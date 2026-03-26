using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects;

public class DepartmentDetailPage : BasePage
{
    public DepartmentDetailPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    public async Task NavigateAsync(Guid departmentId) =>
        await NavigateAsync($"/departments/{departmentId}");

    public async Task NavigateEditAsync(Guid departmentId) =>
        await NavigateAsync($"/departments/{departmentId}/edit");

    public async Task<string> GetNameAsync()
    {
        var name = TestId("department-name")
            .Or(Page.Locator("h1, h2, h3").First);
        return await name.First.InnerTextAsync();
    }

    public async Task<IDictionary<string, string>> GetFieldsAsync()
    {
        var fields = new Dictionary<string, string>();
        var pairs = new[] { "name", "head", "parent", "employee-count" };
        foreach (var field in pairs)
        {
            var locator = TestId($"department-{field}");
            if (await locator.IsVisibleAsync())
                fields[field] = await locator.InnerTextAsync();
        }
        return fields;
    }
}
