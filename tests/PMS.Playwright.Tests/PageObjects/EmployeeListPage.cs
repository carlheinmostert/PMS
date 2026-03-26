using Microsoft.Playwright;
using PMS.Playwright.Tests.PageObjects.Shared;

namespace PMS.Playwright.Tests.PageObjects;

public class EmployeeListPage : BasePage
{
    public MudGridHelper Grid { get; }

    public EmployeeListPage(IPage page, string baseUrl) : base(page, baseUrl)
    {
        Grid = new MudGridHelper(page);
    }

    public async Task NavigateAsync() => await NavigateAsync("/employees");

    public async Task<IReadOnlyList<ILocator>> GetRowsAsync() =>
        await Grid.GetRowsAsync();

    public async Task SearchAsync(string term) =>
        await Grid.SearchAsync(term);

    public async Task ClickEmployeeAsync(string name)
    {
        var row = Page.GetByRole(AriaRole.Row).Filter(new() { HasText = name });
        await row.First.ClickAsync();
        await WaitForNavigationAsync();
    }
}
