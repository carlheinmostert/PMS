using Microsoft.Playwright;
using PMS.Playwright.Tests.PageObjects.Shared;

namespace PMS.Playwright.Tests.PageObjects;

public class GoalListPage : BasePage
{
    public MudGridHelper Grid { get; }

    public GoalListPage(IPage page, string baseUrl) : base(page, baseUrl)
    {
        Grid = new MudGridHelper(page);
    }

    public async Task NavigateAsync() => await NavigateAsync("/goals");

    public async Task<IReadOnlyList<ILocator>> GetRowsAsync() =>
        await Grid.GetRowsAsync();

    public async Task SearchAsync(string term) =>
        await Grid.SearchAsync(term);

    public async Task ClickCreateAsync()
    {
        var createButton = Page.GetByRole(AriaRole.Button, new() { Name = "Create" })
            .Or(Page.GetByRole(AriaRole.Link, new() { Name = "New Goal" }))
            .Or(TestId("create-goal-button"));
        await createButton.First.ClickAsync();
        await WaitForNavigationAsync();
    }

    public async Task ClickGoalAsync(string title)
    {
        var row = Page.GetByRole(AriaRole.Row).Filter(new() { HasText = title });
        await row.First.ClickAsync();
        await WaitForNavigationAsync();
    }
}
