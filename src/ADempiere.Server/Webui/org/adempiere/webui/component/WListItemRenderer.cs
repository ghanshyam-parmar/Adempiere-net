using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using Compiere.MiniGrid;
using Compiere.Util;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.WListItemRenderer</c> (955 J): the list-column renderer state (columns,
/// headers, widths, hidden columns, table-value listeners), the list-head generation with sort comparators, the row/cell
/// rendering with editors/check boxes/labels, and the cell-editor / list-selection event dispatch.
/// </summary>
/// <remarks>
/// <para><b>Substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>ListitemRenderer</c>/<c>ListitemRendererExt</c> interfaces and ZK component base classes are not ported;
/// the stand-in components (<see cref="Listbox"/>, <see cref="ListHead"/>, <see cref="ListHeader"/>, <see cref="ListCell"/>,
/// <see cref="ListItem"/>, <see cref="Checkbox"/>, <see cref="NumberBox"/>, <see cref="Datebox"/>, <see cref="Textbox"/>,
/// <see cref="Combobox"/>, <see cref="Button"/>) keep the state those ZK calls set.</item>
/// <item><c>java.util.Comparator&lt;Object&gt;</c> → <see cref="IComparer{T}"/> and the Java <c>MSort</c> is the Core
/// <see cref="MSort"/>; <c>Timestamp</c> → <see cref="DateTime"/>, <c>BigDecimal</c>/<c>Number</c> → <see cref="decimal"/>
/// and other CLR numeric types.</item>
/// <item>ZK's <c>Event</c> is substituted by <see cref="ZkEvent"/> (name/target) and the ZK listener registration by the
/// stand-ins' listener lists; <c>EventListener</c> is not ported so <see cref="CellListener"/> exposes
/// <c>onEvent(object?)</c>. <c>Events.sendEvent(listBox, evt)</c> is substituted by <see cref="Listbox.onEvent"/>.</item>
/// <item><c>Decimalbox</c> is not a ported class: the editable numeric cell writes through <see cref="NumberBox"/> and its
/// value is handled as the Java <c>Decimalbox</c> branch (the Java event target was the inner Decimalbox of the NumberBox).</item>
/// <item>The Java <c>getHeaderValue()</c> objects are cleaned with <c>Util.cleanAmp</c>; the <c>WTableColumn</c> header
/// values are kept as strings.</item>
/// </list>
/// </remarks>
public class WListItemRenderer
{
    /// <summary>Array of listeners for changes in the table components (Java <c>m_listeners</c>).</summary>
    protected readonly List<TableValueChangeListener> m_listeners = [];

    /// <summary>A set containing the currently selected ListItems (Java <c>m_selectedItems</c>).</summary>
    private readonly HashSet<ListItem> m_selectedItems = [];

    /// <summary>Array of table details (Java <c>m_tableColumns</c>).</summary>
    private readonly List<WTableColumn> m_tableColumns = [];

    /// <summary>Array of <see cref="ListHeader"/>s for the list head (Java <c>m_headers</c>).</summary>
    private readonly List<ListHeader> m_headers = [];

    /// <summary>The listbox being rendered (Java <c>listBox</c>).</summary>
    private Listbox? listBox;

    /// <summary>The cell listener (Java <c>cellListener</c>).</summary>
    private CellListener? cellListener;

    /// <summary>The hidden columns (Java <c>hiddenColumns</c>).</summary>
    private readonly List<WTableColumn> hiddenColumns = [];

    /// <summary>The saved attributes of hidden columns (Java <c>columnAttributesMap</c>).</summary>
    private readonly Dictionary<WTableColumn, ColumnAttributes> columnAttributesMap = [];

    /// <summary>The login language (Java <c>language</c>).</summary>
    private readonly Language language = Language.GetLoginLanguage();

    /// <summary>The date format (Java <c>dateFormat</c>).</summary>
    private readonly SimpleDateFormat dateFormat = DisplayType.GetDateFormat(DisplayType.Date, Language.GetLoginLanguage());

    /// <summary>Java <c>WListItemRenderer.DETACH_ON_RENDER</c> (ZK <c>ListitemRendererExt.DETACH_ON_RENDER</c>).</summary>
    public const int DETACH_ON_RENDER = 2;

    /// <summary>ZK <c>Events.ON_DOUBLE_CLICK</c> event name.</summary>
    private const string ON_DOUBLE_CLICK = "onDoubleClick";

    /// <summary>ZK <c>Events.ON_CHECK</c> event name.</summary>
    private const string ON_CHECK = "onCheck";

    /// <summary>ZK <c>Events.ON_CHANGE</c> event name.</summary>
    private const string ON_CHANGE = "onChange";

    /// <summary>ZK <c>Events.ON_CLICK</c> event name.</summary>
    private const string ON_CLICK = "onClick";

    /// <summary>ZK <c>Events.ON_SELECT</c> event name.</summary>
    private const string ON_SELECT = "onSelect";

    /// <summary>
    /// Parent links for the editor controls created by the renderer: ZK components know their parent, the ported
    /// stand-ins do not, so the cell-renderer keeps the child → ListCell relation here (Java <c>source.getParent()</c>).
    /// </summary>
    private static readonly ConditionalWeakTable<object, object> parentMap = [];

    /// <summary>Java inner class <c>ColumnAttributes</c>: saved column widths of a hidden column.</summary>
    protected class ColumnAttributes
    {
        /// <summary>The header value (Java <c>headerValue</c>).</summary>
        internal object? headerValue { get; set; }

        /// <summary>The minimum width.</summary>
        internal int minWidth;

        /// <summary>The maximum width.</summary>
        internal int maxWidth;

        /// <summary>The preferred width.</summary>
        internal int preferredWidth;
    }

    /// <summary>Default constructor.</summary>
    public WListItemRenderer()
    {
        //	The Java field initialisers (language, dateFormat) run before the constructor body; no extra state.
    }

    /// <summary>Constructor specifying the column headers (Java <c>WListItemRenderer(List&lt;? extends String&gt;)</c>).</summary>
    public WListItemRenderer(IEnumerable<string> columnNames)
    {
        foreach (var columnName in columnNames)
        {
            var tableColumn = new WTableColumn();
            tableColumn.setHeaderValue(Compiere.Util.Util.CleanAmp(columnName));
            m_tableColumns.Add(tableColumn);
        }
    }

    /// <summary>
    /// Get the column details of the specified <c>column</c> (Java <c>getColumn(int)</c>).
    /// </summary>
    /// <param name="columnIndex">The index of the column for which details are to be retrieved.</param>
    /// <returns>The details of the column at the specified index.</returns>
    public WTableColumn getColumn(int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= m_tableColumns.Count)
        {
            throw new ArgumentException("There is no WTableColumn at column " + columnIndex);
        }

        return m_tableColumns[columnIndex];
    }

    /// <summary>Java <c>render(Listitem, Object)</c>: renders one piece of model data (delegates to the <see cref="ListItem"/> overload).</summary>
    public void render(object? item, object? data)
    {
        if (item is not ListItem listItem)
        {
            throw new ArgumentException("The item must be a ListItem", nameof(item));
        }

        render(listItem, data);
    }

    /// <summary>
    /// Renders the <code>data</code> to the specified <code>ListItem</code> (Java private <c>render(ListItem, Object)</c>).
    /// Note: when this method is called, the listitem has no child at all.
    /// </summary>
    private void render(ListItem item, object? data)
    {
        int rowIndex = item.getIndex();
        var table = item.getListbox() as WListbox;

        int colorCode = 0;
        if (table != null)
        {
            colorCode = table.getColorCode(rowIndex);
            if (colorCode < 0)
            {
                //	Color the row.
                //	TODO: do this with a class and CSS
                item.setStyle("color: #FF0000; " + item.getStyle());
            }
        }

        if (data is not IList fields)
        {
            throw new ArgumentException("A model element was not a list");
        }

        var itemListbox = item.getListbox() as Listbox;
        if (listBox == null || !ReferenceEquals(listBox, itemListbox))
        {
            listBox = itemListbox;
        }

        cellListener ??= new CellListener(this);

        int colIndex = 0;
        foreach (var field in fields)
        {
            var listcell = getCellComponent(table, field, rowIndex, colIndex);
            listcell.setParent(item);
            listcell.setColumnIndex(colIndex);
            item.appendChild(listcell);
            listcell.addEventListener(ON_DOUBLE_CLICK, cellListener);
            listcell.setAttribute("zk_component_ID", "ListItem_R" + rowIndex + "_C" + colIndex);

            colIndex++;
        }
    }

    /// <summary>
    /// Generate the cell for the given <code>field</code> (Java <c>getCellComponent</c>).
    /// </summary>
    /// <param name="table">The table into which the cell will be placed.</param>
    /// <param name="field">The data field for which the cell is to be created.</param>
    /// <param name="rowIndex">The row in which the cell is to be placed.</param>
    /// <param name="columnIndex">The column in which the cell is to be placed.</param>
    /// <returns>The list cell component.</returns>
    private ListCell getCellComponent(WListbox? table, object? field, int rowIndex, int columnIndex)
    {
        var listcell = new ListCell();
        bool isCellEditable = table != null && table.isCellEditable(rowIndex, columnIndex);
        bool columnVisible = true;

        if (m_tableColumns.Count > 0)
        {
            columnVisible = isColumnVisible(getColumn(columnIndex));
        }

        // TODO put this in factory method for generating cell renderers, which
        // are assigned to Table Columns
        if (field != null && columnVisible)
        {
            if (field is bool booleanField)
            {
                listcell.setValue(booleanField);

                if (table != null && columnIndex == 0)
                {
                    table.setCheckmark(false);
                }

                var checkbox = new Checkbox();
                checkbox.setChecked(booleanField);

                if (isCellEditable)
                {
                    checkbox.setEnabled(true);
                    //	Java: checkbox.addEventListener(Events.ON_CHECK, this); the ported Checkbox exposes
                    //	addActionListener as the ON_CHECK listener list.
                    checkbox.addActionListener(this);
                }
                else
                {
                    checkbox.setEnabled(false);
                }

                listcell.appendChild(checkbox);
                setParent(checkbox, listcell);
                ZkCssHelper.appendStyle(listcell, "text-align:center");
            }
            else if (isNumber(field))
            {
                var format = field is decimal
                    ? DisplayType.GetNumberFormat(DisplayType.Amount, language)
                    : DisplayType.GetNumberFormat(DisplayType.Integer, language);

                //	set cell value to allow sorting
                listcell.setValue(Convert.ToString(field, CultureInfo.InvariantCulture));

                if (isCellEditable)
                {
                    var numberbox = new NumberBox(false);
                    numberbox.setFormat(format.ToString());
                    numberbox.setValue(field);
                    numberbox.setWidth("100px");
                    numberbox.setEnabled(true);
                    numberbox.addEventListener(ON_CHANGE, this);
                    listcell.appendChild(numberbox);
                    setParent(numberbox, listcell);
                }
                else
                {
                    listcell.setLabel(format.Format(toDecimal(field)));
                    ZkCssHelper.appendStyle(listcell, "text-align:right");
                }
            }
            else if (field is DateTime timestamp)
            {
                listcell.setValue(dateFormat.Format(timestamp));
                if (isCellEditable)
                {
                    var datebox = new Datebox();
                    datebox.Format = dateFormat.ToPattern();
                    datebox.setValue(timestamp);
                    datebox.addEventListener(ON_CHANGE, this);
                    listcell.appendChild(datebox);
                    setParent(datebox, listcell);
                }
                else
                {
                    listcell.setLabel(dateFormat.Format(timestamp));
                }
            }
            else if (field is string text)
            {
                listcell.setValue(text);
                if (isCellEditable)
                {
                    var textbox = new Textbox();
                    textbox.setValue(text);
                    textbox.addEventListener(ON_CHANGE, this);
                    listcell.appendChild(textbox);
                    setParent(textbox, listcell);
                }
                else
                {
                    listcell.setLabel(text);
                }
            }
            else if (field is Combobox comboboxField)
            {
                listcell.setValue(comboboxField);
                if (isCellEditable)
                {
                    comboboxField.addEventListener(ON_CHANGE, this);
                    listcell.appendChild(comboboxField);
                    setParent(comboboxField, listcell);
                }
                else
                {
                    if (comboboxField != null && comboboxField.getItemCount() > 0)
                    {
                        if (comboboxField.getSelectedIndex() >= 0)
                        {
                            listcell.setLabel((string?)comboboxField.getItemAtIndex(comboboxField.getSelectedIndex())?.Label);
                        }
                        else
                        {
                            listcell.setLabel("");
                        }
                    }
                }
            }
            else if (field is Button buttonField)
            {
                listcell.setValue(buttonField);
                if (isCellEditable)
                {
                    buttonField.addEventListener(ON_CLICK, this);
                    listcell.appendChild(buttonField);
                    setParent(buttonField, listcell);
                }
                else
                {
                    if (buttonField != null)
                    {
                        listcell.setLabel("");
                    }
                }
            }
            //	if ID column make it invisible
            else if (field is IDColumn idColumn)
            {
                listcell.setValue(idColumn.GetRecord_ID());
                if (table != null && !table.isCheckmark())
                {
                    table.setCheckmark(true);
                    table.removeEventListener(ON_SELECT, this);
                    table.addEventListener(ON_SELECT, this);
                }
            }
            else
            {
                listcell.setLabel(field.ToString());
                listcell.setValue(field.ToString());
            }
        }
        else
        {
            listcell.setLabel("");
            listcell.setValue("");
        }

        listcell.setAttribute("zk_component_ID", "ListItem_Cell_" + rowIndex + "_" + columnIndex);

        return listcell;
    }

    /// <summary>True for the CLR types that stand in for Java's <c>Number</c> (BigDecimal → decimal, Integer, Double, ...).</summary>
    private static bool isNumber(object field)
        => field is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;

    /// <summary>Java <c>((Number)field).doubleValue()</c> through the core <see cref="DecimalFormat"/> (which formats decimals).</summary>
    private static decimal toDecimal(object field)
        => field is decimal value ? value : Convert.ToDecimal(field, CultureInfo.InvariantCulture);

    /// <summary>
    /// Update Table Column (Java <c>updateColumn(int index, String header)</c>).
    /// </summary>
    /// <param name="index">The index of the column to update.</param>
    /// <param name="header">The header text for the column.</param>
    public void updateColumn(int index, string header)
    {
        var tableColumn = getColumn(index);
        tableColumn.setHeaderValue(Compiere.Util.Util.CleanAmp(header));
    }

    /// <summary>
    /// Add Table Column. Assumes it is visible (Java <c>addColumn(String header)</c>).
    /// </summary>
    /// <param name="header">The header text for the column.</param>
    public void addColumn(string header)
    {
        var tableColumn = new WTableColumn();
        tableColumn.setHeaderValue(Compiere.Util.Util.CleanAmp(header));
        setColumnVisibility(tableColumn, true);
        m_tableColumns.Add(tableColumn);
    }

    /// <summary>
    /// Add Table Column from a <see cref="ColumnInfo"/> (Java <c>addColumn(ColumnInfo info)</c>).
    /// </summary>
    /// <param name="info">ColumnInfo for the column.</param>
    public void addColumn(ColumnInfo info)
    {
        var tableColumn = new WTableColumn();
        tableColumn.setHeaderValue(Compiere.Util.Util.CleanAmp(info.GetColHeader()));
        setColumnVisibility(tableColumn, info.GetVisibility());
        m_tableColumns.Add(tableColumn);
    }

    /// <summary>
    /// Get the number of columns (Java <c>getNoColumns()</c>).
    /// </summary>
    /// <returns>the number of columns.</returns>
    public int getNoColumns() => m_tableColumns.Count;

    /// <summary>
    /// This is unused. The read only property of a column should be set in the parent table (Java <c>setRO</c>).
    /// </summary>
    /// <param name="colIndex">the column index.</param>
    /// <param name="readOnly">the read-only flag.</param>
    public void setRO(int colIndex, bool readOnly)
    {
        //	Java body is empty.
    }

    /// <summary>
    /// Create a ListHeader using the given <code>headerValue</code> to generate the header text (Java
    /// <c>getListHeaderComponent</c>).
    /// </summary>
    /// <param name="headerValue">The object to use for generating the header text.</param>
    /// <param name="headerIndex">The column index of the header.</param>
    /// <param name="classType">The column class.</param>
    /// <returns>The generated ListHeader.</returns>
    private ListHeader getListHeaderComponent(object? headerValue, int headerIndex, Type? classType)
    {
        string headerText = headerValue?.ToString() ?? string.Empty;

        //	If the header doesn't exist, add it to the end of the list
        if (m_headers.Count <= headerIndex || m_headers[headerIndex] == null)
        {
            var created = new ListHeader("");
            while (m_headers.Count < headerIndex)
            {
                m_headers.Add(null!);
            }

            if (m_headers.Count == headerIndex)
            {
                m_headers.Add(created);
            }
            else
            {
                m_headers[headerIndex] = created;
            }
        }

        var header = m_headers[headerIndex];

        if (!isColumnVisible(getColumn(headerIndex)))
        {
            header.setLabel("");
            header.setWidth("0px");
            header.setStyle("width: 0px");
        }
        else if (classType != null && classType.IsAssignableFrom(typeof(IDColumn)))
        {
            header.setLabel("");
            header.setWidth("35px");
        }
        else
        {
            var ascComparator = getColumnComparator(true, headerIndex);
            var dscComparator = getColumnComparator(false, headerIndex);

            header.setLabel(headerText);

            header.setSort("auto");
            header.setSortAscending(ascComparator);
            header.setSortDescending(dscComparator);

            int width = headerText.Trim().Length * 9;
            if (width > 300)
            {
                width = 300;
            }
            else if (classType != null)
            {
                if (classType.Equals(typeof(string)))
                {
                    if (width > 0 && width < 180)
                    {
                        width = 180;
                    }
                }
                else if (classType.Equals(typeof(IDColumn)))
                {
                    header.setSort("none");
                    if (width == 0)
                    {
                        width = 30;
                    }
                }
                else if (width > 0 && width < 100 && (classType == null || !classType.IsAssignableFrom(typeof(bool))))
                {
                    width = 100;
                }
            }
            else if (width > 0 && width < 100)
            {
                width = 100;
            }

            header.setWidth(width + "px");
        }

        header.setAttribute("zk_component_ID", "ListItem_Header_C" + headerIndex);

        return header;
    }

    /// <summary>
    /// Set a custom list header (Java <c>setListHeader(int index, ListHeader header)</c>).
    /// </summary>
    /// <param name="index">the column index.</param>
    /// <param name="header">the custom header.</param>
    public void setListHeader(int index, ListHeader header)
    {
        int size = m_headers.Count;
        if (size <= index)
        {
            while (size <= index)
            {
                if (size == index)
                {
                    m_headers.Add(header);
                }
                else
                {
                    m_headers.Add(null!);
                }

                size++;
            }
        }
        else
        {
            m_headers[index] = header;
        }
    }

    /// <summary>
    /// Get the list headers (Java <c>getHeaders()</c>). The port makes sure the header components exist for all current
    /// columns: ZK creates them through <c>WListbox.initialiseHeader</c>/<c>renderListHead</c>, the ported callers may
    /// attach the <see cref="ListHead"/> explicitly (WTrialBalance) and then configure the headers through this list.
    /// </summary>
    /// <returns>the headers.</returns>
    public List<ListHeader> getHeaders()
    {
        ensureHeaders();
        return m_headers;
    }

    /// <summary>Create and configure any missing header component (port helper for the ZK list-head lifecycle).</summary>
    private void ensureHeaders()
    {
        for (var headerIndex = 0; headerIndex < m_tableColumns.Count; headerIndex++)
        {
            if (headerIndex >= m_headers.Count || m_headers[headerIndex] == null)
            {
                var column = m_tableColumns[headerIndex];
                _ = getListHeaderComponent(column.getHeaderValue(), headerIndex, column.getColumnClass());
            }
        }
    }

    /// <summary>
    /// Obtain the comparator for a given column (Java <c>getColumnComparator(boolean ascending, int columnIndex)</c>).
    /// </summary>
    /// <param name="ascending">whether the comparator will sort ascending.</param>
    /// <param name="columnIndex">the index of the column for which the comparator is required.</param>
    /// <returns>comparator for the given column for the given direction.</returns>
    protected IComparer<object?> getColumnComparator(bool ascending, int columnIndex)
        => new ColumnComparator(ascending, columnIndex);

    /// <summary>Java static class <c>ColumnComparator</c>: compares the column value of two rows with <see cref="MSort"/>.</summary>
    public sealed class ColumnComparator : IComparer<object?>
    {
        private readonly int columnIndex;
        private readonly MSort sort;

        /// <summary>Java <c>ColumnComparator(boolean ascending, int columnIndex)</c>.</summary>
        public ColumnComparator(bool ascending, int columnIndex)
        {
            this.columnIndex = columnIndex;
            sort = new MSort(0, null);
            sort.SetSortAsc(ascending);
        }

        /// <summary>The column index (Java <c>getColumnIndex()</c>).</summary>
        public int getColumnIndex() => columnIndex;

        /// <summary>Java <c>compare(Object o1, Object o2)</c>: compares the columnIndex-th value of two rows.</summary>
        public int compare(object? o1, object? o2)
        {
            object? item1 = o1 is IList list1 && columnIndex < list1.Count ? list1[columnIndex] : null;
            object? item2 = o2 is IList list2 && columnIndex < list2.Count ? list2[columnIndex] : null;
            return sort.Compare(item1, item2);
        }

        /// <summary><see cref="IComparer{T}"/> entry point.</summary>
        public int Compare(object? x, object? y) => compare(x, y);
    }

    /// <summary>
    /// Render the ListHead for the table with headers for the table columns (Java <c>renderListHead(ListHead head)</c>).
    /// </summary>
    /// <param name="head">The ListHead component to render.</param>
    public void renderListHead(ListHead head)
    {
        for (int columnIndex = 0; columnIndex < m_tableColumns.Count; columnIndex++)
        {
            var column = m_tableColumns[columnIndex];
            var header = getListHeaderComponent(column.getHeaderValue(), columnIndex, column.getColumnClass());
            head.appendChild(header);
        }

        head.setSizable(true);
    }

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: a cell editor change creates a <see cref="TableValueChangeEvent"/> and fires it to
    /// the listeners; a <c>onSelect</c> on a check-mark listbox mirrors each item's selection into its <c>IDColumn</c>.
    /// </summary>
    /// <param name="eventArg">a <see cref="ZkEvent"/> (name + target) or the raw event target component.</param>
    public void onEvent(object? eventArg)
    {
        int col = -1;
        int row = -1;
        object? value = null;
        string? eventName = null;
        object? source = eventArg;

        if (eventArg is ZkEvent zkEvent)
        {
            eventName = zkEvent.getName();
            source = zkEvent.getTarget();
        }

        if (isWithinListCell(source))
        {
            row = getRowPosition(source);
            col = getColumnPosition(source);

            var tableColumn = m_tableColumns[col];

            if (source is Checkbox checkbox)
            {
                value = checkbox.isChecked();
            }
            else if (source is NumberBox numberBox)
            {
                //	Java: source instanceof Decimalbox (the inner Decimalbox of the NumberBox is the event target).
                value = numberBox.getValue();
            }
            else if (source is Datebox datebox)
            {
                value = datebox.getValue();
            }
            else if (source is Textbox textbox)
            {
                value = textbox.getValue();
            }

            if (value != null)
            {
                var vcEvent = new TableValueChangeEvent(source, tableColumn.getHeaderValue()?.ToString(), value, value, row, col);
                fireTableValueChange(vcEvent);
            }
        }
        else if (source is WListbox table && (eventName == null || string.Equals(eventName, ON_SELECT, StringComparison.Ordinal)))
        {
            if (table.isCheckmark())
            {
                int cnt = table.getRowCount();
                if (cnt == 0 || table.getValueAt(0, 0) is not IDColumn)
                {
                    return;
                }

                //	update IDColumn
                var tableColumn = m_tableColumns[0];
                for (int i = 0; i < cnt; i++)
                {
                    if (table.getValueAt(i, 0) is IDColumn idcolumn)
                    {
                        var item = table.getItemAtIndex(i);

                        value = item?.isSelected() ?? false;
                        bool old = idcolumn.IsSelected();

                        if (!old.Equals(value))
                        {
                            var vcEvent = new TableValueChangeEvent(source, tableColumn.getHeaderValue()?.ToString(), value, old, i, 0);
                            fireTableValueChange(vcEvent);
                        }
                    }
                }
            }
        }
    }

    /// <summary>Java <c>isWithinListCell(Component)</c>: whether the source is a cell or a child of one.</summary>
    private bool isWithinListCell(object? source)
    {
        if (source is ListCell)
        {
            return true;
        }

        object? c = getParent(source);
        int guard = 0;
        while (c != null && guard++ < 1000)
        {
            if (c is ListCell)
            {
                return true;
            }

            c = getParent(c);
        }

        return false;
    }

    /// <summary>The parent of a ported component (Java <c>Component.getParent()</c>).</summary>
    private static object? getParent(object? child)
    {
        if (child is null)
        {
            return null;
        }

        if (child is ListCell cell)
        {
            return cell.getParent();
        }

        if (child is ListItem item)
        {
            return item.getListbox();
        }

        return parentMap.TryGetValue(child, out var parent) ? parent : null;
    }

    /// <summary>Record the parent link of an editor control appended to a cell (port helper).</summary>
    private static void setParent(object child, object parent) => parentMap.AddOrUpdate(child, parent);

    /// <summary>
    /// Get the row index of the given <code>source</code> component (Java <c>getRowPosition</c>).
    /// </summary>
    /// <param name="source">The component for which the row index is to be found.</param>
    /// <returns>The row index of the given component.</returns>
    protected int getRowPosition(object? source)
    {
        var cell = findListcell(source);
        var item = cell?.getParent() as ListItem;
        return item?.getIndex() ?? -1;
    }

    /// <summary>Java <c>findListcell(Component)</c>: the ListCell containing the source (itself or an ancestor).</summary>
    private static ListCell? findListcell(object? source)
    {
        if (source is ListCell cell)
        {
            return cell;
        }

        object? c = getParent(source);
        int guard = 0;
        while (c != null && guard++ < 1000)
        {
            if (c is ListCell found)
            {
                return found;
            }

            c = getParent(c);
        }

        return null;
    }

    /// <summary>
    /// Get the column index of the given <code>source</code> component (Java <c>getColumnPosition</c>).
    /// </summary>
    /// <param name="source">The component for which the column index is to be found.</param>
    /// <returns>The column index of the given component.</returns>
    protected int getColumnPosition(object? source)
    {
        var cell = findListcell(source);
        return cell?.getColumnIndex() ?? -1;
    }

    /// <summary>
    /// Reset the renderer (Java <c>clearColumns()</c>): this should be called if the table using this renderer is cleared.
    /// </summary>
    public void clearColumns()
    {
        m_tableColumns.Clear();
        columnAttributesMap.Clear();
        hiddenColumns.Clear();
    }

    /// <summary>
    /// Clear the renderer selection (Java <c>clearSelection()</c>).
    /// </summary>
    public void clearSelection() => m_selectedItems.Clear();

    /// <summary>
    /// Add a listener for changes in the table's component values (Java <c>addTableValueChangeListener</c>).
    /// </summary>
    /// <param name="listener">The listener to add.</param>
    public void addTableValueChangeListener(TableValueChangeListener? listener)
    {
        if (listener == null)
        {
            return;
        }

        m_listeners.Add(listener);
    }

    /// <summary>
    /// Remove a listener for changes in the table's component values (Java <c>removeTableValueChangeListener</c>).
    /// </summary>
    /// <param name="listener">The listener to remove.</param>
    public void removeTableValueChangeListener(TableValueChangeListener? listener)
    {
        if (listener == null)
        {
            return;
        }

        m_listeners.Remove(listener);
    }

    /// <summary>
    /// Fire the given table value change <code>event</code> (Java <c>fireTableValueChange</c>).
    /// </summary>
    /// <param name="eventArg">The event to pass to the listeners.</param>
    private void fireTableValueChange(TableValueChangeEvent eventArg)
    {
        foreach (var listener in m_listeners)
        {
            listener.TablevalueChange(eventArg);
        }
    }

    /// <summary>Java <c>getControls()</c>: DETACH_ON_RENDER.</summary>
    public int getControls() => DETACH_ON_RENDER;

    /// <summary>Java <c>newListcell(Listitem item)</c>: a new ListCell with applyProperties.</summary>
    public ListCell newListcell(object? item)
    {
        var cell = new ListCell();
        cell.applyProperties();
        return cell;
    }

    /// <summary>Java <c>newListitem(Listbox listbox)</c>: a new ListItem with applyProperties.</summary>
    public ListItem newListitem(object? listbox)
    {
        var item = new ListItem();
        item.applyProperties();
        if (listbox != null)
        {
            item.setListbox(listbox);
        }

        return item;
    }

    /// <summary>Java <c>setColumnHeader(int index, String header)</c>: sets the header value with '&amp;' cleaned.</summary>
    public void setColumnHeader(int index, string? header)
    {
        if (index >= 0 && index < m_tableColumns.Count)
        {
            m_tableColumns[index].setHeaderValue(Compiere.Util.Util.CleanAmp(header ?? string.Empty));
        }
    }

    /// <summary>Java <c>setColumnClass(int index, Class classType)</c>.</summary>
    public void setColumnClass(int index, Type? classType)
    {
        if (index >= 0 && index < m_tableColumns.Count)
        {
            m_tableColumns[index].setColumnClass(classType);
        }
    }

    /// <summary>
    /// Java <c>isColumnVisible(WTableColumn column)</c>.
    /// </summary>
    /// <param name="column">the column.</param>
    /// <returns>boolean.</returns>
    public bool isColumnVisible(WTableColumn? column) => column is null || !hiddenColumns.Contains(column);

    /// <summary>
    /// Hide or show column (Java <c>setColumnVisibility(int index, boolean visible)</c>).
    /// </summary>
    /// <param name="index">index of the column.</param>
    /// <param name="visible">whether visible.</param>
    public void setColumnVisibility(int index, bool visible)
    {
        if (index >= 0 && index < m_tableColumns.Count)
        {
            setColumnVisibility(m_tableColumns[index], visible);
        }
    }

    /// <summary>
    /// Hide or show column (Java <c>setColumnVisibility(WTableColumn column, boolean visible)</c>): hiding saves the
    /// widths and sets them to 0; showing restores the saved widths.
    /// </summary>
    /// <param name="column">the column.</param>
    /// <param name="visible">whether visible.</param>
    public void setColumnVisibility(WTableColumn? column, bool visible)
    {
        if (column is null)
        {
            return;
        }

        if (visible)
        {
            if (isColumnVisible(column))
            {
                return;
            }

            if (!columnAttributesMap.TryGetValue(column, out var attributes))
            {
                return;
            }

            column.setMinWidth(attributes.minWidth);
            column.setMaxWidth(attributes.maxWidth);
            column.setPreferredWidth(attributes.preferredWidth);
            columnAttributesMap.Remove(column);
            hiddenColumns.Remove(column);
        }
        else
        {
            if (!isColumnVisible(column))
            {
                return;
            }

            var attributes = new ColumnAttributes
            {
                minWidth = column.getMinWidth(),
                maxWidth = column.getMaxWidth(),
                preferredWidth = column.getPreferredWidth(),
            };
            columnAttributesMap[column] = attributes;
            column.setMinWidth(0);
            column.setMaxWidth(0);
            column.setPreferredWidth(0);
            hiddenColumns.Add(column);
        }
    }

    /// <summary>Java class <c>CellListener</c>: forwards a cell double-click to the listbox.</summary>
    protected class CellListener
    {
        /// <summary>The renderer owning the listened-to listbox (Java's implicit outer instance).</summary>
        private readonly WListItemRenderer renderer;

        /// <summary>Java <c>CellListener()</c>.</summary>
        public CellListener(WListItemRenderer renderer)
        {
            this.renderer = renderer;
        }

        /// <summary>Java <c>onEvent(Event event)</c>.</summary>
        public void onEvent(object? eventArg)
        {
            string? eventName = eventArg is ZkEvent zkEvent ? zkEvent.getName() : eventArg as string;
            var listBox = renderer.listBox;
            if (listBox != null && string.Equals(ON_DOUBLE_CLICK, eventName, StringComparison.Ordinal))
            {
                //	Java: Event evt = new Event(Events.ON_DOUBLE_CLICK, listBox); Events.sendEvent(listBox, evt);
                var evt = new ZkEvent(ON_DOUBLE_CLICK, listBox, null);
                listBox.onEvent(evt);
            }
        }
    }
}
