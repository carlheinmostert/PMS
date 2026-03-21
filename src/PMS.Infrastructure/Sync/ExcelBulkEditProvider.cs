using ClosedXML.Excel;
using PMS.Application.Sync;

namespace PMS.Infrastructure.Sync;

public class ExcelBulkEditProvider : IBulkEditDataProvider
{
    private readonly string _filePath;

    public ExcelBulkEditProvider(string filePath)
    {
        _filePath = filePath;
    }

    public Task<IReadOnlyList<BulkEditEmployeeDto>> GetEmployeesAsync(CancellationToken ct = default)
    {
        using var wb = new XLWorkbook(_filePath);
        var sheet = wb.Worksheet("Employees");
        var headerRow = sheet.Row(1);

        var columns = new Dictionary<string, int>();
        for (var col = 1; col <= headerRow.LastCellUsed()?.Address.ColumnNumber; col++)
            columns[headerRow.Cell(col).GetString()] = col;

        if (!columns.ContainsKey("Id"))
            throw new InvalidOperationException("Missing required column: Id. This file does not appear to be a PMS Bulk Edit export.");

        var employees = new List<BulkEditEmployeeDto>();
        for (var row = 2; row <= sheet.LastRowUsed()?.RowNumber(); row++)
        {
            var r = sheet.Row(row);
            var idStr = r.Cell(columns["Id"]).GetString();

            Guid? id = null;
            if (!string.IsNullOrWhiteSpace(idStr))
            {
                if (!Guid.TryParse(idStr, out var parsed))
                    throw new InvalidOperationException($"Invalid Id at row {row}: '{idStr}'");
                id = parsed;
            }

            // Skip completely empty rows
            var firstName = GetOptionalString(r, columns, "FirstName");
            var lastName = GetOptionalString(r, columns, "LastName");
            if (id is null && firstName is null && lastName is null) continue;

            employees.Add(new BulkEditEmployeeDto(
                Id: id,
                FirstName: firstName,
                LastName: lastName,
                Email: GetOptionalString(r, columns, "Email"),
                Role: GetOptionalString(r, columns, "Role"),
                PhoneNumber: GetOptionalString(r, columns, "PhoneNumber"),
                PreferredChannel: GetOptionalString(r, columns, "PreferredChannel")
            ));
        }

        return Task.FromResult<IReadOnlyList<BulkEditEmployeeDto>>(employees);
    }

    private static string? GetOptionalString(IXLRow row, Dictionary<string, int> columns, string name)
        => columns.TryGetValue(name, out var col) ? NullIfEmpty(row.Cell(col).GetString()) : null;

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
