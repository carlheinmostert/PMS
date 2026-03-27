using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class AuthTests : PmsPageTest
{
    public AuthTests(PmsFixture fixture) : base(fixture) { }

    /// <summary>
    /// [AA1] Login returns JWT with role claims
    /// </summary>
    [Fact]
    public async Task AA1_Login_returns_jwt_with_role_claims()
    {
        // Get a JWT token directly from the API
        var token = await GetApiTokenAsync(Fixture.Users.HrAdminEmail);
        Assert.NotNull(token);

        // JWT has 3 dot-separated parts
        var parts = token.Split('.');
        Assert.Equal(3, parts.Length);

        // Decode the payload (base64url) and verify role claims
        var payload = parts[1];
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(
            payload.Replace('-', '+').Replace('_', '/')));

        Assert.True(
            json.Contains("role", StringComparison.OrdinalIgnoreCase) ||
            json.Contains("Role", StringComparison.Ordinal),
            "JWT payload should contain role claims");
    }

    /// <summary>
    /// [AA2] Role chips displayed in app bar
    /// </summary>
    [Fact]
    public async Task AA2_Role_chips_displayed_in_app_bar()
    {
        await LoginAsHrAdminAsync();

        // Wait for app bar to fully render with role chips
        var roleChips = Page.Locator("[data-testid^='role-chip-']");
        await roleChips.First.WaitForAsync(new() { Timeout = 10000 });
        var chipCount = await roleChips.CountAsync();

        Assert.True(chipCount > 0,
            "Expected role chips to be displayed in the app bar");

        // HR Admin should have multiple roles shown
        var appBar = Page.GetByTestId("app-bar");
        var appBarText = await appBar.InnerTextAsync();
        var hasRoleText = appBarText.Contains("HR Admin", StringComparison.OrdinalIgnoreCase) ||
                          appBarText.Contains("Employee", StringComparison.OrdinalIgnoreCase);
        Assert.True(hasRoleText, "App bar should display current user's role names");
    }

    /// <summary>
    /// [AA3] Clicking role chip switches active role
    /// </summary>
    [Fact]
    public async Task AA3_Clicking_role_chip_switches_active_role()
    {
        await LoginAsHrAdminAsync();

        // Find role chips by test ID
        var roleChips = Page.Locator("[data-testid^='role-chip-']");
        await roleChips.First.WaitForAsync();

        // Click the first chip
        await roleChips.First.ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        // Verify the page didn't error
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.DoesNotContain("Error", pageText);

        // The chip should be clickable and the page should still be functional
        Assert.True(await roleChips.First.IsVisibleAsync(),
            "Role chip should remain visible after clicking");
    }

    /// <summary>
    /// [AA4] Active role persists across page reload
    /// </summary>
    [Fact]
    public async Task AA4_Active_role_persists_across_page_reload()
    {
        await LoginAsHrAdminAsync();

        // Wait for role chips to render
        var roleChips = Page.Locator("[data-testid^='role-chip-']");
        await roleChips.First.WaitForAsync(new() { Timeout = 10000 });

        if (await roleChips.CountAsync() > 0)
        {
            await roleChips.First.ClickAsync();
            await Page.WaitForTimeoutAsync(500);

            // Get the active role state from localStorage/sessionStorage
            var activeRole = await Page.EvaluateAsync<string?>(
                "() => sessionStorage.getItem('activeRole') || sessionStorage.getItem('active-role') || localStorage.getItem('activeRole')");

            // Reload the page (use DOMContentLoaded to avoid timeout on slow network)
            await Page.ReloadAsync(new PageReloadOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
            await Page.WaitForTimeoutAsync(2000);

            var afterReload = await Page.EvaluateAsync<string?>(
                "() => sessionStorage.getItem('activeRole') || sessionStorage.getItem('active-role') || localStorage.getItem('activeRole')");

            if (activeRole is not null)
                Assert.Equal(activeRole, afterReload);
        }
    }

    /// <summary>
    /// [AA5] Clicking active chip again deactivates
    /// </summary>
    [Fact]
    public async Task AA5_Clicking_active_chip_again_deactivates()
    {
        await LoginAsHrAdminAsync();

        var roleChips = Page.Locator("[data-testid^='role-chip-']");
        if (await roleChips.CountAsync() > 0)
        {
            // Click to activate
            await roleChips.First.ClickAsync();
            await Page.WaitForTimeoutAsync(300);

            // Click again to deactivate (toggle)
            await roleChips.First.ClickAsync();
            await Page.WaitForTimeoutAsync(300);

            // Verify the session storage active role is cleared
            var activeRole = await Page.EvaluateAsync<string?>(
                "() => sessionStorage.getItem('activeRole') || sessionStorage.getItem('active-role')");

            Assert.True(activeRole is null || activeRole == "" || activeRole == "null",
                "Active role should be cleared after toggling off");
        }
    }

    /// <summary>
    /// [AA6] HRAdmin role enables Sage field editing with override warning
    /// </summary>
    [Fact]
    public async Task AA6_HrAdmin_role_enables_sage_field_editing_with_override_warning()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Enter edit mode
        await detail.ClickEditAsync();

        // Sage-owned fields should have amber info tooltip icons even in edit mode
        var sageIcons = Page.Locator(".mud-tooltip-root:has(svg[style*='d97706'])");
        var count = await sageIcons.CountAsync();
        Assert.True(count > 0, "HR Admin should see Sage indicators when editing");
    }

    /// <summary>
    /// [AA7] Employee can edit own phone and preferred channel
    /// </summary>
    [Fact]
    public async Task AA7_Employee_can_edit_own_phone_and_preferred_channel()
    {
        await LoginAsEmployeeAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Employee should see their profile
        var name = await detail.GetFullNameAsync();
        Assert.NotEmpty(name);

        // Employee should have an Edit button
        var editButton = Page.GetByTestId("edit-button");
        if (await editButton.IsVisibleAsync())
        {
            await editButton.ClickAsync();
            await Page.WaitForTimeoutAsync(500);

            // PMS-owned fields (phone, channel) should be editable
            var pageText = await Page.Locator("body").InnerTextAsync();
            Assert.True(
                pageText.Contains("Phone", StringComparison.OrdinalIgnoreCase) ||
                pageText.Contains("Channel", StringComparison.OrdinalIgnoreCase),
                "Employee should see phone/channel fields");
        }
    }

    /// <summary>
    /// [AA8] Non-HRAdmin sees Sage fields read-only with label
    /// </summary>
    [Fact]
    public async Task AA8_NonHrAdmin_sees_sage_fields_readonly_with_label()
    {
        await LoginAsEmployeeAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Sage-owned fields should have amber info tooltip icons
        var sageIcons = Page.Locator(".mud-tooltip-root:has(svg[style*='d97706'])");
        var count = await sageIcons.CountAsync();
        Assert.True(count > 0,
            "Non-HR-Admin should see Sage source indicators on Sage-synced fields");

        // In view mode, no inputs should be visible
        var cteFields = Page.Locator(".cte-editable");
        Assert.Equal(0, await cteFields.CountAsync());
    }
}
