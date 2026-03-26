using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects;

public class LoginPage : BasePage
{
    public LoginPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    public async Task NavigateAsync() => await NavigateAsync("/login");

    public async Task LoginAsync(string email)
    {
        // MudTextField renders label "Email*" (asterisk from Required), textbox role has that name
        var emailInput = Page.GetByRole(AriaRole.Textbox, new() { Name = "Email" });
        await emailInput.FillAsync(email);

        // MudBlazor uppercases button text: "SIGN IN"
        var loginButton = Page.GetByRole(AriaRole.Button, new() { Name = "SIGN IN" });
        await loginButton.ClickAsync();

        // Wait for redirect after successful login
        await Page.WaitForURLAsync(url => !url.Contains("/login"), new() { Timeout = 10000 });
    }

    public async Task<bool> IsOnLoginPageAsync()
    {
        var loginButton = Page.GetByRole(AriaRole.Button, new() { Name = "SIGN IN" });
        return await loginButton.IsVisibleAsync();
    }

    public async Task<string?> GetErrorMessageAsync()
    {
        var alert = Page.GetByRole(AriaRole.Alert);
        if (await alert.IsVisibleAsync())
            return await alert.InnerTextAsync();
        return null;
    }
}
