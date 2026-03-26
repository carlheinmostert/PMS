namespace PMS.Web.Components;

public enum ColumnType { Text, Number, Decimal, Select, Boolean }

public class ColumnDefinition<TItem>
{
    public string Header { get; set; } = "";
    public ColumnType Type { get; set; } = ColumnType.Text;
    public string? Width { get; set; }
    public Func<TItem, object?> GetValue { get; set; } = _ => null;
    public Action<TItem, object?> SetValue { get; set; } = (_, _) => { };
    public List<string>? Options { get; set; } // For Select type
    public string? Format { get; set; } // For Number/Decimal
    public Func<TItem, bool>? IsReadOnly { get; set; } // Per-item, per-column read-only
    public string? Placeholder { get; set; } // Instructive text for empty cells
    public Func<TItem, ColumnType>? GetColumnType { get; set; } // Per-item type override

    public ColumnType GetEffectiveType(TItem item) => GetColumnType?.Invoke(item) ?? Type;
}
