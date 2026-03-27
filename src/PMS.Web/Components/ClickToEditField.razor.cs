using Microsoft.AspNetCore.Components;

namespace PMS.Web.Components;

public partial class ClickToEditField<TItem>
{
    private TItem? _originalValue;
    private bool _initialized;

    [Parameter] public TItem? Value { get; set; }
    [Parameter] public EventCallback<TItem?> ValueChanged { get; set; }
    [Parameter] public string DisplayText { get; set; } = "";
    [Parameter] public string? Label { get; set; }
    [Parameter] public bool ReadOnly { get; set; }
    [Parameter] public bool IsEditing { get; set; }
    [Parameter] public EventCallback<bool> IsEditingChanged { get; set; }
    [Parameter] public int FieldOrder { get; set; }
    [Parameter] public RenderFragment? EditTemplate { get; set; }
    [Parameter] public bool ShowSageTooltip { get; set; }
    [Parameter] public string SageTooltipText { get; set; } = "Synced from Sage. Changes may be overwritten on next sync.";
    [Parameter] public string? NavigateUrl { get; set; }
    [Parameter] public bool HideCancel { get; set; }
    [Parameter] public string? PlaceholderText { get; set; }

    /// <summary>
    /// Captures unmatched HTML attributes (e.g., data-testid) so they don't cause rendering exceptions.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    public bool IsDirty => !EqualityComparer<TItem>.Default.Equals(Value, _originalValue);

    protected override void OnParametersSet()
    {
        if (!_initialized)
        {
            _originalValue = Value;
            _initialized = true;
        }
    }

    private async Task StartEditing()
    {
        IsEditing = true;
        await IsEditingChanged.InvokeAsync(true);
    }

    private async Task Cancel()
    {
        IsEditing = false;
        await IsEditingChanged.InvokeAsync(false);
        // Revert value
        Value = _originalValue;
        await ValueChanged.InvokeAsync(_originalValue);
    }

    /// <summary>
    /// Called after a successful save to reset the original value baseline.
    /// </summary>
    public void MarkSaved()
    {
        _originalValue = Value;
        _initialized = true;
    }

    /// <summary>
    /// Resets the component to track a new original value (e.g., after reload from server).
    /// </summary>
    public void Reset(TItem? newOriginalValue)
    {
        _originalValue = newOriginalValue;
        _initialized = true;
    }
}
