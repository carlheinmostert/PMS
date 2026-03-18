using PMS.Application.Sync.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Sync.Services;

public class SyncEngine
{
    private readonly IRepository<Employee> _empRepo;
    private readonly IRepository<Department> _deptRepo;

    public SyncEngine(IRepository<Employee> empRepo, IRepository<Department> deptRepo)
    {
        _empRepo = empRepo;
        _deptRepo = deptRepo;
    }

    public async Task<SyncResultDto> RunAsync(ISyncDataProvider provider, CancellationToken ct = default)
    {
        var result = new SyncResultDto();

        // Sync departments first
        var sourceDepts = await provider.GetDepartmentsAsync(ct);
        var existingDepts = await _deptRepo.GetAllAsync(ct);
        var deptBySageId = existingDepts.Where(d => d.SageDepartmentId != null)
            .ToDictionary(d => d.SageDepartmentId!);

        foreach (var src in sourceDepts)
        {
            if (deptBySageId.TryGetValue(src.SageDepartmentId, out var existing))
            {
                if (existing.Name != src.Name)
                {
                    existing.Name = src.Name;
                    await _deptRepo.UpdateAsync(existing, ct);
                    result.DepartmentsUpdated++;
                }
            }
            else
            {
                var dept = new Department { Name = src.Name, SageDepartmentId = src.SageDepartmentId };
                await _deptRepo.AddAsync(dept, ct);
                deptBySageId[src.SageDepartmentId] = dept;
                result.DepartmentsCreated++;
            }
        }

        // Sync employees
        var sourceEmps = await provider.GetEmployeesAsync(ct);
        var existingEmps = await _empRepo.GetAllAsync(ct);
        var empBySageId = existingEmps.Where(e => e.SageEmployeeId != null)
            .ToDictionary(e => e.SageEmployeeId!);
        var sourceSageIds = sourceEmps.Select(e => e.SageEmployeeId).ToHashSet();

        // Create or update
        foreach (var src in sourceEmps)
        {
            if (empBySageId.TryGetValue(src.SageEmployeeId, out var existing))
            {
                var changed = false;
                if (existing.FirstName != src.FirstName) { existing.FirstName = src.FirstName; changed = true; }
                if (existing.LastName != src.LastName) { existing.LastName = src.LastName; changed = true; }
                if (existing.Email != src.Email) { existing.Email = src.Email; changed = true; }
                if (existing.Title != src.Title) { existing.Title = src.Title; changed = true; }
                if (existing.JobLevel != src.JobLevel) { existing.JobLevel = src.JobLevel; changed = true; }
                if (existing.PhoneNumber != src.PhoneNumber) { existing.PhoneNumber = src.PhoneNumber; changed = true; }
                if (existing.HireDate != src.HireDate) { existing.HireDate = src.HireDate; changed = true; }

                // Resolve department
                if (src.SageDepartmentId is not null && deptBySageId.TryGetValue(src.SageDepartmentId, out var dept))
                {
                    if (existing.DepartmentId != dept.Id) { existing.DepartmentId = dept.Id; changed = true; }
                }

                // Resolve manager
                if (src.SageManagerId is not null && empBySageId.TryGetValue(src.SageManagerId, out var mgr))
                {
                    if (existing.ManagerId != mgr.Id)
                    {
                        result.ManagerChanges.Add($"{existing.FullName}: manager changed from {existing.ManagerId} to {mgr.Id}");
                        existing.ManagerId = mgr.Id;
                        changed = true;
                    }
                }

                if (changed)
                {
                    await _empRepo.UpdateAsync(existing, ct);
                    result.EmployeesUpdated++;
                }
                else
                {
                    result.EmployeesSkipped++;
                }
            }
            else
            {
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

                if (src.SageDepartmentId is not null && deptBySageId.TryGetValue(src.SageDepartmentId, out var dept))
                    emp.DepartmentId = dept.Id;

                await _empRepo.AddAsync(emp, ct);
                empBySageId[src.SageEmployeeId] = emp;
                result.EmployeesCreated++;
            }
        }

        // Deactivate missing employees
        foreach (var existing in existingEmps)
        {
            if (existing.SageEmployeeId is not null && !sourceSageIds.Contains(existing.SageEmployeeId))
            {
                existing.SoftDelete();
                await _empRepo.UpdateAsync(existing, ct);
                result.EmployeesDeactivated++;
            }
        }

        return result;
    }
}
