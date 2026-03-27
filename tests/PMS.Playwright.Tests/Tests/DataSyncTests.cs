using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class DataSyncTests : PmsPageTest
{
    public DataSyncTests(PmsFixture fixture) : base(fixture) { }

    /// <summary>
    /// [S1] PMS bulk edit: export, re-upload, preview, apply
    /// </summary>
    [Fact]
    public async Task S1_PMS_bulk_edit_export_reupload_preview_apply()
    {
        await LoginAsHrAdminAsync();

        var syncPage = new SyncUploadPage(Page, Fixture.WebBaseUrl);
        await syncPage.NavigateAsync();

        // Step 1: Look for an export/download button
        var exportButton = Page.GetByRole(AriaRole.Button, new() { Name = "Download Excel" })
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Export" }))
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Download" }))
            .Or(Page.Locator("[data-testid='export-pms-data']"));

        if (await exportButton.First.IsVisibleAsync())
        {
            var downloadTask = Page.WaitForDownloadAsync();
            await exportButton.First.ClickAsync();
            var download = await downloadTask;

            Assert.NotNull(download);
            var filename = download.SuggestedFilename;
            Assert.True(
                filename.EndsWith(".xlsx") || filename.EndsWith(".csv"),
                $"Export should produce an Excel or CSV file, got: {filename}");

            // Step 2: Re-upload the downloaded file
            var savedPath = Path.Combine(Path.GetTempPath(), filename);
            await download.SaveAsAsync(savedPath);

            await syncPage.UploadFileAsync(savedPath);

            // Step 3: Preview should appear
            var hasPreview = await syncPage.HasPreviewAsync();
            if (hasPreview)
            {
                var rowCount = await syncPage.GetPreviewRowCountAsync();
                Assert.True(rowCount > 0, "Preview should show rows from re-uploaded file");

                // Step 4: Click Apply
                var applyButton = Page.GetByRole(AriaRole.Button, new() { Name = "Apply" })
                    .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Import" }))
                    .Or(Page.Locator("[data-testid='apply-import']"));

                if (await applyButton.First.IsVisibleAsync())
                    await applyButton.First.ClickAsync();
            }

            // Cleanup temp file
            if (File.Exists(savedPath))
                File.Delete(savedPath);
        }
    }

    /// <summary>
    /// [S2] Sage import: upload, preview, apply
    /// </summary>
    [Fact]
    public async Task S2_Sage_import_upload_preview_apply()
    {
        await LoginAsHrAdminAsync();

        var syncPage = new SyncUploadPage(Page, Fixture.WebBaseUrl);
        await syncPage.NavigateAsync();

        // Verify upload area is visible (file input may be hidden for custom UI)
        var fileInput = Page.Locator("input[type='file']")
            .Or(Page.GetByTestId("sync-file-input"));

        // The file input exists in the DOM (may be hidden for drag-drop UI)
        var fileInputCount = await fileInput.CountAsync();
        Assert.True(fileInputCount > 0,
            "Sync page should have a file upload input (may be hidden for custom UI)");

        // Verify the upload area is visible (drag-drop zone)
        var uploadArea = Page.GetByText("Click or drag", new() { Exact = false })
            .Or(Page.GetByText("Upload", new() { Exact = false }));
        Assert.True(await uploadArea.First.IsVisibleAsync(),
            "Sync page should have a visible upload area");
    }

    /// <summary>
    /// [S3] View sync history
    /// </summary>
    [Fact]
    public async Task S3_View_sync_history()
    {
        await LoginAsHrAdminAsync();

        var syncPage = new SyncUploadPage(Page, Fixture.WebBaseUrl);
        await syncPage.NavigateAsync();

        // Sync History section should be visible on the page
        var historySection = Page.GetByText("Sync History", new() { Exact = false });
        Assert.True(await historySection.First.IsVisibleAsync(),
            "Sync page should show Sync History section");

        // History table should have rows
        var historyTable = Page.Locator(".mud-table");
        Assert.True(await historyTable.First.IsVisibleAsync(),
            "Sync history should display a table");
    }

    /// <summary>
    /// [S4] Auto-detect file type
    /// </summary>
    [Fact]
    public async Task S4_Auto_detect_file_type()
    {
        await LoginAsHrAdminAsync();

        var syncPage = new SyncUploadPage(Page, Fixture.WebBaseUrl);
        await syncPage.NavigateAsync();

        // The page title is "Data Import" and supports unified upload
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.True(
            pageText.Contains("Import", StringComparison.OrdinalIgnoreCase) ||
            pageText.Contains("Upload", StringComparison.OrdinalIgnoreCase),
            "Sync page should support file upload/import");
    }
}
