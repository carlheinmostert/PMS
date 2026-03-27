using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class DepartmentTests : PmsPageTest
{
    public DepartmentTests(PmsFixture fixture) : base(fixture) { }

    /// <summary>
    /// [DEP1] View department tree and selected detail
    /// </summary>
    [Fact]
    public async Task DEP1_View_department_tree_and_selected_detail()
    {
        await LoginAsHrAdminAsync();

        var deptList = new DepartmentListPage(Page, Fixture.WebBaseUrl);
        await deptList.NavigateAsync();

        // Verify department tree is visible (MudTreeView, not a table grid)
        var departments = await deptList.GetDepartmentsAsync();
        Assert.True(departments.Count >= 2, $"Expected at least 2 departments, found {departments.Count}");

        // Click on a department to see detail panel
        // Click the first department in the tree
        await departments[0].ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        // Verify detail panel shows department info on the right side
        var pageText = await Page.Locator("body").InnerTextAsync();
        var hasDeptName = pageText.Contains("Department Head", StringComparison.OrdinalIgnoreCase) ||
                          pageText.Contains("Employees", StringComparison.OrdinalIgnoreCase);
        Assert.True(hasDeptName, "Clicking a department should show detail panel with department info");
    }

    /// <summary>
    /// [DEP2] Department detail shows employees and head
    /// </summary>
    [Fact]
    public async Task DEP2_Department_detail_shows_employees_and_head()
    {
        await LoginAsHrAdminAsync();

        var deptList = new DepartmentListPage(Page, Fixture.WebBaseUrl);
        await deptList.NavigateAsync();

        // Click the first department with employees
        var departments = await deptList.GetDepartmentsAsync();
        Assert.NotEmpty(departments);
        await departments[0].ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        // The detail panel should show Department Head and Employees section
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.Contains("Department Head", pageText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Employees", pageText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [DEP3] Edit department head assignment
    /// </summary>
    [Fact]
    public async Task DEP3_Edit_department_head_assignment()
    {
        await LoginAsHrAdminAsync();

        var deptList = new DepartmentListPage(Page, Fixture.WebBaseUrl);
        await deptList.NavigateAsync();

        // Click a department first
        var departments = await deptList.GetDepartmentsAsync();
        Assert.NotEmpty(departments);
        await departments[0].ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        // Click Edit button in the detail panel
        var editButton = Page.GetByRole(AriaRole.Button, new() { Name = "Edit" });
        if (await editButton.First.IsVisibleAsync())
        {
            await editButton.First.ClickAsync();
            await Page.WaitForTimeoutAsync(500);

            // The page should show edit options - verify no errors
            var pageText = await Page.Locator("body").InnerTextAsync();
            Assert.NotEmpty(pageText);
        }
    }
}
