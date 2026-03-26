using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace PMS.Web.Components;

public partial class InlineChildEditor<TItem>
{
    [Parameter] public List<TItem> Items { get; set; } = [];
    [Parameter] public List<ColumnDefinition<TItem>> Columns { get; set; } = [];
    [Parameter] public Func<TItem>? OnAdd { get; set; }
    [Parameter] public EventCallback<TItem> OnDelete { get; set; }
    [Parameter] public bool ReadOnly { get; set; } = false;
    [Parameter] public string AddLabel { get; set; } = "Add Item";
    [Parameter] public EventCallback OnValueChanged { get; set; }

    // Tracks which cell is currently being edited: (rowIndex, colIndex)
    private (int Row, int Col)? _editingCell;

    private void AddItem()
    {
        if (OnAdd is null) return;
        var newItem = OnAdd();
        Items.Add(newItem);

        // Auto-focus the first editable cell of the new row
        var rowIndex = Items.Count - 1;
        for (var c = 0; c < Columns.Count; c++)
        {
            if (!ReadOnly && !IsCellReadOnly(Columns[c], newItem))
            {
                _editingCell = (rowIndex, c);
                break;
            }
        }
    }

    private async Task DeleteItem(TItem item)
    {
        var idx = Items.IndexOf(item);
        Items.Remove(item);

        // Clear editing if the deleted row was being edited
        if (_editingCell.HasValue && _editingCell.Value.Row == idx)
            _editingCell = null;
        else if (_editingCell.HasValue && _editingCell.Value.Row > idx)
            _editingCell = (_editingCell.Value.Row - 1, _editingCell.Value.Col);

        if (OnDelete.HasDelegate)
            await OnDelete.InvokeAsync(item);
    }

    private object? GetCellValue(ColumnDefinition<TItem> col, TItem item)
        => col.GetValue(item);

    private async Task SetCellValue(ColumnDefinition<TItem> col, TItem item, object? value)
    {
        col.SetValue(item, value);
        if (OnValueChanged.HasDelegate)
            await OnValueChanged.InvokeAsync();
        StateHasChanged();
    }

    private bool IsCellReadOnly(ColumnDefinition<TItem> col, TItem item)
        => col.IsReadOnly?.Invoke(item) ?? false;

    private bool IsCellEditing(int rowIndex, int colIndex)
        => _editingCell.HasValue && _editingCell.Value.Row == rowIndex && _editingCell.Value.Col == colIndex;

    private void StartCellEdit(int rowIndex, int colIndex)
    {
        _editingCell = (rowIndex, colIndex);
    }

    private void CancelCellEdit()
    {
        _editingCell = null;
    }

    private void OnTableKeyDown(KeyboardEventArgs e)
    {
        if (_editingCell is null) return;

        if (e.Key == "Escape")
        {
            _editingCell = null;
            return;
        }

        if (e.Key == "Tab")
        {
            var (row, col) = _editingCell.Value;
            var direction = e.ShiftKey ? -1 : 1;

            // Close current cell
            _editingCell = null;

            // Walk through all cells across rows to find next editable
            var totalCells = Items.Count * Columns.Count;
            var currentFlat = row * Columns.Count + col;

            for (var i = 1; i <= totalCells; i++)
            {
                var nextFlat = (currentFlat + i * direction + totalCells) % totalCells;
                var nextRow = nextFlat / Columns.Count;
                var nextCol = nextFlat % Columns.Count;
                var nextItem = Items[nextRow];
                var nextColDef = Columns[nextCol];

                if (!IsCellReadOnly(nextColDef, nextItem))
                {
                    _editingCell = (nextRow, nextCol);
                    break;
                }
            }
        }
    }

    private string GetDisplayText(ColumnDefinition<TItem> col, TItem item)
    {
        var value = GetCellValue(col, item);

        if (col.GetEffectiveType(item) == ColumnType.Boolean)
        {
            var isTrue = value is true || (value is decimal d && d >= 1m) || (value is int i && i >= 1);
            return isTrue ? "Yes" : "No";
        }

        return value switch
        {
            null => "--",
            decimal d when col.Format is not null => d.ToString(col.Format),
            double d when col.Format is not null => d.ToString(col.Format),
            _ => value.ToString() ?? "--"
        };
    }
}
