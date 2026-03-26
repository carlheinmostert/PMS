using MudBlazor;

namespace PMS.Web.Tests.Helpers;

/// <summary>
/// No-op popover service that prevents MudTooltip from requiring MudPopoverProvider.
/// </summary>
public class MockPopoverService : IPopoverService, IDisposable
{
    public PopoverOptions PopoverOptions { get; } = new();

    public IEnumerable<IMudPopoverHolder> ActivePopovers => [];

    public bool IsInitialized => true;

    public event EventHandler? FragmentsChanged;

    public Task CreatePopoverAsync(IPopover popover) => Task.CompletedTask;

    public Task<bool> UpdatePopoverAsync(IPopover popover) => Task.FromResult(true);

    public Task<bool> DestroyPopoverAsync(IPopover popover) => Task.FromResult(true);

    public ValueTask<int> GetProviderCountAsync() => ValueTask.FromResult(1);

    public void Subscribe(IPopoverObserver observer) { }

    public void Unsubscribe(IPopoverObserver observer) { }

    public void Dispose() { }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
