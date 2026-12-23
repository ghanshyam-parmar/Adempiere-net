namespace Compiere.Print;

/// <summary>
/// A column selected for printing (metadata about the column, its alias and ordering).
/// Port of <c>org.compiere.print.PrintDataColumn</c>.
/// </summary>
public class PrintDataColumn
{
    private readonly int columnId;
    private readonly string columnName;
    private readonly int displayType;
    private readonly int columnSize;
    private readonly string alias;
    private readonly bool pageBreak;
    private string? formatPattern;
    private readonly int printFormatItemId;
    private readonly bool isHideGrandTotal;

    private int sortOrderIndex = -1;
    private int displayOrderIndex = -1;

    /// <summary>Creates a print column descriptor.</summary>
    public PrintDataColumn(int columnId, string columnName, int displayType, int columnSize, string? alias,
        bool isPageBreak, int printFormatItemId, bool isHideGrandTotal)
    {
        this.columnId = columnId;
        this.columnName = columnName;
        //
        this.displayType = displayType;
        this.columnSize = columnSize;
        //
        this.alias = alias ?? columnName;
        pageBreak = isPageBreak;
        this.printFormatItemId = printFormatItemId;
        this.isHideGrandTotal = isHideGrandTotal;
    }

    /// <summary>The column id.</summary>
    public int GetAD_Column_ID() => columnId;

    /// <summary>The column name.</summary>
    public string GetColumnName() => columnName;

    /// <summary>The display type.</summary>
    public int GetDisplayType() => displayType;

    /// <summary>The alias (defaults to the column name).</summary>
    public string GetAlias() => alias;

    /// <summary>Whether the alias differs from the column name.</summary>
    public bool HasAlias() => columnName != alias;

    /// <summary>Whether this column starts a page.</summary>
    public bool IsPageBreak() => pageBreak;

    /// <summary>The print format item id.</summary>
    public int GetPrinformatItemId() => printFormatItemId;

    /// <summary>Whether the grand total is hidden for this column.</summary>
    public bool IsHideGrandTotal() => isHideGrandTotal;

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("PrintDataColumn[");
        sb.Append("ID=").Append(columnId)
            .Append('-').Append(columnName);
        if (HasAlias())
        {
            sb.Append('(').Append(alias).Append(')');
        }

        sb.Append(",DisplayType=").Append(displayType)
            .Append(",Size=").Append(columnSize)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>Sets the format pattern.</summary>
    public void SetFormatPattern(string? value) => formatPattern = value;

    /// <summary>The format pattern.</summary>
    public string? GetFormatPattern() => formatPattern;

    /// <summary>The sort order index (-1 when unset).</summary>
    public int GetSortOrderIndex() => sortOrderIndex;

    /// <summary>Sets the sort order index.</summary>
    public void SetSortOrderIndex(int value) => sortOrderIndex = value;

    /// <summary>The display order index (-1 when unset).</summary>
    public int GetDisplayOrderIndex() => displayOrderIndex;

    /// <summary>Sets the display order index.</summary>
    public void SetDisplayOrderIndex(int value) => displayOrderIndex = value;
}
