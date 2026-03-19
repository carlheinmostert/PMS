using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Employees.Commands;

public record UpdateEmployeeCommand
{
    public Guid EmployeeId { get; init; }
    public Role? Role { get; init; }
    public string? PhoneNumber { get; init; }
    public PreferredChannel? PreferredChannel { get; init; }
}

public class UpdateEmployeeCommandHandler
{
    private readonly IRepository<Employee> _empRepo;

    public UpdateEmployeeCommandHandler(IRepository<Employee> empRepo)
    {
        _empRepo = empRepo;
    }

    public async Task Handle(UpdateEmployeeCommand command, CancellationToken ct = default)
    {
        var emp = await _empRepo.GetByIdAsync(command.EmployeeId, ct)
            ?? throw new InvalidOperationException($"Employee {command.EmployeeId} not found");

        if (command.Role.HasValue) emp.Role = command.Role.Value;
        if (command.PhoneNumber is not null) emp.PhoneNumber = command.PhoneNumber;
        if (command.PreferredChannel.HasValue) emp.PreferredChannel = command.PreferredChannel.Value;

        await _empRepo.UpdateAsync(emp, ct);
    }
}
