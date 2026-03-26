using Bunit;
using PMS.Web.Components;
using PMS.Web.Tests.Helpers;

namespace PMS.Web.Tests.Components;

public class InlineChildEditorTests : MudBlazorTestContext
{
    private class TestRow
    {
        public string Name { get; set; } = "";
        public int Quantity { get; set; }
    }

    private static List<ColumnDefinition<TestRow>> CreateColumns() =>
    [
        new() { Header = "Name", Type = ColumnType.Text, GetValue = r => r.Name, SetValue = (r, v) => r.Name = v?.ToString() ?? "" },
        new() { Header = "Qty", Type = ColumnType.Number, Width = "80px", GetValue = r => r.Quantity, SetValue = (r, v) => r.Quantity = v is int i ? i : 0 }
    ];

    [Fact]
    public void RendersTableWithCorrectColumnHeaders()
    {
        var items = new List<TestRow> { new() { Name = "Item1", Quantity = 5 } };

        var cut = Render<InlineChildEditor<TestRow>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Columns, CreateColumns()));

        var headers = cut.FindAll("th");
        Assert.Contains(headers, h => h.TextContent.Contains("Name"));
        Assert.Contains(headers, h => h.TextContent.Contains("Qty"));
    }

    [Fact]
    public void ReadOnly_HidesAddAndDeleteButtons()
    {
        var items = new List<TestRow> { new() { Name = "Item1", Quantity = 5 } };

        var cut = Render<InlineChildEditor<TestRow>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Columns, CreateColumns())
            .Add(x => x.ReadOnly, true));

        Assert.DoesNotContain("pms-child-add-btn", cut.Markup);
        Assert.DoesNotContain("pms-child-delete-cell", cut.Markup);
    }

    [Fact]
    public void NotReadOnly_ShowsAddButtonWithCustomLabel()
    {
        var items = new List<TestRow>();

        var cut = Render<InlineChildEditor<TestRow>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Columns, CreateColumns())
            .Add(x => x.ReadOnly, false)
            .Add(x => x.AddLabel, "Add Row"));

        var addBtn = cut.Find(".pms-child-add-btn");
        Assert.Contains("Add Row", addBtn.TextContent);
    }

    [Fact]
    public void AddItem_IncreasesRowCount()
    {
        var items = new List<TestRow>();

        var cut = Render<InlineChildEditor<TestRow>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Columns, CreateColumns())
            .Add(x => x.ReadOnly, false)
            .Add(x => x.OnAdd, () => new TestRow { Name = "New", Quantity = 0 }));

        Assert.Contains("No items", cut.Markup);

        var addBtn = cut.Find(".pms-child-add-btn");
        addBtn.Click();

        // After adding, there should be a row in tbody
        var rows = cut.FindAll("tbody tr");
        Assert.Single(rows);
        Assert.DoesNotContain("No items", cut.Markup);
    }

    [Fact]
    public void DeleteItem_RemovesRow()
    {
        var items = new List<TestRow>
        {
            new() { Name = "Item1", Quantity = 1 },
            new() { Name = "Item2", Quantity = 2 }
        };
        TestRow? deletedItem = null;

        var cut = Render<InlineChildEditor<TestRow>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Columns, CreateColumns())
            .Add(x => x.ReadOnly, false)
            .Add(x => x.OnDelete, (TestRow item) => deletedItem = item));

        Assert.Equal(2, cut.FindAll("tbody tr").Count);

        // Click first delete button
        var deleteBtn = cut.Find(".pms-child-delete-cell button");
        deleteBtn.Click();

        Assert.Single(cut.FindAll("tbody tr"));
        Assert.NotNull(deletedItem);
    }

    [Fact]
    public void EmptyItems_ShowsNoItemsMessage()
    {
        var items = new List<TestRow>();

        var cut = Render<InlineChildEditor<TestRow>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Columns, CreateColumns()));

        Assert.Contains("No items", cut.Markup);
        var emptyCell = cut.Find(".pms-child-empty");
        Assert.NotNull(emptyCell);
    }

    [Fact]
    public void ReadOnly_CellsDontShowPencil()
    {
        var items = new List<TestRow> { new() { Name = "Item1", Quantity = 5 } };

        var cut = Render<InlineChildEditor<TestRow>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.Columns, CreateColumns())
            .Add(x => x.ReadOnly, true));

        Assert.DoesNotContain("cte-editable", cut.Markup);
        Assert.DoesNotContain("cte-pencil", cut.Markup);
    }
}
