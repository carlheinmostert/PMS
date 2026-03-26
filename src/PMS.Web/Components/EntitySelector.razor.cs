using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace PMS.Web.Components;

public partial class EntitySelector<TItem>
{
    // ── Injected services ────────────────────────────────────────────────────
    [Inject] private ILogger<EntitySelector<TItem>>? Logger { get; set; }

    // ── Parameters ──────────────────────────────────────────────────────────

    [Parameter] public Guid? Value { get; set; }
    [Parameter] public EventCallback<Guid?> ValueChanged { get; set; }

    /// <summary>Async search function — receives search text, returns matching items.</summary>
    [Parameter] public Func<string, Task<IEnumerable<TItem>>>? SearchFunc { get; set; }

    /// <summary>Returns the primary display string for an item (used in the dropdown and preview).</summary>
    [Parameter] public Func<TItem, string>? DisplayFunc { get; set; }

    /// <summary>Returns secondary detail text shown below the primary display in the dropdown item.</summary>
    [Parameter] public Func<TItem, string>? DetailFunc { get; set; }

    /// <summary>Label shown above the field in all modes.</summary>
    [Parameter] public string Label { get; set; } = "";

    /// <summary>When true the component renders in view-only mode (no editing).</summary>
    [Parameter] public bool ReadOnly { get; set; }

    /// <summary>When true an amber override banner is shown in edit mode.</summary>
    [Parameter] public bool ShowOverrideWarning { get; set; }

    /// <summary>When true the "Synced from Sage" label is shown below the value in view mode.</summary>
    [Parameter] public bool SageLabel { get; set; }

    /// <summary>Returns the navigation URL for the selected item (used for the clickable link in view mode).</summary>
    [Parameter] public Func<TItem, string>? NavigateUrl { get; set; }

    /// <summary>Returns the unique identifier for an item (used to match Value back to a TItem).</summary>
    [Parameter] public Func<TItem, Guid>? IdFunc { get; set; }

    /// <summary>
    /// Pre-populated display text supplied by the parent when it already has the label from its DTO.
    /// Used to render view mode without an additional lookup round-trip.
    /// </summary>
    [Parameter] public string? InitialDisplayText { get; set; }

    // ── Private state ────────────────────────────────────────────────────────

    private string _searchText = "";
    private TItem? _selectedItem;
    private IEnumerable<TItem> _searchResults = [];

    private CancellationTokenSource? _debounceCts;

    // ── Lifecycle ────────────────────────────────────────────────────────────

    protected override async Task OnParametersSetAsync()
    {
        // If a Value is provided but we have no resolved item yet, try to warm the display
        // via a single-character search that might surface the item. Callers should prefer
        // passing InitialDisplayText to avoid this fetch.
        if (Value.HasValue && _selectedItem is null && IdFunc is not null && SearchFunc is not null
            && !string.IsNullOrWhiteSpace(InitialDisplayText))
        {
            // Use InitialDisplayText as the search seed so the parent DTO display text is
            // available immediately without a server round-trip.
            try
            {
                var results = await SearchFunc(InitialDisplayText);
                _selectedItem = results.FirstOrDefault(r => IdFunc(r) == Value.Value);
            }
            catch (Exception ex) { Logger?.LogWarning(ex, "EntitySelector failed to resolve initial item"); }
        }

        await base.OnParametersSetAsync();
    }

    // ── Event handlers ───────────────────────────────────────────────────────

    /// <summary>
    /// Called by MudAutocomplete's SearchFunc binding.
    /// Debounces 300 ms; requires at least 2 characters before calling the injected SearchFunc.
    /// </summary>
    public async Task<IEnumerable<TItem>> OnSearchAsync(string searchText, CancellationToken token)
    {
        _searchText = searchText ?? "";

        if (_searchText.Length < 2)
            return [];

        // Debounce — cancel any in-flight search
        _debounceCts?.Cancel();
        _debounceCts = CancellationTokenSource.CreateLinkedTokenSource(token);

        try
        {
            await Task.Delay(300, _debounceCts.Token);
        }
        catch (OperationCanceledException)
        {
            return [];
        }

        if (SearchFunc is null)
            return [];

        try
        {
            _searchResults = await SearchFunc(_searchText);
            return _searchResults;
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, "EntitySelector search failed for text '{SearchText}'", _searchText);
            return [];
        }
    }

    /// <summary>Called when the user picks an item from the autocomplete dropdown.</summary>
    public async Task OnItemSelected(TItem? item)
    {
        if (item is null)
        {
            await Clear();
            return;
        }

        _selectedItem = item;
        var id = IdFunc is not null ? IdFunc(item) : (Guid?)null;
        await ValueChanged.InvokeAsync(id);
    }

    /// <summary>Resets the selection — sets Value to null and clears the displayed item.</summary>
    public async Task Clear()
    {
        _selectedItem = default;
        _searchText = "";
        await ValueChanged.InvokeAsync(null);
    }

    // ── Computed helpers ─────────────────────────────────────────────────────

    private string DisplayText
    {
        get
        {
            if (_selectedItem is not null && DisplayFunc is not null)
                return DisplayFunc(_selectedItem);
            if (!string.IsNullOrWhiteSpace(InitialDisplayText))
                return InitialDisplayText;
            return "";
        }
    }

    private string ViewHref =>
        _selectedItem is not null && NavigateUrl is not null
            ? NavigateUrl(_selectedItem)
            : "";

    private bool HasValue => Value.HasValue;
}
