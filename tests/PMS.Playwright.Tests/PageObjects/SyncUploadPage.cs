using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects;

public class SyncUploadPage : BasePage
{
    public SyncUploadPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    public async Task NavigateAsync() => await NavigateAsync("/admin/sync");

    public async Task UploadFileAsync(string filePath)
    {
        var fileInput = Page.Locator("input[type='file']")
            .Or(TestId("sync-file-input"));
        await fileInput.First.SetInputFilesAsync(filePath);
    }

    public async Task ClickUploadAsync()
    {
        var uploadButton = Page.GetByRole(AriaRole.Button, new() { Name = "Upload" })
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Import" }))
            .Or(TestId("sync-upload-button"));
        await uploadButton.First.ClickAsync();
        await WaitForNavigationAsync();
    }

    public async Task<bool> HasPreviewAsync()
    {
        var preview = TestId("sync-preview")
            .Or(Page.Locator(".mud-table"));
        return await preview.First.IsVisibleAsync();
    }

    public async Task<int> GetPreviewRowCountAsync()
    {
        var rows = TestId("sync-preview-row")
            .Or(Page.Locator(".mud-table-body .mud-table-row"));
        return await rows.CountAsync();
    }
}
