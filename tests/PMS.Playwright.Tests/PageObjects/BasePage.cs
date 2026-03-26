using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects;

public abstract class BasePage
{
    protected readonly IPage Page;
    protected readonly string BaseUrl;

    protected BasePage(IPage page, string baseUrl)
    {
        Page = page;
        BaseUrl = baseUrl.TrimEnd('/');
    }

    /// <summary>
    /// Navigate to a path relative to the base URL and wait for network idle.
    /// </summary>
    protected async Task NavigateAsync(string path)
    {
        await Page.GotoAsync($"{BaseUrl}{path}", new PageGotoOptions
        {
            WaitUntil = WaitUntilState.NetworkIdle,
            Timeout = 60000 // 60s timeout for Blazor WASM cold starts
        });
    }

    /// <summary>
    /// Wait for navigation to complete after an action (e.g. clicking a link).
    /// </summary>
    protected async Task WaitForNavigationAsync()
    {
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Get a locator by data-testid attribute.
    /// </summary>
    protected ILocator TestId(string testId) =>
        Page.GetByTestId(testId);

    /// <summary>
    /// Get visible text content of the page body.
    /// </summary>
    public async Task<string> GetPageTextAsync() =>
        await Page.Locator("body").InnerTextAsync();

    /// <summary>
    /// Take a screenshot for debugging.
    /// </summary>
    public async Task ScreenshotAsync(string path) =>
        await Page.ScreenshotAsync(new PageScreenshotOptions { Path = path });

    /// <summary>
    /// Wait for a selector to appear on the page.
    /// </summary>
    protected async Task WaitForSelectorAsync(string selector, float? timeout = null) =>
        await Page.WaitForSelectorAsync(selector, new PageWaitForSelectorOptions
        {
            Timeout = timeout
        });

    /// <summary>
    /// Get the current URL path (without base).
    /// </summary>
    public string CurrentPath
    {
        get
        {
            var uri = new Uri(Page.Url);
            return uri.AbsolutePath;
        }
    }
}
