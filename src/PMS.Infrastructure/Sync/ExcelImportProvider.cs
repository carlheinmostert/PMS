using ClosedXML.Excel;
using PMS.Application.Sync;
using PMS.Application.Sync.DTOs;

namespace PMS.Infrastructure.Sync;

public class ExcelImportProvider : IImportDataProvider
{
    private readonly string _filePath;

    public ExcelImportProvider(string filePath)
    {
        _filePath = filePath;
    }

    public Task<IReadOnlyList<ImportEmployeeDto>> GetEmployeesAsync(CancellationToken ct = default)
    {
        using var wb = new XLWorkbook(_filePath);
        var sheet = wb.Worksheet("Employees");
        var headerRow = sheet.Row(1);

        var columns = BuildColumnMap(headerRow);

        var employees = new List<ImportEmployeeDto>();
        for (var row = 2; row <= sheet.LastRowUsed()?.RowNumber(); row++)
        {
            var r = sheet.Row(row);
            if (IsRowEmpty(r, columns)) continue;

            employees.Add(new ImportEmployeeDto(
                SageEmployeeId: GetOptionalString(r, columns, "SageEmployeeId"),
                Id: GetOptionalGuid(r, columns, "Id"),
                FirstName: GetOptionalString(r, columns, "FirstName"),
                LastName: GetOptionalString(r, columns, "LastName"),
                Email: GetOptionalString(r, columns, "Email"),
                Title: GetOptionalString(r, columns, "Title"),
                JobLevel: GetOptionalString(r, columns, "JobLevel"),
                HireDate: GetOptionalDate(r, columns, "HireDate"),
                DepartmentName: GetOptionalString(r, columns, "DepartmentName"),
                ManagerEmail: GetOptionalString(r, columns, "ManagerEmail"),
                Role: GetOptionalString(r, columns, "Role"),
                PhoneNumber: GetOptionalString(r, columns, "PhoneNumber"),
                PreferredChannel: GetOptionalString(r, columns, "PreferredChannel"),
                Status: GetOptionalString(r, columns, "Status")
            ));
        }

        return Task.FromResult<IReadOnlyList<ImportEmployeeDto>>(employees);
    }

    public Task<IReadOnlyList<ImportDepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default)
    {
        using var wb = new XLWorkbook(_filePath);
        if (!wb.TryGetWorksheet("Departments", out var sheet))
            return Task.FromResult<IReadOnlyList<ImportDepartmentDto>>([]);

        var headerRow = sheet.Row(1);
        var columns = BuildColumnMap(headerRow);

        var departments = new List<ImportDepartmentDto>();
        for (var row = 2; row <= sheet.LastRowUsed()?.RowNumber(); row++)
        {
            var r = sheet.Row(row);
            if (IsRowEmpty(r, columns)) continue;

            departments.Add(new ImportDepartmentDto(
                SageDepartmentId: GetOptionalString(r, columns, "SageDepartmentId"),
                Id: GetOptionalGuid(r, columns, "Id"),
                Name: GetOptionalString(r, columns, "Name"),
                ParentDepartmentName: GetOptionalString(r, columns, "ParentDepartmentName"),
                HeadEmail: GetOptionalString(r, columns, "HeadEmail")
            ));
        }

        return Task.FromResult<IReadOnlyList<ImportDepartmentDto>>(departments);
    }

    private static Dictionary<string, int> BuildColumnMap(IXLRow headerRow)
    {
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var col = 1; col <= headerRow.LastCellUsed()?.Address.ColumnNumber; col++)
        {
            var name = headerRow.Cell(col).GetString().Trim();
            if (!string.IsNullOrEmpty(name))
                columns[name] = col;
        }
        return columns;
    }

    private static bool IsRowEmpty(IXLRow row, Dictionary<string, int> columns)
    {
        foreach (var col in columns.Values)
        {
            if (!string.IsNullOrWhiteSpace(row.Cell(col).GetString()))
                return false;
        }
        return true;
    }

    private static string? GetOptionalString(IXLRow row, Dictionary<string, int> columns, string name)
        => columns.TryGetValue(name, out var col) ? NullIfEmpty(row.Cell(col).GetString()) : null;

    private static Guid? GetOptionalGuid(IXLRow row, Dictionary<string, int> columns, string name)
    {
        if (!columns.TryGetValue(name, out var col)) return null;
        var str = row.Cell(col).GetString();
        return Guid.TryParse(str, out var parsed) ? parsed : null;
    }

    private static DateTime? GetOptionalDate(IXLRow row, Dictionary<string, int> columns, string name)
    {
        if (!columns.TryGetValue(name, out var col) || !row.Cell(col).TryGetValue(out DateTime val))
            return null;
        // Excel dates have Kind=Unspecified; PostgreSQL requires UTC
        return val.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(val, DateTimeKind.Utc) : val.ToUniversalTime();
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
