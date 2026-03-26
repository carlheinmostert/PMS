using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace PMS.Web.Components;

public partial class LinkableCollection<TItem>
{
    [Inject] private ILogger<LinkableCollection<TItem>>? Logger { get; set; }
    [Parameter] public IEnumerable<TItem> Items { get; set; } = [];
    [Parameter] public string Label { get; set; } = "";
    [Parameter] public Func<TItem, string> DisplayFunc { get; set; } = _ => "";
    [Parameter] public Func<TItem, string>? DetailFunc { get; set; }
    [Parameter] public Func<TItem, string>? CurrentAssignmentFunc { get; set; }
    [Parameter] public Func<TItem, Guid> IdFunc { get; set; } = _ => Guid.Empty;
    [Parameter] public Func<TItem, string> NavigateUrl { get; set; } = _ => "#";
    [Parameter] public Func<string, CancellationToken, Task<IEnumerable<TItem>>>? SearchFunc { get; set; }
    [Parameter] public EventCallback<TItem> OnLink { get; set; }
    [Parameter] public EventCallback<TItem> OnUnlink { get; set; }
    [Parameter] public bool ReadOnly { get; set; } = true;
    [Parameter] public bool ShowOverrideWarning { get; set; }
    [Parameter] public bool DefaultExpanded { get; set; }

    [Inject] private NavigationManager Nav { get; set; } = default!;

    private bool _expanded;
    private string _searchText = "";
    private IEnumerable<TItem> _searchResults = [];
    private bool _searching;

    private CancellationTokenSource? _debounceCts;

    protected override void OnInitialized()
    {
        _expanded = DefaultExpanded;
    }

    private void Toggle() => _expanded = !_expanded;

    private int Count => Items.Count();

    private HashSet<Guid> LinkedIds => Items.Select(i => IdFunc(i)).ToHashSet();

    private async Task OnSearchTextChanged(string text)
    {
        _searchText = text;

        if (string.IsNullOrWhiteSpace(text) || text.Length < 2)
        {
            _searchResults = [];
            return;
        }

        _debounceCts?.Cancel();
        _debounceCts = new CancellationTokenSource();
        var token = _debounceCts.Token;

        try
        {
            await Task.Delay(300, token);
        }
        catch (OperationCanceledException) { return; }

        if (SearchFunc is null) return;

        _searching = true;
        try
        {
            var results = await SearchFunc(text, token);
            var linked = LinkedIds;
            _searchResults = results.Where(r => !linked.Contains(IdFunc(r)));
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Logger?.LogWarning(ex, "LinkableCollection search failed"); _searchResults = []; }
        finally { _searching = false; }
    }

    private async Task LinkItem(TItem item)
    {
        await OnLink.InvokeAsync(item);
        _searchText = "";
        _searchResults = [];
    }

    private async Task UnlinkItem(TItem item)
    {
        await OnUnlink.InvokeAsync(item);
    }

    private string GetInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{parts[0][0]}{parts[^1][0]}".ToUpper()
            : parts[0][..Math.Min(2, parts[0].Length)].ToUpper();
    }
}
