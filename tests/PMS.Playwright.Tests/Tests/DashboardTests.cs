using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests.Tests;

[Collection("PmsE2E")]
public class DashboardTests : PmsPageTest
{
    public DashboardTests(PmsFixture fixture) : base(fixture) { }

    /// <summary>
    /// [D1] Dashboard shows KPI cards for Active Goals, Pending Reviews, Feedback Given, Action Items
    /// </summary>
    [Fact]
    public async Task D1_Dashboard_shows_kpi_cards()
    {
        await LoginAsHrAdminAsync();

        var dashboard = new DashboardPage(Page, Fixture.WebBaseUrl);
        await dashboard.NavigateAsync();

        Assert.True(await dashboard.IsOnDashboardAsync(), "Should be on the dashboard page");

        var cards = await dashboard.GetKpiCardsAsync();
        Assert.True(cards.Count >= 4, $"Expected at least 4 KPI cards, found {cards.Count}");

        // Verify expected KPI card titles exist
        var titles = cards.Select(c => c.Title.ToLowerInvariant()).ToList();

        Assert.Contains(titles, t => t.Contains("goal"));
        Assert.Contains(titles, t => t.Contains("review"));
        Assert.Contains(titles, t => t.Contains("feedback"));
        Assert.Contains(titles, t => t.Contains("action"));
    }

    /// <summary>
    /// [D2] KPI cards show placeholder values when no data
    /// </summary>
    [Fact]
    public async Task D2_Kpi_cards_show_placeholder_values()
    {
        await LoginAsHrAdminAsync();

        var dashboard = new DashboardPage(Page, Fixture.WebBaseUrl);
        await dashboard.NavigateAsync();

        var cards = await dashboard.GetKpiCardsAsync();
        Assert.NotEmpty(cards);

        // Each card should have a non-empty value (even if placeholder like "0" or "--")
        foreach (var (title, value) in cards)
        {
            Assert.False(string.IsNullOrWhiteSpace(value),
                $"KPI card '{title}' should have a visible value");
        }
    }
}
