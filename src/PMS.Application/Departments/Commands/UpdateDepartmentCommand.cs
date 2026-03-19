using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Departments.Commands;

public record UpdateDepartmentCommand
{
    public Guid DepartmentId { get; init; }
    public Guid? HeadId { get; init; }
}

public class UpdateDepartmentCommandHandler
{
    private readonly IRepository<Department> _deptRepo;

    public UpdateDepartmentCommandHandler(IRepository<Department> deptRepo)
    {
        _deptRepo = deptRepo;
    }

    public async Task Handle(UpdateDepartmentCommand command, CancellationToken ct = default)
    {
        var dept = await _deptRepo.GetByIdAsync(command.DepartmentId, ct)
            ?? throw new InvalidOperationException($"Department {command.DepartmentId} not found");

        dept.HeadId = command.HeadId;

        await _deptRepo.UpdateAsync(dept, ct);
    }
}
