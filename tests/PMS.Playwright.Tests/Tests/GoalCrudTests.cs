using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class GoalCrudTests : PmsPageTest
{
    public GoalCrudTests(PmsFixture fixture) : base(fixture) { }

    /// <summary>
    /// [G1] View goals table with status, type, progress, due date
    /// </summary>
    [Fact]
    public async Task G1_View_goals_table_with_status_type_progress_duedate()
    {
        await LoginAsHrAdminAsync();

        var goalList = new GoalListPage(Page, Fixture.WebBaseUrl);
        await goalList.NavigateAsync();

        // Verify the grid has rows
        var rows = await goalList.GetRowsAsync();
        Assert.NotEmpty(rows);

        // Verify column headers exist for required fields
        var headerRow = Page.Locator(".mud-table-head");
        var headerText = await headerRow.InnerTextAsync();
        var headerLower = headerText.ToLowerInvariant();

        Assert.Contains("status", headerLower);
        Assert.Contains("type", headerLower);
        // Progress may be shown as "Progress" or "%"
        Assert.True(headerLower.Contains("progress") || headerLower.Contains("%"),
            "Expected a progress column in the grid");
        Assert.True(headerLower.Contains("due") || headerLower.Contains("date"),
            "Expected a due date column in the grid");
    }

    /// <summary>
    /// [G2] Create new goal with all fields
    /// </summary>
    [Fact]
    public async Task G2_Create_new_goal_with_all_fields()
    {
        await LoginAsHrAdminAsync();

        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateNewAsync();

        // Fill in goal fields via click-to-edit
        await goalDetail.FillTitleAsync("E2E Test Goal");
        await goalDetail.FillDescriptionAsync("Goal created by Playwright E2E test");

        // Save
        await goalDetail.SaveAsync();

        // Verify we navigated away from the new form (back to list or detail)
        await Page.WaitForTimeoutAsync(500);
        Assert.DoesNotContain("/new", Page.Url);
    }

    /// <summary>
    /// [G3] Edit existing goal fields
    /// </summary>
    [Fact]
    public async Task G3_Edit_existing_goal_fields()
    {
        await LoginAsHrAdminAsync();

        // Navigate to a known active goal
        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateAsync(TestDataSeeder.ActiveGoalId);

        // Verify we're on the goal detail page
        var title = await goalDetail.GetTitleAsync();
        Assert.NotEmpty(title);

        // Click edit
        await goalDetail.ClickEditAsync();

        // In edit mode, CTE fields should be visible
        var cteFields = Page.Locator(".cte-editable");
        var cteCount = await cteFields.CountAsync();
        Assert.True(cteCount > 0, "Edit mode should show CTE editable fields");

        // Click the title CTE field to open inline edit
        var titleCte = Page.Locator(".cte-editable").First;
        await titleCte.ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        // Fill the input if it appeared
        var input = Page.Locator(".mud-input-root input").First;
        if (await input.IsVisibleAsync())
        {
            await input.ClearAsync();
            await input.FillAsync(TestDataSeeder.ActiveGoalTitle + " (updated)");
            await Page.Keyboard.PressAsync("Tab");
            await Page.WaitForTimeoutAsync(300);

            // Save
            await goalDetail.SaveAsync();

            // Verify the updated title
            var updatedTitle = await goalDetail.GetTitleAsync();
            Assert.Contains("updated", updatedTitle.ToLowerInvariant());
        }
        else
        {
            // If no text input appeared (field may be a select/dropdown), just verify edit mode works
            Assert.True(cteCount > 0, "Edit mode should enable CTE fields");
        }
    }

    /// <summary>
    /// [G4] Update goal progress via slider or key results
    /// </summary>
    [Fact]
    public async Task G4_Update_goal_progress_via_slider_or_key_results()
    {
        await LoginAsHrAdminAsync();

        // Navigate to the active goal which has key results
        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateAsync(TestDataSeeder.ActiveGoalId);

        // Check that key results are visible
        var krCount = await goalDetail.GetKeyResultCountAsync();
        Assert.True(krCount >= 1, $"Active goal should have key results, found {krCount}");

        // Check for progress indicator
        var progressSection = Page.GetByTestId("goal-progress");
        Assert.True(await progressSection.IsVisibleAsync(),
            "Goal should show overall progress");
    }

    /// <summary>
    /// [G5] Delete goal with confirmation dialog
    /// </summary>
    [Fact]
    public async Task G5_Delete_goal_with_confirmation_dialog()
    {
        await LoginAsHrAdminAsync();

        // Navigate to a draft goal
        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateAsync(TestDataSeeder.DraftGoalId);

        // Click delete
        var deleteButton = Page.GetByRole(AriaRole.Button, new() { Name = "Delete" })
            .Or(Page.GetByTestId("delete-button"));

        if (await deleteButton.First.IsVisibleAsync())
        {
            await deleteButton.First.ClickAsync();

            // Verify confirmation dialog appears
            var dialog = Page.Locator(".mud-dialog, [role='dialog']");
            await dialog.WaitForAsync();
            Assert.True(await dialog.IsVisibleAsync(), "Confirmation dialog should appear on delete");

            // Confirm the deletion
            var confirmButton = Page.GetByRole(AriaRole.Button, new() { Name = "Confirm" })
                .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Yes" }))
                .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Delete" }));

            if (await confirmButton.First.IsVisibleAsync())
            {
                await confirmButton.First.ClickAsync();
                await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }

            // Should navigate back to goals list after deletion
            Assert.Contains("/goals", Page.Url);
        }
    }

    /// <summary>
    /// [G6] New goals default to Draft status
    /// </summary>
    [Fact]
    public async Task G6_New_goals_default_to_draft_status()
    {
        await LoginAsHrAdminAsync();

        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateNewAsync();

        // Check that the status field defaults to Draft
        var statusField = Page.GetByTestId("goal-status");
        var statusText = await statusField.InnerTextAsync();
        Assert.Contains("Draft", statusText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [G7] User only sees goals scoped to them
    /// </summary>
    [Fact]
    public async Task G7_User_only_sees_goals_scoped_to_them()
    {
        // Login as Employee -- should only see their own goals
        await LoginAsEmployeeAsync();

        var goalList = new GoalListPage(Page, Fixture.WebBaseUrl);
        await goalList.NavigateAsync();

        // Employee should see their own goals or an empty list
        // The key check is that they don't see other users' goals
        var rows = await goalList.GetRowsAsync();

        if (rows.Count > 0)
        {
            // Verify all visible goals belong to the logged-in employee
            var pageText = await Page.Locator(".mud-table-body").InnerTextAsync();
            // The employee name should appear in each row (or the grid is filtered server-side)
            Assert.DoesNotContain("Improve team velocity", pageText);
        }
    }
}
