using System.Data.Common;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.WListbox</c> (1456 J, partial): the grid/listbox model wrapper (key column,
/// a ListModelTable data model, cell get/set, column helpers), the <see cref="WListItemRenderer"/> wiring (setData, renderAll,
/// list-head creation, table-value change listener). The browser DOM is not built.</summary>
public class WListbox : Listbox, IMiniTable, TableValueChangeListener
{
    /// <summary>Logger (Java <c>CLogger.getCLogger(MiniTable.class)</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(IMiniTable));

    /// <summary>INFO_DEFAULTSELECTED.</summary>
    public const string SYSCONFIG_INFO_DEFAULTSELECTED = "INFO_DEFAULTSELECTED";

    /// <summary>INFO_DOUBLECLICKTOGGLESSELECTION.</summary>
    public const string SYSCONFIG_INFO_DOUBLECLICKTOGGLESSELECTION = "INFO_DOUBLECLICKTOGGLESSELECTION";

    /// <summary>The key column index (Java m_keyColumnIndex).</summary>
    protected int m_keyColumnIndex = -1;

    /// <summary>Auto resize (Java isAutoResize/setAutoResize; Java default true).</summary>
    public bool autoResize { get; private set; } = true;

    /// <summary>Java ColumnInfo[] m_layout.</summary>
    protected ColumnInfo[]? m_layout;

    /// <summary>Java int m_colorColumnIndex = -1.</summary>
    protected int m_colorColumnIndex = -1;

    /// <summary>Java Object m_colorDataCompare.</summary>
    protected object? m_colorDataCompare;

    /// <summary>Java boolean p_isDefaultSelected (MSysConfig INFO_DEFAULTSELECTED).</summary>
    protected bool p_isDefaultSelected
        => Compiere.Model.MSysConfig.GetBooleanValue(SYSCONFIG_INFO_DEFAULTSELECTED, true);

    /// <summary>The data model (Java getModel).</summary>
    public object? Model { get; private set; }

    /// <summary>The item renderer (Java <c>getItemRenderer()</c>).</summary>
    private WListItemRenderer itemRenderer = new();

    /// <summary>Java <c>getItemRenderer()</c>: the list-column renderer (headers, column classes).</summary>
    public new WListItemRenderer getItemRenderer() => itemRenderer;

    /// <summary>Java <c>WListbox()</c>.</summary>
    public WListbox()
    {
        //	Java: new WListItemRenderer() + rowRenderer.addTableValueChangeListener(this) + setModel(new ListModelTable())
        itemRenderer.addTableValueChangeListener(this);
        Model = new ListModelTable<object?>();
    }

    /// <summary>Java <c>setAutoResize</c>.</summary>
    public void setAutoResize(bool autoResize) => this.autoResize = autoResize;

    /// <summary>Java <c>isAutoResize</c>.</summary>
    public bool isAutoResize() => autoResize;

    /// <summary>Java <c>setData(ListModelTable, List&lt;String&gt;)</c>.</summary>
    public void setData(object model, IEnumerable<string> columnNames)
    {
        WListItemRenderer? rowRenderer = null;
        var names = columnNames?.ToList() ?? [];
        if (names.Count > 0)
        {
            //	instantiate our custom row renderer and listen to its component changes
            rowRenderer = new WListItemRenderer(names);
            rowRenderer.addTableValueChangeListener(this);
        }

        //	assign the model and renderer
        Model = model;
        if (rowRenderer != null)
        {
            if (Model is ListModelTable<object?> tableModel)
            {
                tableModel.setNoColumns(names.Count);
            }

            itemRenderer = rowRenderer;

            //	recreate listhead if needed
            var head = getListHead();
            if (head != null)
            {
                head.Children.Clear();
                rowRenderer.renderListHead(head);
            }
        }

        autoSize();
        if (getShowTotals() && getLayout() is ColumnInfo[] layout)
        {
            addTotals(layout);
        }

        repaint();
    }

    /// <summary>Java <c>setModel(ListModel)</c>.</summary>
    public new void setModel(object? model) => Model = model;

    /// <summary>Java <c>getModel()</c>.</summary>
    public new object? getModel() => Model;

    /// <summary>Java <c>addColumn(String)</c>.</summary>
    public void addColumn(string header)
    {
        itemRenderer.addColumn(header);
    }

    /// <summary>Java <c>renderAll()</c>: renders the model rows into the ZK list items (one <see cref="ListItem"/> per
    /// row with one <see cref="ListCell"/> per column, values from the model; the selection mirrors the IDColumn flag).
    /// The browser DOM is not built.</summary>
    public void renderAll()
    {
        Items.Clear();
        var columns = getColumnCount();
        for (var row = 0; row < getRowCount(); row++)
        {
            var item = itemRenderer.newListitem(this);
            item.setIndex(row);
            item.setSelected(getValueAt(row, 0) is IDColumn id && id.IsSelected());
            var rowData = new List<object?>(columns);
            for (var col = 0; col < columns; col++)
            {
                rowData.Add(getValueAt(row, col));
            }

            itemRenderer.render(item, rowData);
            Items.Add(item);
        }
    }

    /// <summary>Check-mark selection mode (Java ZK <c>isCheckmark()</c>).</summary>
    private bool checkmark;

    /// <summary>Java ZK <c>isCheckmark()</c>.</summary>
    public bool isCheckmark() => checkmark;

    /// <summary>Java ZK <c>setCheckmark(boolean)</c>.</summary>
    public void setCheckmark(bool checkmark) => this.checkmark = checkmark;

    /// <summary>Java <c>clear()</c>.</summary>
    public void clear() => Items.Clear();

    /// <summary>Java <c>getSelectedRow()</c>.</summary>
    public int getSelectedRow() => selectedIndex;

    /// <summary>Read-write columns (Java m_readWriteColumn).</summary>
    protected readonly List<int> m_readWriteColumn = [];

    /// <summary>Java <c>isCellEditable(int row, int column)</c>.</summary>
    public bool isCellEditable(int row, int column)
    {
        //	if the first column holds a boolean and it is false, it is not editable
        if (column != 0 && getValueAt(row, 0) is bool first && !first)
        {
            return false;
        }

        return m_readWriteColumn.Contains(column);
    }

    /// <summary>Java <c>getValueAt(int row, int column)</c>: model.getDataAt(row, convertColumnIndexToModel(column)).</summary>
    public object? getValueAt(int row, int column)
        => (Model as ListModelTable<object?>)?.getDataAt(row, convertColumnIndexToModel(column));

    /// <summary>Java <c>setValueAt(Object value, int row, int column)</c>: model.setDataAt(value, row, convertColumnIndexToModel(column));
    /// an <see cref="IDColumn"/> also mirrors its check mark onto the rendered list item and the selected row index.</summary>
    public void setValueAt(object? value, int row, int column)
    {
        (Model as ListModelTable<object?>)?.setDataAt(value, row, convertColumnIndexToModel(column));
        if (value is IDColumn idColumn && row >= 0 && row < Items.Count)
        {
            Items[row].setSelected(idColumn.IsSelected());
            if (idColumn.IsSelected())
            {
                if (selectedIndex < 0)
                {
                    selectedIndex = row;
                }
            }
            else if (selectedIndex == row)
            {
                selectedIndex = -1;
                for (var i = 0; i < Items.Count; i++)
                {
                    if (Items[i].isSelected())
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }
        }
    }

    /// <summary>Java <c>convertColumnIndexToModel(int viewColumnIndex)</c>.</summary>
    public int convertColumnIndexToModel(int viewColumnIndex) => viewColumnIndex;

    /// <summary>Java <c>setColumnReadOnly(int index, boolean readOnly)</c>: maintain m_readWriteColumn.</summary>
    public void setColumnReadOnly(int index, bool readOnly)
    {
        if (m_readWriteColumn.Contains(index))
        {
            if (readOnly)
            {
                m_readWriteColumn.Remove(index);
            }
        }
        else if (!readOnly)
        {
            m_readWriteColumn.Add(index);
        }
    }

    /// <summary>Java <c>getRowCount()</c>: the model's row count.</summary>
    public int getRowCount() => (Model as ListModelTable<object?>)?.getRowCount() ?? 0;

    /// <summary>Java <c>setRowCount(int rowCount)</c>: resize the model.</summary>
    public void setRowCount(int rowCount)
    {
        if (Model is ListModelTable<object?> model)
        {
            model.setNoRows(rowCount);
        }
    }

    /// <summary>Java <c>getSelectedRowKey()</c>: the Integer value of the selected row's key column, else null.</summary>
    public int? getSelectedRowKey()
    {
        var row = getSelectedRow();
        if (row != -1 && m_keyColumnIndex != -1)
        {
            var data = getValueAt(row, m_keyColumnIndex);
            if (data is int key)
            {
                return key;
            }
        }

        return null;
    }

    /// <summary>Multiple selection (Java setMultiple/isMultiple).</summary>
    private bool m_multiSelection;

    /// <summary>Show totals (Java showTotals).</summary>
    private bool showTotals;

    /// <summary>Java <c>setMultiSelection(boolean)</c>.</summary>
    public void setMultiSelection(bool multiSelection) => m_multiSelection = multiSelection;

    /// <summary>Java <c>isMultiSelection()</c>.</summary>
    public bool isMultiSelection() => m_multiSelection;

    /// <summary>Java <c>setShowTotals(boolean)</c>.</summary>
    public void setShowTotals(bool show) => showTotals = show;

    /// <summary>Java <c>getShowTotals()</c>.</summary>
    public bool getShowTotals() => showTotals;

    /// <summary>Java <c>getColumnCount()</c>: model.getNoColumns(), 0 when no model.</summary>
    public int getColumnCount() => (Model as ListModelTable<object?>)?.getNoColumns() ?? 0;

    /// <summary>Java <c>getKeyColumnIndex()</c>.</summary>
    public int getKeyColumnIndex() => m_keyColumnIndex;

    /// <summary>Java <c>setKeyColumnIndex(int)</c>.</summary>
    public void setKeyColumnIndex(int keyColumnIndex) => m_keyColumnIndex = keyColumnIndex;

    /// <summary>Java <c>convertColumnIndexToView(int modelColumnIndex)</c>.</summary>
    public int convertColumnIndexToView(int modelColumnIndex) => modelColumnIndex;

    /// <summary>Java <c>convertRowIndexToModel(int row)</c>.</summary>
    public int convertRowIndexToModel(int row) => row;

    /// <summary>Java <c>getLeadRowKey()</c>: selected row key, 0 when none.</summary>
    public int getLeadRowKey() => getSelectedRowKey() ?? 0;

    /// <summary>Java ZK <c>getSelectedCount()</c>: the checked key rows, otherwise the rendered selected item, otherwise
    /// the selected row when one is highlighted.</summary>
    public new int getSelectedCount()
    {
        var keys = getSelectedKeys();
        if (keys.Count > 0)
        {
            return keys.Count;
        }

        if (Items.Count > 0)
        {
            return Items.Count(item => item.isSelected());
        }

        return selectedIndex >= 0 ? 1 : 0;
    }

    /// <summary>Java <c>isRowChecked(int row)</c>: the key-column IDColumn check mark or Boolean value.</summary>
    public bool isRowChecked(int row)
    {
        var keyColumn = getKeyColumnIndex();
        if (keyColumn < 0)
        {
            return false;
        }

        var data = getValueAt(row, convertColumnIndexToView(keyColumn));
        if (data is IDColumn idColumn)
        {
            return idColumn.IsSelected();
        }

        return data is bool value && value;
    }

    /// <summary>Java <c>setRowChecked(int row, boolean setValue)</c>: set the key-column IDColumn check mark or Boolean.</summary>
    public void setRowChecked(int row, bool setValue)
    {
        object? data = getValueAt(row, convertColumnIndexToView(getKeyColumnIndex()));
        if (data is IDColumn idColumn)
        {
            idColumn.SetSelected(setValue);
        }
        else if (data is bool)
        {
            data = setValue;
        }
        else
        {
            return;
        }

        setValueAt(data, row, convertColumnIndexToView(getKeyColumnIndex()));
    }

    /// <summary>Java <c>setColorColumn(int modelIndex)</c>.</summary>
    public void setColorColumn(int modelIndex) => m_colorColumnIndex = modelIndex;

    /// <summary>Java <c>setColorCompare(Object dataCompare)</c>.</summary>
    public void setColorCompare(object? dataCompare) => m_colorDataCompare = dataCompare;

    /// <summary>Java <c>getColorCode(int row)</c>: -1 when the compare value is greater, 1 when less, 0 otherwise
    /// (only a number column; Timestamp and BigDecimal comparison as in Java).</summary>
    public int getColorCode(int row)
    {
        const int valPositive = 1;
        const int valNegative = -1;
        const int valOtherwise = 0;
        if (m_colorColumnIndex == -1)
        {
            return valOtherwise;
        }

        var data = (Model as ListModelTable<object?>)?.getDataAt(row, m_colorColumnIndex);
        if (data is null)
        {
            return valOtherwise;
        }

        try
        {
            int cmp;
            if (data is DateTime)
            {
                if (m_colorDataCompare is not DateTime)
                {
                    m_colorDataCompare = DateTime.Now;
                }

                cmp = ((DateTime)m_colorDataCompare).CompareTo((DateTime)data);
            }
            else
            {
                if (m_colorDataCompare is not decimal)
                {
                    m_colorDataCompare = 0m;
                }

                var dataValue = data is decimal d ? d : Convert.ToDecimal(data.ToString());
                cmp = ((decimal)m_colorDataCompare).CompareTo(dataValue);
            }

            if (cmp > 0)
            {
                return valNegative;
            }

            if (cmp < 0)
            {
                return valPositive;
            }

            return valOtherwise;
        }
        catch (Exception)
        {
            return valOtherwise;
        }
    }

    /// <summary>Java <c>getLayout()</c>.</summary>
    public ColumnInfo[]? getLayout() => m_layout;

    /// <summary>Java <c>getLayoutInfo()</c>.</summary>
    public ColumnInfo[]? getLayoutInfo() => getLayout();

    /// <summary>Java <c>setColumnClass(int index, Class classType, boolean readOnly, String header)</c>.</summary>
    public void setColumnClass(int index, Type? classType, bool readOnly, string? header)
    {
        setColumnReadOnly(index, readOnly);
        itemRenderer.setColumnHeader(index, header);
        itemRenderer.setColumnClass(index, classType);
        if (classType is null)
        {
            return;
        }

        //	Java: if (index < m_modelHeaderClass.size()) set(index, classType); else add(classType)
        if (index < m_modelHeaderClass.Count)
        {
            m_modelHeaderClass[index] = classType;
        }
        else
        {
            m_modelHeaderClass.Add(classType);
        }
    }

    /// <summary>Java <c>setColumnClass(int index, Class classType, boolean readOnly)</c>.</summary>
    public void setColumnClass(int index, Type? classType, bool readOnly)
    {
        setColumnReadOnly(index, readOnly);
        itemRenderer.setColumnClass(index, classType);
        if (classType is not null)
        {
            m_modelHeaderClass.Add(classType);
        }
    }

    /// <summary>Java m_modelHeaderClass.</summary>
    protected readonly List<Type> m_modelHeaderClass = [];

    /// <summary>Java <c>clearTable()</c>: clears the model and the renderer selection.</summary>
    public void clearTable()
    {
        if (Model is ListModelTable<object?> model)
        {
            model.setNoRows(0);
        }

        Items.Clear();
    }

    /// <summary>Java <c>getRowKey(int row)</c>: the record id of the IDColumn in the key column (0 when not an IDColumn).</summary>
    public int getRowKey(int row)
    {
        if (getKeyColumnIndex() < 0)
        {
            throw new InvalidOperationException("Key Column is not defined");
        }

        var rows = getRowCount();
        if (getShowTotals())
        {
            rows -= 1;
        }

        if (row >= 0 && row < rows)
        {
            var data = getValueAt(row, convertColumnIndexToView(getKeyColumnIndex()));
            if (data is Compiere.Util.IDColumn id && id.GetRecord_ID() is int recordId)
            {
                return recordId;
            }
        }

        return 0;
    }

    /// <summary>Java <c>getSelectedKeys()</c>: the record ids of the selected IDColumn rows in the key column.</summary>
    public List<int> getSelectedKeys()
    {
        if (Model is null)
        {
            throw new InvalidOperationException("Layout not defined");
        }

        if (getKeyColumnIndex() < 0)
        {
            throw new InvalidOperationException("Key Column is not defined");
        }

        var list = new List<int>();
        for (var row = 0; row < getRowCount(); row++)
        {
            var data = getValueAt(row, getKeyColumnIndex());
            if (data is Compiere.Util.IDColumn record && record.IsSelected() && record.GetRecord_ID() is int id)
            {
                list.Add(id);
            }
        }

        return list;
    }

    /// <summary>Java <c>isDefaultSelected()</c>: MSysConfig INFO_DEFAULTSELECTED.</summary>
    public bool isDefaultSelected() => p_isDefaultSelected;

    /// <summary>Java <c>autoSize()</c>: when autoResize is off returns immediately (the ZK column measuring is not ported).</summary>
    public void autoSize()
    {
        if (!autoResize)
        {
            return;
        }
    }

    /// <summary>Java <c>repaint()</c>: creates the list head (once) and re-sets the model so the list re-renders.</summary>
    public void repaint()
    {
        //	create the head
        initialiseHeader();

        //	this causes re-rendering of the Listbox
        setModel(getModel());
    }

    /// <summary>Java private <c>initialiseHeader()</c>: creates the list head and renders the renderer's headers once.</summary>
    private void initialiseHeader()
    {
        var head = getListHead();
        if (head != null)
        {
            return;
        }

        head = new ListHead();
        itemRenderer.renderListHead(head);
        appendChild(head);
    }

    /// <summary>Java <c>recreateListHead()</c>: clears and re-renders the list head.</summary>
    public void recreateListHead()
    {
        var head = getListHead();
        if (head != null)
        {
            head.Children.Clear();
            itemRenderer.renderListHead(head);
        }
    }

    /// <summary>Java <c>addTotals(ColumnInfo[] layout)</c>: sums the BigDecimal/Double columns and appends a total row
    /// (the label cell gets the sum marker).</summary>
    public void addTotals(ColumnInfo[] layout)
    {
        if (getRowCount() == 0 || layout.Length == 0)
        {
            return;
        }

        var total = new object?[layout.Length];
        var model = Model as ListModelTable<object?>;
        if (model is null)
        {
            return;
        }

        for (var row = 0; row < getRowCount(); row++)
        {
            for (var col = 0; col < layout.Length; col++)
            {
                var data = model.getValueAt(row, col);
                var c = layout[col].GetColClass();
                if (c == typeof(decimal))
                {
                    var subtotal = total[col] is decimal s ? s : 0m;
                    var amt = data is decimal a ? a : 0m;
                    total[col] = subtotal + amt;
                }
                else if (c == typeof(double))
                {
                    var subtotal = total[col] is double s ? s : 0d;
                    var amt = data is double a ? a : 0d;
                    total[col] = subtotal + amt;
                }
            }
        }

        var newRow = getRowCount() + 1;
        var markerSet = false;
        setRowCount(newRow);
        for (var col = 0; col < layout.Length; col++)
        {
            var modelCol = convertColumnIndexToModel(col);
            var c = layout[modelCol].GetColClass();
            if (c == typeof(decimal) || c == typeof(double))
            {
                setValueAt(total[col], newRow - 1, col);
            }
            else if (c == typeof(string) && !markerSet)
            {
                setValueAt(" Σ  ", newRow - 1, col);
                markerSet = true;
            }
        }
    }

    /// <summary>Java <c>prepareTable(ColumnInfo[], String, String, boolean, String)</c>: prepares the layout (adding the
    /// role access SQL) and returns the SQL used to load the table.</summary>
    public string prepareTable(ColumnInfo[] layout, string? from, string? where, bool multiSelection, string? tableName)
        => prepareTable(layout, from, where, multiSelection, tableName, true);

    /// <summary>Java <c>prepareTable(ColumnInfo[], String, String, boolean, String, boolean)</c>: sets the layout, the
    /// colour/key columns and the column classes, then builds the SELECT and (when <paramref name="addAccessSQL"/> is
    /// true) adds the role access SQL. <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>.</summary>
    public string prepareTable(ColumnInfo[] layout, string? from, string? where, bool multiSelection, string? tableName, bool addAccessSQL)
    {
        ArgumentNullException.ThrowIfNull(layout);
        var sql = new System.Text.StringBuilder("SELECT ");
        setLayout(layout);

        clearColumns();
        setColorColumn(-1); // No color column assigned.

        setMultiSelection(multiSelection);

        //  add columns & sql
        for (var columnIndex = 0; columnIndex < layout.Length; columnIndex++)
        {
            //  create sql
            if (columnIndex > 0)
            {
                _ = sql.Append(", ");
            }
            _ = sql.Append(layout[columnIndex].GetColSQL());

            //  adding ID column
            if (layout[columnIndex].IsKeyPairCol())
            {
                _ = sql.Append(',').Append(layout[columnIndex].GetKeyPairColSQL());
            }

            //  add to model
            addColumn(layout[columnIndex]);

            // set the colour column
            if (layout[columnIndex].IsColorColumn())
            {
                setColorColumn(columnIndex);
            }
            if (layout[columnIndex].GetColClass() == typeof(IDColumn))
            {
                setKeyColumnIndex(columnIndex);
            }
        }

        //  set editors (two steps)
        for (var columnIndex = 0; columnIndex < layout.Length; columnIndex++)
        {
            setColumnClass(columnIndex,
                layout[columnIndex].GetColClass(),
                layout[columnIndex].IsReadOnly(),
                layout[columnIndex].GetColHeader());
        }

        _ = sql.Append(" FROM ").Append(from);
        _ = sql.Append(" WHERE ").Append(where);

        if ((from?.Length ?? 0) == 0)
        {
            return sql.ToString();
        }
        //
        if (addAccessSQL)
        {
            var finalSQL = MRole.GetDefault().AddAccessSQL(sql.ToString(),
                tableName ?? string.Empty,
                MRole.SQL_FULLYQUALIFIED,
                MRole.SQL_RO);

            Log.Finest(finalSQL);

            return finalSQL;
        }

        return sql.ToString();
    }

    /// <summary>Java private <c>setLayout(ColumnInfo[])</c>: stores the layout and sizes the model's columns.</summary>
    private void setLayout(ColumnInfo[] layout)
    {
        m_layout = layout;
        if (Model is ListModelTable<object?> model)
        {
            model.setNoColumns(layout.Length);
        }
    }

    /// <summary>Java private <c>clearColumns()</c>: clears the renderer's columns and the model's column count.</summary>
    private void clearColumns()
    {
        itemRenderer.clearColumns();
        if (Model is ListModelTable<object?> model)
        {
            model.setNoColumns(0);
        }
    }

    /// <summary>Java <c>addColumn(ColumnInfo)</c>: adds the column to the renderer and increments the model's column count.</summary>
    public void addColumn(ColumnInfo info)
    {
        itemRenderer.addColumn(info);
        if (Model is ListModelTable<object?> model)
        {
            model.addColumn();
        }
    }

    /// <summary>Java private <c>isColumnClassMismatch(int, Class)</c>: true when the layout class differs from the class
    /// registered for the column in <see cref="m_modelHeaderClass"/>.</summary>
    private bool isColumnClassMismatch(int col, Type? columnClass) => !Equals(columnClass, m_modelHeaderClass[col]);

    /// <summary>Java <c>loadTable(ResultSet rs)</c>: loads the rows using the layout from
    /// <see cref="prepareTable(ColumnInfo[], string?, string?, bool, string?)"/>; the reader is not closed.
    /// <c>ResultSet</c> → <see cref="DbDataReader"/> (JDBC 1-based columns → 0-based ordinals) and Java's
    /// <c>getItemCount()</c> row index (ZK item rendering) → the model row count (<see cref="getRowCount"/>).</summary>
    public void loadTable(DbDataReader rs)
    {
        ArgumentNullException.ThrowIfNull(rs);
        var layout = getLayout() ?? throw new NotSupportedException("Layout not defined");

        clearTable();

        var no = 0;
        try
        {
            while (rs.Read())
            {
                var row = getRowCount();
                setRowCount(row + 1);
                var rsColOffset = 1;
                no++;
                for (var col = 0; col < layout.Length; col++)
                {
                    // reset the data value
                    object? data = null;
                    var columnClass = layout[col].GetColClass();
                    var rsColIndex = col + rsColOffset;
                    var ordinal = rsColIndex - 1; //  result set columns start with 1 in Java

                    if (isColumnClassMismatch(col, columnClass))
                    {
                        throw new org.adempiere.webui.exception.ApplicationException(
                            "Cannot enter a " + (columnClass?.Name ?? "null") + " in column " + col + ". "
                            + "An object of type " + m_modelHeaderClass[col].Name + " was expected.");
                    }

                    if (columnClass == typeof(IDColumn)
                        && !string.Equals(layout[col].GetColSQL(), "'Row' AS \"Row\"", StringComparison.Ordinal))
                    {
                        data = new IDColumn(JdbcRead.GetInt(rs, ordinal));
                    }
                    else if (columnClass == typeof(IDColumn))
                    {
                        data = new IDColumn(no);
                    }
                    else if (columnClass == typeof(bool))
                    {
                        var text = JdbcRead.GetString(rs, ordinal);
                        data = text is not null && string.Equals(text, "Y", StringComparison.Ordinal);
                    }
                    else if (columnClass == typeof(DateTime))
                    {
                        data = JdbcRead.GetTimestamp(rs, ordinal);
                    }
                    else if (columnClass == typeof(decimal))
                    {
                        data = JdbcRead.GetDecimal(rs, ordinal);
                    }
                    else if (columnClass == typeof(double))
                    {
                        data = rs.IsDBNull(ordinal) ? 0d : rs.GetDouble(ordinal);
                    }
                    else if (columnClass == typeof(int))
                    {
                        data = JdbcRead.GetInt(rs, ordinal);
                    }
                    else if (columnClass == typeof(KeyNamePair))
                    {
                        // TODO factor out this generation
                        var display = JdbcRead.GetString(rs, ordinal);
                        var key = JdbcRead.GetInt(rs, ordinal + 1);
                        data = new KeyNamePair(key, display);
                        rsColOffset++;
                    }
                    else
                    {
                        // TODO factor out this cleanup
                        var s = JdbcRead.GetString(rs, ordinal);
                        if (s is not null)
                        {
                            data = s.Trim(); // problems with NCHAR
                        }
                    }
                    //  store in underlying model
                    (Model as ListModelTable<object?>)?.setDataAt(data, row, col);
                }
            }
        }
        catch (DbException exception)
        {
            Log.Log(Compiere.Util.LogLevel.Severe, "", exception);
        }

        autoSize();
        if (getShowTotals())
        {
            addTotals(layout);
        }

        // repaint the table
        repaint();

        Log.Config("Row(rs)=" + getRowCount());
    }

    /// <summary>Java <c>loadTable(PO[] pos)</c>: loads one row per persistent object, reading the layout's column SQL as
    /// the value column name (IDColumn → new IDColumn; BigDecimal → double).</summary>
    public void loadTable(PO[] pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        var layout = m_layout ?? throw new NotSupportedException("Layout not defined");

        //  Clear Table
        clearTable();

        for (var poIndex = 0; poIndex < pos.Length; poIndex++)
        {
            var myPO = pos[poIndex];
            var row = getRowCount();
            setRowCount(row + 1);

            for (var col = 0; col < layout.Length; col++)
            {
                var columnName = layout[col].GetColSQL();
                var data = myPO.Get_Value(columnName);
                if (data is not null)
                {
                    var columnClass = layout[col].GetColClass();

                    if (isColumnClassMismatch(col, columnClass))
                    {
                        throw new org.adempiere.webui.exception.ApplicationException(
                            "Cannot enter a " + (columnClass?.Name ?? "null") + " in column " + col + ". "
                            + "An object of type " + m_modelHeaderClass[col].Name + " was expected.");
                    }

                    if (columnClass == typeof(IDColumn))
                    {
                        data = new IDColumn(Convert.ToInt32(data, System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else if (columnClass == typeof(double))
                    {
                        data = Convert.ToDouble(data, System.Globalization.CultureInfo.InvariantCulture);
                    }
                }
                //  store
                (Model as ListModelTable<object?>)?.setDataAt(data, row, col);
            }
        }

        autoSize();
        if (getShowTotals())
        {
            addTotals(layout);
        }

        // repaint the table
        repaint();

        Log.Config("Row(array)=" + getRowCount());
    }

    /// <summary>Java <c>tableValueChange(TableValueChangeEvent event)</c>: a Boolean value on an IDColumn toggles its
    /// selected flag (and writes the IDColumn back); any other value is stored directly in the model.</summary>
    public void tableValueChange(TableValueChangeEvent eventArg)
    {
        var col = eventArg.getColumn(); // column of table field which caused the event
        var row = eventArg.getRow(); // row of table field which caused the event

        // if the event was caused by an ID Column and the value is a boolean
        // then set the IDColumn's select field
        if (col >= 0 && row >= 0)
        {
            if (getValueAt(row, col) is IDColumn idColumn && eventArg.getNewValue() is bool newBoolean)
            {
                idColumn.SetSelected(newBoolean);
                setValueAt(idColumn, row, col);
            }
            // otherwise just set the value in the model to the new value
            else
            {
                setValueAt(eventArg.getNewValue(), row, col);
            }
        }
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent event)</c>: repaints on a whole-table change; for a row/range
    /// change in an editable table refreshes the model component and keeps the selection. The ZK ListItem re-render is
    /// substituted by the model's <c>updateComponent</c> and the selection is tracked by the listbox selected index.</summary>
    public void tableChanged(WTableModelEvent eventArg)
    {
        if (eventArg.getType() == WTableModelEvent.CONTENTS_CHANGED
            && eventArg.getColumn() == WTableModelEvent.ALL_COLUMNS
            && eventArg.getFirstRow() == WTableModelEvent.ALL_ROWS)
        {
            repaint();
        }
        else if (eventArg.getType() == WTableModelEvent.CONTENTS_CHANGED
            && eventArg.getFirstRow() != WTableModelEvent.ALL_ROWS
            && m_readWriteColumn.Count > 0
            && Model is ListModelTable<object?> model)
        {
            var firstRow = eventArg.getFirstRow();
            if (eventArg.getLastRow() > firstRow)
            {
                var indices = getSelectedIndices();
                model.updateComponent(firstRow, eventArg.getLastRow());
                if (indices is not null && indices.Length > 0)
                {
                    setSelectedIndices(indices);
                }
            }
            else
            {
                var selected = getSelectedIndex() == firstRow;
                model.updateComponent(firstRow);
                if (selected && getSelectedIndex() != firstRow)
                {
                    setSelectedIndex(firstRow);
                }
            }
        }
    }

    //	IMiniTable (org.compiere.minigrid.IMiniTable): the Core interface uses the legacy PascalCase names; the camelCase
    //	methods above are the Java-faithful surface (Java: WListbox extends Listbox implements IMiniTable).

    /// <inheritdoc />
    void IMiniTable.SetValueAt(object? value, int row, int column) => setValueAt(value, row, column);

    /// <inheritdoc />
    object? IMiniTable.GetValueAt(int row, int column) => getValueAt(row, column);

    /// <inheritdoc />
    int IMiniTable.ConvertColumnIndexToModel(int viewColumnIndex) => convertColumnIndexToModel(viewColumnIndex);

    /// <inheritdoc />
    int IMiniTable.ConvertColumnIndexToView(int modelColumnIndex) => convertColumnIndexToView(modelColumnIndex);

    /// <inheritdoc />
    void IMiniTable.SetColumnReadOnly(int index, bool readOnly) => setColumnReadOnly(index, readOnly);

    /// <inheritdoc />
    string? IMiniTable.PrepareTable(ColumnInfo[] layout, string? from, string? where, bool multiSelection,
        string? tableName) => prepareTable(layout, from, where, multiSelection, tableName);

    /// <inheritdoc />
    void IMiniTable.AddColumn(string header) => addColumn(header);

    /// <inheritdoc />
    void IMiniTable.SetColumnClass(int index, Type? classType, bool readOnly, string? header)
        => setColumnClass(index, classType, readOnly, header);

    /// <inheritdoc />
    void IMiniTable.SetColumnClass(int index, Type? classType, bool readOnly)
        => setColumnClass(index, classType, readOnly);

    /// <inheritdoc />
    void IMiniTable.LoadTable(DbDataReader reader) => loadTable(reader);

    /// <inheritdoc />
    void IMiniTable.LoadTable(PO[] pos) => loadTable(pos);

    /// <inheritdoc />
    void IMiniTable.SetKeyColumnIndex(int keyColumnIndex) => setKeyColumnIndex(keyColumnIndex);

    /// <inheritdoc />
    int IMiniTable.GetKeyColumnIndex() => getKeyColumnIndex();

    /// <inheritdoc />
    List<int>? IMiniTable.GetSelectedKeys() => getSelectedKeys();

    /// <inheritdoc />
    int? IMiniTable.GetSelectedRowKey() => getSelectedRowKey();

    /// <inheritdoc />
    int IMiniTable.GetSelectedRow() => getSelectedRow();

    /// <inheritdoc />
    int IMiniTable.GetRowKey(int row) => getRowKey(row);

    /// <inheritdoc />
    bool IMiniTable.IsRowChecked(int row) => isRowChecked(row);

    /// <inheritdoc />
    void IMiniTable.SetRowCount(int rowCount) => setRowCount(rowCount);

    /// <inheritdoc />
    ColumnInfo[] IMiniTable.GetLayoutInfo() => getLayoutInfo() ?? [];

    /// <inheritdoc />
    int IMiniTable.GetColumnCount() => getColumnCount();

    /// <inheritdoc />
    int IMiniTable.GetRowCount() => getRowCount();

    /// <inheritdoc />
    bool IMiniTable.GetShowTotals() => getShowTotals();

    /// <inheritdoc />
    void IMiniTable.SetMultiSelection(bool multiSelection) => setMultiSelection(multiSelection);

    /// <inheritdoc />
    bool IMiniTable.IsMultiSelection() => isMultiSelection();

    /// <inheritdoc />
    int IMiniTable.GetColorCode(int row) => getColorCode(row);

    /// <inheritdoc />
    void IMiniTable.SetColorCompare(object? dataCompare) => setColorCompare(dataCompare);

    /// <inheritdoc />
    void IMiniTable.Repaint() => repaint();

    /// <inheritdoc />
    void IMiniTable.AutoSize() => autoSize();

    /// <inheritdoc />
    int IMiniTable.ConvertRowIndexToModel(int row) => convertRowIndexToModel(row);

    /// <inheritdoc />
    void IMiniTable.SetRowChecked(int row, bool value) => setRowChecked(row, value);

    /// <summary><see cref="TableValueChangeListener"/> (Java <c>tableValueChange</c>).</summary>
    void TableValueChangeListener.TablevalueChange(TableValueChangeEvent e) => tableValueChange(e);
}
