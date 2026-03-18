// src/PMS.Infrastructure/Sync/ExcelSyncProvider.cs
using ClosedXML.Excel;
using PMS.Application.Sync;

namespace PMS.Infrastructure.Sync;

public class ExcelSyncProvider : ISyncDataProvider
{
    private readonly string _filePath;

    public ExcelSyncProvider(string filePath)
    {
        _filePath = filePath;
    }

    public Task<IReadOnlyList<SyncEmployeeDto>> GetEmployeesAsync(CancellationToken ct = default)
    {
        using var wb = new XLWorkbook(_filePath);
        var sheet = wb.Worksheet("Employees");
        var headerRow = sheet.Row(1);

        var columns = new Dictionary<string, int>();
        for (var col = 1; col <= headerRow.LastCellUsed()?.Address.ColumnNumber; col++)
            columns[headerRow.Cell(col).GetString()] = col;

        var required = new[] { "SageEmployeeId", "FirstName", "LastName", "Email" };
        var missing = required.Where(r => !columns.ContainsKey(r)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Missing required columns: {string.Join(", ", missing)}");

        var employees = new List<SyncEmployeeDto>();
        for (var row = 2; row <= sheet.LastRowUsed()?.RowNumber(); row++)
        {
            var r = sheet.Row(row);
            if (string.IsNullOrWhiteSpace(r.Cell(columns["SageEmployeeId"]).GetString())) continue;

            employees.Add(new SyncEmployeeDto(
                SageEmployeeId: r.Cell(columns["SageEmployeeId"]).GetString(),
                FirstName: r.Cell(columns["FirstName"]).GetString(),
                LastName: r.Cell(columns["LastName"]).GetString(),
                Email: r.Cell(columns["Email"]).GetString(),
                Title: GetOptionalString(r, columns, "Title"),
                JobLevel: GetOptionalString(r, columns, "JobLevel"),
                PhoneNumber: GetOptionalString(r, columns, "PhoneNumber"),
                HireDate: GetOptionalDate(r, columns, "HireDate"),
                SageManagerId: GetOptionalString(r, columns, "SageManagerId"),
                SageDepartmentId: GetOptionalString(r, columns, "SageDepartmentId")
            ));
        }

        return Task.FromResult<IReadOnlyList<SyncEmployeeDto>>(employees);
    }

    public Task<IReadOnlyList<SyncDepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default)
    {
        using var wb = new XLWorkbook(_filePath);
        if (!wb.TryGetWorksheet("Departments", out var sheet))
            return Task.FromResult<IReadOnlyList<SyncDepartmentDto>>([]);

        var headerRow = sheet.Row(1);
        var columns = new Dictionary<string, int>();
        for (var col = 1; col <= headerRow.LastCellUsed()?.Address.ColumnNumber; col++)
            columns[headerRow.Cell(col).GetString()] = col;

        var departments = new List<SyncDepartmentDto>();
        for (var row = 2; row <= sheet.LastRowUsed()?.RowNumber(); row++)
        {
            var r = sheet.Row(row);
            if (string.IsNullOrWhiteSpace(r.Cell(columns["SageDepartmentId"]).GetString())) continue;

            departments.Add(new SyncDepartmentDto(
                SageDepartmentId: r.Cell(columns["SageDepartmentId"]).GetString(),
                Name: r.Cell(columns["Name"]).GetString(),
                ParentSageDepartmentId: GetOptionalString(r, columns, "ParentSageDepartmentId"),
                HeadSageEmployeeId: GetOptionalString(r, columns, "HeadSageEmployeeId")
            ));
        }

        return Task.FromResult<IReadOnlyList<SyncDepartmentDto>>(departments);
    }

    private static string? GetOptionalString(IXLRow row, Dictionary<string, int> columns, string name)
        => columns.TryGetValue(name, out var col) ? NullIfEmpty(row.Cell(col).GetString()) : null;

    private static DateTime? GetOptionalDate(IXLRow row, Dictionary<string, int> columns, string name)
        => columns.TryGetValue(name, out var col) && row.Cell(col).TryGetValue(out DateTime val) ? val : null;

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
