using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects;

public class EmployeeDetailPage : BasePage
{
    public EmployeeDetailPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    public async Task NavigateAsync(Guid employeeId) =>
        await NavigateAsync($"/employees/{employeeId}");

    public async Task NavigateEditAsync(Guid employeeId) =>
        await NavigateAsync($"/employees/{employeeId}/edit");

    public async Task<string> GetFullNameAsync()
    {
        var name = TestId("employee-name")
            .Or(Page.Locator("h1, h2, h3").First);
        return await name.First.InnerTextAsync();
    }

    public async Task<IDictionary<string, string>> GetFieldsAsync()
    {
        var fields = new Dictionary<string, string>();
        var pairs = new[] { "name", "email", "title", "department", "manager", "role", "status", "phone" };
        foreach (var field in pairs)
        {
            var locator = TestId($"employee-{field}");
            if (await locator.IsVisibleAsync())
                fields[field] = await locator.InnerTextAsync();
        }
        return fields;
    }

    public async Task ClickEditAsync()
    {
        var editButton = Page.GetByRole(AriaRole.Button, new() { Name = "Edit" })
            .Or(TestId("edit-button"));
        await editButton.First.ClickAsync();
        await WaitForNavigationAsync();
    }

    public async Task SaveAsync()
    {
        var saveButton = Page.GetByRole(AriaRole.Button, new() { Name = "Save" })
            .Or(TestId("save-button"));
        await saveButton.First.ClickAsync();
        await WaitForNavigationAsync();
    }
}
