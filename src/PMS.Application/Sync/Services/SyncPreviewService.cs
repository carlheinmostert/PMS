using PMS.Application.Sync.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Sync.Services;

public class SyncPreviewService
{
    private readonly IRepository<Employee> _empRepo;
    private readonly IRepository<Department> _deptRepo;

    public SyncPreviewService(IRepository<Employee> empRepo, IRepository<Department> deptRepo)
    {
        _empRepo = empRepo;
        _deptRepo = deptRepo;
    }

    public async Task<SyncPreviewDto> PreviewAsync(ISyncDataProvider provider, CancellationToken ct = default)
    {
        var preview = new SyncPreviewDto();

        try
        {
            // Load source data
            var sourceDepts = await provider.GetDepartmentsAsync(ct);
            var sourceEmps = await provider.GetEmployeesAsync(ct);

            // Load existing data with relationships
            var existingDepts = await _deptRepo.FindAsync(d => true, ct, d => d.ParentDepartment!, d => d.Head!);
            var existingEmps = await _empRepo.FindAsync(e => true, ct, e => e.Manager!, e => e.Department!);

            var deptBySageId = existingDepts.Where(d => d.SageDepartmentId != null)
                .ToDictionary(d => d.SageDepartmentId!);
            var empBySageId = existingEmps.Where(e => e.SageEmployeeId != null)
                .ToDictionary(e => e.SageEmployeeId!);
            var sourceSageIds = sourceEmps.Select(e => e.SageEmployeeId).ToHashSet();

            // Preview departments
            foreach (var src in sourceDepts)
            {
                if (deptBySageId.TryGetValue(src.SageDepartmentId, out var existing))
                {
                    var changes = new List<string>();
                    if (existing.Name != src.Name)
                        changes.Add($"Name: \"{existing.Name}\" -> \"{src.Name}\"");

                    if (changes.Count > 0)
                    {
                        preview.Departments.Add(new SyncPreviewItem
                        {
                            Action = "Update",
                            SageId = src.SageDepartmentId,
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
                            SageId = src.SageDepartmentId,
                            Name = existing.Name
                        });
                        preview.Summary.DepartmentsUnchanged++;
                    }
                }
                else
                {
                    preview.Departments.Add(new SyncPreviewItem
                    {
                        Action = "New",
                        SageId = src.SageDepartmentId,
                        Name = src.Name
                    });
                    preview.Summary.DepartmentsCreated++;
                }
            }

            // Preview employees
            foreach (var src in sourceEmps)
            {
                if (empBySageId.TryGetValue(src.SageEmployeeId, out var existing))
                {
                    var changes = new List<string>();
                    if (existing.FirstName != src.FirstName) changes.Add($"FirstName: \"{existing.FirstName}\" -> \"{src.FirstName}\"");
                    if (existing.LastName != src.LastName) changes.Add($"LastName: \"{existing.LastName}\" -> \"{src.LastName}\"");
                    if (existing.Email != src.Email) changes.Add($"Email: \"{existing.Email}\" -> \"{src.Email}\"");
                    if (existing.Title != src.Title) changes.Add($"Title: \"{existing.Title}\" -> \"{src.Title}\"");
                    if (existing.JobLevel != src.JobLevel) changes.Add($"JobLevel: \"{existing.JobLevel}\" -> \"{src.JobLevel}\"");
                    if (existing.PhoneNumber != src.PhoneNumber) changes.Add($"Phone: \"{existing.PhoneNumber}\" -> \"{src.PhoneNumber}\"");
                    if (existing.HireDate != src.HireDate) changes.Add($"HireDate: \"{existing.HireDate:yyyy-MM-dd}\" -> \"{src.HireDate:yyyy-MM-dd}\"");

                    // Check department change
                    if (src.SageDepartmentId is not null && deptBySageId.TryGetValue(src.SageDepartmentId, out var dept))
                    {
                        if (existing.DepartmentId != dept.Id)
                            changes.Add($"Department: \"{existing.Department?.Name}\" -> \"{dept.Name}\"");
                    }

                    // Check manager change
                    if (src.SageManagerId is not null && empBySageId.TryGetValue(src.SageManagerId, out var mgr))
                    {
                        if (existing.ManagerId != mgr.Id)
                        {
                            preview.ManagerChanges.Add(new ManagerChangePreview
                            {
                                EmployeeName = existing.FullName,
                                PreviousManager = existing.Manager?.FullName,
                                NewManager = mgr.FullName
                            });
                            changes.Add($"Manager: \"{existing.Manager?.FullName}\" -> \"{mgr.FullName}\"");
                        }
                    }
                    else if (src.SageManagerId is null && existing.ManagerId is not null)
                    {
                        preview.ManagerChanges.Add(new ManagerChangePreview
                        {
                            EmployeeName = existing.FullName,
                            PreviousManager = existing.Manager?.FullName,
                            NewManager = null
                        });
                        changes.Add($"Manager: \"{existing.Manager?.FullName}\" -> (none)");
                    }

                    if (changes.Count > 0)
                    {
                        preview.Employees.Add(new SyncPreviewItem
                        {
                            Action = "Update",
                            SageId = src.SageEmployeeId,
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
                            SageId = src.SageEmployeeId,
                            Name = existing.FullName
                        });
                        preview.Summary.EmployeesUnchanged++;
                    }
                }
                else
                {
                    preview.Employees.Add(new SyncPreviewItem
                    {
                        Action = "New",
                        SageId = src.SageEmployeeId,
                        Name = $"{src.FirstName} {src.LastName}"
                    });
                    preview.Summary.EmployeesCreated++;
                }
            }

            // Deactivations
            foreach (var existing in existingEmps)
            {
                if (existing.SageEmployeeId is not null && !sourceSageIds.Contains(existing.SageEmployeeId))
                {
                    preview.Employees.Add(new SyncPreviewItem
                    {
                        Action = "Deactivate",
                        SageId = existing.SageEmployeeId,
                        Name = existing.FullName,
                        Details = "Will be deactivated (not in source data)"
                    });
                    preview.Summary.EmployeesDeactivated++;
                }
            }
        }
        catch (Exception ex)
        {
            preview.Errors.Add(ex.Message);
        }

        return preview;
    }
}
