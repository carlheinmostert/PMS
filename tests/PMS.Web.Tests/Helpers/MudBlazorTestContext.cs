using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using PMS.Web.Services;

namespace PMS.Web.Tests.Helpers;

/// <summary>
/// Base test context that configures MudBlazor services, a fake AuthService,
/// and a stub HttpClient for bUnit component tests.
/// </summary>
public class MudBlazorTestContext : BunitContext
{
    public FakeAuthService FakeAuth { get; }

    public MudBlazorTestContext()
    {
        FakeAuth = new FakeAuthService();

        Services.AddMudServices();

        // Register a mock IPopoverService so MudTooltip does not require MudPopoverProvider
        Services.AddSingleton<IPopoverService, MockPopoverService>();

        // Register FakeAuthService as both its own type and as the AuthService
        // that components resolve via DI.
        Services.AddSingleton(FakeAuth);
        Services.AddSingleton<AuthService>(sp =>
        {
            // AuthService requires IJSRuntime, but in tests we use FakeAuthService directly.
            // Register a throwing proxy so any accidental resolve surfaces immediately.
            throw new InvalidOperationException(
                "AuthService should not be resolved in tests. Use FakeAuthService instead.");
        });

        // Stub HttpClient pointing at a fake base address
        Services.AddScoped(_ => new HttpClient
        {
            BaseAddress = new Uri("http://localhost/")
        });

        // Configure bUnit's JSInterop to handle MudBlazor's JS calls in loose mode
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>
    /// Override to call DisposeAsync on service providers that only implement IAsyncDisposable.
    /// MudBlazor registers services like PopoverService and PointerEventsNoneService
    /// that only implement IAsyncDisposable which causes errors on synchronous dispose.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        try
        {
            base.Dispose(disposing);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("IAsyncDisposable"))
        {
            // Swallow the IAsyncDisposable disposal error from MudBlazor services
        }
        catch (AggregateException ex) when (ex.InnerExceptions.Any(e =>
            e is InvalidOperationException ioe && ioe.Message.Contains("IAsyncDisposable")))
        {
            // Swallow aggregate exceptions wrapping the IAsyncDisposable error
        }
    }
}
