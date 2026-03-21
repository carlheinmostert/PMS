using PMS.Application.Sync.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Sync.Services;

public class BulkEditEngine
{
    private readonly IRepository<Employee> _empRepo;

    public BulkEditEngine(IRepository<Employee> empRepo)
    {
        _empRepo = empRepo;
    }

    public async Task<SyncResultDto> RunAsync(IBulkEditDataProvider provider, CancellationToken ct = default)
    {
        var result = new SyncResultDto();

        var sourceEmps = await provider.GetEmployeesAsync(ct);
        var existingEmps = await _empRepo.GetAllAsync(ct);
        var empById = existingEmps.ToDictionary(e => e.Id);

        foreach (var src in sourceEmps)
        {
            // New employee (no Id)
            if (src.Id is null)
            {
                if (string.IsNullOrWhiteSpace(src.FirstName) || string.IsNullOrWhiteSpace(src.LastName))
                {
                    result.Errors.Add($"New employee row missing required FirstName/LastName — skipped");
                    result.EmployeesSkipped++;
                    continue;
                }

                var newEmp = new Employee
                {
                    FirstName = src.FirstName,
                    LastName = src.LastName,
                    Email = src.Email ?? string.Empty,
                    PhoneNumber = src.PhoneNumber
                };

                if (src.Role is not null && TryParseRole(src.Role, out var newRole))
                    newEmp.Role = newRole;

                if (src.PreferredChannel is not null &&
                    Enum.TryParse<PreferredChannel>(src.PreferredChannel, true, out var newChannel))
                    newEmp.PreferredChannel = newChannel;

                await _empRepo.AddAsync(newEmp, ct);
                result.EmployeesCreated++;
                continue;
            }

            if (!empById.TryGetValue(src.Id.Value, out var existing))
            {
                result.Errors.Add($"Employee with Id '{src.Id}' not found — skipped");
                result.EmployeesSkipped++;
                continue;
            }

            var changed = false;

            // Role
            if (src.Role is not null && TryParseRole(src.Role, out var role) && existing.Role != role)
            {
                existing.Role = role;
                changed = true;
            }

            // PhoneNumber
            if (src.PhoneNumber is not null && existing.PhoneNumber != src.PhoneNumber)
            {
                existing.PhoneNumber = src.PhoneNumber;
                changed = true;
            }

            // PreferredChannel
            if (src.PreferredChannel is not null &&
                Enum.TryParse<PreferredChannel>(src.PreferredChannel, true, out var channel) &&
                existing.PreferredChannel != channel)
            {
                existing.PreferredChannel = channel;
                changed = true;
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

        return result;
    }

    private static bool TryParseRole(string roleStr, out Role role)
    {
        role = default;
        // Support comma-separated flags like "Employee, Manager"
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
