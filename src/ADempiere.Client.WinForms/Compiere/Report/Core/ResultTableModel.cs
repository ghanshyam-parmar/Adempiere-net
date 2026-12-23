namespace Compiere.Report.Core;

/// <summary>
/// Table model that presents an <see cref="RModel"/> to the result table: it forwards the row/column count, the column
/// name and class, and the cell values, and reports updates to its owner. Port of
/// <c>org.compiere.report.core.ResultTableModel</c>.
/// </summary>
/// <remarks>
/// <para>Java is a package-private class extending <c>javax.swing.table.AbstractTableModel</c>; the port keeps the
/// package visibility as <see langword="internal"/> and derives from <see cref="object"/>, because the ported grid
/// (<see cref="Compiere.Swing.CTable"/>, a <see cref="DataGridView"/>) has no table-model abstraction to extend.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>AbstractTableModel</c> → a plain class; the Java model members (<c>getRowCount</c>, <c>getColumnCount</c>,
/// <c>getColumnName</c>, <c>getColumnClass</c>, <c>isCellEditable</c>, <c>getValueAt</c>, <c>setValueAt</c>,
/// <c>moveRow</c>) are kept unchanged.</item>
/// <item><c>java.lang.Class&lt;?&gt;</c> → <see cref="Type"/>; <c>java.util.ArrayList</c> →
/// <see cref="List{T}"/>.</item>
/// <item><c>fireTableChanged(new TableModelEvent(this, row, row, col, TableModelEvent.UPDATE))</c> → the
/// <see cref="TableChanged"/> event. Java's <c>TableModelEvent</c> carries the first/last row, the column and the change
/// type; the port's only subscriber is <see cref="ResultTable"/>, which re-reads the whole model, so the event carries
/// <see cref="EventArgs.Empty"/> and the detail is documented as not carried (an unbound
/// <see cref="DataGridView"/> has no row/column model notification).</item>
/// <item><c>getDataList()</c> is <c>protected</c> in Java with package access; the port declares it
/// <see langword="internal"/> so <see cref="ResultTable"/> can sort the live model rows, exactly the Java access.</item>
/// </list>
/// </remarks>
internal sealed class ResultTableModel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>; the port's model is not serializable).</summary>
    public const long SerialVersionUid = 9197559914473854935L;

    /// <summary>
    /// Creates a table model around a report model (Java <c>ResultTableModel(RModel)</c>).
    /// </summary>
    /// <param name="reportModel">the report model.</param>
    public ResultTableModel(RModel reportModel)
    {
        m_model = reportModel;
    }   //  ResultTableModel

    /// <summary>The report model (Java <c>m_model</c>).</summary>
    private readonly RModel m_model;

    /// <summary>Raised after <see cref="SetValueAt"/> changed the model (Java <c>fireTableChanged</c>).</summary>
    public event EventHandler? TableChanged;

    /// <summary>
    /// Gets the row count (Java <c>getRowCount</c>).
    /// </summary>
    /// <returns>the row count.</returns>
    public int GetRowCount() => m_model.GetRowCount();   //  getRowCount

    /// <summary>
    /// Gets the column count (Java <c>getColumnCount</c>).
    /// </summary>
    /// <returns>the column count.</returns>
    public int GetColumnCount() => m_model.GetColumnCount();   //  getColumnCount

    /// <summary>
    /// Gets the column name (Java <c>getColumnName(int)</c>).
    /// </summary>
    /// <param name="columnIndex">the column index.</param>
    /// <returns>the column name.</returns>
    public string? GetColumnName(int columnIndex) => m_model.GetColumnName(columnIndex);   //  getColumnIndex

    /// <summary>
    /// Gets the column class (Java <c>getColumnClass(int)</c>).
    /// </summary>
    /// <param name="columnIndex">the column index.</param>
    /// <returns>the value type.</returns>
    public Type? GetColumnClass(int columnIndex) => m_model.GetColumnClass(columnIndex);   //  getColumnClass

    /// <summary>
    /// Whether a cell is editable (Java <c>isCellEditable(int, int)</c>): never, the result table is read-only.
    /// </summary>
    /// <param name="rowIndex">the row index (unused, as in Java).</param>
    /// <param name="columnIndex">the column index (unused, as in Java).</param>
    /// <returns>always <see langword="false"/>.</returns>
    public bool IsCellEditable(int rowIndex, int columnIndex) => false;   //  isCellEditable

    /// <summary>
    /// Gets a cell value (Java <c>getValueAt(int, int)</c>).
    /// </summary>
    /// <param name="row">the row index.</param>
    /// <param name="col">the column index.</param>
    /// <returns>the value.</returns>
    public object? GetValueAt(int row, int col) => m_model.GetValueAt(row, col);   //  getValueAt

    /// <summary>
    /// Sets a cell value and notifies the owner (Java <c>setValueAt</c>).
    /// </summary>
    /// <param name="aValue">the value.</param>
    /// <param name="row">the row index.</param>
    /// <param name="col">the column index.</param>
    public void SetValueAt(object? aValue, int row, int col)
    {
        m_model.SetValueAt(aValue, row, col);
        TableChanged?.Invoke(this, EventArgs.Empty);
    }   //  setValueAt

    /// <summary>
    /// Moves a row (Java <c>moveRow</c>).
    /// </summary>
    /// <param name="from">the source index.</param>
    /// <param name="to">the target index.</param>
    public void MoveRow(int from, int to) => m_model.MoveRow(from, to);   //  moveRow

    /// <summary>
    /// Returns the live list of row lists that holds the table's data values (Java <c>getDataList()</c>, Teo Sarca
    /// [ 1734327 ]).
    /// </summary>
    /// <returns>the model's row list, not a copy — sorting it reorders the model.</returns>
    internal List<List<object?>?> GetDataList() => m_model.GetRows();
}   //  ResultTableModel
