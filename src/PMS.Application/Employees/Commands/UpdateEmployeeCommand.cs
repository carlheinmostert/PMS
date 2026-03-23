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
    /// <summary>Set to a Guid to assign a manager, or Guid.Empty to clear. Null = no change.</summary>
    public Guid? ManagerId { get; init; }
    public bool ClearManager { get; init; }
    /// <summary>Set to a Guid to assign a department, or Guid.Empty to clear. Null = no change.</summary>
    public Guid? DepartmentId { get; init; }
    public bool ClearDepartment { get; init; }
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
        if (command.ClearManager) emp.ManagerId = null;
        else if (command.ManagerId.HasValue) emp.ManagerId = command.ManagerId.Value;
        if (command.ClearDepartment) emp.DepartmentId = null;
        else if (command.DepartmentId.HasValue) emp.DepartmentId = command.DepartmentId.Value;

        await _empRepo.UpdateAsync(emp, ct);
    }
}
