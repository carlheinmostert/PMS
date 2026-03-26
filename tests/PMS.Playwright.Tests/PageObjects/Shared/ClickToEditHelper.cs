using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects.Shared;

/// <summary>
/// Helper for click-to-edit inline editing components.
/// Handles the pattern: display value -> click -> input appears -> edit -> save/cancel.
/// </summary>
public class ClickToEditHelper
{
    private readonly IPage _page;

    public ClickToEditHelper(IPage page)
    {
        _page = page;
    }

    /// <summary>
    /// Click a display field to enter edit mode.
    /// </summary>
    public async Task ClickFieldAsync(string fieldName)
    {
        var field = _page.Locator($"[data-testid='field-{fieldName}']")
            .Or(_page.GetByText(fieldName).Locator(".."));
        await field.First.ClickAsync();
    }

    /// <summary>
    /// Edit a field by clicking it and typing a new value.
    /// </summary>
    public async Task EditFieldAsync(string fieldName, string newValue)
    {
        await ClickFieldAsync(fieldName);

        // Wait for the input to appear
        var input = _page.Locator($"[data-testid='edit-{fieldName}'] input")
            .Or(_page.Locator($"[data-testid='field-{fieldName}'] input"));

        await input.First.WaitForAsync();
        await input.First.ClearAsync();
        await input.First.FillAsync(newValue);
    }

    /// <summary>
    /// Get the list of fields that have been modified (dirty).
    /// </summary>
    public async Task<IReadOnlyList<string>> GetDirtyFieldsAsync()
    {
        var dirty = _page.Locator("[data-testid^='field-'].dirty, .field-dirty");
        var count = await dirty.CountAsync();
        var fields = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var testId = await dirty.Nth(i).GetAttributeAsync("data-testid");
            if (testId?.StartsWith("field-") == true)
                fields.Add(testId["field-".Length..]);
        }
        return fields;
    }

    /// <summary>
    /// Save all pending inline edits.
    /// </summary>
    public async Task SaveAsync()
    {
        var saveButton = _page.GetByRole(AriaRole.Button, new() { Name = "Save" })
            .Or(_page.Locator("[data-testid='inline-save']"));
        await saveButton.First.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Cancel all pending inline edits.
    /// </summary>
    public async Task CancelAsync()
    {
        var cancelButton = _page.GetByRole(AriaRole.Button, new() { Name = "Cancel" })
            .Or(_page.Locator("[data-testid='inline-cancel']"));
        await cancelButton.First.ClickAsync();
    }
}
