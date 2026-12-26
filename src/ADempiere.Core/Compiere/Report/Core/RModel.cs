using Compiere.Util;

namespace Compiere.Report.Core;

/// <summary>
/// Report model: the column/row model behind the account viewer result table and the Excel exporter. The data itself is
/// maintained by the <see cref="RModelData"/> value object it owns. Port of <c>org.compiere.report.core.RModel</c>.
/// </summary>
/// <remarks>
/// <para>Java <c>implements Serializable</c>; the port carries no serialization (the ported client does not serialize its
/// forms), which is the only contract Java declared for it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> â†’ <see cref="IDictionary{TKey,TValue}"/> of string/object (the port's context shape), as
/// the ported <see cref="Compiere.Acct.AcctViewerData"/> already calls it.</item>
/// <item><c>java.util.ArrayList</c> â†’ <see cref="List{T}"/>; <c>Integer</c> keys/values in the group and function maps â†’
/// <see cref="int"/>/<see cref="string"/>.</item>
/// <item><c>java.lang.Class&lt;?&gt;</c> â†’ <see cref="Type"/> (<c>getColumnClass</c>).</item>
/// <item>The <c>TableModel</c> interface members (<c>getRowCount</c>, <c>getColumnCount</c>, <c>getColumnName</c>,
/// <c>getColumnClass</c>, <c>isCellEditable</c>, <c>getValueAt</c>, <c>setValueAt</c>) are kept with the same names and
/// semantics; the port's grid consumes them through <see cref="ResultTableModel"/>.</item>
/// <item><c>IllegalArgumentException</c> â†’ <see cref="ArgumentException"/> (the port's convention for an invalid index);
/// <c>CLogger</c> â†’ <see cref="CLogger.GetCLogger(Type)"/>.</item>
/// <item><c>getRColumn(int)</c> is <c>protected</c> in Java with package access for the report classes; the port declares
/// it <see langword="internal"/> so <see cref="ResultTable"/>, <see cref="ResultTableModel"/> and
/// <see cref="RModelExcelExporter"/> reach it, exactly the Java access.</item>
/// </list>
/// <para><b>Preserved upstream quirks:</b></para>
/// <list type="bullet">
/// <item><c>getRColumn(int)</c>, <c>getColumnName(int)</c> and <c>getColumnClass(int)</c> test <c>col &gt; size</c> rather
/// than <c>col &gt;= size</c>, so an index equal to the column count passes the check and then fails on the list access
/// (Java: <c>IndexOutOfBoundsException</c>; port: <see cref="ArgumentOutOfRangeException"/>). The checks are kept
/// verbatim.</item>
/// <item><c>getColumnIndex(String)</c> matches the column SQL with <c>startsWith</c>; a column whose SQL is
/// <see langword="null"/> is skipped (Java threw a <c>NullPointerException</c>).</item>
/// </list>
/// </remarks>
public class RModel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>; the port carries no serialization).</summary>
    public const long SerialVersionUid = 1283407521250413019L;

    /// <summary>
    /// Creates the model and its data (Java <c>RModel(String)</c>).
    /// </summary>
    /// <param name="tableName">the table name the query selects from.</param>
    public RModel(string tableName)
    {
        m_data = new RModelData(tableName);
    }   //  RModel

    /// <summary>Table alias for SQL (Java <c>TABLE_ALIAS</c>).</summary>
    public const string TABLE_ALIAS = "zz";

    /// <summary>Function: Count (Java <c>FUNCTION_COUNT</c>).</summary>
    public const string FUNCTION_COUNT = "Count";

    /// <summary>Function: Sum (Java <c>FUNCTION_SUM</c>).</summary>
    public const string FUNCTION_SUM = "Sum";

    /// <summary>Helper that holds the actual data (Java <c>m_data</c>).</summary>
    private readonly RModelData m_data;

    /// <summary>Whether the content is editable by the user (Java <c>m_editable</c>; the Java class has no setter, so it
    /// stays <see langword="false"/>).</summary>
    private readonly bool m_editable = false;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(RModel));

    /**************************************************************************
     *  Get Column Display Name
     *  @param col
     *  @return RColumn
     *************************************************************************/

    /// <summary>
    /// Gets a report column by index (Java <c>getRColumn(int)</c>, protected + package access).
    /// </summary>
    /// <param name="col">the column index.</param>
    /// <returns>the column.</returns>
    /// <exception cref="ArgumentException">when the index is out of range (see the class remarks on the <c>&gt;</c>
    /// check).</exception>
    public RColumn GetRColumn(int col)
    {
        if (col < 0 || col > m_data.cols.Count)
        {
            throw new ArgumentException("Column invalid", nameof(col));
        }

        return m_data.cols[col];
    }   //  getRColumn

    /// <summary>
    /// Gets a report column by column name (Java <c>getRColumn(String)</c>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the column, or <see langword="null"/> when no column has that name.</returns>
    public RColumn? GetRColumn(string? columnName)
    {
        if (columnName is null)
        {
            return null;
        }

        foreach (var column in m_data.cols)
        {
            if (string.Equals(columnName, column.GetColumnName(), StringComparison.Ordinal))
            {
                return column;
            }
        }

        return null;
    }

    /**************************************************************************
     *  Add Column
     *  @param rc
     *************************************************************************/

    /// <summary>
    /// Adds a column at the end (Java <c>addColumn(RColumn)</c>).
    /// </summary>
    /// <param name="rc">the column.</param>
    public void AddColumn(RColumn rc) => m_data.cols.Add(rc);   //  addColumn

    /// <summary>
    /// Adds a column at an index (Java <c>addColumn(RColumn, int)</c>).
    /// </summary>
    /// <param name="rc">the column.</param>
    /// <param name="index">the index.</param>
    public void AddColumn(RColumn rc, int index) => m_data.cols.Insert(index, rc);   //  addColumn

    /**************************************************************************
     *  Get Column
     *  @param index
     *************************************************************************/

    /// <summary>
    /// Gets a column by index (Java <c>getColumn(int)</c>).
    /// </summary>
    /// <param name="index">the index.</param>
    /// <returns>the column.</returns>
    public RColumn GetColumn(int index) => m_data.cols[index];   //  getColumn

    /// <summary>
    /// Adds an empty row (Java <c>addRow()</c>).
    /// </summary>
    public void AddRow()
    {
        m_data.rows.Add(new List<object?>());
        m_data.rowsMeta.Add(null);
    }   //  addRow

    /// <summary>
    /// Adds an empty row at an index (Java <c>addRow(int)</c>).
    /// </summary>
    /// <param name="index">the index.</param>
    public void AddRow(int index)
    {
        m_data.rows.Insert(index, new List<object?>());
        m_data.rowsMeta.Insert(index, null);
    }   //  addRow

    /// <summary>
    /// Adds a row (Java <c>addRow(ArrayList)</c>).
    /// </summary>
    /// <param name="list">the row values.</param>
    public void AddRow(List<object?>? list)
    {
        m_data.rows.Add(list);
        m_data.rowsMeta.Add(null);
    }   //  addRow

    /// <summary>
    /// Adds a row at an index (Java <c>addRow(ArrayList, int)</c>).
    /// </summary>
    /// <param name="list">the row values.</param>
    /// <param name="index">the index.</param>
    public void AddRow(List<object?>? list, int index)
    {
        m_data.rows.Insert(index, list);
        m_data.rowsMeta.Insert(index, null);
    }   //  addRow

    /// <summary>
    /// Finds the index of a column by name (Java <c>getColumnIndex(String)</c>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the index, or -1 when it is not found.</returns>
    public int GetColumnIndex(string? columnName)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            return -1;
        }

        //
        for (var i = 0; i < m_data.cols.Count; i++)
        {
            var rc = m_data.cols[i];
            var colSql = rc.GetColSQL();
            if (colSql is not null && colSql.StartsWith(columnName!, StringComparison.Ordinal))
            {
                s_log.Fine("Column " + i + " " + rc.GetColSQL() + " = " + columnName);
                return i;
            }
        }

        return -1;
    }   //  getColumnIndex

    /**************************************************************************
     *  Query
     *  @param ctx
     *  @param whereClause
     *  @param orderClause
     *************************************************************************/

    /// <summary>
    /// Queries the database and processes the rows (Java <c>query</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="whereClause">the SQL where clause without the <c>WHERE</c>.</param>
    /// <param name="orderClause">the SQL order-by clause without the <c>ORDER BY</c>.</param>
    public void Query(IDictionary<string, object?> ctx, string? whereClause, string? orderClause)
        => m_data.Query(ctx, whereClause, orderClause);   //  query

    /**************************************************************************
     *  Set a group column
     *  @param columnName
     *************************************************************************/

    /// <summary>
    /// Sets a group column by name (Java <c>setGroup(String)</c>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    public void SetGroup(string? columnName) => SetGroup(GetColumnIndex(columnName));   //  setGroup

    /// <summary>
    /// Sets a group column by index: if the group value changes, a new row is inserted performing the calculations set in
    /// <see cref="SetFunction(int,string?)"/>. Multiple groups are set from the highest level down (e.g. Country, Region,
    /// City) and the data is assumed to be sorted so the groups are meaningful (Java <c>setGroup(int)</c>).
    /// </summary>
    /// <param name="col">the group-by column.</param>
    public void SetGroup(int col)
    {
        s_log.Config("RModel.setGroup col=" + col);
        if (col < 0 || col >= m_data.cols.Count)
        {
            return;
        }

        if (!m_data.groups.Contains(col))
        {
            m_data.groups.Add(col);
        }
    }   //  setGroup

    /// <summary>
    /// Whether a row is a group row (Java <c>isGroupRow</c>).
    /// </summary>
    /// <param name="row">the row index.</param>
    /// <returns><see langword="true"/> when the row is a group row.</returns>
    public bool IsGroupRow(int row) => m_data.IsGroupRow(row);   // isGroupRow

    /// <summary>
    /// Sets the function of a column by name (Java <c>setFunction(String, String)</c>).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="function">the function, e.g. <see cref="FUNCTION_SUM"/>.</param>
    public void SetFunction(string? columnName, string? function)
        => SetFunction(GetColumnIndex(columnName), function);   //  setFunction

    /// <summary>
    /// Sets the function of a column, e.g. <see cref="FUNCTION_SUM"/>/<see cref="FUNCTION_COUNT"/> (Java
    /// <c>setFunction(int, String)</c>).
    /// </summary>
    /// <param name="col">the column the function is performed on.</param>
    /// <param name="function">the function.</param>
    public void SetFunction(int col, string? function)
    {
        s_log.Config("RModel.setFunction col=" + col + " - " + function);
        if (col < 0 || col >= m_data.cols.Count)
        {
            return;
        }

        m_data.functions[col] = function;
    }   //  setFunction

    /*************************************************************************/
    //  TableModel interface

    /// <summary>
    /// Returns the total number of rows (Java <c>getRowCount</c>).
    /// </summary>
    /// <returns>the row count.</returns>
    public int GetRowCount() => m_data.rows.Count;   //  getRowCount

    /// <summary>
    /// Returns the total number of columns (Java <c>getColumnCount</c>).
    /// </summary>
    /// <returns>the column count.</returns>
    public int GetColumnCount() => m_data.cols.Count;   //  getColumnCount

    /// <summary>
    /// Gets the column display name (Java <c>getColumnName(int)</c>).
    /// </summary>
    /// <param name="col">the column index.</param>
    /// <returns>the column header.</returns>
    /// <exception cref="ArgumentException">when the index is out of range (see the class remarks on the <c>&gt;</c>
    /// check).</exception>
    public string? GetColumnName(int col)
    {
        if (col < 0 || col > m_data.cols.Count)
        {
            throw new ArgumentException("Column invalid", nameof(col));
        }

        var rc = m_data.cols[col];
        if (rc is not null)
        {
            return rc.GetColHeader();
        }

        return null;
    }   //  getColumnName

    /// <summary>
    /// Gets the column value class (Java <c>getColumnClass(int)</c>).
    /// </summary>
    /// <param name="col">the column index.</param>
    /// <returns>the value type.</returns>
    /// <exception cref="ArgumentException">when the index is out of range (see the class remarks on the <c>&gt;</c>
    /// check).</exception>
    public Type? GetColumnClass(int col)
    {
        if (col < 0 || col > m_data.cols.Count)
        {
            throw new ArgumentException("Column invalid", nameof(col));
        }

        var rc = m_data.cols[col];
        if (rc is not null)
        {
            return rc.GetColClass();
        }

        return null;
    }   //  getColumnC;ass

    /// <summary>
    /// Whether a cell is editable (Java <c>isCellEditable(int, int)</c>): the model is never editable, and the Java class
    /// has no setter for that flag.
    /// </summary>
    /// <param name="rowIndex">the row index (unused, as in Java).</param>
    /// <param name="columnIndex">the column index (unused, as in Java).</param>
    /// <returns>the editability flag.</returns>
    public bool IsCellEditable(int rowIndex, int columnIndex) => m_editable;   //  isCellEditable

    /// <summary>
    /// Gets a cell value (Java <c>getValueAt(int, int)</c>).
    /// </summary>
    /// <param name="row">the row index.</param>
    /// <param name="col">the column index.</param>
    /// <returns>the value, or <see langword="null"/> when the row, column or cell does not exist.</returns>
    public object? GetValueAt(int row, int col)
    {
        //  invalid row
        if (row < 0 || row >= m_data.rows.Count)
        {
            return null;
        }

        if (col < 0 || col >= m_data.cols.Count)
        {
            return null;
        }

        //
        var myRow = m_data.rows[row];
        //  invalid column
        if (myRow is null || col >= myRow.Count)
        {
            return null;
        }

        //  setValue
        return myRow[col];
    }   //  getValueAt

    /// <summary>
    /// Sets a cell value (Java <c>setValueAt(Object, int, int)</c>).
    /// </summary>
    /// <param name="aValue">the value.</param>
    /// <param name="row">the row index.</param>
    /// <param name="col">the column index.</param>
    /// <exception cref="ArgumentException">when the row or column is invalid, the cell is read-only or the row is not
    /// initialized.</exception>
    public void SetValueAt(object? aValue, int row, int col)
    {
        //  invalid row
        if (row < 0 || row >= m_data.rows.Count)
        {
            throw new ArgumentException("Row invalid", nameof(row));
        }

        if (col < 0 || col >= m_data.cols.Count)
        {
            throw new ArgumentException("Column invalid", nameof(col));
        }

        if (!IsCellEditable(row, col))
        {
            throw new ArgumentException("Cell is read only");
        }

        //
        var myRow = m_data.rows[row] ?? throw new ArgumentException("Row not initialized");
        //  not enough columns - add nulls
        if (col >= myRow.Count)
        {
            while (myRow.Count < m_data.cols.Count)
            {
                myRow.Add(null);
            }
        }

        //  setValue
        myRow[col] = aValue;
    }   //  setValueAt

    /// <summary>
    /// Moves a row (Java <c>moveRow(int, int)</c>).
    /// </summary>
    /// <param name="from">the source index.</param>
    /// <param name="to">the target index.</param>
    public void MoveRow(int from, int to) => m_data.MoveRow(from, to);   //  moveRow

    /// <summary>
    /// Returns the list of row lists that holds the table's data values; each inner list is one row (Java
    /// <c>getRows()</c>, Teo Sarca [ 1734327 ]).
    /// </summary>
    /// <returns>the live row list of the model.</returns>
    public List<List<object?>?> GetRows() => m_data.rows;

    /*************************************************************************/
}   //  RModel
