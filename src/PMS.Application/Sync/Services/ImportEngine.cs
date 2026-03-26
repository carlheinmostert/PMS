using Microsoft.Extensions.Logging;
using PMS.Application.Sync.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Sync.Services;

public class ImportEngine
{
    private readonly IRepository<Employee> _empRepo;
    private readonly IRepository<Department> _deptRepo;
    private readonly ILogger<ImportEngine> _logger;

    public ImportEngine(IRepository<Employee> empRepo, IRepository<Department> deptRepo, ILogger<ImportEngine> logger)
    {
        _empRepo = empRepo;
        _deptRepo = deptRepo;
        _logger = logger;
    }

    public async Task<SyncResultDto> RunAsync(IImportDataProvider provider, CancellationToken ct = default)
    {
        _logger.LogInformation("Import started");
        var result = new SyncResultDto();

        // Phase 1: Departments
        var sourceDepts = await provider.GetDepartmentsAsync(ct);
        var existingDepts = await _deptRepo.GetAllAsync(ct);
        var deptById = existingDepts.ToDictionary(d => d.Id);
        var deptBySageId = existingDepts.Where(d => d.SageDepartmentId != null)
            .ToDictionary(d => d.SageDepartmentId!);
        var allDepts = existingDepts.ToList(); // mutable list including newly created

        // Load existing employees for HeadEmail resolution (against DB employees only)
        var existingEmps = await _empRepo.GetAllAsync(ct);
        var empByEmail = existingEmps.Where(e => !string.IsNullOrEmpty(e.Email))
            .GroupBy(e => e.Email, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < sourceDepts.Count; i++)
        {
            var src = sourceDepts[i];
            var rowLabel = $"Departments row {i + 2}";

            try
            {
                var existing = MatchDepartment(src, deptById, deptBySageId);

                if (existing is not null)
                {
                    var changed = false;

                    if (src.Name is not null && existing.Name != src.Name)
                    {
                        existing.Name = src.Name;
                        changed = true;
                    }

                    if (src.SageDepartmentId is not null && existing.SageDepartmentId != src.SageDepartmentId)
                    {
                        existing.SageDepartmentId = src.SageDepartmentId;
                        changed = true;
                    }

                    // Resolve ParentDepartmentName
                    if (src.ParentDepartmentName is not null)
                    {
                        var parentResult = ResolveDepartmentByName(src.ParentDepartmentName, allDepts);
                        if (parentResult.Error is not null)
                        {
                            result.Errors.Add($"{rowLabel}: {parentResult.Error}");
                        }
                        else if (parentResult.Department is not null && existing.ParentDepartmentId != parentResult.Department.Id)
                        {
                            existing.ParentDepartmentId = parentResult.Department.Id;
                            changed = true;
                        }
                    }

                    // Resolve HeadEmail (against existing employees only)
                    if (src.HeadEmail is not null)
                    {
                        var headResult = ResolveEmployeeByEmail(src.HeadEmail, empByEmail);
                        if (headResult.Error is not null)
                        {
                            result.Errors.Add($"{rowLabel}: {headResult.Error}");
                        }
                        else if (headResult.Employee is not null && existing.HeadId != headResult.Employee.Id)
                        {
                            existing.HeadId = headResult.Employee.Id;
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        await _deptRepo.UpdateAsync(existing, ct);
                        result.DepartmentsUpdated++;
                    }
                }
                else
                {
                    // Create new department
                    if (string.IsNullOrWhiteSpace(src.Name))
                    {
                        result.Errors.Add($"{rowLabel}: New department missing required Name -- skipped");
                        continue;
                    }

                    var dept = new Department
                    {
                        Name = src.Name,
                        SageDepartmentId = src.SageDepartmentId
                    };

                    // Resolve ParentDepartmentName
                    if (src.ParentDepartmentName is not null)
                    {
                        var parentResult = ResolveDepartmentByName(src.ParentDepartmentName, allDepts);
                        if (parentResult.Error is not null)
                            result.Errors.Add($"{rowLabel}: {parentResult.Error}");
                        else if (parentResult.Department is not null)
                            dept.ParentDepartmentId = parentResult.Department.Id;
                    }

                    // Resolve HeadEmail (against existing employees only)
                    if (src.HeadEmail is not null)
                    {
                        var headResult = ResolveEmployeeByEmail(src.HeadEmail, empByEmail);
                        if (headResult.Error is not null)
                            result.Errors.Add($"{rowLabel}: {headResult.Error}");
                        else if (headResult.Employee is not null)
                            dept.HeadId = headResult.Employee.Id;
                    }

                    await _deptRepo.AddAsync(dept, ct);
                    deptById[dept.Id] = dept;
                    if (dept.SageDepartmentId is not null)
                        deptBySageId[dept.SageDepartmentId] = dept;
                    allDepts.Add(dept);
                    result.DepartmentsCreated++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Import error at {RowLabel}", rowLabel);
                result.Errors.Add($"{rowLabel}: {ex.Message}");
            }
        }

        _logger.LogInformation("Departments processed: {Created} created, {Updated} updated", result.DepartmentsCreated, result.DepartmentsUpdated);

        // Phase 2: Employees
        var sourceEmps = await provider.GetEmployeesAsync(ct);
        // Reload employees to include any that may have been referenced
        var empById = existingEmps.ToDictionary(e => e.Id);
        var empBySageId = existingEmps.Where(e => e.SageEmployeeId != null)
            .ToDictionary(e => e.SageEmployeeId!);
        var allEmps = existingEmps.ToList(); // mutable list including newly created

        for (var i = 0; i < sourceEmps.Count; i++)
        {
            var src = sourceEmps[i];
            var rowLabel = $"Employees row {i + 2}";

            try
            {
                var existing = MatchEmployee(src, empById, empBySageId);

                if (existing is not null)
                {
                    var changed = false;

                    // Update any non-null field
                    if (src.FirstName is not null && existing.FirstName != src.FirstName) { existing.FirstName = src.FirstName; changed = true; }
                    if (src.LastName is not null && existing.LastName != src.LastName) { existing.LastName = src.LastName; changed = true; }
                    if (src.Email is not null && existing.Email != src.Email)
                    {
                        // Update the email lookup
                        RemoveFromEmailLookup(empByEmail, existing.Email, existing);
                        existing.Email = src.Email;
                        AddToEmailLookup(empByEmail, existing.Email, existing);
                        changed = true;
                    }
                    if (src.Title is not null && existing.Title != src.Title) { existing.Title = src.Title; changed = true; }
                    if (src.JobLevel is not null && existing.JobLevel != src.JobLevel) { existing.JobLevel = src.JobLevel; changed = true; }
                    if (src.PhoneNumber is not null && existing.PhoneNumber != src.PhoneNumber) { existing.PhoneNumber = src.PhoneNumber; changed = true; }
                    if (src.HireDate is not null && existing.HireDate?.Date != src.HireDate.Value.Date) { existing.HireDate = src.HireDate; changed = true; }
                    if (src.SageEmployeeId is not null && existing.SageEmployeeId != src.SageEmployeeId) { existing.SageEmployeeId = src.SageEmployeeId; changed = true; }

                    // Resolve DepartmentName
                    if (src.DepartmentName is not null)
                    {
                        var deptResult = ResolveDepartmentByName(src.DepartmentName, allDepts);
                        if (deptResult.Error is not null)
                            result.Errors.Add($"{rowLabel}: {deptResult.Error}");
                        else if (deptResult.Department is not null && existing.DepartmentId != deptResult.Department.Id)
                        {
                            existing.DepartmentId = deptResult.Department.Id;
                            changed = true;
                        }
                    }

                    // Resolve ManagerEmail
                    if (src.ManagerEmail is not null)
                    {
                        var mgrResult = ResolveEmployeeByEmail(src.ManagerEmail, empByEmail);
                        if (mgrResult.Error is not null)
                            result.Errors.Add($"{rowLabel}: {mgrResult.Error}");
                        else if (mgrResult.Employee is not null && existing.ManagerId != mgrResult.Employee.Id)
                        {
                            result.ManagerChanges.Add($"{existing.FullName}: manager changed to {mgrResult.Employee.FullName}");
                            existing.ManagerId = mgrResult.Employee.Id;
                            changed = true;
                        }
                    }

                    // Parse Role
                    if (src.Role is not null && TryParseRole(src.Role, out var role) && existing.Role != role)
                    {
                        existing.Role = role;
                        changed = true;
                    }

                    // Parse PreferredChannel
                    if (src.PreferredChannel is not null &&
                        Enum.TryParse<PreferredChannel>(src.PreferredChannel, true, out var channel) &&
                        existing.PreferredChannel != channel)
                    {
                        existing.PreferredChannel = channel;
                        changed = true;
                    }

                    // Parse Status
                    if (src.Status is not null)
                    {
                        if (string.Equals(src.Status, "Inactive", StringComparison.OrdinalIgnoreCase) && !existing.IsDeleted)
                        {
                            existing.SoftDelete();
                            changed = true;
                            result.EmployeesDeactivated++;
                        }
                        else if (string.Equals(src.Status, "Active", StringComparison.OrdinalIgnoreCase) && existing.IsDeleted)
                        {
                            existing.IsDeleted = false;
                            existing.DeletedAt = null;
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        await _empRepo.UpdateAsync(existing, ct);
                        // Only count as updated if not already counted as deactivated
                        if (!(src.Status is not null && string.Equals(src.Status, "Inactive", StringComparison.OrdinalIgnoreCase) && existing.IsDeleted))
                            result.EmployeesUpdated++;
                    }
                    else
                    {
                        result.EmployeesSkipped++;
                    }
                }
                else
                {
                    // Create new employee
                    if (string.IsNullOrWhiteSpace(src.FirstName) || string.IsNullOrWhiteSpace(src.LastName) || string.IsNullOrWhiteSpace(src.Email))
                    {
                        result.Errors.Add($"{rowLabel}: New employee missing required FirstName/LastName/Email -- skipped");
                        result.EmployeesSkipped++;
                        continue;
                    }

                    var emp = new Employee
                    {
                        FirstName = src.FirstName,
                        LastName = src.LastName,
                        Email = src.Email,
                        Title = src.Title,
                        JobLevel = src.JobLevel,
                        PhoneNumber = src.PhoneNumber,
                        HireDate = src.HireDate,
                        SageEmployeeId = src.SageEmployeeId
                    };

                    // Resolve DepartmentName
                    if (src.DepartmentName is not null)
                    {
                        var deptResult = ResolveDepartmentByName(src.DepartmentName, allDepts);
                        if (deptResult.Error is not null)
                            result.Errors.Add($"{rowLabel}: {deptResult.Error}");
                        else if (deptResult.Department is not null)
                            emp.DepartmentId = deptResult.Department.Id;
                    }

                    // Resolve ManagerEmail (includes newly created employees)
                    if (src.ManagerEmail is not null)
                    {
                        var mgrResult = ResolveEmployeeByEmail(src.ManagerEmail, empByEmail);
                        if (mgrResult.Error is not null)
                            result.Errors.Add($"{rowLabel}: {mgrResult.Error}");
                        else if (mgrResult.Employee is not null)
                            emp.ManagerId = mgrResult.Employee.Id;
                    }

                    // Parse Role
                    if (src.Role is not null && TryParseRole(src.Role, out var role))
                        emp.Role = role;

                    // Parse PreferredChannel
                    if (src.PreferredChannel is not null &&
                        Enum.TryParse<PreferredChannel>(src.PreferredChannel, true, out var channel))
                        emp.PreferredChannel = channel;

                    // Parse Status
                    if (src.Status is not null && string.Equals(src.Status, "Inactive", StringComparison.OrdinalIgnoreCase))
                        emp.SoftDelete();

                    await _empRepo.AddAsync(emp, ct);
                    empById[emp.Id] = emp;
                    if (emp.SageEmployeeId is not null)
                        empBySageId[emp.SageEmployeeId] = emp;
                    AddToEmailLookup(empByEmail, emp.Email, emp);
                    allEmps.Add(emp);
                    result.EmployeesCreated++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Import error at {RowLabel}", rowLabel);
                result.Errors.Add($"{rowLabel}: {ex.Message}");
            }
        }

        _logger.LogInformation("Import completed: {EmpCreated} employees created, {EmpUpdated} updated, {DeptCreated} departments created, {DeptUpdated} updated, {ErrorCount} errors",
            result.EmployeesCreated, result.EmployeesUpdated, result.DepartmentsCreated, result.DepartmentsUpdated, result.Errors.Count);

        return result;
    }

    private static Department? MatchDepartment(
        ImportDepartmentDto src,
        Dictionary<Guid, Department> byId,
        Dictionary<string, Department> bySageId)
    {
        if (src.Id is not null && byId.TryGetValue(src.Id.Value, out var byIdMatch))
            return byIdMatch;
        if (src.SageDepartmentId is not null && bySageId.TryGetValue(src.SageDepartmentId, out var bySageMatch))
            return bySageMatch;
        return null;
    }

    private static Employee? MatchEmployee(
        ImportEmployeeDto src,
        Dictionary<Guid, Employee> byId,
        Dictionary<string, Employee> bySageId)
    {
        if (src.Id is not null && byId.TryGetValue(src.Id.Value, out var byIdMatch))
            return byIdMatch;
        if (src.SageEmployeeId is not null && bySageId.TryGetValue(src.SageEmployeeId, out var bySageMatch))
            return bySageMatch;
        return null;
    }

    private static (Department? Department, string? Error) ResolveDepartmentByName(string name, List<Department> allDepts)
    {
        var matches = allDepts.Where(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count == 0)
            return (null, $"Department '{name}' not found");
        if (matches.Count > 1)
            return (null, $"Ambiguous department name '{name}' -- {matches.Count} matches found");
        return (matches[0], null);
    }

    private static (Employee? Employee, string? Error) ResolveEmployeeByEmail(
        string email,
        Dictionary<string, List<Employee>> byEmail)
    {
        if (!byEmail.TryGetValue(email, out var matches) || matches.Count == 0)
            return (null, $"Employee with email '{email}' not found");
        if (matches.Count > 1)
            return (null, $"Ambiguous email '{email}' -- {matches.Count} matches found");
        return (matches[0], null);
    }

    private static void AddToEmailLookup(Dictionary<string, List<Employee>> byEmail, string email, Employee emp)
    {
        if (string.IsNullOrEmpty(email)) return;
        if (!byEmail.TryGetValue(email, out var list))
        {
            list = [];
            byEmail[email] = list;
        }
        list.Add(emp);
    }

    private static void RemoveFromEmailLookup(Dictionary<string, List<Employee>> byEmail, string email, Employee emp)
    {
        if (string.IsNullOrEmpty(email)) return;
        if (byEmail.TryGetValue(email, out var list))
            list.Remove(emp);
    }

    private static bool TryParseRole(string roleStr, out Role role)
    {
        role = default;
        var parts = roleStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Role combined = 0;
        foreach (var part in parts)
        {
            if (!Enum.TryParse<Role>(part, true, out var parsed))
                return false;
            combined |= parsed;
        }
        role = combined;
        return combined != 0;
    }
}
