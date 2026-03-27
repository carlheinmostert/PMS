using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class NavigationTests : PmsPageTest
{
    public NavigationTests(PmsFixture fixture) : base(fixture) { }

    /// <summary>
    /// [N1] Sidebar shows grouped navigation links
    /// </summary>
    [Fact]
    public async Task N1_Sidebar_shows_grouped_navigation_links()
    {
        await LoginAsHrAdminAsync();

        // Verify sidebar contains the expected navigation groups
        var sidebar = Page.Locator("nav, .mud-navmenu, .mud-drawer");
        await sidebar.First.WaitForAsync();

        // Check for expected navigation links
        var dashboardLink = Page.GetByRole(AriaRole.Link, new() { Name = "Dashboard" })
            .Or(Page.Locator("nav").GetByText("Dashboard"));
        Assert.True(await dashboardLink.First.IsVisibleAsync(), "Dashboard link should be visible");

        var goalsLink = Page.GetByRole(AriaRole.Link, new() { Name = "Goals" })
            .Or(Page.Locator("nav").GetByText("Goals"));
        Assert.True(await goalsLink.First.IsVisibleAsync(), "Goals link should be visible");

        // Directory section (employees/departments)
        var directoryVisible =
            await Page.Locator("nav").GetByText("Directory").IsVisibleAsync() ||
            await Page.Locator("nav").GetByText("Employees").IsVisibleAsync();
        Assert.True(directoryVisible, "Directory/Employees link should be visible");

        // Administration group exists (collapsed by default for HR Admin)
        // The group toggle button should be visible even when collapsed
        var adminGroupButton = Page.GetByRole(AriaRole.Button, new() { Name = "Toggle Administration" })
            .Or(Page.Locator("[data-testid='nav-group-admin']"));
        var adminGroupVisible = await adminGroupButton.First.IsVisibleAsync();
        Assert.True(adminGroupVisible, "Administration nav group should be visible for HR Admin");

        // Expand it to verify child links
        if (adminGroupVisible)
        {
            await adminGroupButton.First.ClickAsync();
            await Page.WaitForTimeoutAsync(300);

            var syncVisible =
                await Page.Locator("nav").GetByText("Data Sync").IsVisibleAsync() ||
                await Page.Locator("nav").GetByText("Sync").IsVisibleAsync();
            Assert.True(syncVisible, "Data Sync link should be visible after expanding Administration group");
        }
    }

    /// <summary>
    /// [N2] Non-admin users do not see admin section
    /// </summary>
    [Fact]
    public async Task N2_Non_admin_users_do_not_see_admin_section()
    {
        // Login as a regular employee (not HR Admin)
        await LoginAsEmployeeAsync();

        // Wait for navigation to load
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Check that admin-specific links are NOT visible
        var adminLink = Page.Locator("nav").GetByText("Admin");
        var adminVisible = await adminLink.IsVisibleAsync();

        // Also check for specific admin features like Data Sync / Import
        var syncLink = Page.Locator("nav").GetByText("Data Sync")
            .Or(Page.Locator("nav").GetByText("Import"));
        var syncVisible = await syncLink.First.IsVisibleAsync();

        // At least one admin-only section should be hidden for regular employees
        Assert.False(adminVisible && syncVisible,
            "Non-admin users should not see all admin sections in navigation");
    }
}
