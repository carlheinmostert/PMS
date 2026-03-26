using Bunit;
using PMS.Web.Components;
using PMS.Web.Tests.Helpers;

namespace PMS.Web.Tests.Components;

public class LinkableCollectionTests : MudBlazorTestContext
{
    private record TestItem(Guid Id, string Name, string Detail);

    [Fact]
    public void CollapsedByDefault()
    {
        var items = new[] { new TestItem(Guid.NewGuid(), "Alice", "Dept A") };

        var cut = Render<LinkableCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Team Members")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.IdFunc, i => i.Id)
            .Add(x => x.NavigateUrl, i => "#"));

        // Collapsed: no list, no search
        Assert.DoesNotContain("pms-related-list", cut.Markup);
        Assert.DoesNotContain("pms-linkable-search", cut.Markup);
    }

    [Fact]
    public void Expanded_ReadOnly_NoSearchNoUnlink()
    {
        var items = new[] { new TestItem(Guid.NewGuid(), "Alice", "Dept A") };

        var cut = Render<LinkableCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Team Members")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.IdFunc, i => i.Id)
            .Add(x => x.NavigateUrl, i => "#")
            .Add(x => x.ReadOnly, true)
            .Add(x => x.DefaultExpanded, true));

        // Should show items but no search bar and no unlink buttons
        Assert.Contains("pms-related-list", cut.Markup);
        Assert.DoesNotContain("pms-linkable-search", cut.Markup);
        Assert.DoesNotContain("pms-linkable-remove-btn", cut.Markup);
    }

    [Fact]
    public void Expanded_NotReadOnly_ShowsSearchBar()
    {
        var items = new[] { new TestItem(Guid.NewGuid(), "Alice", "Dept A") };

        var cut = Render<LinkableCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Team Members")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.IdFunc, i => i.Id)
            .Add(x => x.NavigateUrl, i => "#")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.DefaultExpanded, true)
            .Add(x => x.SearchFunc, (string s, CancellationToken ct) => Task.FromResult<IEnumerable<TestItem>>([])));

        Assert.Contains("pms-linkable-search", cut.Markup);
        // Unlink buttons should be present for existing items
        Assert.Contains("pms-linkable-remove-btn", cut.Markup);
    }

    [Fact]
    public void ReadOnly_EmptyExpanded_ShowsNoItemsMessage()
    {
        var items = Array.Empty<TestItem>();

        var cut = Render<LinkableCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Team Members")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.IdFunc, i => i.Id)
            .Add(x => x.NavigateUrl, i => "#")
            .Add(x => x.ReadOnly, true)
            .Add(x => x.DefaultExpanded, true));

        Assert.Contains("No items.", cut.Markup);
    }

    [Fact]
    public void ShowOverrideWarning_RendersWarningDiv()
    {
        var items = new[] { new TestItem(Guid.NewGuid(), "Alice", "Dept A") };

        var cut = Render<LinkableCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Team Members")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.IdFunc, i => i.Id)
            .Add(x => x.NavigateUrl, i => "#")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.ShowOverrideWarning, true)
            .Add(x => x.DefaultExpanded, true)
            .Add(x => x.SearchFunc, (string s, CancellationToken ct) => Task.FromResult<IEnumerable<TestItem>>([])));

        Assert.Contains("pms-linkable-warning", cut.Markup);
        Assert.Contains("#d97706", cut.Markup);
    }
}
