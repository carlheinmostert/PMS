using Microsoft.Extensions.Logging;
using PMS.Application.Sync.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Sync.Services;

public class ImportPreviewService
{
    private readonly IRepository<Employee> _empRepo;
    private readonly IRepository<Department> _deptRepo;
    private readonly ILogger<ImportPreviewService> _logger;

    public ImportPreviewService(IRepository<Employee> empRepo, IRepository<Department> deptRepo, ILogger<ImportPreviewService> logger)
    {
        _empRepo = empRepo;
        _deptRepo = deptRepo;
        _logger = logger;
    }

    public async Task<SyncPreviewDto> GeneratePreviewAsync(IImportDataProvider provider, CancellationToken ct = default)
    {
        _logger.LogInformation("Import preview started");
        var preview = new SyncPreviewDto();

        try
        {
            var sourceDepts = await provider.GetDepartmentsAsync(ct);
            var sourceEmps = await provider.GetEmployeesAsync(ct);

            var existingDepts = await _deptRepo.FindAsync(d => true, ct, d => d.ParentDepartment!, d => d.Head!);
            var existingEmps = await _empRepo.FindAsync(e => true, ct, e => e.Manager!, e => e.Department!);

            var deptById = existingDepts.ToDictionary(d => d.Id);
            var deptBySageId = existingDepts.Where(d => d.SageDepartmentId != null)
                .ToDictionary(d => d.SageDepartmentId!);
            var allDeptNames = existingDepts.ToList(); // track all depts for name resolution

            var empById = existingEmps.ToDictionary(e => e.Id);
            var empBySageId = existingEmps.Where(e => e.SageEmployeeId != null)
                .ToDictionary(e => e.SageEmployeeId!);
            var empByEmail = existingEmps.Where(e => !string.IsNullOrEmpty(e.Email))
                .GroupBy(e => e.Email, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            // Preview departments
            foreach (var src in sourceDepts)
            {
                var existing = MatchDepartment(src, deptById, deptBySageId);

                if (existing is not null)
                {
                    var changes = new List<string>();

                    if (src.Name is not null && existing.Name != src.Name)
                        changes.Add($"Name: \"{existing.Name}\" -> \"{src.Name}\"");

                    if (src.SageDepartmentId is not null && existing.SageDepartmentId != src.SageDepartmentId)
                        changes.Add($"SageId: \"{existing.SageDepartmentId ?? "(none)"}\" -> \"{src.SageDepartmentId}\"");

                    if (src.ParentDepartmentName is not null)
                    {
                        var parentResult = ResolveDepartmentByName(src.ParentDepartmentName, allDeptNames);
                        if (parentResult.Error is not null)
                        {
                            changes.Add($"Parent: ERROR - {parentResult.Error}");
                            preview.Errors.Add(parentResult.Error);
                        }
                        else if (parentResult.Department is not null && existing.ParentDepartmentId != parentResult.Department.Id)
                        {
                            changes.Add($"Parent: \"{existing.ParentDepartment?.Name ?? "(none)"}\" -> \"{parentResult.Department.Name}\"");
                        }
                    }

                    if (src.HeadEmail is not null)
                    {
                        var headResult = ResolveEmployeeByEmail(src.HeadEmail, empByEmail);
                        if (headResult.Error is not null)
                        {
                            changes.Add($"Head: ERROR - {headResult.Error}");
                            preview.Errors.Add(headResult.Error);
                        }
                        else if (headResult.Employee is not null && existing.HeadId != headResult.Employee.Id)
                        {
                            changes.Add($"Head: \"{existing.Head?.FullName ?? "(none)"}\" -> \"{headResult.Employee.FullName}\"");
                        }
                    }

                    if (changes.Count > 0)
                    {
                        preview.Departments.Add(new SyncPreviewItem
                        {
                            Action = "Update",
                            SageId = existing.SageDepartmentId ?? "",
                            Name = existing.Name,
                            Details = string.Join("; ", changes)
                        });
                        preview.Summary.DepartmentsUpdated++;
                    }
                    else
                    {
                        preview.Departments.Add(new SyncPreviewItem
                        {
                            Action = "Unchanged",
                            SageId = existing.SageDepartmentId ?? "",
                            Name = existing.Name
                        });
                        preview.Summary.DepartmentsUnchanged++;
                    }
                }
                else
                {
                    // New department
                    if (string.IsNullOrWhiteSpace(src.Name))
                    {
                        preview.Departments.Add(new SyncPreviewItem
                        {
                            Action = "Error",
                            Name = "(unnamed)",
                            Details = "Missing required Name"
                        });
                        preview.Errors.Add("New department missing required Name");
                        continue;
                    }

                    var details = new List<string>();
                    if (src.SageDepartmentId is not null) details.Add($"SageId: {src.SageDepartmentId}");

                    if (src.ParentDepartmentName is not null)
                    {
                        var parentResult = ResolveDepartmentByName(src.ParentDepartmentName, allDeptNames);
                        if (parentResult.Error is not null)
                        {
                            details.Add($"Parent: ERROR - {parentResult.Error}");
                            preview.Errors.Add(parentResult.Error);
                        }
                        else
                        {
                            details.Add($"Parent: {src.ParentDepartmentName}");
                        }
                    }

                    if (src.HeadEmail is not null)
                    {
                        var headResult = ResolveEmployeeByEmail(src.HeadEmail, empByEmail);
                        if (headResult.Error is not null)
                        {
                            details.Add($"Head: ERROR - {headResult.Error}");
                            preview.Errors.Add(headResult.Error);
                        }
                        else
                        {
                            details.Add($"Head: {headResult.Employee?.FullName}");
                        }
                    }

                    preview.Departments.Add(new SyncPreviewItem
                    {
                        Action = "New",
                        SageId = src.SageDepartmentId ?? "",
                        Name = src.Name,
                        Details = details.Count > 0 ? string.Join("; ", details) : ""
                    });
                    preview.Summary.DepartmentsCreated++;

                    // Track the new department for subsequent name resolution
                    allDeptNames.Add(new Department { Name = src.Name });
                }
            }

            // Preview employees
            foreach (var src in sourceEmps)
            {
                var existing = MatchEmployee(src, empById, empBySageId);

                if (existing is not null)
                {
                    var changes = new List<string>();

                    if (src.FirstName is not null && existing.FirstName != src.FirstName)
                        changes.Add($"FirstName: \"{existing.FirstName}\" -> \"{src.FirstName}\"");
                    if (src.LastName is not null && existing.LastName != src.LastName)
                        changes.Add($"LastName: \"{existing.LastName}\" -> \"{src.LastName}\"");
                    if (src.Email is not null && existing.Email != src.Email)
                        changes.Add($"Email: \"{existing.Email}\" -> \"{src.Email}\"");
                    if (src.Title is not null && existing.Title != src.Title)
                        changes.Add($"Title: \"{existing.Title ?? "(none)"}\" -> \"{src.Title}\"");
                    if (src.JobLevel is not null && existing.JobLevel != src.JobLevel)
                        changes.Add($"JobLevel: \"{existing.JobLevel ?? "(none)"}\" -> \"{src.JobLevel}\"");
                    if (src.PhoneNumber is not null && existing.PhoneNumber != src.PhoneNumber)
                        changes.Add($"Phone: \"{existing.PhoneNumber ?? "(none)"}\" -> \"{src.PhoneNumber}\"");
                    if (src.HireDate is not null && existing.HireDate?.Date != src.HireDate.Value.Date)
                        changes.Add($"HireDate: \"{existing.HireDate:yyyy-MM-dd}\" -> \"{src.HireDate:yyyy-MM-dd}\"");
                    if (src.SageEmployeeId is not null && existing.SageEmployeeId != src.SageEmployeeId)
                        changes.Add($"SageId: \"{existing.SageEmployeeId ?? "(none)"}\" -> \"{src.SageEmployeeId}\"");

                    // DepartmentName
                    if (src.DepartmentName is not null)
                    {
                        var deptResult = ResolveDepartmentByName(src.DepartmentName, allDeptNames);
                        if (deptResult.Error is not null)
                        {
                            changes.Add($"Department: ERROR - {deptResult.Error}");
                            preview.Errors.Add(deptResult.Error);
                        }
                        else if (deptResult.Department is not null && existing.DepartmentId != deptResult.Department.Id)
                        {
                            changes.Add($"Department: \"{existing.Department?.Name ?? "(none)"}\" -> \"{deptResult.Department.Name}\"");
                        }
                    }

                    // ManagerEmail
                    if (src.ManagerEmail is not null)
                    {
                        var mgrResult = ResolveEmployeeByEmail(src.ManagerEmail, empByEmail);
                        if (mgrResult.Error is not null)
                        {
                            changes.Add($"Manager: ERROR - {mgrResult.Error}");
                            preview.Errors.Add(mgrResult.Error);
                        }
                        else if (mgrResult.Employee is not null && existing.ManagerId != mgrResult.Employee.Id)
                        {
                            preview.ManagerChanges.Add(new ManagerChangePreview
                            {
                                EmployeeName = existing.FullName,
                                PreviousManager = existing.Manager?.FullName,
                                NewManager = mgrResult.Employee.FullName
                            });
                            changes.Add($"Manager: \"{existing.Manager?.FullName ?? "(none)"}\" -> \"{mgrResult.Employee.FullName}\"");
                        }
                    }

                    // Role
                    if (src.Role is not null && TryParseRole(src.Role, out var role) && existing.Role != role)
                        changes.Add($"Role: \"{existing.Role}\" -> \"{role}\"");

                    // PreferredChannel
                    if (src.PreferredChannel is not null &&
                        Enum.TryParse<PreferredChannel>(src.PreferredChannel, true, out var channel) &&
                        existing.PreferredChannel != channel)
                        changes.Add($"Channel: \"{existing.PreferredChannel}\" -> \"{channel}\"");

                    // Status
                    if (src.Status is not null)
                    {
                        if (string.Equals(src.Status, "Inactive", StringComparison.OrdinalIgnoreCase) && !existing.IsDeleted)
                        {
                            preview.Employees.Add(new SyncPreviewItem
                            {
                                Action = "Deactivate",
                                SageId = existing.SageEmployeeId ?? "",
                                Name = existing.FullName,
                                Details = "Will be deactivated (Status: Inactive)"
                            });
                            preview.Summary.EmployeesDeactivated++;
                            continue; // skip to next, deactivate takes precedence
                        }
                        else if (string.Equals(src.Status, "Active", StringComparison.OrdinalIgnoreCase) && existing.IsDeleted)
                        {
                            changes.Add("Status: \"Inactive\" -> \"Active\" (reactivated)");
                        }
                    }

                    if (changes.Count > 0)
                    {
                        preview.Employees.Add(new SyncPreviewItem
                        {
                            Action = "Update",
                            SageId = existing.SageEmployeeId ?? "",
                            Name = existing.FullName,
                            Details = string.Join("; ", changes)
                        });
                        preview.Summary.EmployeesUpdated++;
                    }
                    else
                    {
                        preview.Employees.Add(new SyncPreviewItem
                        {
                            Action = "Unchanged",
                            SageId = existing.SageEmployeeId ?? "",
                            Name = existing.FullName
                        });
                        preview.Summary.EmployeesUnchanged++;
                    }
                }
                else
                {
                    // New employee
                    if (string.IsNullOrWhiteSpace(src.FirstName) || string.IsNullOrWhiteSpace(src.LastName) || string.IsNullOrWhiteSpace(src.Email))
                    {
                        preview.Employees.Add(new SyncPreviewItem
                        {
                            Action = "Error",
                            Name = $"{src.FirstName} {src.LastName}".Trim(),
                            Details = "Missing required FirstName/LastName/Email"
                        });
                        preview.Errors.Add("New employee row missing required FirstName/LastName/Email");
                        continue;
                    }

                    var details = new List<string>();
                    if (src.Role is not null) details.Add($"Role: {src.Role}");
                    if (src.PhoneNumber is not null) details.Add($"Phone: {src.PhoneNumber}");
                    if (src.PreferredChannel is not null) details.Add($"Channel: {src.PreferredChannel}");

                    if (src.DepartmentName is not null)
                    {
                        var deptResult = ResolveDepartmentByName(src.DepartmentName, allDeptNames);
                        if (deptResult.Error is not null)
                        {
                            details.Add($"Department: ERROR - {deptResult.Error}");
                            preview.Errors.Add(deptResult.Error);
                        }
                        else
                        {
                            details.Add($"Department: {src.DepartmentName}");
                        }
                    }

                    if (src.ManagerEmail is not null)
                    {
                        var mgrResult = ResolveEmployeeByEmail(src.ManagerEmail, empByEmail);
                        if (mgrResult.Error is not null)
                        {
                            details.Add($"Manager: ERROR - {mgrResult.Error}");
                            preview.Errors.Add(mgrResult.Error);
                        }
                        else
                        {
                            details.Add($"Manager: {mgrResult.Employee?.FullName}");
                        }
                    }

                    preview.Employees.Add(new SyncPreviewItem
                    {
                        Action = "New",
                        SageId = src.SageEmployeeId ?? "",
                        Name = $"{src.FirstName} {src.LastName}",
                        Details = details.Count > 0 ? string.Join("; ", details) : ""
                    });
                    preview.Summary.EmployeesCreated++;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import preview failed");
            preview.Errors.Add(ex.Message);
        }

        _logger.LogInformation("Import preview completed: {DeptCount} departments, {EmpCount} employees, {ErrorCount} errors",
            preview.Departments.Count, preview.Employees.Count, preview.Errors.Count);

        return preview;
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
