namespace PMS.Application.Sync;

public interface ISyncDataProvider
{
    Task<IReadOnlyList<SyncEmployeeDto>> GetEmployeesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SyncDepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default);
}

public record SyncEmployeeDto(
    string SageEmployeeId,
    string FirstName,
    string LastName,
    string Email,
    string? Title,
    string? JobLevel,
    string? PhoneNumber,
    DateTime? HireDate,
    string? SageManagerId,
    string? SageDepartmentId
);

public record SyncDepartmentDto(
    string SageDepartmentId,
    string Name,
    string? ParentSageDepartmentId,
    string? HeadSageEmployeeId
);
