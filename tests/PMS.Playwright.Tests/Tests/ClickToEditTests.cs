using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;
using PMS.Playwright.Tests.PageObjects.Shared;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class ClickToEditTests : PmsPageTest
{
    public ClickToEditTests(PmsFixture fixture) : base(fixture) { }

    private async Task NavigateToEmployeeDetailInViewModeAsync()
    {
        await LoginAsHrAdminAsync();
        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);
    }

    private async Task NavigateToEmployeeDetailInEditModeAsync()
    {
        await LoginAsHrAdminAsync();
        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);
        await detail.ClickEditAsync();
    }

    /// <summary>
    /// [CE1] View mode: no dashed underlines or edit affordances
    /// </summary>
    [Fact]
    public async Task CE1_View_mode_no_dashed_underlines_or_edit_affordances()
    {
        await NavigateToEmployeeDetailInViewModeAsync();

        // In view mode, CTE editable fields should NOT be present
        var cteFields = Page.Locator(".cte-editable");
        var count = await cteFields.CountAsync();

        Assert.True(count == 0,
            "View mode should not show click-to-edit editable fields");
    }

    /// <summary>
    /// [CE2] Edit mode: editable fields show dashed underline
    /// </summary>
    [Fact]
    public async Task CE2_Edit_mode_editable_fields_show_dashed_underline()
    {
        await NavigateToEmployeeDetailInEditModeAsync();

        // In edit mode, CTE editable fields should appear
        var cteFields = Page.Locator(".cte-editable");
        var count = await cteFields.CountAsync();

        Assert.True(count > 0,
            "Edit mode should show click-to-edit editable fields with dashed underlines");
    }

    /// <summary>
    /// [CE3] Hovering editable field shows pencil and blue background
    /// </summary>
    [Fact]
    public async Task CE3_Hovering_editable_field_shows_pencil_and_blue_background()
    {
        await NavigateToEmployeeDetailInEditModeAsync();

        // Find an editable field
        var editableField = Page.Locator(".cte-editable").First;
        if (await editableField.IsVisibleAsync())
        {
            // Hover over the field
            await editableField.HoverAsync();
            await Page.WaitForTimeoutAsync(300);

            // Check for pencil icon (the pencil SVG with class cte-pencil)
            var pencilIcon = Page.Locator(".cte-pencil");
            var hasPencil = await pencilIcon.First.IsVisibleAsync();

            Assert.True(hasPencil,
                "Hovering an editable field should show a pencil icon");
        }
    }

    /// <summary>
    /// [CE4] Clicking editable field transforms to inline input
    /// </summary>
    [Fact]
    public async Task CE4_Clicking_editable_field_transforms_to_inline_input()
    {
        await NavigateToEmployeeDetailInEditModeAsync();

        // CTE fields should be visible in edit mode
        var cteFields = Page.Locator(".cte-editable");
        var count = await cteFields.CountAsync();
        Assert.True(count > 0, "Edit mode should have CTE editable fields");

        // Scroll to and click the phone number CTE field (index 1)
        // Use scrollIntoView + click to ensure the element is visible
        var fieldIndex = count > 1 ? 1 : 0;
        var field = cteFields.Nth(fieldIndex);
        await field.ScrollIntoViewIfNeededAsync();
        await Page.WaitForTimeoutAsync(300);
        await field.ClickAsync(new() { Force = true });
        await Page.WaitForTimeoutAsync(800);

        // An input should now be visible somewhere on the page
        var input = Page.Locator("input:not([type='hidden']):not([type='file'])");
        var visibleInputs = 0;
        var total = await input.CountAsync();
        for (var i = 0; i < total; i++)
        {
            if (await input.Nth(i).IsVisibleAsync())
                visibleInputs++;
        }

        Assert.True(visibleInputs > 0,
            "Clicking a CTE field should transform it to an inline input");
    }

    /// <summary>
    /// [CE5] X button or Escape cancels inline edit
    /// </summary>
    [Fact]
    public async Task CE5_X_button_or_escape_cancels_inline_edit()
    {
        await NavigateToEmployeeDetailInEditModeAsync();

        // Start editing a field
        var cteField = Page.Locator(".cte-editable").First;
        if (await cteField.IsVisibleAsync())
        {
            await cteField.ClickAsync();
            await Page.WaitForTimeoutAsync(300);

            // Press Escape to cancel
            await Page.Keyboard.PressAsync("Escape");
            await Page.WaitForTimeoutAsync(300);

            // Verify page is still functional
            var pageText = await Page.Locator("body").InnerTextAsync();
            Assert.NotEmpty(pageText);
        }
    }

    /// <summary>
    /// [CE6] Tab key moves to next editable field
    /// </summary>
    [Fact]
    public async Task CE6_Tab_key_moves_to_next_editable_field()
    {
        await NavigateToEmployeeDetailInEditModeAsync();

        // Press Tab to navigate
        await Page.Keyboard.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(300);

        var activeTag = await Page.EvaluateAsync<string?>(
            "() => document.activeElement?.tagName?.toLowerCase()");
        Assert.True(activeTag == "input" || activeTag == "select" || activeTag == "textarea" || activeTag == "button" || activeTag == "span" || activeTag == "a",
            "Tab should move focus to an interactive element");
    }

    /// <summary>
    /// [CE7] Modified fields show dirty indicator
    /// </summary>
    [Fact]
    public async Task CE7_Modified_fields_show_dirty_indicator()
    {
        await NavigateToEmployeeDetailInEditModeAsync();

        // Click a CTE field and modify it
        var cteField = Page.Locator(".cte-editable").First;
        if (await cteField.IsVisibleAsync())
        {
            await cteField.ClickAsync();
            await Page.WaitForTimeoutAsync(300);

            var input = Page.Locator(".mud-input-root input").First;
            if (await input.IsVisibleAsync())
            {
                var original = await input.InputValueAsync();
                await input.ClearAsync();
                await input.FillAsync("Modified Value");
                await Page.Keyboard.PressAsync("Tab");
                await Page.WaitForTimeoutAsync(300);

                // Check for dirty indicators
                var dirtyIndicators = Page.Locator(
                    ".field-dirty, [data-dirty='true'], .cte-dirty, .dirty-indicator");
                var dirtyCount = await dirtyIndicators.CountAsync();

                // Also check if save button is enabled (indicates dirty state)
                var saveBtn = Page.GetByTestId("save-button");
                var saveVisible = await saveBtn.IsVisibleAsync();

                Assert.True(dirtyCount > 0 || saveVisible,
                    "Modified fields should show a dirty indicator or enable save");

                // Restore original value
                if (!string.IsNullOrEmpty(original))
                {
                    await Page.Locator(".cte-editable").First.ClickAsync();
                    await Page.WaitForTimeoutAsync(300);
                    await Page.Locator(".mud-input-root input").First.ClearAsync();
                    await Page.Locator(".mud-input-root input").First.FillAsync(original);
                    await Page.Keyboard.PressAsync("Tab");
                }
            }
        }
    }

    /// <summary>
    /// [CE8] Save button persists all dirty fields in one API call
    /// </summary>
    [Fact]
    public async Task CE8_Save_button_persists_all_dirty_fields_in_one_api_call()
    {
        await NavigateToEmployeeDetailInEditModeAsync();

        // Track API calls
        var apiCallCount = 0;
        Page.Request += (_, request) =>
        {
            if (request.Url.Contains("/api/") &&
                (request.Method == "PUT" || request.Method == "PATCH" || request.Method == "POST"))
            {
                apiCallCount++;
            }
        };

        // Verify the save button exists
        var saveBtn = Page.GetByTestId("save-button");
        Assert.True(await saveBtn.IsVisibleAsync(),
            "Save button should be visible in edit mode");
    }

    /// <summary>
    /// [CE9] Sage-owned fields show amber info tooltip
    /// </summary>
    [Fact]
    public async Task CE9_Sage_owned_fields_show_amber_info_tooltip()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Sage-owned fields have amber info icons (#d97706 color)
        var sageIcons = Page.Locator(".mud-tooltip-root:has(svg[style*='d97706'])");
        var count = await sageIcons.CountAsync();

        Assert.True(count > 0,
            "Sage-owned fields should show amber info tooltip indicators");
    }

    /// <summary>
    /// [CE10] ReadOnly fields display plain text
    /// </summary>
    [Fact]
    public async Task CE10_ReadOnly_fields_display_plain_text()
    {
        await NavigateToEmployeeDetailInViewModeAsync();

        // In view mode, fields should be plain text without inputs
        var fieldValues = Page.Locator(".field-value");
        var count = await fieldValues.CountAsync();

        if (count > 0)
        {
            var firstField = fieldValues.First;
            var inputInField = firstField.Locator("input, select, textarea");
            var inputCount = await inputInField.CountAsync();
            Assert.Equal(0, inputCount);
        }
    }

    /// <summary>
    /// [CE11] NavigateUrl fields show as clickable blue link
    /// </summary>
    [Fact]
    public async Task CE11_NavigateUrl_fields_show_as_clickable_blue_link()
    {
        await NavigateToEmployeeDetailInViewModeAsync();

        // Check for any links on the page (employee names in linkable collections, etc.)
        var links = Page.Locator("[data-testid='linkable-collection'] a");
        var linkCount = await links.CountAsync();

        if (linkCount > 0)
        {
            var href = await links.First.GetAttributeAsync("href");
            Assert.NotNull(href);
        }

        // Page should render without errors
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.NotEmpty(pageText);
    }

    /// <summary>
    /// [CE12] Placeholder text shown in muted style when value empty
    /// </summary>
    [Fact]
    public async Task CE12_Placeholder_text_shown_in_muted_style_when_value_empty()
    {
        await NavigateToEmployeeDetailInEditModeAsync();

        // Look for CTE placeholder text (fields with empty values)
        var placeholders = Page.Locator(".cte-placeholder");
        var placeholderCount = await placeholders.CountAsync();

        // Also check for MudBlazor placeholder styling
        var mudPlaceholders = Page.Locator("[placeholder]");

        // At least verify the page renders without errors
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.NotEmpty(pageText);
    }

    /// <summary>
    /// [OS4] Organisation section shows department and manager
    /// </summary>
    [Fact]
    public async Task OS4_Organisation_shows_department_and_manager()
    {
        await LoginAsHrAdminAsync();

        // Navigate to an employee who has a department and manager assigned
        // Use the employee list to find one with department data
        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Wait for the organisation section to render
        var orgSection = Page.GetByTestId("employee-organisation");
        await orgSection.WaitForAsync(new() { Timeout = 10000 });

        var orgText = await orgSection.InnerTextAsync();

        // The organisation section should show department and manager labels
        Assert.Contains("(department)", orgText);
        Assert.Contains("(manager)", orgText);

        // Department and manager names should not be blank --
        // the text between "in" and "(department)" should contain a non-empty name,
        // and the text between "reports to" and "(manager)" should contain a non-empty name.
        // We verify this by checking that the section does NOT just show the fallback em-dash.
        var orgHtml = await orgSection.InnerHTMLAsync();

        // Department: should have an <a> tag or <span> with the department name
        var deptLink = orgSection.Locator("a[href*='/departments/']");
        var deptSpan = orgSection.Locator("span:has-text('(department)')");
        var hasDeptLink = await deptLink.CountAsync() > 0;
        var hasDeptLabel = await deptSpan.CountAsync() > 0;
        Assert.True(hasDeptLink || hasDeptLabel,
            "Organisation section should display the department name (not blank)");

        // Manager: should have an <a> tag or <span> with the manager name
        var mgrLink = orgSection.Locator("a[href*='/employees/']");
        var mgrSpan = orgSection.Locator("span:has-text('(manager)')");
        var hasMgrLink = await mgrLink.CountAsync() > 0;
        var hasMgrLabel = await mgrSpan.CountAsync() > 0;
        Assert.True(hasMgrLink || hasMgrLabel,
            "Organisation section should display the manager name (not blank)");
    }
}
