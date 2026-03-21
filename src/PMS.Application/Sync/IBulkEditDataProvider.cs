namespace PMS.Application.Sync;

public interface IBulkEditDataProvider
{
    Task<IReadOnlyList<BulkEditEmployeeDto>> GetEmployeesAsync(CancellationToken ct = default);
}

public record BulkEditEmployeeDto(
    Guid? Id,
    string? FirstName,
    string? LastName,
    string? Email,
    string? Role,
    string? PhoneNumber,
    string? PreferredChannel
);
