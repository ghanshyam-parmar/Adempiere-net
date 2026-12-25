using Compiere.MiniGrid;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.WListbox</c> (1456 J, partial): the grid/listbox model wrapper (key column,
/// a ListModelTable data model, cell get/set, column helpers). ZK rendering / TableValueChangeListener plumbing not ported yet.</summary>
public class WListbox : Listbox
{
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

    /// <summary>Java <c>WListbox()</c>.</summary>
    public WListbox()
    {
    }

    /// <summary>Java <c>setAutoResize</c>.</summary>
    public void setAutoResize(bool autoResize) => this.autoResize = autoResize;

    /// <summary>Java <c>isAutoResize</c>.</summary>
    public bool isAutoResize() => autoResize;

    /// <summary>Java <c>setData(ListModelTable, List&lt;String&gt;)</c>.</summary>
    public void setData(object model, IEnumerable<string> columnNames)
    {
        Model = model;
        foreach (var name in columnNames)
        {
            addColumn(name);
        }
    }

    /// <summary>Java <c>setModel(ListModel)</c>.</summary>
    public void setModel(object? model) => Model = model;

    /// <summary>Java <c>getModel()</c>.</summary>
    public object? getModel() => Model;

    /// <summary>Java <c>addColumn(String)</c>.</summary>
    public void addColumn(string header)
    {
    }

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

    /// <summary>Java <c>setValueAt(Object value, int row, int column)</c>: model.setDataAt(value, row, convertColumnIndexToModel(column)).</summary>
    public void setValueAt(object? value, int row, int column)
        => (Model as ListModelTable<object?>)?.setDataAt(value, row, convertColumnIndexToModel(column));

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

    /// <summary>Java <c>isRowChecked(int row)</c>: the key-column Boolean value (IDColumn not ported).</summary>
    public bool isRowChecked(int row)
    {
        var keyColumn = getKeyColumnIndex();
        if (keyColumn < 0)
        {
            return false;
        }

        var data = getValueAt(row, convertColumnIndexToView(keyColumn));
        return data is bool value && value;
    }

    /// <summary>Java <c>setRowChecked(int row, boolean setValue)</c>: toggle the key-column Boolean.</summary>
    public void setRowChecked(int row, bool setValue)
    {
        var data = getValueAt(row, convertColumnIndexToView(getKeyColumnIndex()));
        if (data is not bool)
        {
            return;
        }

        setValueAt(setValue, row, convertColumnIndexToView(getKeyColumnIndex()));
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
        if (classType is not null)
        {
            m_modelHeaderClass.Add(classType);
        }

        _ = header;
    }

    /// <summary>Java <c>setColumnClass(int index, Class classType, boolean readOnly)</c>.</summary>
    public void setColumnClass(int index, Type? classType, bool readOnly)
    {
        setColumnReadOnly(index, readOnly);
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

    /// <summary>Java <c>repaint()</c>: re-sets the model so the list re-renders.</summary>
    public void repaint() => setModel(getModel());

    /// <summary>Java <c>recreateListHead()</c>: clears and re-renders the list head (the ZK list head is not ported).</summary>
    public void recreateListHead()
    {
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
}
