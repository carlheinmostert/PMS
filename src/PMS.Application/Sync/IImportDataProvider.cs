using PMS.Application.Sync.DTOs;

namespace PMS.Application.Sync;

public interface IImportDataProvider
{
    Task<IReadOnlyList<ImportEmployeeDto>> GetEmployeesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ImportDepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default);
}
