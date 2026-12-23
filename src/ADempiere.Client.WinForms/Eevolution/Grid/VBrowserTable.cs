using System.Data.Common;
using Adempiere.Eevolution.Grid;
using Adempiere.Model;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Util;

namespace Eevolution.Grid;

/// <summary>
/// Smart Browser grid: the browse adapter the ported <see cref="Browser"/> controller drives. It keeps the browse rows
/// (<see cref="BrowserRow"/>), builds the query columns and cell classes from the browse fields, loads the rows and pushes
/// edited cells back into the model. Port of <c>org.eevolution.grid.VBrowserTable</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CTable</c> and implements <c>IBrowserTable</c> over a <c>DefaultTableModel</c>. The port derives from
/// the ported <see cref="MiniTable"/> — the port's grid widget with the column/row/editor plumbing (<c>prepareTable</c>,
/// <c>addColumn</c>, <c>setColumnClass</c>, <c>setRowCount</c>, <c>loadTable</c>, the renderers/editors) — and implements the
/// ported <see cref="Adempiere.Eevolution.Grid.IBrowserTable"/> contract, which is the type <see cref="Browser"/> already
/// expects. Every Java field, constant, constructor and method is ported; the members <see cref="MiniTable"/> already
/// provides are inherited rather than duplicated (listed below).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>DefaultTableModel</c>/<c>TableColumn</c>/<c>TableColumnModel</c> → the unbound grid's columns and cells:
/// <c>getColumnModel().getColumn(n)</c> → the <see cref="DataGridViewColumnCollection"/> indexer,
/// <c>model.getColumnCount()</c> → <see cref="DataGridViewColumnCollection.Count"/>, <c>model.getValueAt</c> →
/// <see cref="MiniTable.GetValueAt"/>/<see cref="MiniTable.SetValueAt(object?,int,int)"/>.</item>
/// <item><c>VHeaderRenderer</c>/<c>IDColumnRenderer</c>/<c>IDColumnEditor</c>/<c>VCellRenderer</c>/<c>VBrowserCellEditor</c>
/// installation: the ported <see cref="MiniTable"/> installs its renderers/editors through private members (the same
/// documented limitation as <c>MiniTable</c>'s own remarks), so <see cref="SetColumnClass(int,GridField,int,bool,string)"/>
/// delegates to <see cref="MiniTable.SetColumnClass(int,Type?,int,bool,string?)"/> with the value type derived from the
/// display type, which installs the equivalent renderer, editor, alignment and minimum width. The field-aware
/// <c>VCellRenderer</c> and the ported <see cref="VBrowserCellEditor"/> therefore cannot be attached to this grid yet — the gap
/// is the grid's renderer installation, not the classes (both are ported completely).</item>
/// <item><c>sort(int)</c> (Java's override that only sorts when every browse field is read-only): the ported
/// <see cref="CTable.Sort(int)"/> is not virtual, so the guard cannot be overridden; the base sort is used unchanged
/// (documented gap, no behaviour change for the read-only browses).</item>
/// <item><c>Integer</c>/<c>Boolean</c>/<c>IDColumn</c> tests → <c>is</c> patterns; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>; <c>Env.ZERO</c> → the decimal zero.</item>
/// <item><c>ResultSet</c> → <see cref="DbDataReader"/> with the <see cref="JdbcRead"/> accessors; Java's 1-based
/// <c>rs.get*(column + colOffset)</c> ordinals are the reader's 0-based column ordinals, and a <c>DBNull</c> is returned as
/// <see langword="null"/> (Java's JDBC getters returned null for nullable columns).</item>
/// <item><c>MBrowseField.createGridFieldVO(field, windowNo)</c> → <see cref="MBrowseField.createGridFieldVO"/>, which returns
/// the ready <see cref="GridField"/> in the port. Java passed the generated <c>X_AD_Browse_Field</c> there; the ported factory
/// requires the ported <see cref="MBrowseField"/>, so <see cref="LoadTable(DbDataReader)"/> and <see cref="AddTotals"/> take
/// the layout entry of the current ordinal (<c>m_browserFields</c>) and skip a column that has none (documented gap: a
/// browse column without a layout entry gets no grid field); <c>field.getAD_View_Column().getColumnSQL()</c> →
/// <see cref="MBrowseField.getAD_View_Column"/> over the generated view-column row.</item>
/// <item><c>browser.getWindowNo()</c> → <see cref="Eevolution.Form.VBrowser.GetWindowNo"/>; <c>browser.keyColumnIndex</c> →
/// the ported public field of the same name.</item>
/// <item><c>get_Translation(COLUMNNAME_Name)</c> → <see cref="PO.Get_Translation(string,string)"/> with the login language
/// (the ported <c>PO</c> has no one-argument overload).</item>
/// <item><c>addTotals</c> keeps Java's algorithm (skip non-numeric fields, sum decimal/integer values, write a <c>Σ</c>
/// marker in the first text column) over the ported <see cref="BrowserRow"/> accessors instead of the table model; the field of
/// a column is the layout entry of the same ordinal (see above).</item>
/// <item><b>Inherited, not re-ported</b> (the ported <see cref="MiniTable"/> already carries Java's identical code or the
/// documented equivalent): <c>setColumnReadOnly</c>, <c>getSelectedRowKey</c>, <c>isMultiSelection</c>/<c>setMultiSelection</c>,
/// <c>setColorColumn</c>, <c>setColorCompare</c>, <c>getColorCode</c>, <c>getShowTotals</c>/<c>setShowTotals</c>,
/// <c>addColumn</c>, <c>setRowCount</c>, <c>isAutoResize</c>/<c>setAutoResize</c>, <c>autoSize</c>, <c>getColumn(int)</c>,
/// <c>getColumnCount</c>, <c>getRowCount</c>, <c>repaint</c> and the private <c>m_readWriteColumn</c>/<c>m_minWidth</c>/
/// <c>m_multiSelection</c>/<c>showTotals</c>/<c>autoResize</c>/<c>m_colorColumnIndex</c>/<c>m_colorDataCompare</c> state they
/// need.</item>
/// </list>
/// </remarks>
public class VBrowserTable : MiniTable, Adempiere.Eevolution.Grid.IBrowserTable
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 2853772547464132497L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(VBrowserTable));

    /// <summary>The browse rows (Java <c>browserRows</c>).</summary>
    private readonly BrowserRow m_browserRows;

    /// <summary>The browser controller (Java <c>browser</c>).</summary>
    private readonly Eevolution.Form.VBrowser m_browser;

    /// <summary>Context (Java <c>ctx</c>).</summary>
    private readonly IDictionary<string, object?> m_ctx = Env.GetCtx();

    /// <summary>The layout set in <see cref="PrepareTable"/> and used by <see cref="LoadTable(DbDataReader)"/> (Java
    /// <c>browserFields</c>).</summary>
    private List<MBrowseField>? m_browserFields;

    /// <summary>
    /// Creates the table for a browser (Java <c>VBrowserTable(VBrowser)</c>): the row model is created, the selection model is
    /// the row model (the ported grid is always full-row) and the default read-only cell editor is the ported
    /// <see cref="ROCellEditor"/>.
    /// </summary>
    /// <param name="browser">the browser controller.</param>
    public VBrowserTable(Eevolution.Form.VBrowser browser)
    {
        ArgumentNullException.ThrowIfNull(browser);

        m_browserRows = new BrowserRow();
        //	Java: setCellSelectionEnabled(false)/setRowSelectionAllowed(false) — a DataGridView is either cell or row based and
        //	every behaviour here is row based, so the ported grid stays in full-row mode (see MiniTable).
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        m_browser = browser;
    }

    /// <summary>
    /// Is Cell Editable: the selection column is always editable and another column only when its row is selected and the
    /// column is read/write (Java <c>isCellEditable</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns><see langword="true"/> when the cell is editable.</returns>
    public new bool IsCellEditable(int row, int column)
    {
        //	Get Selected
        var isSelected = false;
        var value = GetValueAt(row, 0);
        if (value is bool flag)
        {
            isSelected = flag;
        }
        else if (value is IDColumn idColumn)
        {
            isSelected = idColumn.IsSelected();
        }

        //	is the column RW?
        if (column == 0 || (isSelected && IsReadWriteColumn(column)))
        {
            return true;
        }

        //	Default
        return false;
    }

    /// <summary>
    /// Builds the query columns and the cell classes from the browse fields and returns the SQL column list (Java
    /// <c>prepareTable(List&lt;MBrowseField&gt;, boolean)</c>).
    /// </summary>
    /// <param name="fields">the browse fields.</param>
    /// <param name="multiSelection">whether multiple rows may be selected.</param>
    /// <returns>the SQL select part.</returns>
    public string PrepareTable(List<MBrowseField> fields, bool multiSelection)
    {
        ArgumentNullException.ThrowIfNull(fields);

        var sql = new System.Text.StringBuilder("");
        SetMultiSelection(multiSelection);
        m_browserFields = fields;
        var col = 0;
        //  Add columns & sql
        foreach (var field in fields)
        {
            var columnView = field.getAD_View_Column();
            var columnSql = columnView.ColumnSQL ?? string.Empty;
            //  create sql
            if (col > 0 && columnSql.Length > 0)
            {
                _ = sql.Append(", ");
            }

            if (IsYes(field.IsKey))
            {
                SetKey(col);
                field.Name = "#";
            }

            _ = sql.Append(columnSql)
                .Append(' ')
                .Append("AS")
                .Append(' ')
                .Append(columnView.ColumnName);

            m_browserRows.AddBrowserField(field, col);
            if (IsYes(field.IsDisplayed))
            {
                AddColumn(field.Get_Translation(MBrowseField.COLUMNNAME_Name, Env.GetAD_Language(Env.GetCtx()))
                    ?? string.Empty);
            }

            //	BR [ 257 ]
            col++;
        }

        //	Set Column Class
        col = 0;
        foreach (var field in fields)
        {
            if (IsYes(field.IsDisplayed))
            {
                SetColumnClass(col,
                    MBrowseField.createGridFieldVO(field, m_browser.GetWindowNo()),
                    field.AD_Reference_ID,
                    IsYes(field.IsReadOnly),
                    //	#845 Bad translation for table column
                    field.Get_Translation(MBrowseField.COLUMNNAME_Name, Env.GetAD_Language(Env.GetCtx())) ?? string.Empty);
                col++;
            }
        }

        //
        return sql.ToString();
    }

    /// <summary>
    /// Sets a column's class, read-only flag and header from its field (Java
    /// <c>setColumnClass(int, GridField, int, boolean, String)</c>).
    /// </summary>
    /// <param name="index">the column index.</param>
    /// <param name="gridField">the grid field of the column.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="readOnly">whether the column is read-only.</param>
    /// <param name="header">the optional header.</param>
    public void SetColumnClass(int index, GridField gridField, int displayType, bool readOnly, string header)
    {
        ArgumentNullException.ThrowIfNull(gridField);
        if (index < 0 || index >= Columns.Count)
        {
            return;
        }

        //	Java: the key column gets the ID renderer/editor, every other column the field renderer/editor. The ported MiniTable
        //	installs the equivalent set from the value type and the display type (see the class remarks).
        var valueType = index == p_keyColumnIndex ? typeof(IDColumn) : GetColumnValueType(displayType);
        base.SetColumnClass(index, valueType, displayType, readOnly, header);
    }

    /// <summary>The value type of a browse column, from its display type.</summary>
    /// <param name="displayType">the display type.</param>
    /// <returns>the type the ported grid must use for the column.</returns>
    private static Type GetColumnValueType(int displayType)
    {
        if (DisplayType.IsID(displayType))
        {
            return typeof(IDColumn);
        }

        return displayType switch
        {
            DisplayType.YesNo => typeof(bool),
            DisplayType.Amount or DisplayType.Number or DisplayType.Quantity or DisplayType.CostPrice => typeof(decimal),
            DisplayType.Integer => typeof(int),
            DisplayType.Date or DisplayType.DateTime or DisplayType.Time => typeof(DateTime),
            _ => typeof(string),
        };
    }

    /// <summary>
    /// Sets a cell from a grid field, keeping the browser rows in step (Java <c>setValueAt(int, int, GridField)</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <param name="gridField">the field.</param>
    public void SetValueAt(int row, int column, GridField gridField)
    {
        if (gridField is null)
        {
            throw new NotSupportedException("No GridField");
        }

        m_browserRows.SetValue(row, m_browserRows.GetTableIndex(column), gridField);

        if (gridField.IsDisplayed())
        {
            base.SetValueAt(gridField.GetValue(), row, column);
        }
    }

    /// <summary>
    /// Sets a cell value through the browser row model (Java <c>setValueAt(Object, int, int)</c>, FR [ 245 ]).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    public new void SetValueAt(object? value, int row, int column)
    {
        var gridField = m_browserRows.GetValue(row, m_browserRows.GetTableIndex(column));
        if (gridField is null)
        {
            return;
        }

        gridField.SetValue(value, true);
        //	Set standard method
        SetValueAt(row, column, gridField);
    }

    /// <summary>
    /// Sets a value in any column, displaying it when the field is displayed (Java <c>setValueAnyColumn</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="column">the model column.</param>
    /// <param name="gridField">the field.</param>
    private void SetValueAnyColumn(int row, int column, GridField gridField)
    {
        ArgumentNullException.ThrowIfNull(gridField);

        m_browserRows.SetValue(row, column, gridField);
        //	For display
        if (gridField.IsDisplayed())
        {
            base.SetValueAt(gridField.GetValue(), row, m_browserRows.GetDisplayIndex(column));
        }
    }

    /// <summary>Sets the key column (Java <c>setKey</c>).</summary>
    /// <param name="col">the column index.</param>
    private void SetKey(int col)
    {
        p_keyColumnIndex = col;
        m_browser.keyColumnIndex = col;
    }

    /// <summary>The browse fields of the layout (Java <c>getFields</c>).</summary>
    /// <returns>the fields, or <see langword="null"/> before <see cref="PrepareTable"/>.</returns>
    public List<MBrowseField>? GetFields() => m_browserFields;

    /// <summary>
    /// Loads the rows of the browse result (Java <c>loadTable(ResultSet)</c>, BR [ 257 ]), converts every value to its field
    /// value, adds the totals row when requested and sizes the columns.
    /// </summary>
    /// <param name="rs">the result-set reader.</param>
    /// <returns>the number of rows loaded.</returns>
    public new int LoadTable(DbDataReader rs)
    {
        ArgumentNullException.ThrowIfNull(rs);

        var start = Environment.TickCount64;
        //	Row
        var row = 0;
        var no = 0;
        var fields = m_browserFields ?? throw new NotSupportedException("Layout not defined");
        //	Delete Row
        SetRowCount(row);
        try
        {
            s_log.Fine("Start load - " + (Environment.TickCount64 - start) + "ms");
            while (rs.Read())
            {
                no++;
                SetRowCount(row + 1);
                for (var column = 0; column < rs.FieldCount; column++)
                {
                    //	The layout entry of the current ordinal. The ported createGridFieldVO needs the MBrowseField (Java passed
                    //	the generated X_AD_Browse_Field), so a result column without a layout entry is skipped (documented gap).
                    if (column >= fields.Count)
                    {
                        continue;
                    }

                    var field = fields[column];
                    object? value = null;
                    var referenceId = field.AD_Reference_ID;
                    var columnSql = field.getAD_View_Column().ColumnSQL ?? string.Empty;
                    if (IsYes(field.IsKey)
                        && DisplayType.IsID(referenceId)
                        && !string.Equals(columnSql, "'Row' AS \"Row\"", StringComparison.Ordinal))
                    {
                        value = new IDColumn(JdbcRead.GetInt(rs, column));
                    }
                    else if (IsYes(field.IsKey)
                             && ((DisplayType.IsNumeric(referenceId)
                                  && string.Equals(columnSql, "'Row' AS \"Row\"", StringComparison.Ordinal))
                                 || (!DisplayType.IsID(referenceId) && DisplayType.Integer != referenceId)))
                    {
                        value = new IDColumn(no);
                    }
                    else if (DisplayType.IsID(referenceId) || referenceId == DisplayType.Integer)
                    {
                        var id = JdbcRead.GetInt(rs, column);
                        value = id != 0 ? id : null;
                    }
                    else if (DisplayType.IsNumeric(referenceId))
                    {
                        value = JdbcRead.GetDecimal(rs, column);
                    }
                    else if (DisplayType.IsDate(referenceId))
                    {
                        value = JdbcRead.GetTimestamp(rs, column);
                    }
                    else if (referenceId == DisplayType.YesNo)
                    {
                        var text = JdbcRead.GetString(rs, column);
                        if (text is not null)
                        {
                            value = string.Equals(text, "Y", StringComparison.Ordinal);
                        }
                    }
                    else
                    {
                        value = rs.IsDBNull(column) ? null : rs.GetValue(column);
                    }

                    var gridField = MBrowseField.createGridFieldVO(field, m_browser.GetWindowNo());
                    gridField.SetValue(value, true);
                    //	Set Value
                    SetValueAnyColumn(row, column, gridField);
                }

                //	Increment Row
                row++;
            }

            s_log.Fine("End load - " + (Environment.TickCount64 - start) + "ms");
        }
        catch (Exception e) when (e is DbException or InvalidOperationException)
        {
            s_log.Log(LogLevel.Severe, "", e);
        }

        s_log.Fine("#" + no + " - " + (Environment.TickCount64 - start) + "ms");
        if (IsShowTotals())
        {
            AddTotals();
        }

        //
        AutoSize();
        //
        return no;
    }

    /// <summary>
    /// Processes the callout of a changed field through the browser rows (Java <c>processCallOut</c>, BR [ 268 ]).
    /// </summary>
    /// <param name="field">the field.</param>
    /// <param name="value">the new value.</param>
    /// <param name="oldValue">the old value.</param>
    /// <param name="currentRow">the current row.</param>
    /// <param name="currentColumn">the current column.</param>
    /// <returns>the error message, or <c>""</c>.</returns>
    public string ProcessCallOut(GridField field, object? value, object? oldValue, int currentRow, int currentColumn)
        => m_browserRows.ProcessCallOut(m_ctx, m_browser.GetWindowNo(), field, value, oldValue, currentRow,
            currentColumn) ?? string.Empty;

    /// <summary>
    /// The grid field of a cell (Java <c>getGridFieldAt</c>).
    /// </summary>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetGridFieldAt(int row, int column)
        => m_browserRows.GetValue(row, m_browserRows.GetTableIndex(column));

    /// <summary>
    /// The selected column (Java's inherited <c>JTable.getSelectedColumn</c>).
    /// </summary>
    /// <returns>the column, or <c>-1</c> when nothing is selected.</returns>
    public int GetSelectedColumn() => CurrentCell?.ColumnIndex ?? -1;

    /// <summary>The browse rows (Java <c>getData</c>).</summary>
    /// <returns>the browser row model.</returns>
    public BrowserRow GetData() => m_browserRows;

    /// <summary>Whether the totals row is shown (Java <c>isShowTotals</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsShowTotals() => GetShowTotals();

    /// <summary>
    /// Adds the totals row (Java <c>addTotals</c>): numeric fields are summed, the first text field gets the <c>Σ</c> marker.
    /// </summary>
    public void AddTotals()
    {
        if (GetRowCount() == 0 || m_browserRows.GetNoViewColumns() == 0)
        {
            return;
        }

        var viewColumns = m_browserRows.GetNoViewColumns();
        var total = new object?[viewColumns];

        for (var row = 0; row < GetRowCount(); row++)
        {
            for (var col = 0; col < viewColumns; col++)
            {
                //	The layout entry of the column; the ported createGridFieldVO needs the MBrowseField, so a column without a
                //	layout entry is skipped (documented gap, see the class remarks).
                if (m_browserFields is null || col >= m_browserFields.Count)
                {
                    continue;
                }

                var data = GetValueAt(row, col);
                if (!DisplayType.IsNumeric(m_browserFields[col].AD_Reference_ID))
                {
                    continue;
                }

                var subtotal = total[col] switch
                {
                    decimal amount => amount,
                    int number => number,
                    _ => 0m,
                };

                var amt = data switch
                {
                    decimal amount => amount,
                    int number => number,
                    _ => 0m,
                };

                total[col] = subtotal + amt;
            }
        }

        //	adding total row
        var totalRow = GetRowCount() + 1;
        var markerSet = false;
        SetRowCount(totalRow);
        for (var col = 0; col < viewColumns; col++)
        {
            if (m_browserFields is null || col >= m_browserFields.Count)
            {
                continue;
            }

            var field = m_browserFields[col];
            var gridField = MBrowseField.createGridFieldVO(field, m_browser.GetWindowNo());
            if (DisplayType.IsNumeric(field.AD_Reference_ID))
            {
                gridField.SetValue(total[col], true);
                SetValueAt(totalRow - 1, col, gridField);
            }
            else if (DisplayType.IsText(field.AD_Reference_ID) && !markerSet)
            {
                gridField.SetValue(" Σ ", true);
                SetValueAt(totalRow - 1, col, gridField);
                markerSet = true;
            }
            else
            {
                gridField.SetValue(null, true);
                SetValueAt(totalRow - 1, col, gridField);
            }
        }
    }

    /// <summary>
    /// The record ids of the selected rows (Java <c>getSelectedKeys</c>).
    /// </summary>
    /// <returns>the selected record ids.</returns>
    public new List<int>? GetSelectedKeys()
    {
        if (m_browserRows.GetColumnCount() == 0)
        {
            throw new NotSupportedException("Layout not defined");
        }

        if (p_keyColumnIndex < 0)
        {
            throw new NotSupportedException("Key Column is not defined");
        }

        //
        var list = new List<int>();
        for (var row = 0; row < GetRowCount(); row++)
        {
            if (GetValueAt(row, p_keyColumnIndex) is IDColumn record && record.IsSelected()
                && record.GetRecord_ID() is int recordId)
            {
                list.Add(recordId);
            }
        }

        return list;
    }

    /// <summary>
    /// Whether a column is in the read/write list (Java's <c>m_readWriteColumn.contains</c>); the list itself is the ported
    /// <see cref="MiniTable"/>'s state, so the test asks the grid's column flag instead.
    /// </summary>
    /// <param name="column">the column index.</param>
    /// <returns>the flag.</returns>
    private bool IsReadWriteColumn(int column)
    {
        if (column < 0 || column >= Columns.Count)
        {
            return false;
        }

        return !Columns[column].ReadOnly;
    }

    /// <summary>Whether a Java <c>"Y"</c>/<c>"N"</c> column value is the boolean <see langword="true"/>.</summary>
    /// <param name="value">the column value.</param>
    /// <returns>the flag.</returns>
    /// <summary>Sort Table (Java <c>VBrowserTable.sort(int)</c>): sorts only when every browse field is read-only.</summary>
    /// <param name="modelColumnIndex">the model column sort index.</param>
    protected override void Sort(int modelColumnIndex)
    {
        var isCanSort = true;
        foreach (var browseField in m_browserFields ?? [])
        {
            //	Java: browseField.isReadOnly() — the generated AD_Browse_Field getter (MBrowseField extends X_AD_Browse_Field).
            if (browseField.IsReadOnly != "Y")
            {
                isCanSort = false;
                break;
            }
        }

        if (isCanSort)
        {
            base.Sort(modelColumnIndex);
        }
    }

    private static bool IsYes(string? value) => string.Equals(value, "Y", StringComparison.Ordinal);

    /// <summary>The string representation (kept for the logging parity of Java's inherited <c>JTable.toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString() => "VBrowserTable[" + GetRowCount() + " rows, " + GetColumnCount() + " columns]";
}
