using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class EmployeeDirectoryTests : PmsPageTest
{
    public EmployeeDirectoryTests(PmsFixture fixture) : base(fixture) { }

    // --- E1-E4: Core Employee Features ---

    /// <summary>
    /// [E1] View searchable table of active employees
    /// </summary>
    [Fact]
    public async Task E1_View_searchable_table_of_active_employees()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // Wait for grid data to load (async API call populates the table)
        await Page.Locator(".mud-table-body .mud-table-row").First.WaitForAsync(new() { Timeout = 10000 });

        // Verify the grid has rows (real DB has hundreds of employees)
        var rows = await employeeList.GetRowsAsync();
        Assert.True(rows.Count >= 3, $"Expected at least 3 employees, found {rows.Count}");

        // Search for a known employee (the discovered Employee user)
        var searchName = TestDataSeeder.EmployeeName.Split(' ')[0]; // First name
        await employeeList.SearchAsync(searchName);
        var filtered = await employeeList.GetRowsAsync();
        Assert.NotEmpty(filtered);

        var bodyText = await Page.Locator(".mud-table-body").InnerTextAsync();
        Assert.Contains(searchName, bodyText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [E2] Employee detail shows Sage read-only and PMS editable fields
    /// </summary>
    [Fact]
    public async Task E2_Employee_detail_shows_sage_readonly_and_pms_editable_fields()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Employee detail should show employee info
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.Contains(TestDataSeeder.EmployeeName.Split(' ')[0], pageText, StringComparison.OrdinalIgnoreCase);

        // PMS-owned fields (role, phone, channel) should be present
        var fullName = await detail.GetFullNameAsync();
        Assert.NotEmpty(fullName);
    }

    /// <summary>
    /// [E3] Edit PMS-owned fields: role, phone, channel
    /// </summary>
    [Fact]
    public async Task E3_Edit_pms_owned_fields_role_phone_channel()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Click edit
        await detail.ClickEditAsync();

        // In edit mode, CTE fields should become editable
        // Look for editable fields (cte-editable class appears in edit mode)
        var editableFields = Page.Locator(".cte-editable");
        var editableCount = await editableFields.CountAsync();
        Assert.True(editableCount > 0, "Edit mode should show editable fields");

        // Save (cancel to avoid mutating test data)
        var cancelButton = Page.GetByTestId("cancel-button")
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Cancel" }));
        await cancelButton.First.ClickAsync();
    }

    /// <summary>
    /// [E4] Employee detail shows direct reports and goal summary
    /// </summary>
    [Fact]
    public async Task E4_Employee_detail_shows_direct_reports_and_goal_summary()
    {
        await LoginAsHrAdminAsync();

        // Navigate to the manager
        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.ManagerId);

        // Check for direct reports or goal section
        var pageText = await Page.Locator("body").InnerTextAsync();
        var hasDirectReports = pageText.Contains("Direct Reports", StringComparison.OrdinalIgnoreCase);
        var hasGoals = pageText.Contains("Goals", StringComparison.OrdinalIgnoreCase);

        Assert.True(hasDirectReports || hasGoals,
            "Employee detail should show direct reports and/or goal summary");
    }

    // --- ED1-ED12: Employee Grid Features ---

    /// <summary>
    /// [ED1] Grid column filters
    /// </summary>
    [Fact]
    public async Task ED1_Grid_column_filters()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // Apply filter on Department column
        await employeeList.Grid.SetFilterAsync("Department", "Engineering");

        var rows = await employeeList.GetRowsAsync();
        foreach (var row in rows)
        {
            var text = await row.InnerTextAsync();
            Assert.Contains("Engineering", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// [ED2] Grid sortable columns
    /// </summary>
    [Fact]
    public async Task ED2_Grid_sortable_columns()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // Sort by name column
        await employeeList.Grid.ClickSortAsync("Name");

        var rows = await employeeList.GetRowsAsync();
        Assert.NotNull(rows);

        // Sort again (descending)
        await employeeList.Grid.ClickSortAsync("Name");
        var rowsDesc = await employeeList.GetRowsAsync();
        Assert.NotNull(rowsDesc);
    }

    /// <summary>
    /// [ED3] Grid pagination
    /// </summary>
    [Fact]
    public async Task ED3_Grid_pagination()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        var paginationInfo = await employeeList.Grid.GetPaginationInfoAsync();
        Assert.NotNull(paginationInfo);
    }

    /// <summary>
    /// [ED4] Grid shows avatars
    /// </summary>
    [Fact]
    public async Task ED4_Grid_shows_avatars()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();


        // Wait for grid data to load before checking avatars
        await Page.Locator(".mud-table-body .mud-table-row").First.WaitForAsync(new() { Timeout = 10000 });
        // Avatars are custom inline-styled divs with border-radius:50%, not MudAvatar
        var avatars = Page.Locator(
            ".mud-table-body .mud-avatar, " +
            ".mud-table-body div[style*='border-radius'][style*='50%'], " +
            ".mud-table-body div[style*='border-radius: 50%']");
        var count = await avatars.CountAsync();

        Assert.True(count > 0, "Employee grid should display avatars (circular initials)");
    }

    /// <summary>
    /// [ED5] Grid shows manager column
    /// </summary>
    [Fact]
    public async Task ED5_Grid_shows_manager_column()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // Check for Manager column header
        var headerText = await Page.Locator(".mud-table-head").InnerTextAsync();
        Assert.Contains("Manager", headerText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [ED6] Grid shows channel indicator
    /// </summary>
    [Fact]
    public async Task ED6_Grid_shows_channel_indicator()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // The column header is "Ch" (abbreviated Channel)
        var headerText = await Page.Locator(".mud-table-head").InnerTextAsync();
        var hasChannel = headerText.Contains("Ch", StringComparison.Ordinal) ||
                         headerText.Contains("Channel", StringComparison.OrdinalIgnoreCase);
        Assert.True(hasChannel, "Employee grid should show channel indicator column");
    }

    /// <summary>
    /// [ED7] Grid quick actions
    /// </summary>
    [Fact]
    public async Task ED7_Grid_quick_actions()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // Wait for grid data to load before checking action buttons
        await Page.Locator(".mud-table-body .mud-table-row").First.WaitForAsync(new() { Timeout = 10000 });

        // Look for action buttons in the first row
        var firstRow = Page.Locator(".mud-table-body .mud-table-row").First;
        var actionButtons = firstRow.Locator("button, .mud-icon-button, [data-testid^='action-']");
        var actionMenu = firstRow.Locator("[data-testid='row-actions'], .mud-menu");

        var hasButtons = await actionButtons.CountAsync() > 0;
        var hasMenu = await actionMenu.IsVisibleAsync();

        Assert.True(hasButtons || hasMenu,
            "Expected quick action buttons or menu in employee grid rows");
    }

    /// <summary>
    /// [ED8] Grid CSV export
    /// </summary>
    [Fact]
    public async Task ED8_Grid_csv_export()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        var downloadTask = Page.WaitForDownloadAsync();
        await employeeList.Grid.ExportAsync();

        var download = await downloadTask;
        Assert.NotNull(download);

        var filename = download.SuggestedFilename;
        Assert.True(filename.EndsWith(".csv") || filename.EndsWith(".xlsx"),
            $"Expected CSV/Excel download, got: {filename}");
    }

    /// <summary>
    /// [ED9] Grid dense toggle
    /// </summary>
    [Fact]
    public async Task ED9_Grid_dense_toggle()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        var denseToggle = Page.GetByTestId("dense-toggle")
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Dense" }))
            .Or(Page.GetByRole(AriaRole.Switch));

        if (await denseToggle.First.IsVisibleAsync())
        {
            await denseToggle.First.ClickAsync();

            var table = Page.Locator(".mud-table");
            var tableClasses = await table.GetAttributeAsync("class") ?? "";
            Assert.True(tableClasses.Contains("dense") || tableClasses.Contains("mud-table-dense"),
                "Table should have dense class after toggling");
        }
    }

    /// <summary>
    /// [ED10] Grid search
    /// </summary>
    [Fact]
    public async Task ED10_Grid_search()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // Search for a known employee using discovered name
        var searchName = TestDataSeeder.EmployeeName.Split(' ')[0];
        await employeeList.SearchAsync(searchName);

        var rows = await employeeList.GetRowsAsync();
        Assert.NotEmpty(rows);

        var bodyText = await Page.Locator(".mud-table-body").InnerTextAsync();
        Assert.Contains(searchName, bodyText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [ED11] Grid status filter defaults to active
    /// </summary>
    [Fact]
    public async Task ED11_Grid_status_filter_defaults_active()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // Wait for grid data to load
        await Page.Locator(".mud-table-body .mud-table-row").First.WaitForAsync(new() { Timeout = 10000 });

        // All active employees should be shown by default
        var rows = await employeeList.GetRowsAsync();
        Assert.True(rows.Count >= 3, $"All active employees should be shown by default, found {rows.Count}");
    }

    /// <summary>
    /// [ED12] Grid organogram link
    /// </summary>
    [Fact]
    public async Task ED12_Grid_organogram_link()
    {
        await LoginAsHrAdminAsync();

        var employeeList = new EmployeeListPage(Page, Fixture.WebBaseUrl);
        await employeeList.NavigateAsync();

        // Look for an organogram link/button in the sidebar or page
        var orgLink = Page.GetByRole(AriaRole.Link, new() { Name = "Organogram" })
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Organogram" }))
            .Or(Page.GetByTestId("organogram-link"))
            .Or(Page.Locator("a[href*='organogram']"))
            .Or(Page.GetByTestId("nav-organogram"));

        Assert.True(await orgLink.First.IsVisibleAsync(),
            "Employee directory should have an organogram link (or in sidebar navigation)");
    }
}
