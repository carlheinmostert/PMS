using System.Net.Http.Json;
using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests;

/// <summary>
/// Base class for all Playwright page tests.
/// Provides browser/page lifecycle, login helper, and page object access.
/// Use with [Collection("PmsE2E")] and IClassFixture&lt;PmsFixture&gt;.
/// </summary>
public abstract class PmsPageTest : IClassFixture<PmsFixture>, IAsyncLifetime
{
    protected readonly PmsFixture Fixture;
    protected IBrowser Browser = null!;
    protected IBrowserContext Context = null!;
    protected IPage Page = null!;

    protected PmsPageTest(PmsFixture fixture)
    {
        Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        Browser = await Fixture.CreateBrowserAsync();
        Context = await Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = Fixture.WebBaseUrl
        });
        Page = await Context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await Page.CloseAsync();
        await Context.DisposeAsync();
        await Browser.DisposeAsync();
    }

    /// <summary>
    /// Log in as the specified user by injecting a JWT token directly into localStorage.
    /// This bypasses the login page UI for reliability in E2E tests.
    /// </summary>
    protected async Task LoginAsAsync(string email)
    {
        await Page.GotoAsync("/login");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        var token = await GetApiTokenAsync(email);
        await Page.EvaluateAsync($"localStorage.setItem('pms_token', '{token}')");
        await Page.GotoAsync("/", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await Page.Locator(".mud-appbar").WaitForAsync(new() { Timeout = 15000 });
    }

    /// <summary>
    /// Log in as the HR Admin test user (discovered from real database).
    /// </summary>
    protected Task LoginAsHrAdminAsync() => LoginAsAsync(Fixture.Users.HrAdminEmail);

    /// <summary>
    /// Log in as the Manager test user (discovered from real database).
    /// </summary>
    protected Task LoginAsManagerAsync() => LoginAsAsync(Fixture.Users.ManagerEmail);

    /// <summary>
    /// Log in as the Employee test user (discovered from real database).
    /// </summary>
    protected Task LoginAsEmployeeAsync() => LoginAsAsync(Fixture.Users.EmployeeEmail);

    /// <summary>
    /// Get a JWT token for direct API calls in tests.
    /// </summary>
    protected async Task<string> GetApiTokenAsync(string email)
    {
        using var httpClient = new HttpClient { BaseAddress = new Uri(Fixture.ApiBaseUrl) };
        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/login", new { email });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return result!.Token;
    }

    private record LoginResponse(string Token);
}
