using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects;

public class DashboardPage : BasePage
{
    public DashboardPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    public async Task NavigateAsync() => await NavigateAsync("/");

    /// <summary>
    /// Get all KPI cards displayed on the dashboard.
    /// Returns a list of (title, value) tuples.
    /// Dashboard uses MudPaper with data-testid attributes for KPI cards.
    /// Each card has a caption (title) and h4 (value) rendered by MudText.
    /// </summary>
    public async Task<IReadOnlyList<(string Title, string Value)>> GetKpiCardsAsync()
    {
        var cards = new List<(string, string)>();

        // Dashboard KPI cards are MudPaper elements with data-testid="kpi-card-*"
        var cardElements = Page.Locator("[data-testid^='kpi-card-']")
            .Filter(new() { Has = Page.Locator("[data-testid$='-title']") });
        var count = await cardElements.CountAsync();

        for (var i = 0; i < count; i++)
        {
            var card = cardElements.Nth(i);
            var title = await card.Locator("[data-testid$='-title']")
                .InnerTextAsync().ConfigureAwait(false);
            var value = await card.Locator("[data-testid$='-value']")
                .InnerTextAsync().ConfigureAwait(false);
            cards.Add((title.Trim(), value.Trim()));
        }

        return cards;
    }

    public async Task<bool> IsOnDashboardAsync()
    {
        // Use heading role to avoid matching the nav link "Dashboard"
        return CurrentPath == "/" &&
               await Page.GetByRole(AriaRole.Heading, new() { Name = "Dashboard" }).IsVisibleAsync();
    }
}
