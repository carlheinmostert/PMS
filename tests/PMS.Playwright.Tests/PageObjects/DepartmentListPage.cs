using Microsoft.Playwright;
using PMS.Playwright.Tests.PageObjects.Shared;

namespace PMS.Playwright.Tests.PageObjects;

public class DepartmentListPage : BasePage
{
    public MudGridHelper Grid { get; }

    public DepartmentListPage(IPage page, string baseUrl) : base(page, baseUrl)
    {
        Grid = new MudGridHelper(page);
    }

    public async Task NavigateAsync() => await NavigateAsync("/departments");

    /// <summary>
    /// Get department items from the tree view (not a table grid).
    /// </summary>
    public async Task<IReadOnlyList<ILocator>> GetDepartmentsAsync()
    {
        // The department page uses MudTreeView, not MudTable
        var treeItems = Page.Locator(".mud-treeview-item-content");
        var count = await treeItems.CountAsync();
        var list = new List<ILocator>();
        for (var i = 0; i < count; i++)
            list.Add(treeItems.Nth(i));
        return list;
    }

    /// <summary>
    /// Click a department in the tree view by its name.
    /// </summary>
    public async Task ClickDepartmentAsync(string name)
    {
        var treeItem = Page.Locator(".mud-treeview-item-content").Filter(new() { HasText = name });
        await treeItem.First.ClickAsync();
        await Page.WaitForTimeoutAsync(500);
    }
}
