using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class LoginTests : PmsPageTest
{
    public LoginTests(PmsFixture fixture) : base(fixture) { }

    [Fact]
    public async Task L1_Login_stores_jwt_in_localStorage()
    {
        // Navigate to login page and log in
        await LoginAsHrAdminAsync();

        // Verify JWT token is stored in localStorage (key is 'pms_token' per AuthService)
        var token = await Page.EvaluateAsync<string?>("() => localStorage.getItem('pms_token')");

        Assert.NotNull(token);
        Assert.NotEmpty(token);

        // JWT tokens have 3 dot-separated parts
        var parts = token.Split('.');
        Assert.Equal(3, parts.Length);
    }

    [Fact]
    public async Task L2_Auth_token_attached_to_subsequent_api_requests()
    {
        // Login first
        await LoginAsHrAdminAsync();

        // Listen for API requests and check authorization header
        var authHeaderFound = false;
        Page.Request += (_, request) =>
        {
            if (request.Url.Contains("/api/"))
            {
                var authHeader = request.Headers.GetValueOrDefault("authorization");
                if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
                    authHeaderFound = true;
            }
        };

        // Navigate to a page that triggers API calls
        var dashboard = new DashboardPage(Page, Fixture.WebBaseUrl);
        await dashboard.NavigateAsync();

        // Also try navigating to goals to trigger an API call
        var goalList = new GoalListPage(Page, Fixture.WebBaseUrl);
        await goalList.NavigateAsync();

        Assert.True(authHeaderFound, "Expected Authorization: Bearer header on API requests");
    }
}
