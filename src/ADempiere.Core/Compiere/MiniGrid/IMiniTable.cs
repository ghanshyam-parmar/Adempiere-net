using Compiere.MiniGrid;
using Compiere.Model;

namespace Compiere.MiniGrid;

/// <summary>
/// Mini-grid (result table) contract.
/// Port of <c>org.compiere.minigrid.IMiniTable</c>.
/// </summary>
/// <remarks>Substitutions: <c>Class&lt;?&gt;</c> → <see cref="Type"/>, <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>.</remarks>
public interface IMiniTable
{
    /// <summary>Sets a cell value.</summary>
    void SetValueAt(object? value, int row, int column);

    /// <summary>Returns the value of a cell (Java's IMiniTable.getValueAt).</summary>
    object? GetValueAt(int row, int column);

    /// <summary>Converts a view column index to the model index.</summary>
    int ConvertColumnIndexToModel(int viewColumnIndex);

    /// <summary>Converts a model column index to the view index.</summary>
    int ConvertColumnIndexToView(int modelColumnIndex);

    /// <summary>Sets whether a column is read-only.</summary>
    void SetColumnReadOnly(int index, bool readOnly);

    /// <summary>Prepares the table, returning the SQL used.</summary>
    string? PrepareTable(ColumnInfo[] layout, string? from, string? where, bool multiSelection, string? tableName);

    /// <summary>Adds a column.</summary>
    void AddColumn(string header);

    /// <summary>Sets a column class, read-only flag and header.</summary>
    void SetColumnClass(int index, Type? classType, bool readOnly, string? header);

    /// <summary>Sets a column class and read-only flag.</summary>
    void SetColumnClass(int index, Type? classType, bool readOnly);

    /// <summary>Loads the table from a query.</summary>
    void LoadTable(System.Data.Common.DbDataReader reader);

    /// <summary>Loads the table from records.</summary>
    void LoadTable(PO[] pos);

    /// <summary>Sets the key column index.</summary>
    void SetKeyColumnIndex(int keyColumnIndex);

    /// <summary>The key column index.</summary>
    int GetKeyColumnIndex();

    /// <summary>The selected keys.</summary>
    List<int>? GetSelectedKeys();

    /// <summary>The selected row key.</summary>
    int? GetSelectedRowKey();

    /// <summary>The selected row index.</summary>
    int GetSelectedRow();

    /// <summary>The key of a row.</summary>
    int GetRowKey(int row);

    /// <summary>Whether a row is checked.</summary>
    bool IsRowChecked(int row);

    /// <summary>Sets the row count.</summary>
    void SetRowCount(int rowCount);

    /// <summary>The column layout.</summary>
    ColumnInfo[] GetLayoutInfo();

    /// <summary>The number of columns.</summary>
    int GetColumnCount();

    /// <summary>The number of rows.</summary>
    int GetRowCount();

    /// <summary>Whether totals are shown.</summary>
    bool GetShowTotals();

    /// <summary>Sets multi-selection.</summary>
    void SetMultiSelection(bool multiSelection);

    /// <summary>Whether multi-selection is enabled.</summary>
    bool IsMultiSelection();

    /// <summary>The colour code of a row.</summary>
    int GetColorCode(int row);

    /// <summary>Sets the data compare object.</summary>
    void SetColorCompare(object? dataCompare);

    /// <summary>Repaints the table.</summary>
    void Repaint();

    /// <summary>Auto-sizes the columns.</summary>
    void AutoSize();

    /// <summary>Converts a view row index to the model index.</summary>
    int ConvertRowIndexToModel(int row);

    /// <summary>Sets whether a row is checked.</summary>
    void SetRowChecked(int row, bool value);
}
