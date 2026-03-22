using Microsoft.AspNetCore.Components;

namespace PMS.Web.Components;

public partial class RelatedCollection<TItem>
{
    [Parameter] public IEnumerable<TItem> Items { get; set; } = [];
    [Parameter] public string Label { get; set; } = "";
    [Parameter] public Func<TItem, string> DisplayFunc { get; set; } = _ => "";
    [Parameter] public Func<TItem, string>? DetailFunc { get; set; }
    [Parameter] public Func<TItem, string> NavigateUrl { get; set; } = _ => "#";
    [Parameter] public bool DefaultExpanded { get; set; } = false;

    [Inject] private NavigationManager Nav { get; set; } = default!;

    private bool _expanded;

    protected override void OnInitialized()
    {
        _expanded = DefaultExpanded;
    }

    private void Toggle() => _expanded = !_expanded;

    private int Count => Items.Count();
}
