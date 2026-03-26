using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects;

public class GoalDetailPage : BasePage
{
    public GoalDetailPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    public async Task NavigateAsync(Guid goalId) =>
        await NavigateAsync($"/goals/{goalId}");

    public async Task NavigateNewAsync() =>
        await NavigateAsync("/goals/new");

    public async Task NavigateEditAsync(Guid goalId) =>
        await NavigateAsync($"/goals/{goalId}/edit");

    public async Task<string> GetTitleAsync()
    {
        var title = TestId("goal-title")
            .Or(Page.Locator("h1, h2, h3, h4").First);
        return await title.First.InnerTextAsync();
    }

    public async Task<string> GetStatusAsync()
    {
        var status = TestId("goal-status");
        if (await status.IsVisibleAsync())
            return await status.InnerTextAsync();
        return "";
    }

    public async Task<IDictionary<string, string>> GetFieldsAsync()
    {
        var fields = new Dictionary<string, string>();

        var pairs = new[] { "title", "description", "status", "type", "weight", "due-date", "progress" };
        foreach (var field in pairs)
        {
            var locator = TestId($"goal-{field}");
            if (await locator.IsVisibleAsync())
                fields[field] = await locator.InnerTextAsync();
        }

        return fields;
    }

    public async Task ClickEditAsync()
    {
        var editButton = TestId("edit-button")
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Edit" }));
        await editButton.First.ClickAsync();
        await Page.WaitForTimeoutAsync(500);
    }

    /// <summary>
    /// Fill the title using click-to-edit: click the CTE field, then fill the input.
    /// Works for both new goals (placeholder text) and edit mode (existing value).
    /// </summary>
    public async Task FillTitleAsync(string title)
    {
        // First try the CTE approach: click the editable span to open input
        var cteField = Page.Locator(".field-full:has(.field-label:text-is('Title')) .cte-editable, .field-full:has(.field-label:text-is('TITLE')) .cte-editable")
            .Or(Page.Locator(".cte-placeholder:text-is('Add title')"))
            .Or(Page.GetByText("Add title"));

        if (await cteField.First.IsVisibleAsync())
        {
            await cteField.First.ClickAsync();
            await Page.WaitForTimeoutAsync(300);
        }

        // Now find and fill the input that appeared
        var input = Page.Locator("input[placeholder*='title' i]")
            .Or(Page.Locator(".mud-input-root input").First);
        await input.First.WaitForAsync(new() { Timeout = 3000 });
        await input.First.ClearAsync();
        await input.First.FillAsync(title);

        // Press Tab to commit the edit
        await Page.Keyboard.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(300);
    }

    /// <summary>
    /// Fill the description using click-to-edit pattern.
    /// </summary>
    public async Task FillDescriptionAsync(string description)
    {
        var cteField = Page.Locator(".cte-placeholder:text-is('Add description')")
            .Or(Page.GetByText("Add description"));

        if (await cteField.First.IsVisibleAsync())
        {
            await cteField.First.ClickAsync();
            await Page.WaitForTimeoutAsync(300);
        }

        var input = Page.Locator("input[placeholder*='description' i], textarea[placeholder*='description' i]")
            .Or(Page.Locator(".mud-input-root input, .mud-input-root textarea").First);
        if (await input.First.IsVisibleAsync())
        {
            await input.First.ClearAsync();
            await input.First.FillAsync(description);
            await Page.Keyboard.PressAsync("Tab");
            await Page.WaitForTimeoutAsync(300);
        }
    }

    public async Task SaveAsync()
    {
        var saveButton = TestId("save-button")
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Save" }));
        await saveButton.First.ClickAsync();
        await Page.WaitForTimeoutAsync(1000);
        await WaitForNavigationAsync();
    }

    public async Task CancelAsync()
    {
        var cancelButton = TestId("cancel-button")
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Cancel" }));
        await cancelButton.First.ClickAsync();
        await WaitForNavigationAsync();
    }

    /// <summary>
    /// Count key results in the inline child editor table (excluding header row).
    /// </summary>
    public async Task<int> GetKeyResultCountAsync()
    {
        var krTable = TestId("inline-child-table");
        if (await krTable.IsVisibleAsync())
        {
            var rows = krTable.Locator("tr");
            var count = await rows.CountAsync();
            // Subtract 1 for header row
            return Math.Max(0, count - 1);
        }

        // Fallback: check section header badge
        var krSection = TestId("goal-key-results");
        if (await krSection.IsVisibleAsync())
        {
            var text = await krSection.InnerTextAsync();
            // The section header shows "Key Results" with a count badge
            if (int.TryParse(text.Replace("Key Results", "").Trim(), out var parsed))
                return parsed;
        }

        return 0;
    }
}
