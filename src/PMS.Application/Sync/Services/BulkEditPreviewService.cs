using PMS.Application.Sync.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Sync.Services;

public class BulkEditPreviewService
{
    private readonly IRepository<Employee> _empRepo;

    public BulkEditPreviewService(IRepository<Employee> empRepo)
    {
        _empRepo = empRepo;
    }

    public async Task<SyncPreviewDto> PreviewAsync(IBulkEditDataProvider provider, CancellationToken ct = default)
    {
        var preview = new SyncPreviewDto();

        try
        {
            var sourceEmps = await provider.GetEmployeesAsync(ct);
            var existingEmps = await _empRepo.FindAsync(e => true, ct, e => e.Department!);
            var empById = existingEmps.ToDictionary(e => e.Id);

            foreach (var src in sourceEmps)
            {
                // New employee (no Id)
                if (src.Id is null)
                {
                    if (string.IsNullOrWhiteSpace(src.FirstName) || string.IsNullOrWhiteSpace(src.LastName))
                    {
                        preview.Employees.Add(new SyncPreviewItem
                        {
                            Action = "Error",
                            Name = $"{src.FirstName} {src.LastName}".Trim(),
                            Details = "Missing required FirstName/LastName"
                        });
                        preview.Errors.Add("New employee row missing required FirstName/LastName");
                        continue;
                    }

                    var details = new List<string>();
                    if (src.Role is not null) details.Add($"Role: {src.Role}");
                    if (src.PhoneNumber is not null) details.Add($"Phone: {src.PhoneNumber}");
                    if (src.PreferredChannel is not null) details.Add($"Channel: {src.PreferredChannel}");

                    preview.Employees.Add(new SyncPreviewItem
                    {
                        Action = "New",
                        Name = $"{src.FirstName} {src.LastName}",
                        Details = details.Count > 0 ? string.Join("; ", details) : ""
                    });
                    preview.Summary.EmployeesCreated++;
                    continue;
                }

                if (!empById.TryGetValue(src.Id.Value, out var existing))
                {
                    preview.Employees.Add(new SyncPreviewItem
                    {
                        Action = "Error",
                        SageId = src.Id.ToString()!,
                        Name = $"(Id: {src.Id})",
                        Details = "Employee not found"
                    });
                    preview.Errors.Add($"Employee with Id '{src.Id}' not found");
                    continue;
                }

                var changes = new List<string>();

                // Role
                if (src.Role is not null && TryParseRole(src.Role, out var role) && existing.Role != role)
                    changes.Add($"Role: \"{existing.Role}\" -> \"{role}\"");

                // PhoneNumber
                if (src.PhoneNumber is not null && existing.PhoneNumber != src.PhoneNumber)
                    changes.Add($"Phone: \"{existing.PhoneNumber ?? "(none)"}\" -> \"{src.PhoneNumber}\"");

                // PreferredChannel
                if (src.PreferredChannel is not null &&
                    Enum.TryParse<PreferredChannel>(src.PreferredChannel, true, out var channel) &&
                    existing.PreferredChannel != channel)
                    changes.Add($"Channel: \"{existing.PreferredChannel}\" -> \"{channel}\"");

                if (changes.Count > 0)
                {
                    preview.Employees.Add(new SyncPreviewItem
                    {
                        Action = "Update",
                        SageId = "",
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
                        SageId = "",
                        Name = existing.FullName
                    });
                    preview.Summary.EmployeesUnchanged++;
                }
            }
        }
        catch (Exception ex)
        {
            preview.Errors.Add(ex.Message);
        }

        return preview;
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
