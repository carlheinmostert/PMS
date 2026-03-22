using Microsoft.AspNetCore.Components;

namespace PMS.Web.Components;

public partial class InlineChildEditor<TItem>
{
    [Parameter] public List<TItem> Items { get; set; } = [];
    [Parameter] public List<ColumnDefinition<TItem>> Columns { get; set; } = [];
    [Parameter] public Func<TItem>? OnAdd { get; set; }
    [Parameter] public EventCallback<TItem> OnDelete { get; set; }
    [Parameter] public bool ReadOnly { get; set; } = false;
    [Parameter] public string AddLabel { get; set; } = "Add Item";

    private void AddItem()
    {
        if (OnAdd is null) return;
        var newItem = OnAdd();
        Items.Add(newItem);
    }

    private async Task DeleteItem(TItem item)
    {
        Items.Remove(item);
        if (OnDelete.HasDelegate)
            await OnDelete.InvokeAsync(item);
    }

    private object? GetCellValue(ColumnDefinition<TItem> col, TItem item)
        => col.GetValue(item);

    private void SetCellValue(ColumnDefinition<TItem> col, TItem item, object? value)
        => col.SetValue(item, value);

    private bool IsCellReadOnly(ColumnDefinition<TItem> col, TItem item)
        => col.IsReadOnly?.Invoke(item) ?? false;
}
