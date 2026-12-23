using System.Data.Common;
using Adempiere.Model;
using Compiere.Model;

namespace Adempiere.Eevolution.Grid;

/// <summary>
/// The table (grid) contract of a Smart Browser: the adapter between the browse model and the grid widget.
/// Port of <c>org.eevolution.grid.IBrowserTable</c> (93 Java lines); Java package <c>org.eevolution.grid</c> →
/// C# namespace <c>Adempiere.Eevolution.Grid</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// its eventual home is <c>Adempiere\Eevolution\Grid\IBrowserTable.cs</c>.</para>
/// <para><b>What it is.</b> In Java the interface is implemented once, by the Swing <c>VBrowser</c> table adapter
/// (<c>BrowserTable</c>), and is the type the old <c>BrowserRow</c> constructor took. It mixes three concerns: cell
/// access/editing (<see cref="IsCellEditable"/>, <see cref="GetValueAt(int,int)"/>, <see cref="SetValueAt(object?,int,int)"/>,
/// <see cref="SetValueAt(int,int,GridField)"/>, <see cref="GetGridFieldAt"/>), data loading and column setup
/// (<see cref="PrepareTable"/>, <see cref="LoadTable"/>, <see cref="AddColumn"/>, <see cref="SetColumnClass"/>,
/// <see cref="SetColumnReadOnly"/>, <see cref="SetRowCount"/>), selection/colors/totals and the reflect-to-model index
/// translation, plus the callout hook <see cref="ProcessCallOut"/>. All members are ported; none is added or dropped.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>org.adempiere.model.MBrowseField</c> in <see cref="PrepareTable"/>: the ported
/// <see cref="Adempiere.Model.MBrowseField"/> is used directly, so the signature matches Java exactly. The already
/// ported <see cref="BrowserRow"/> still works with the generated <see cref="Adempiere.Core.Domains.Models.X_AD_Browse_Field"/>
/// rows and documents that substitution; because <c>MBrowseField</c> now exists, rebasing the row's field-map element type
/// to <see cref="Adempiere.Model.MBrowseField"/> is the remaining edit for a browse/UI implementation of this
/// interface (the generated record is its base class, so the change is mechanical — see the
/// <see cref="BrowserRow"/> remarks).</item>
/// <item><c>java.sql.ResultSet</c> in <see cref="LoadTable"/>: the port's JDBC-result convention is
/// <see cref="DbDataReader"/> (the generated <c>X_*</c> constructors use it), so the method takes a
/// <see cref="DbDataReader"/>.</item>
/// <item><c>getSelectedRowKey()</c> returns Java's nullable <c>Integer</c>; the port keeps the nullability as
/// <see cref="int"/>? (a key is absent when nothing is selected) — the return type only, never a nullable
/// <c>.Value</c> access.</item>
/// <item><c>Object</c> → <see cref="object"/>?; <c>String</c> → <see cref="string"/>; <c>boolean</c> →
/// <see cref="bool"/>; the Java method names are kept PascalCased.</item>
/// <item><b>Swing gap:</b> Java's <see cref="Repaint"/> and <see cref="AutoSize"/> are <c>JTable</c> widget operations.
/// They are kept on the contract (a UI implementation is free to implement them as no-ops), but no ported class
/// implements this interface yet — see the rebase note below.</item>
/// </list>
/// <para><b>Rebase note (the interface <see cref="BrowserRow"/> no longer implements).</b> The ported
/// <see cref="BrowserRow"/> does <b>not</b> implement this interface and no longer holds a table adapter: its remarks
/// record that the <c>IBrowserTable</c> constructor argument, <c>getTable()</c>/<c>setTable()</c> and the
/// <c>m_Table</c> usages were replaced by plain selection state (<see cref="BrowserRow.GetSelectedRow"/> /
/// <see cref="BrowserRow.GetSelectedColumn"/> with setters) and the <see cref="BrowserRow.ValueAtChanged"/> event. The
/// Java uses of the interface inside <c>BrowserRow</c> were only <c>getSelectedRow()</c>, <c>getSelectedColumn()</c>,
/// <c>getRowCount()</c> and <c>setValueAt(int,int,GridField)</c>; the first three are reproduced by
/// <see cref="BrowserRow"/> members and the last by the event. A future browser grid adapter can therefore implement this
/// interface, resolve <see cref="GetData"/> to the <see cref="BrowserRow"/> instance of the model (the interface's
/// <c>getData()</c> is precisely that hand-off, FR [245]), keep the selection itself, and subscribe to
/// <see cref="BrowserRow.ValueAtChanged"/> in order to refresh the cell that <see cref="SetValueAt(int,int,GridField)"/>
/// received. Such an adapter is also where <see cref="BrowserRow"/> could re-adopt the Java shape (a
/// <c>IBrowserTable</c> field used for selection/notification) instead of its documented substitution.</para>
/// </remarks>
public interface IBrowserTable
{
    /// <summary>Returns whether the cell is editable (Java <c>isCellEditable</c>).</summary>
    /// <param name="row">Row index.</param>
    /// <param name="column">Column index.</param>
    /// <returns><see langword="true"/> if the cell can be edited.</returns>
    bool IsCellEditable(int row, int column);

    /// <summary>Returns the value of a cell (Java <c>getValueAt</c>).</summary>
    /// <param name="row">Row index.</param>
    /// <param name="column">Column index.</param>
    /// <returns>The cell value, or <see langword="null"/>.</returns>
    object? GetValueAt(int row, int column);

    /// <summary>Returns the browse data (the view model) behind the table (Java <c>getData</c>, FR [245]).</summary>
    /// <returns>The browser row model.</returns>
    BrowserRow GetData();

    /// <summary>Sets the value of a cell (Java <c>setValueAt(Object,int,int)</c>).</summary>
    /// <param name="value">New value.</param>
    /// <param name="row">Row index.</param>
    /// <param name="column">Column index.</param>
    void SetValueAt(object? value, int row, int column);

    /// <summary>Prepares the displayed columns from the browse field definitions (Java <c>prepareTable</c>).</summary>
    /// <param name="fields">Browse fields (the ported <see cref="Adempiere.Model.MBrowseField"/>).</param>
    /// <param name="multiSelection">Whether multiple rows may be selected.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    string PrepareTable(List<MBrowseField> fields, bool multiSelection);

    /// <summary>Returns the selected column index (Java <c>getSelectedColumn</c>).</summary>
    /// <returns>The selected column, or <c>-1</c> when nothing is selected.</returns>
    int GetSelectedColumn();

    /// <summary>Loads the table from a result set (Java <c>loadTable</c>, BR [257]).</summary>
    /// <param name="rs">The JDBC result set (see the <see cref="DbDataReader"/> substitution).</param>
    /// <returns>The number of rows loaded, or an error code (as in Java).</returns>
    int LoadTable(DbDataReader rs);

    /// <summary>Processes the callout of a field (Java <c>processCallOut</c>, BR [268]).</summary>
    /// <param name="field">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <param name="currentRow">Current row.</param>
    /// <param name="currentColumn">Current column.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    string ProcessCallOut(GridField field, object? value, object? oldValue, int currentRow, int currentColumn);

    /// <summary>Returns the model field at a table position (Java <c>getGridFieldAt</c>).</summary>
    /// <param name="row">Row index.</param>
    /// <param name="column">Column index.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    GridField? GetGridFieldAt(int row, int column);

    /// <summary>Translates a view (displayed) column index to its model column index (Java
    /// <c>convertColumnIndexToModel</c>).</summary>
    /// <param name="viewColumnIndex">View column index.</param>
    /// <returns>The model column index.</returns>
    int ConvertColumnIndexToModel(int viewColumnIndex);

    /// <summary>Sets a column read-only (Java <c>setColumnReadOnly</c>).</summary>
    /// <param name="index">Column index.</param>
    /// <param name="readOnly">Read-only flag.</param>
    void SetColumnReadOnly(int index, bool readOnly);

    /// <summary>Returns whether the totals row is shown (Java <c>isShowTotals</c>).</summary>
    /// <returns><see langword="true"/> if totals are shown.</returns>
    bool IsShowTotals();

    /// <summary>Sets whether the totals row is shown (Java <c>setShowTotals</c>).</summary>
    /// <param name="show">Show flag.</param>
    void SetShowTotals(bool show);

    /// <summary>Adds a column with the given header (Java <c>addColumn</c>).</summary>
    /// <param name="header">Column header.</param>
    void AddColumn(string header);

    /// <summary>Sets a cell to a model field (Java <c>setValueAt(int,int,GridField)</c>; this is the method the old
    /// <c>BrowserRow</c> called to push a changed field back into the table).</summary>
    /// <param name="row">Row index.</param>
    /// <param name="column">Column index.</param>
    /// <param name="value">Model field.</param>
    void SetValueAt(int row, int column, GridField value);

    /// <summary>Configures a column class (Java <c>setColumnClass</c>).</summary>
    /// <param name="index">Column index.</param>
    /// <param name="gField">Model field.</param>
    /// <param name="displayType">Display type (see <see cref="Compiere.Util.DisplayType"/>).</param>
    /// <param name="readOnly">Read-only flag.</param>
    /// <param name="header">Column header.</param>
    void SetColumnClass(int index, GridField gField, int displayType, bool readOnly, string header);

    /// <summary>Returns the key of the selected row (Java <c>getSelectedRowKey</c>).</summary>
    /// <returns>The selected row key, or <see langword="null"/> when nothing is selected.</returns>
    int? GetSelectedRowKey();

    /// <summary>Returns the selected row index (Java <c>getSelectedRow</c>).</summary>
    /// <returns>The selected row, or <c>-1</c> when nothing is selected.</returns>
    int GetSelectedRow();

    /// <summary>Sets the row count (Java <c>setRowCount</c>).</summary>
    /// <param name="rowCount">Row count.</param>
    void SetRowCount(int rowCount);

    /// <summary>Returns the column count (Java <c>getColumnCount</c>).</summary>
    /// <returns>Column count.</returns>
    int GetColumnCount();

    /// <summary>Returns the row count (Java <c>getRowCount</c>).</summary>
    /// <returns>Row count.</returns>
    int GetRowCount();

    /// <summary>Sets multiple-row selection (Java <c>setMultiSelection</c>).</summary>
    /// <param name="multiSelection">Multi-selection flag.</param>
    void SetMultiSelection(bool multiSelection);

    /// <summary>Returns whether multiple rows may be selected (Java <c>isMultiSelection</c>).</summary>
    /// <returns><see langword="true"/> if multi-selection is enabled.</returns>
    bool IsMultiSelection();

    /// <summary>Returns the color code of a row (Java <c>getColorCode</c>).</summary>
    /// <param name="row">Row index.</param>
    /// <returns>The color code.</returns>
    int GetColorCode(int row);

    /// <summary>Sets the data value used for row color comparison (Java <c>setColorCompare</c>).</summary>
    /// <param name="dataCompare">Comparison value.</param>
    void SetColorCompare(object? dataCompare);

    /// <summary>Repaints the table (Java <c>repaint</c>; Swing widget operation, see the Swing gap in the type
    /// remarks).</summary>
    void Repaint();

    /// <summary>Auto-sizes the columns (Java <c>autoSize</c>; Swing widget operation, see the Swing gap in the type
    /// remarks).</summary>
    void AutoSize();
}
