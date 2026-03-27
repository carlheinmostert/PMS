// tests/PMS.Infrastructure.Tests/Sync/ExcelImportProviderTests.cs
using ClosedXML.Excel;
using PMS.Infrastructure.Sync;

namespace PMS.Infrastructure.Tests.Sync;

public class ExcelImportProviderTests
{
    /// <summary>
    /// [S2] Reads employees from Excel
    /// </summary>
    [Fact]
    public async Task S2_Reads_employees_from_Excel()
    {
        var path = CreateTestExcel();
        var provider = new ExcelImportProvider(path);
        var employees = await provider.GetEmployeesAsync();

        Assert.Equal(2, employees.Count);
        Assert.Equal("Sipho", employees[0].FirstName);
        Assert.Equal("SAGE001", employees[0].SageEmployeeId);
    }

    /// <summary>
    /// [S2] Reads departments from Excel
    /// </summary>
    [Fact]
    public async Task S2_Reads_departments_from_Excel()
    {
        var path = CreateTestExcel();
        var provider = new ExcelImportProvider(path);
        var departments = await provider.GetDepartmentsAsync();

        Assert.Single(departments);
        Assert.Equal("Engineering", departments[0].Name);
    }

    /// <summary>
    /// [INTERNAL] Missing departments sheet returns empty list
    /// </summary>
    [Fact]
    public async Task Returns_empty_when_no_departments_sheet()
    {
        var path = CreateEmployeesOnlyExcel();
        var provider = new ExcelImportProvider(path);
        var departments = await provider.GetDepartmentsAsync();

        Assert.Empty(departments);
    }

    private static string CreateTestExcel()
    {
        var path = Path.GetTempFileName() + ".xlsx";
        using var wb = new XLWorkbook();

        var empSheet = wb.AddWorksheet("Employees");
        empSheet.Cell(1, 1).Value = "SageEmployeeId";
        empSheet.Cell(1, 2).Value = "FirstName";
        empSheet.Cell(1, 3).Value = "LastName";
        empSheet.Cell(1, 4).Value = "Email";
        empSheet.Cell(1, 5).Value = "Title";
        empSheet.Cell(1, 6).Value = "JobLevel";
        empSheet.Cell(1, 7).Value = "PhoneNumber";
        empSheet.Cell(1, 8).Value = "HireDate";
        empSheet.Cell(1, 9).Value = "DepartmentName";
        empSheet.Cell(1, 10).Value = "ManagerEmail";

        empSheet.Cell(2, 1).Value = "SAGE001";
        empSheet.Cell(2, 2).Value = "Sipho";
        empSheet.Cell(2, 3).Value = "Ndlovu";
        empSheet.Cell(2, 4).Value = "sipho@co.za";
        empSheet.Cell(2, 5).Value = "Engineer";
        empSheet.Cell(2, 6).Value = "3";
        empSheet.Cell(2, 9).Value = "Engineering";

        empSheet.Cell(3, 1).Value = "SAGE002";
        empSheet.Cell(3, 2).Value = "Lerato";
        empSheet.Cell(3, 3).Value = "Molefe";
        empSheet.Cell(3, 4).Value = "lerato@co.za";
        empSheet.Cell(3, 10).Value = "sipho@co.za";

        var deptSheet = wb.AddWorksheet("Departments");
        deptSheet.Cell(1, 1).Value = "SageDepartmentId";
        deptSheet.Cell(1, 2).Value = "Name";
        deptSheet.Cell(1, 3).Value = "ParentDepartmentName";
        deptSheet.Cell(1, 4).Value = "HeadEmail";
        deptSheet.Cell(2, 1).Value = "DEPT001";
        deptSheet.Cell(2, 2).Value = "Engineering";
        deptSheet.Cell(2, 4).Value = "sipho@co.za";

        wb.SaveAs(path);
        return path;
    }

    private static string CreateEmployeesOnlyExcel()
    {
        var path = Path.GetTempFileName() + ".xlsx";
        using var wb = new XLWorkbook();
        var sheet = wb.AddWorksheet("Employees");
        sheet.Cell(1, 1).Value = "FirstName";
        sheet.Cell(1, 2).Value = "LastName";
        sheet.Cell(1, 3).Value = "Email";
        sheet.Cell(2, 1).Value = "Test";
        sheet.Cell(2, 2).Value = "User";
        sheet.Cell(2, 3).Value = "test@co.za";
        wb.SaveAs(path);
        return path;
    }
}
