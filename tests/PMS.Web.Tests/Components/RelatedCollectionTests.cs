using Bunit;
using PMS.Web.Components;
using PMS.Web.Tests.Helpers;

namespace PMS.Web.Tests.Components;

public class RelatedCollectionTests : MudBlazorTestContext
{
    private record TestItem(string Name, string Detail);

    [Fact]
    public void CollapsedByDefault_NoListVisible()
    {
        var items = new[] { new TestItem("Alice", "Dept A") };

        var cut = Render<RelatedCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Reports")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.NavigateUrl, i => $"/emp/{i.Name}"));

        Assert.DoesNotContain("pms-related-list", cut.Markup);
        Assert.DoesNotContain("pms-related-empty", cut.Markup);
    }

    [Fact]
    public void ShowsCountBadge()
    {
        var items = new[] { new TestItem("Alice", "A"), new TestItem("Bob", "B") };

        var cut = Render<RelatedCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Reports")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.NavigateUrl, i => "#"));

        var badge = cut.Find(".pms-related-badge");
        Assert.Equal("2", badge.TextContent);
    }

    [Fact]
    public void ClickHeader_TogglesExpanded()
    {
        var items = new[] { new TestItem("Alice", "A") };

        var cut = Render<RelatedCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Reports")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.NavigateUrl, i => "#"));

        // Initially collapsed
        Assert.DoesNotContain("pms-related-list", cut.Markup);

        // Click to expand
        var header = cut.Find(".pms-related-header");
        header.Click();

        Assert.Contains("pms-related-list", cut.Markup);

        // Click again to collapse
        header.Click();
        Assert.DoesNotContain("pms-related-list", cut.Markup);
    }

    [Fact]
    public void Expanded_ShowsItemsWithDisplayText()
    {
        var items = new[] { new TestItem("Alice", "Dept A"), new TestItem("Bob", "Dept B") };

        var cut = Render<RelatedCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Reports")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.DetailFunc, i => i.Detail)
            .Add(x => x.NavigateUrl, i => $"/emp/{i.Name}")
            .Add(x => x.DefaultExpanded, true));

        var rows = cut.FindAll(".pms-related-row");
        Assert.Equal(2, rows.Count);
        Assert.Contains("Alice", cut.Markup);
        Assert.Contains("Bob", cut.Markup);
        Assert.Contains("Dept A", cut.Markup);
    }

    [Fact]
    public void Expanded_EmptyItems_ShowsNoItemsMessage()
    {
        var items = Array.Empty<TestItem>();

        var cut = Render<RelatedCollection<TestItem>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Label, "Reports")
            .Add(x => x.DisplayFunc, i => i.Name)
            .Add(x => x.NavigateUrl, i => "#")
            .Add(x => x.DefaultExpanded, true));

        var empty = cut.Find(".pms-related-empty");
        Assert.Contains("No items.", empty.TextContent);
    }
}
