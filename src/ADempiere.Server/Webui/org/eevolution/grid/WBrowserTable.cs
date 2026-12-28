using System.Data.Common;
using Adempiere.Eevolution.Grid;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.eevolution.form;

namespace org.eevolution.grid;

/// <summary>
/// Port of <c>org.eevolution.grid.WBrowserTable</c> (Java 1180 lines): the smart-browser table - model and columns,
/// field layout (MBrowseField), load, totals, colours, selection and callouts. ZK's Listbox is substituted by the port's
/// component <see cref="Listbox"/> stand-in; BrowserRow is the Core <see cref="BrowserRow"/>; the item renderer is the
/// C# <see cref="WBrowserListItemRenderer"/>.
/// </summary>
public class WBrowserTable : Listbox, TableValueChangeListener, WTableModelListener, IBrowserTable
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(WBrowserTable));

    /// <summary>Model Index of Key Column.</summary>
    protected int m_keyColumnIndex = -1;

    /// <summary>List of R/W columns.</summary>
    private readonly List<int> m_readWriteColumn = [];

    /// <summary>Layout set in prepareTable and used in loadTable.</summary>
    private List<MBrowseField>? browserFields;

    /// <summary>Column class types (e.g. Boolean).</summary>
    private readonly List<Type?> m_modelHeaderClass = [];

    /// <summary>Color Column Index of Model.</summary>
    private int m_colorColumnIndex = -1;

    /// <summary>Color Column compare data.</summary>
    private object? m_colorDataCompare = decimal.Zero;

    /// <summary>Is Total Show.</summary>
    private bool showTotals;

    /// <summary>Auto resize.</summary>
    private bool autoResize = true;

    /// <summary>Browser Rows.</summary>
    private BrowserRow? browserRows;

    /// <summary>The browser window.</summary>
    private WBrowser? browser;

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> ctx = Env.GetCtx();

    /// <summary>The item renderer (Java getItemRenderer).</summary>
    private WBrowserListItemRenderer? itemRenderer;

    /// <summary>The data model (Java getModel).</summary>
    private ListModelTable<object?>? model;

    /// <summary>Multi selection (Java setMultiple/isMultiple).</summary>
    private bool m_multiSelection;

    /// <summary>Java <c>isAutoResize()</c>.</summary>
    public bool isAutoResize() => autoResize;

    /// <summary>Java <c>setAutoResize(boolean)</c>.</summary>
    public void setAutoResize(bool autoResize) => this.autoResize = autoResize;

    /// <summary>Java ctor <c>WBrowserTable(WBrowser browser)</c>.</summary>
    public WBrowserTable(WBrowser browser)
    {
        this.browser = browser;
        var rowRenderer = new WBrowserListItemRenderer();
        rowRenderer.addTableValueChangeListener(this);
        itemRenderer = rowRenderer;
        setModel(new ListModelTable<object?>());
    }

    /// <summary>Default ctor (port helper; Java has only the WBrowser ctor).</summary>
    public WBrowserTable()
    {
        var rowRenderer = new WBrowserListItemRenderer();
        rowRenderer.addTableValueChangeListener(this);
        itemRenderer = rowRenderer;
        setModel(new ListModelTable<object?>());
    }

    /// <summary>Java <c>setData(ListModelTable model, List&lt;? extends String&gt; columnNames)</c>: assigns the model and
    /// (re)creates the renderer when column names are given, then autosizes, adds totals and repaints.</summary>
    public void setData(ListModelTable<object?>? model, List<string>? columnNames)
    {
        WBrowserListItemRenderer? rowRenderer = null;
        var size = columnNames?.Count ?? 0;
        if (size > 0)
        {
            rowRenderer = new WBrowserListItemRenderer();
            rowRenderer.addTableValueChangeListener(this);
        }

        //  assign the model and renderer
        setModel(model);
        if (rowRenderer is not null)
        {
            getModel()?.setNoColumns(size);
            itemRenderer = rowRenderer;
            //  recreate listhead if needed (the ListHead marker class has no children in the port)
            var head = getListHead();
            if (head is not null)
            {
                rowRenderer.renderListHead(head);
            }
        }

        autoSize();
        if (isShowTotals())
        {
            addTotals();
        }

        //  re-render
        repaint();
    }

    /// <summary>Java <c>setModel(ListModel)</c>: stores the ListModelTable and registers as its table model listener.</summary>
    public new void setModel(object? newModel)
    {
        model = newModel as ListModelTable<object?>;
        if (model is not null)
        {
            model.addTableModelListener(this);
        }
    }

    /// <summary>Java <c>getModel()</c>: the ListModelTable.</summary>
    public new ListModelTable<object?>? getModel() => model;

    /// <summary>Java private <c>initialiseHeader()</c>: creates the list head through the renderer (the ListHead marker
    /// class has no children in the port, so only the renderer call and the renderer check remain).</summary>
    private void initialiseHeader()
    {
        if (getListHead() is not null)
        {
            return;
        }

        if (itemRenderer is null)
        {
            throw new InvalidOperationException("Rendering of the ListHead is unsupported for this renderer");
        }

        var head = new ListHead();
        itemRenderer.renderListHead(head);
    }

    /// <summary>Java <c>isCellEditable(int row, int column)</c>: column 0 or a RW column of a selected row (Boolean key
    /// or IDColumn.isSelected).</summary>
    public bool isCellEditable(int row, int column)
    {
        var isSelected = false;
        var value = getValueAt(row, 0);
        if (value is bool selected)
        {
            isSelected = selected;
        }
        else if (value is IDColumn id)
        {
            isSelected = id.IsSelected();
        }

        //  is the column RW?
        if (column == 0 || (isSelected && m_readWriteColumn.Contains(column)))
        {
            return true;
        }

        return false;
    }

    /// <summary>Java <c>getValueAt(int row, int column)</c>: model.getDataAt(row, convertColumnIndexToModel(column)).</summary>
    public object? getValueAt(int row, int column)
        => getModel()?.getDataAt(row, convertColumnIndexToModel(column));

    /// <summary>Java <c>setValueAt(Object value, int row, int column)</c>: sets the model value and keeps the list
    /// selection in sync when the value is a selected IDColumn (the ListItem selection is the port's selected index).</summary>
    public void setValueAt(object? value, int row, int column)
    {
        getModel()?.setDataAt(value, row, convertColumnIndexToModel(column));
        if (value is IDColumn id)
        {
            var selected = id.IsSelected();
            if (selected && getSelectedIndex() != row)
            {
                setSelectedIndex(row);
            }
        }
    }

    /// <summary>Java <c>convertColumnIndexToModel(int viewColumnIndex)</c>: the same index (column ordering is fixed).</summary>
    public int convertColumnIndexToModel(int viewColumnIndex) => viewColumnIndex;

    /// <summary>Java <c>convertColumnIndexToView(int modelColumnIndex)</c>: the same index.</summary>
    public int convertColumnIndexToView(int modelColumnIndex) => modelColumnIndex;

    /// <summary>Java <c>convertRowIndexToModel(int row)</c>: the same index.</summary>
    public int convertRowIndexToModel(int row) => row;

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

    /// <summary>Java <c>setValueAt(int row, int column, GridField gridField)</c>: stores the field in browserRows and,
    /// when displayed, writes its value into the model.</summary>
    public void setValueAt(int row, int column, GridField gridField)
    {
        if (gridField is null)
        {
            throw new NotSupportedException("No GridField");
        }

        browserRows?.SetValue(row, browserRows.GetTableIndex(column), gridField);
        if (gridField.IsDisplayed())
        {
            setValueAt(gridField.GetValue(), row, column);
        }
    }

    /// <summary>Java private <c>setValueAnyColumn(int row, int column, GridField gridField)</c>: stores the field and writes
    /// the displayed value at the display index of the table column.</summary>
    private void setValueAnyColumn(int row, int column, GridField gridField)
    {
        if (gridField is null)
        {
            throw new NotSupportedException("No GridField");
        }

        browserRows?.SetValue(row, column, gridField);
        if (gridField.IsDisplayed())
        {
            var displayIndex = browserRows?.GetDisplayIndex(column) ?? column;
            setValueAt(gridField.GetValue(), row, displayIndex);
        }
    }

    /// <summary>Java <c>prepareTable(List&lt;MBrowseField&gt; fields, boolean multiSelection)</c>: builds the SELECT list
    /// from the view columns, registers the fields in browserRows, adds the displayed columns and sets their classes.</summary>
    public string prepareTable(List<MBrowseField> fields, bool multiSelection)
    {
        browserRows = new BrowserRow();
        var sql = new System.Text.StringBuilder();
        browserFields = fields;
        clearColumns();
        var col = 0;
        //  Add columns & sql
        foreach (var field in fields)
        {
            var columnView = field.getAD_View_Column();
            //  create sql
            if (col > 0 && !string.IsNullOrEmpty(columnView.ColumnSQL))
            {
                sql.Append(", ");
            }

            if (field.IsKey == "Y")
            {
                setKey(col);
                field.Name = "#";
            }

            sql.Append(columnView.ColumnSQL).Append(' ').Append("AS").Append(' ').Append(columnView.ColumnName);

            browserRows.AddBrowserField(field, col);
            if (field.IsDisplayed == "Y")
            {
                // Use the value get from memory entity because field can be calculated
                addColumn(field.GetName());
            }

            //	BR [ 257 ]
            col++;
        }

        //	Set Column Class
        col = 0;
        foreach (var field in fields)
        {
            if (field.IsDisplayed == "Y")
            {
                setColumnClass(col,
                    MBrowseField.createGridFieldVO(field, browser?.getWindowNo() ?? 0),
                    field.AD_Reference_ID,
                    field.IsReadOnly == "Y",
                    //	#845 Bad translation for table column
                    field.GetName());
                col++;
            }
        }

        return sql.ToString();
    }

    /// <summary>Java private <c>clearColumns()</c>: clears the renderer's columns and the model's column count.</summary>
    private void clearColumns()
    {
        itemRenderer?.clearColumns();
        getModel()?.setNoColumns(0);
    }

    /// <summary>Java <c>addColumn(String header)</c>: adds a column to the renderer (cleaned header) and the model.</summary>
    public void addColumn(string? header)
    {
        itemRenderer?.addColumn(Util.CleanAmp(header ?? string.Empty));
        getModel()?.addColumn();
    }

    /// <summary>Java <c>addColumn(MBrowseField info)</c>: adds a column using the field name.</summary>
    public void addColumn(MBrowseField info)
    {
        itemRenderer?.addColumn(info.GetName());
        getModel()?.addColumn();
    }

    /// <summary>Java <c>setColumnClass(int index, Class classType, boolean readOnly, String header)</c>.</summary>
    public void setColumnClass(int index, Type? classType, bool readOnly, string? header)
    {
        setColumnReadOnly(index, readOnly);
        itemRenderer?.setColumnHeader(index, header);
        itemRenderer?.setColumnClass(index, classType);
        if (index < m_modelHeaderClass.Count)
        {
            m_modelHeaderClass[index] = classType;
        }
        else
        {
            m_modelHeaderClass.Add(classType);
        }
    }

    /// <summary>Java <c>setColumnClass(int index, GridField gridField, int displayType, boolean readOnly, String header)</c>.</summary>
    public void setColumnClass(int index, GridField? gridField, int displayType, bool readOnly, string? header)
    {
        itemRenderer?.setColumnHeader(index, header);
        //  Set R/O
        setColumnReadOnly(index, readOnly);
        // repaint the table
        repaint();
    }

    /// <summary>Java <c>setColorColumn(int modelIndex)</c>: the column used to decide the row colour.</summary>
    public void setColorColumn(int modelIndex) => m_colorColumnIndex = modelIndex;

    /// <summary>Java <c>getFields()</c>: the browser fields of the layout.</summary>
    public List<MBrowseField>? getFields() => browserFields;

    /// <summary>Java <c>loadTable(ResultSet rs)</c>: reads the rows into the model (Java 1-based ResultSet column indexes
    /// are the 0-based DbDataReader indexes here), creates the GridField values and applies callouts; returns the row count.</summary>
    public int loadTable(DbDataReader rs)
    {
        var no = 0;
        var row = 0;
        clearTable();
        try
        {
            while (rs.Read())
            {
                no++;
                setRowCount(row + 1);
                var col = 0;
                //	BR [ 257 ]
                foreach (var field in getFields() ?? [])
                {
                    object? value;
                    var referenceId = field.AD_Reference_ID;
                    if (field.IsKey == "Y"
                        && DisplayType.IsID(referenceId)
                        && !string.Equals(field.getAD_View_Column().ColumnSQL, "'Row' AS \"Row\"", StringComparison.Ordinal))
                    {
                        value = new IDColumn(rs.GetInt32(col));
                    }
                    else if (field.IsKey == "Y"
                             && ((DisplayType.IsNumeric(referenceId)
                                  && string.Equals(field.getAD_View_Column().ColumnSQL, "'Row' AS \"Row\"", StringComparison.Ordinal))
                                 || (!DisplayType.IsID(referenceId) && DisplayType.Integer != referenceId)))
                    {
                        value = new IDColumn(no);
                    }
                    else if (DisplayType.IsID(referenceId) || referenceId == DisplayType.Integer)
                    {
                        var id = rs.IsDBNull(col) ? 0 : rs.GetInt32(col);
                        value = id != 0 ? id : null;
                    }
                    else if (DisplayType.IsNumeric(referenceId))
                    {
                        value = rs.IsDBNull(col) ? null : rs.GetDecimal(col);
                    }
                    else if (DisplayType.IsDate(referenceId))
                    {
                        value = rs.IsDBNull(col) ? null : rs.GetDateTime(col);
                    }
                    else if (DisplayType.YesNo == referenceId)
                    {
                        value = rs.IsDBNull(col) ? null : rs.GetString(col);
                        if (value is not null)
                        {
                            value = value.Equals("Y");
                        }
                    }
                    else
                    {
                        value = rs.IsDBNull(col) ? null : rs.GetValue(col);
                    }

                    var gridField = MBrowseField.createGridFieldVO(field, browser?.getWindowNo() ?? 0);
                    gridField.SetValue(value, true);
                    //	Set Value
                    setValueAnyColumn(row, col, gridField);
                    col++;
                }

                row++;
            }
        }
        catch (Exception exception)
        {
            logger.Severe(exception.ToString());
        }

        autoSize();
        if (isShowTotals())
        {
            addTotals();
        }

        // repaint the table
        repaint();

        logger.Config("Row(rs)=" + getRowCount());
        //	Return Row No
        return no;
    }

    /// <summary>Java <c>clear()</c>: clears the list items (Java getChildren().clear()).</summary>
    public void clear() => Items.Clear();

    /// <summary>Java <c>getSelectedRowKey()</c>: the key of the selected row (IDColumn record id or Integer), null when
    /// none selected / no layout.</summary>
    public int? getSelectedRowKey()
    {
        const int noSelection = -1;
        const int noIndex = -1;
        if (browserRows is null || browserRows.GetColumnCount() == 0)
        {
            throw new NotSupportedException("Layout not defined");
        }

        var row = getSelectedRow();
        if (row != noSelection && m_keyColumnIndex != noIndex)
        {
            object? data = getModel()?.getDataAt(row, m_keyColumnIndex);
            if (data is IDColumn id)
            {
                data = id.GetRecord_ID();
            }

            if (data is int value)
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>Java <c>getSelectedRow()</c>: the selected index, -1 if none.</summary>
    public int getSelectedRow() => getSelectedIndex();

    /// <summary>Java <c>setRowCount(int rowCount)</c>: sizes the model.</summary>
    public void setRowCount(int rowCount) => getModel()?.setNoRows(rowCount);

    /// <summary>Java <c>clearTable()</c>: clears the model then the renderer selection.</summary>
    public void clearTable()
    {
        // First clear the model
        getModel()?.clear();

        // Then the renderer
        if (itemRenderer is not null)
        {
            itemRenderer.clearSelection();
        }
        else
        {
            throw new ArgumentException("Renderer must be instance of WBrowseListItemRenderer");
        }
    }

    /// <summary>Java <c>getRowCount()</c>: the model's row count.</summary>
    public int getRowCount() => getModel()?.getSize() ?? 0;

    /// <summary>Java <c>setMultiSelection(boolean multiSelection)</c>.</summary>
    public void setMultiSelection(bool multiSelection) => m_multiSelection = multiSelection;

    /// <summary>Java <c>isMultiSelection()</c>.</summary>
    public bool isMultiSelection() => m_multiSelection;

    /// <summary>Java <c>setColorCompare(Object dataCompare)</c>.</summary>
    public void setColorCompare(object? dataCompare) => m_colorDataCompare = dataCompare;

    /// <summary>Java <c>getColorCode(int row)</c>: -1 when the compare value is greater than the cell, 1 when smaller,
    /// 0 otherwise (numeric or timestamp compare column).</summary>
    public int getColorCode(int row)
    {
        const int valPositive = 1;
        const int valNegative = -1;
        const int valOtherwise = 0;
        if (m_colorColumnIndex == -1)
        {
            return valOtherwise;
        }

        var data = getModel()?.getDataAt(row, m_colorColumnIndex);
        if (data is null)
        {
            return valOtherwise;
        }

        try
        {
            if (data is DateTime timestamp)
            {
                if (m_colorDataCompare is not DateTime)
                {
                    m_colorDataCompare = DateTime.Now;
                }

                var cmp = ((DateTime)m_colorDataCompare).CompareTo(timestamp);
                if (cmp > 0)
                {
                    return valNegative;
                }

                return cmp < 0 ? valPositive : valOtherwise;
            }
            else
            {
                if (m_colorDataCompare is not decimal)
                {
                    m_colorDataCompare = decimal.Zero;
                }

                decimal amount;
                if (data is decimal d)
                {
                    amount = d;
                }
                else if (data is int i)
                {
                    amount = i;
                }
                else if (data is long l)
                {
                    amount = l;
                }
                else if (data is double db)
                {
                    amount = (decimal)db;
                }
                else
                {
                    amount = Convert.ToDecimal(data.ToString());
                }

                var cmp = ((decimal)m_colorDataCompare).CompareTo(amount);
                if (cmp > 0)
                {
                    return valNegative;
                }

                return cmp < 0 ? valPositive : valOtherwise;
            }
        }
        catch (Exception)
        {
            return valOtherwise;
        }
    }

    /// <summary>Java <c>setShowTotals(boolean show)</c>.</summary>
    public void setShowTotals(bool show) => showTotals = show;

    /// <summary>Java <c>isShowTotals()</c>.</summary>
    public bool isShowTotals() => showTotals;

    /// <summary>Java <c>addTotals()</c>: appends a totals row - numeric fields are summed, the first text field gets the
    /// sigma marker, the other non-numeric cells are cleared.</summary>
    public void addTotals()
    {
        if (browserRows is null || getRowCount() == 0 || browserRows.GetNoViewColumns() == 0)
        {
            return;
        }

        var viewColumns = browserRows.GetNoViewColumns();
        var total = new object?[viewColumns];

        for (var row = 0; row < getRowCount(); row++)
        {
            for (var col = 0; col < viewColumns; col++)
            {
                var data = getModel()?.getValueAt(row, col);
                var browserField = browserRows.GetBrowserField(browserRows.GetTableIndex(col));
                var referenceType = browserField?.AD_Reference_ID ?? 0;
                if (DisplayType.IsNumeric(referenceType))
                {
                    decimal subtotal = 0;
                    switch (total[col])
                    {
                        case decimal sub:
                            subtotal = sub;
                            break;
                        case int subInt:
                            subtotal = subInt;
                            break;
                    }

                    decimal amt = 0;
                    switch (data)
                    {
                        case decimal d:
                            amt = d;
                            break;
                        case int i:
                            amt = i;
                            break;
                    }

                    total[col] = subtotal + amt;
                }
            }
        }

        // adding total row
        var totalRow = getRowCount() + 1;
        var markerSet = false;
        setRowCount(totalRow);
        for (var col = 0; col < viewColumns; col++)
        {
            var field = browserRows.GetBrowserField(browserRows.GetTableIndex(col)) as MBrowseField;
            if (field is null)
            {
                continue;
            }

            var gridField = MBrowseField.createGridFieldVO(field, browser?.getWindowNo() ?? 0);
            if (DisplayType.IsNumeric(field.AD_Reference_ID))
            {
                gridField.SetValue(total[col], true);
                setValueAt(totalRow - 1, col, gridField);
            }
            else if (DisplayType.IsText(field.AD_Reference_ID) && !markerSet)
            {
                gridField.SetValue(" \u03a3 ", true);
                setValueAt(totalRow - 1, col, gridField);
                markerSet = true;
            }
            else
            {
                gridField.SetValue(null, true);
                setValueAt(totalRow - 1, col, gridField);
            }
        }
    }

    /// <summary>Java <c>tableValueChange(TableValueChangeEvent event)</c>: a checked IDColumn toggles selection; other
    /// changes update the GridField, the model value and run the field callout.</summary>
    public void tableValueChange(TableValueChangeEvent evt)
    {
        var col = evt.getColumn();
        var row = evt.getRow();
        if (col >= 0 && row >= 0)
        {
            if (getValueAt(row, col) is IDColumn idColumn && evt.getNewValue() is bool newBoolean)
            {
                idColumn.SetSelected(newBoolean);
                setValueAt(idColumn, row, col);
            }
            else
            {
                var gridField = getGridFieldAt(row, col);
                if (gridField is not null)
                {
                    gridField.SetValue(evt.getNewValue(), true);
                    setValueAt(row, col, gridField);
                    if (!string.IsNullOrEmpty(gridField.GetCallout()))
                    {
                        processCallOut(gridField, evt.getNewValue(), evt.getOldValue(), row, col);
                    }
                }
            }
        }
    }

    /// <inheritdoc />
    void TableValueChangeListener.TablevalueChange(TableValueChangeEvent e) => tableValueChange(e);

    /// <summary>Java <c>repaint()</c>: creates the head and sets the model again (re-renders the Listbox).</summary>
    public void repaint()
    {
        initialiseHeader();
        setModel(getModel());
    }

    /// <summary>Java <c>getLeadRowKey()</c>: the selected row key, 0 when none.</summary>
    public int getLeadRowKey() => getSelectedRowKey() ?? 0;

    /// <summary>Java <c>tableChanged(WTableModelEvent event)</c>: whole-table change repaints; a row/column change in a
    /// table with RW columns updates the component for the row interval and keeps the selection.</summary>
    public void tableChanged(WTableModelEvent evt)
    {
        if (evt.getType() == WTableModelEvent.CONTENTS_CHANGED
            && evt.getColumn() == WTableModelEvent.ALL_COLUMNS
            && evt.getFirstRow() == WTableModelEvent.ALL_ROWS)
        {
            repaint();
        }
        else if (evt.getType() == WTableModelEvent.CONTENTS_CHANGED
                 && evt.getFirstRow() != WTableModelEvent.ALL_ROWS
                 && m_readWriteColumn.Count > 0)
        {
            var currentModel = getModel();
            if (currentModel is null)
            {
                return;
            }

            if (evt.getLastRow() > evt.getFirstRow())
            {
                var indices = getSelectedIndices();
                currentModel.updateComponent(evt.getFirstRow(), evt.getLastRow());
                if (indices is { Length: > 0 })
                {
                    setSelectedIndices(indices);
                }
            }
            else
            {
                var selected = getSelectedIndex() == evt.getFirstRow();
                currentModel.updateComponent(evt.getFirstRow());
                if (selected && getSelectedIndex() != evt.getFirstRow())
                {
                    setSelectedIndex(evt.getFirstRow());
                }
            }
        }
    }

    /// <summary>Java <c>getColumnCount()</c>: the model's column count.</summary>
    public int getColumnCount() => getModel()?.getNoColumns() ?? 0;

    /// <summary>Java <c>getKeyColumnIndex()</c>.</summary>
    public int getKeyColumnIndex() => m_keyColumnIndex;

    /// <summary>Java private <c>setKey(int col)</c>: sets the key column index here and on the browser.</summary>
    private void setKey(int col)
    {
        m_keyColumnIndex = col;
        if (browser is not null)
        {
            browser.keyColumnIndex = col;
        }
    }

    /// <summary>Java <c>getSelectedKeys()</c>: the record ids of the rows whose key IDColumn is selected.</summary>
    public List<int> getSelectedKeys()
    {
        if (getModel() is null)
        {
            throw new NotSupportedException("Layout not defined");
        }

        if (getKeyColumnIndex() < 0)
        {
            throw new NotSupportedException("Key Column is not defined");
        }

        var list = new List<int>();
        for (var row = 0; row < getRowCount(); row++)
        {
            var data = getModel()!.getValueAt(row, getKeyColumnIndex());
            if (data is IDColumn record && record.IsSelected())
            {
                var id = record.GetRecord_ID();
                if (id is int value)
                {
                    list.Add(value);
                }
            }
        }

        return list;
    }

    /// <summary>Java <c>autoSize()</c>: TODO finish port from Swing - does nothing yet unless autoResize.</summary>
    public void autoSize()
    {
        if (!autoResize)
        {
            return;
        }
    }

    /// <summary>Java <c>isRowChecked(int row)</c>: the selection state in the key column (IDColumn or Boolean).</summary>
    public bool isRowChecked(int row)
    {
        var keyColumn = getKeyColumnIndex();
        if (keyColumn < 0)
        {
            return false;
        }

        var data = getValueAt(row, convertColumnIndexToView(keyColumn));
        if (data is IDColumn id)
        {
            return id.IsSelected();
        }

        if (data is bool value)
        {
            return value;
        }

        return false;
    }

    /// <summary>Java <c>setKeyColumnIndex(int keyColumnIndex)</c>.</summary>
    public void setKeyColumnIndex(int keyColumnIndex) => m_keyColumnIndex = keyColumnIndex;

    /// <summary>Java <c>setRowChecked(int row, boolean setValue)</c>: sets the IDColumn/Boolean key cell of the row.</summary>
    public void setRowChecked(int row, bool setValue)
    {
        var keyColumn = convertColumnIndexToView(getKeyColumnIndex());
        var data = getValueAt(row, keyColumn);
        if (data is IDColumn id)
        {
            id.SetSelected(setValue);
        }
        else if (data is bool)
        {
            data = setValue;
        }
        else
        {
            return;
        }

        setValueAt(data, row, keyColumn);
    }

    /// <summary>Java <c>getData()</c>: the BrowserRow data.</summary>
    public BrowserRow? getData() => browserRows;

    /// <summary>Java <c>processCallOut(GridField field, Object value, Object oldValue, int currentRow, int currentColumn)</c>:
    /// delegates to BrowserRow.ProcessCallOut.</summary>
    public string processCallOut(GridField field, object? value, object? oldValue, int currentRow, int currentColumn)
        => browserRows?.ProcessCallOut(ctx, browser?.getWindowNo() ?? 0, field, value, oldValue, currentRow, currentColumn)
           ?? string.Empty;

    /// <summary>Java <c>getSelectedColumn()</c> (Java returns getSelectedIndex()).</summary>
    public int getSelectedColumn() => getSelectedIndex();

    /// <summary>Java <c>getGridFieldAt(int row, int column)</c>: the GridField of the row/display column from browserRows.</summary>
    public GridField? getGridFieldAt(int row, int column)
        => browserRows is null ? null : browserRows.GetValue(row, browserRows.GetTableIndex(column));

    //  IBrowserTable (the Core org.eevolution.grid controller contract): explicit PascalCase forwarding to the Java-named
    //  port methods, exactly as the Java class implements the interface members (same bodies, camelCase names).
    bool IBrowserTable.IsCellEditable(int row, int column) => isCellEditable(row, column);

    object? IBrowserTable.GetValueAt(int row, int column) => getValueAt(row, column);

    BrowserRow IBrowserTable.GetData() => browserRows!;

    void IBrowserTable.SetValueAt(object? value, int row, int column) => setValueAt(value, row, column);

    string IBrowserTable.PrepareTable(List<MBrowseField> fields, bool multiSelection) => prepareTable(fields, multiSelection);

    int IBrowserTable.GetSelectedColumn() => getSelectedColumn();

    int IBrowserTable.LoadTable(DbDataReader rs) => loadTable(rs);

    string IBrowserTable.ProcessCallOut(GridField field, object? value, object? oldValue, int currentRow, int currentColumn)
        => processCallOut(field, value, oldValue, currentRow, currentColumn);

    GridField? IBrowserTable.GetGridFieldAt(int row, int column) => getGridFieldAt(row, column);

    int IBrowserTable.ConvertColumnIndexToModel(int viewColumnIndex) => convertColumnIndexToModel(viewColumnIndex);

    void IBrowserTable.SetColumnReadOnly(int index, bool readOnly) => setColumnReadOnly(index, readOnly);

    bool IBrowserTable.IsShowTotals() => isShowTotals();

    void IBrowserTable.SetShowTotals(bool show) => setShowTotals(show);

    void IBrowserTable.AddColumn(string header) => addColumn(header);

    void IBrowserTable.SetValueAt(int row, int column, GridField value) => setValueAt(row, column, value);

    void IBrowserTable.SetColumnClass(int index, GridField gField, int displayType, bool readOnly, string header)
        => setColumnClass(index, gField, displayType, readOnly, header);

    int? IBrowserTable.GetSelectedRowKey() => getSelectedRowKey();

    int IBrowserTable.GetSelectedRow() => getSelectedRow();

    void IBrowserTable.SetRowCount(int rowCount) => setRowCount(rowCount);

    int IBrowserTable.GetColumnCount() => getColumnCount();

    int IBrowserTable.GetRowCount() => getRowCount();

    void IBrowserTable.SetMultiSelection(bool multiSelection) => setMultiSelection(multiSelection);

    bool IBrowserTable.IsMultiSelection() => isMultiSelection();

    int IBrowserTable.GetColorCode(int row) => getColorCode(row);

    void IBrowserTable.SetColorCompare(object? dataCompare) => setColorCompare(dataCompare);

    void IBrowserTable.Repaint() => repaint();

    void IBrowserTable.AutoSize() => autoSize();
}
