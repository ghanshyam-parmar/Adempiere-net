using Compiere.MiniGrid;
using System.Data.Common;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.@event;
namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.InfoPanel</c> (2122 J, partial): the abstract info-window base with the static
/// create/showXxx entry points. The ZK UI build-up is not ported; the static helpers return null.
/// </summary>
public abstract class InfoPanel : Component.Window
{
    /// <summary>The window number (Java protected int m_WindowNo).</summary>
    protected int m_WindowNo;

    /// <summary>Loaded OK flag (Java p_loadedOK).</summary>
    protected bool p_loadedOK;

    /// <summary>The status bar (Java protected StatusBarPanel statusBar).</summary>
    protected StatusBarPanel statusBar = new();

    /// <summary>Auto query checkbox state (Java checkAutoQuery).</summary>
    protected bool checkAutoQuery = true;

    /// <summary>Window number (Java p_WindowNo).</summary>
    protected int p_WindowNo;

    /// <summary>Tab number (Java p_TabNo).</summary>
    protected int p_TabNo;

    /// <summary>The info table (Java p_tableName).</summary>
    protected string? p_tableName;

    /// <summary>The key column (Java p_keyColumn).</summary>
    protected string? p_keyColumn;

    /// <summary>Multiple selection (Java p_multipleSelection).</summary>
    protected bool p_multipleSelection;

    /// <summary>The where clause (Java p_whereClause).</summary>
    protected string? p_whereClause = "";

    /// <summary>The concrete where clause (Java p_concreteWhereClause).</summary>
    protected string? p_concreteWhereClause = "";

    /// <summary>The selected record key (Java p_selectedRecordKey).</summary>
    protected int p_selectedRecordKey;

    /// <summary>OK pressed (Java m_ok).</summary>
    protected bool m_ok;

    /// <summary>Cancel pressed (Java m_cancel).</summary>
    protected bool m_cancel;

    /// <summary>The selected keys (Java m_results).</summary>
    protected List<object?> m_results = [];

    /// <summary>Java GET_TEXT/auto wildcard sysconfig key.</summary>
    private const string SYSCONFIG_INFO_AUTO_WILDCARD = "INFO_AUTO_WILDCARD";

    /// <summary>Java lISTENER_EVENTS (empty for the base info panel).</summary>
    private static readonly string[] LISTENER_EVENTS = [];

    /// <summary>Java p_sqlFrom.</summary>
    protected string? p_sqlFrom;

    /// <summary>Java p_sqlOrder.</summary>
    protected string? p_sqlOrder;

    /// <summary>Java p_layout (ColumnInfo[]).</summary>
    protected ColumnInfo[]? p_layout;

    /// <summary>Java m_showTotals.</summary>
    protected bool m_showTotals;

    /// <summary>Java m_modal.</summary>
    protected bool m_modal;

    /// <summary>Java m_resetRecordID.</summary>
    protected bool m_resetRecordID;

    /// <summary>Java p_numRecordsSelected.</summary>
    protected int p_numRecordsSelected;

    /// <summary>Java listeners (ValueChangeListener list).</summary>
    protected readonly List<ValueChangeListener> listeners = [];

    /// <summary>Java p_table (WListbox).</summary>
    protected Component.WListbox p_table = new();

    /// <summary>Java confirmPanel (ConfirmPanel with Ok/Cancel).</summary>
    public Component.ConfirmPanel confirmPanel { get; } = new(true);

    /// <summary>Java <c>loadedOK()</c>.</summary>
    public bool loadedOK() => p_loadedOK;

    /// <summary>Java <c>setStatusLine(String, boolean)</c>.</summary>
    public void setStatusLine(string? text, bool error) => statusBar.setStatusLine(text, error);

    /// <summary>Java <c>setStatusDB(String)</c>.</summary>
    public void setStatusDB(string? text) => statusBar.setStatusDB(text);

    /// <summary>Java <c>autoQuery()</c>: the auto-query checkbox state.</summary>
    public bool autoQuery() => checkAutoQuery;

    /// <summary>Java <c>getStatusBar()</c>.</summary>
    public StatusBarPanel getStatusBar() => statusBar;

    /// <summary>Java ctor.</summary>
    protected InfoPanel()
    {
    }

    /// <summary>Java static <c>create(int windowNo, ...)</c>.</summary>
    public static InfoPanel? create(int windowNo, bool modal, string? tableName, string? keyColumn, int recordId,
        string? value, bool multipleSelection, bool saveResults, string? whereClause) => null;

    /// <summary>Java static <c>showBPartner(int)</c>: new InfoBPartnerPanel + AEnv.showWindow.</summary>
    public static void showBPartner(int windowNo) => org.adempiere.webui.apps.AEnv.showWindow(new InfoBPartnerPanel(0, "", windowNo));

    /// <summary>Java static <c>showAsset(int)</c>: new InfoAssetPanel + AEnv.showWindow.</summary>
    public static void showAsset(int windowNo) => org.adempiere.webui.apps.AEnv.showWindow(new InfoAssetPanel(windowNo, 0, ""));

    /// <summary>Java static <c>showProduct(int)</c> (Java also passes warehouse/price-list ids) + AEnv.showWindow.</summary>
    public static void showProduct(int windowNo) => org.adempiere.webui.apps.AEnv.showWindow(new InfoProductPanel(windowNo, 0, ""));

    /// <summary>Java static <c>showOrder(int, String)</c>: new InfoOrderPanel + AEnv.showWindow.</summary>
    public static void showOrder(int windowNo, string? value) => org.adempiere.webui.apps.AEnv.showWindow(new InfoOrderPanel(windowNo, 0, value));

    /// <summary>Java static <c>showInvoice(int, String)</c>: new InfoInvoicePanel + AEnv.showWindow.</summary>
    public static void showInvoice(int windowNo, string? value) => org.adempiere.webui.apps.AEnv.showWindow(new InfoInvoicePanel(windowNo, 0, value));

    /// <summary>Java static <c>showInOut(int, String)</c>: new InfoInOutPanel + AEnv.showWindow.</summary>
    public static void showInOut(int windowNo, string? value) => org.adempiere.webui.apps.AEnv.showWindow(new InfoInOutPanel(windowNo, 0, value));

    /// <summary>Java static <c>showPayment(int, String)</c>: new InfoPaymentPanel + AEnv.showWindow.</summary>
    public static void showPayment(int windowNo, string? value) => org.adempiere.webui.apps.AEnv.showWindow(new InfoPaymentPanel(windowNo, 0, value));

    /// <summary>Java static <c>showCashLine(int, String)</c>: new InfoCashLinePanel + AEnv.showWindow.</summary>
    public static void showCashLine(int windowNo, string? value) => org.adempiere.webui.apps.AEnv.showWindow(new InfoCashLinePanel(windowNo, 0, value));

    /// <summary>Java static <c>showAssignment(int, String)</c>: new InfoAssignmentPanel + AEnv.showWindow.</summary>
    public static void showAssignment(int windowNo, string? value) => org.adempiere.webui.apps.AEnv.showWindow(new InfoAssignmentPanel(windowNo, 0, value));

    /// <summary>Java <c>init()</c>.</summary>
    protected void init()
    {
    }

    /// <summary>Java <c>onSelect()</c>.</summary>
    public void onSelect()
    {
    }


    /// <summary>Java <c>getTableName()</c>.</summary>
    protected string? getTableName() => p_tableName;

    /// <summary>Java <c>getKeyColumn()</c>.</summary>
    protected string? getKeyColumn() => p_keyColumn;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>isCancelled()</c>.</summary>
    public bool isCancelled() => m_cancel;

    /// <summary>Java <c>isOk()</c>.</summary>
    public bool isOk() => m_ok;

    /// <summary>Java <c>getSelectedKeys()</c>: the selected keys when OK was pressed and results exist.</summary>
    public object?[]? getSelectedKeys()
    {
        if (!m_ok || m_results.Count == 0)
        {
            return null;
        }

        return m_results.ToArray();
    }

    /// <summary>Java <c>getSelectedKey()</c>: the first selected key.</summary>
    public object? getSelectedKey()
    {
        if (!m_ok || m_results.Count == 0)
        {
            return null;
        }

        return m_results[0];
    }

    /// <summary>Java <c>getSelectedSQL()</c>: "KeyCol=value" or "KeyCol IN (v1,v2)" built from the selected keys
    /// (values quoted unless the key column ends with _ID).</summary>
    public string getSelectedSQL()
    {
        var keys = getSelectedKeys();
        if (keys is null || keys.Length == 0)
        {
            return string.Empty;
        }

        var keyColumn = getKeyColumn() ?? string.Empty;
        var sb = new System.Text.StringBuilder(keyColumn);
        sb.Append(keys.Length > 1 ? " IN (" : "=");
        for (var i = 0; i < keys.Length; i++)
        {
            if (keyColumn.EndsWith("_ID", StringComparison.Ordinal))
            {
                sb.Append(keys[i]?.ToString()).Append(',');
            }
            else
            {
                sb.Append('\'').Append(keys[i]?.ToString()).Append("',");
            }
        }

        sb.Remove(sb.Length - 1, 1);
        if (keys.Length > 1)
        {
            sb.Append(')');
        }

        return sb.ToString();
    }

    /// <summary>Java <c>isValidSQLText(Textbox)</c>.</summary>
    public static bool isValidSQLText(Component.Textbox? f)
    {
        if (f is not null && f.getText() is not null)
        {
            return isValidSQLText(f.getText() ?? string.Empty);
        }

        return false;
    }

    /// <summary>Java <c>isValidSQLText(String)</c>: true when the SQL text is not empty.</summary>
    public static bool isValidSQLText(string? s) => !string.IsNullOrEmpty(s);

    /// <summary>Java <c>getSQLText(Textbox)</c>.</summary>
    public static string getSQLText(Component.Textbox? f) => getSQLText(f?.getText() ?? string.Empty);

    /// <summary>Java <c>getSQLText(String)</c>: uppercase text with the % wild card per MSysConfig INFO_AUTO_WILDCARD
    /// (default "*%": last-only; a leading "%" also prefixes, a trailing "%" also suffixes).</summary>
    public static string getSQLText(string? s)
    {
        s = (s ?? string.Empty).ToUpperInvariant();
        var wildCardPattern = Compiere.Model.MSysConfig.GetValue(SYSCONFIG_INFO_AUTO_WILDCARD, "*%",
            Compiere.Util.Env.GetAD_Client_ID(Compiere.Util.Env.GetCtx())) ?? "*%";
        if (wildCardPattern.StartsWith("%", StringComparison.Ordinal))
        {
            if (!s.StartsWith("%", StringComparison.Ordinal))
            {
                s = "%" + s;
            }
        }

        if (wildCardPattern.EndsWith("%", StringComparison.Ordinal))
        {
            if (!s.EndsWith("%", StringComparison.Ordinal))
            {
                s += "%";
            }
        }

        return s;
    }

    /// <summary>Java <c>hasHistory()</c> - false (overridden by concrete info panels).</summary>
    protected virtual bool hasHistory() => false;

    /// <summary>Java <c>showHistory()</c> - no-op.</summary>
    protected virtual void showHistory()
    {
    }

    /// <summary>Java <c>customize()</c> - no-op.</summary>
    protected virtual void customize()
    {
    }

    /// <summary>Java <c>hasCustomize()</c> - false.</summary>
    protected virtual bool hasCustomize() => false;

    /// <summary>Java <c>hasZoom()</c> - false.</summary>
    protected virtual bool hasZoom() => false;

    /// <summary>Java <c>saveSelectionDetail()</c> - no-op.</summary>
    public virtual void saveSelectionDetail()
    {
    }

    /// <summary>SO window id of the info table (Java m_SO_Window_ID).</summary>
    protected int m_SO_Window_ID;

    /// <summary>PO window id of the info table (Java m_PO_Window_ID).</summary>
    protected int m_PO_Window_ID;

    /// <summary>Java <c>getAD_Window_ID(String tableName, boolean isSOTrx)</c>: the SO/PO window of the table
    /// (SELECT AD_Window_ID, PO_Window_ID FROM AD_Table WHERE TableName=?), cached.</summary>
    protected int getAD_Window_ID(string? tableName, bool isSOTrx)
    {
        if (!isSOTrx && m_PO_Window_ID > 0)
        {
            return m_PO_Window_ID;
        }

        if (m_SO_Window_ID > 0)
        {
            return m_SO_Window_ID;
        }

        try
        {
            m_SO_Window_ID = Compiere.Util.DB.GetSQLValue(null, "SELECT AD_Window_ID FROM AD_Table WHERE TableName=?", tableName);
            m_PO_Window_ID = Compiere.Util.DB.GetSQLValue(null, "SELECT PO_Window_ID FROM AD_Table WHERE TableName=?", tableName);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("[InfoPanel] getAD_Window_ID: " + exception.Message);
        }

        if (!isSOTrx && m_PO_Window_ID > 0)
        {
            return m_PO_Window_ID;
        }

        return m_SO_Window_ID;
    }

    /// <summary>Java <c>getFromClause()</c>.</summary>
    protected string? getFromClause() => p_sqlFrom;

    /// <summary>Java <c>setFromClause(String)</c>.</summary>
    protected void setFromClause(string? from) => p_sqlFrom = from;

    /// <summary>Java <c>getWhereClause()</c>.</summary>
    protected string? getWhereClause() => p_whereClause;

    /// <summary>Java <c>setWhereClause(String)</c>.</summary>
    protected void setWhereClause(string? where) => p_whereClause = where;

    /// <summary>Java <c>getOrderClause()</c>.</summary>
    protected string? getOrderClause() => p_sqlOrder;

    /// <summary>Java <c>setOrderClause(String)</c>.</summary>
    protected void setOrderClause(string? order) => p_sqlOrder = order;

    /// <summary>Java <c>getShowTotals()</c>.</summary>
    protected bool getShowTotals() => m_showTotals;

    /// <summary>Java <c>setShowTotals(boolean)</c>: also toggles the table show-totals flag.</summary>
    protected void setShowTotals(bool showTotals)
    {
        m_showTotals = showTotals;
        p_table.setShowTotals(m_showTotals);
    }

    /// <summary>Java <c>getTableLayout()</c>.</summary>
    protected virtual ColumnInfo[]? getTableLayout() => p_layout;

    /// <summary>Java <c>setTableLayout(ColumnInfo[])</c>.</summary>
    protected void setTableLayout(ColumnInfo[]? layout) => p_layout = layout;

    /// <summary>Java <c>isModal()</c>.</summary>
    public bool isModal() => m_modal;

    /// <summary>Java <c>isResetRecordID()</c>.</summary>
    public bool isResetRecordID() => m_resetRecordID;

    /// <summary>Java <c>isValidVObject(Object)</c>: a search/table-dir/attribute editor with a non-null, non-zero value.</summary>
    public bool isValidVObject(object? o)
    {
        if (o is null)
        {
            return false;
        }

        try
        {
            if (o is org.adempiere.webui.editor.WSearchEditor search)
            {
                return search.getValue() is int sv && sv != 0;
            }

            if (o is org.adempiere.webui.editor.WTableDirEditor tableDir)
            {
                return tableDir.getValue() is int tv && tv != 0;
            }

            if (o is org.adempiere.webui.editor.WPAttributeEditor attribute)
            {
                return attribute.getValue() is int av && av != 0;
            }
        }
        catch (InvalidCastException)
        {
            return false;
        }

        return false;
    }

    /// <summary>Java <c>addValueChangeListener(ValueChangeListener)</c>.</summary>
    public void addValueChangeListener(ValueChangeListener? listener)
    {
        if (listener is null)
        {
            return;
        }

        listeners.Add(listener);
    }

    /// <summary>Java <c>fireValueChange(ValueChangeEvent)</c>: notifies all registered listeners.</summary>
    public void fireValueChange(ValueChangeEvent evt)
    {
        foreach (var listener in listeners)
        {
            listener.valueChange(evt);
        }
    }

    /// <summary>Java <c>dispose()</c>: dispose(false).</summary>
    public new void dispose() => dispose(false);

    /// <summary>Java <c>dispose(boolean ok)</c>: records OK, saves the selection when modal, closes the window.</summary>
    public void dispose(bool ok)
    {
        m_ok = ok;
        if (isModal())
        {
            saveSelection();
        }

        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }

    /// <summary>Java <c>saveSelection()</c>: when not OK clears the results; otherwise fills m_results from the selected
    /// row key(s) and calls saveSelectionDetail().</summary>
    protected void saveSelection()
    {
        if (!m_ok)
        {
            m_results.Clear();
            return;
        }

        if (p_multipleSelection)
        {
            foreach (var key in getSelectedRowKeys())
            {
                m_results.Add(key);
            }
        }
        else
        {
            var data = getSelectedRowKey();
            if (data is not null)
            {
                m_results.Add(data);
            }
        }

        saveSelectionDetail();
    }

    /// <summary>Java <c>getSelectedRowKey()</c>: the key of the currently selected row.</summary>
    protected int? getSelectedRowKey() => p_table.getSelectedRowKey();

    /// <summary>Java <c>getSelectedRowKeys()</c>: the keys of the selected rows based on the layout key column.</summary>
    protected List<int> getSelectedRowKeys()
    {
        var selectedDataList = new List<int>();
        if (p_table.getKeyColumnIndex() == -1)
        {
            return selectedDataList;
        }

        //	multi-selection: the port's WListbox has no getSelectedIndices() over the model rows
        if (selectedDataList.Count == 0)
        {
            var row = p_table.getSelectedRow();
            if (row != -1 && p_table.getKeyColumnIndex() != -1)
            {
                var data = p_table.getValueAt(row, p_table.getKeyColumnIndex());
                if (data is Compiere.Util.IDColumn idColumn && idColumn.GetRecord_ID() is int id)
                {
                    selectedDataList.Add(id);
                }

                if (data is int intValue)
                {
                    selectedDataList.Add(intValue);
                }
            }
        }

        return selectedDataList;
    }

    /// <summary>Java <c>scrollToSelectedRow()</c>: focus the selected list item (the port has no ZK focus).</summary>
    public void scrollToSelectedRow()
    {
        if (p_table is not null && p_table.getSelectedIndex() >= 0)
        {
            _ = p_table.getItemAtIndex(p_table.getSelectedIndex());
        }
    }

    /// <summary>Java <c>columnIsDynamic(Object)</c>: true when the component carries the IsDynamic="True" attribute
    /// (attributes are not modelled by the port components).</summary>
    protected bool columnIsDynamic(object? o) => false;

    /// <summary>Java <c>setFieldOldValues()</c> - no-op.</summary>
    protected virtual void setFieldOldValues()
    {
    }

    /// <summary>Java <c>recordSelected(int key)</c> - no-op.</summary>
    protected virtual void recordSelected(int key)
    {
    }

    /// <summary>Java <c>noRecordSelected()</c> - no-op.</summary>
    protected virtual void noRecordSelected()
    {
    }

    /// <summary>Java <c>getNumRecordsSelected()</c>.</summary>
    protected int getNumRecordsSelected() => p_numRecordsSelected;

    /// <summary>Java <c>setNumRecordsSelected(int)</c>.</summary>
    protected void setNumRecordsSelected(int numRecordsSelected) => p_numRecordsSelected = numRecordsSelected;

    /// <summary>Java <c>refresh()</c>: re-runs the query (the ZK preparation is not ported).</summary>
    protected virtual void refresh()
    {
    }

    /// <summary>Java <c>getColumnHeader(ColumnInfo[] p_layout)</c>: the column header texts of the layout.</summary>
    public List<string?> getColumnHeader(ColumnInfo[] p_layout)
    {
        var columnHeader = new List<string?>();
        foreach (var info in p_layout)
        {
            columnHeader.Add(info.GetColHeader());
        }

        return columnHeader;
    }

    /// <summary>Java <c>enableButtons()</c>: OK enabled when at least one row is selected; History/Zoom only for exactly one.</summary>
    protected virtual void enableButtons()
    {
        var selected = p_table.getSelectedIndices().Length;
        var enable = selected == 1;
        confirmPanel.getOKButton()?.setEnabled(selected > 0);
        if (hasHistory())
        {
            confirmPanel.getButton(Component.ConfirmPanel.A_HISTORY)?.setEnabled(enable);
        }

        if (hasZoom())
        {
            confirmPanel.getButton(Component.ConfirmPanel.A_ZOOM)?.setEnabled(enable);
        }
    }

    /// <summary>Java <c>showBusyDialog()</c>: shows the busy dialog (BusyDialog is not ported).</summary>
    protected void showBusyDialog()
    {
    }

    /// <summary>Java <c>zoom()</c>: fires the zoom value-change event when listeners are registered, else zooms to the
    /// selected record through its table (derived from the key column when the table name is unknown).</summary>
    public virtual void zoom()
    {
        if (listeners.Count > 0)
        {
            var recordKey = p_table.getSelectedRowKey();
            var evt = new ValueChangeEvent(this, "zoom", recordKey, recordKey);
            fireValueChange(evt);
            return;
        }

        var recordId = p_table.getSelectedRowKey();
        var adTableId = Compiere.Model.MTable.GetTableID(p_tableName);
        if (adTableId <= 0 && p_keyColumn is not null && p_keyColumn.EndsWith("_ID", StringComparison.Ordinal))
        {
            adTableId = Compiere.Model.MTable.GetTableID(p_keyColumn[..^3]);
        }

        if (adTableId > 0 && recordId is not null)
        {
            org.adempiere.webui.apps.AEnv.zoom(adTableId, recordId.Value);
        }
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent event)</c> - empty in Java.</summary>
    public void tableChanged(object? eventArg)
    {
    }

    /// <summary>Java <c>setSizes()</c>: sizes the ZK layout regions (the ZK layout is not ported).</summary>
    protected void setSizes()
    {
    }

    /// <summary>Java <c>insertPagingComponent()</c>: adds the paging component to the north layout (the ZK layout is not
    /// ported).</summary>
    protected void insertPagingComponent()
    {
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: a search/attribute editor change re-runs the query handler
    /// (the ZK event is not ported).</summary>
    public void valueChange(ValueChangeEvent evt)
    {
        _ = evt;
    }

    /// <summary>Java <c>setSelectedRow(int record_id)</c>: selects the row with the given key (or the first row when the
    /// record is not found or the id is not positive).</summary>
    protected bool setSelectedRow(int record_id)
    {
        if (p_table is null || p_table.getKeyColumnIndex() == -1)
        {
            return false;
        }

        if (p_table.getRowCount() == 0)
        {
            return false;
        }

        if (p_table.isMultiSelection() && p_table.isDefaultSelected())
        {
            return false;
        }

        if (record_id <= 0)
        {
            p_table.setSelectedIndex(0);
            return true;
        }

        var selectedKey = getSelectedKey();
        if (selectedKey is int key && key == record_id)
        {
            return true;
        }

        var rows = p_table.getRowCount();
        if (p_table.getShowTotals())
        {
            rows -= 1;
        }

        var keyColumn = p_table.getKeyColumnIndex();
        for (var row = 0; row < rows; row++)
        {
            var data = p_table.getValueAt(row, keyColumn);
            if (data is Compiere.Util.IDColumn dataColumn && dataColumn.GetRecord_ID() == record_id)
            {
                p_table.setSelectedIndex(row);
                return true;
            }

            if (data is int intKey && intKey == record_id)
            {
                p_table.setSelectedIndex(row);
                return true;
            }
        }

        p_table.setSelectedIndex(0);
        return true;
    }

    /// <summary>Java <c>reselectRecord()</c>: tries to reselect the previously selected record, else selects the first row
    /// and notifies noRecordSelected.</summary>
    public void reselectRecord()
    {
        if (!setSelectedRow(p_selectedRecordKey))
        {
            noRecordSelected();
            setNumRecordsSelected(0);
        }
        else
        {
            recordSelected(p_table.getLeadRowKey());
            setNumRecordsSelected(1);
        }

        p_selectedRecordKey = p_table.getLeadRowKey();
    }

    /// <summary>Java <c>m_busy</c>.</summary>
    protected bool m_busy;

    /// <summary>Java <c>line</c>: the data rows read by the query.</summary>
    protected List<object?> line = [];

    /// <summary>Java <c>m_useDatabasePaging</c>.</summary>
    protected bool m_useDatabasePaging;

    /// <summary>Java <c>hasOutstandingChanges()</c> - false in the base class.</summary>
    protected virtual bool hasOutstandingChanges() => false;

    /// <summary>Java <c>initInfo()</c> - empty in the base class (overridden by the subordinate classes).</summary>
    public virtual void initInfo()
    {
    }

    /// <summary>Java <c>prepareAndExecuteQuery()</c>: marks busy, shows the busy dialog and triggers the query
    /// callback (the ZK AuEcho is not ported).</summary>
    protected void prepareAndExecuteQuery()
    {
        m_busy = true;
        showBusyDialog();
        //  Java executes onQueryCallback() through AuEcho; the C# port calls it directly.
        onQueryCallback();
    }

    /// <summary>Java boolean p_resetColumns: the layout needs to be rebuilt (true by default, first time always).</summary>
    protected bool p_resetColumns = true;

    /// <summary>Java String m_sqlMain: the main SQL statement built by prepareTable.</summary>
    private string? m_sqlMain;

    /// <summary>Java String m_sqlCount: the count SQL statement.</summary>
    private string? m_sqlCount;

    /// <summary>Java String m_sqlOrder: the ORDER BY clause.</summary>
    private string? m_sqlOrder;

    /// <summary>Java String m_sqlUserOrder: the user ORDER BY clause.</summary>
    private string? m_sqlUserOrder { get; set; }

    /// <summary>Java <c>prepareTable(ColumnInfo[] layout, String from, String where, String orderBy)</c>: wipes the table
    /// for dynamic columns, lets WListbox.prepareTable build the SQL/layout, and stores the main/count/order SQL.</summary>
    protected virtual void prepareTable(ColumnInfo[] layout, string? from, string? where, string? orderBy)
    {
        //  For dynamic columns, we need to wipe the table.
        if (p_resetColumns)
        {
            p_table.clear();
            //  Prevent repeats
            p_resetColumns = false;
        }

        var sql = p_table.prepareTable(layout, from, where, p_multipleSelection && m_modal, getTableName(), false);
        p_layout = p_table.getLayout();
        m_sqlMain = sql;
        m_sqlCount = "SELECT COUNT(*) FROM " + from + " WHERE " + where;
        m_sqlOrder = "";
        m_sqlUserOrder = "";
        if (!string.IsNullOrEmpty(orderBy))
        {
            m_sqlOrder = " ORDER BY " + orderBy;
        }
    }

    /// <summary>Java abstract <c>getSQLWhere()</c>: the dynamic WHERE clause of the concrete info panel (empty in the base).</summary>
    public virtual string? getSQLWhere() => string.Empty;

    /// <summary>Java abstract <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the SQL parameters
    /// of the concrete info panel (empty in the base; the port's filter values are inlined in getSQLWhere).</summary>
    protected virtual void setParameters(object? pstmt, bool forCount)
    {
    }

    /// <summary>Java <c>sort(Comparator cmpr, boolean ascending)</c>: sorts the row data with the column comparator
    /// (database paging ordering is not ported) and re-renders.</summary>
    public void sort(object? cmpr, bool ascending)
    {
        if (cmpr is Component.WListItemRenderer.ColumnComparator lsc && !m_useDatabasePaging && line.Count > 0)
        {
            line.Sort((a, b) => lsc.compare(a, b));
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: the criteria-panel event dispatch (text/checkbox change, OK/Reset/Refresh/
    /// Cancel/History/Customize/Zoom buttons, table double click and key events). The ZK Event/Component target model is
    /// not ported yet; this virtual provides the override point used by the concrete info panels.</summary>
    public virtual void onEvent(object? eventArg)
    {
    }

    //	Paging / count state used by the query engine (Java PAGE_SIZE, m_count, pageNo, cacheStart, cacheEnd, p_triggerRefresh).
    /// <summary>Java PAGE_SIZE.</summary>
    private const int PAGE_SIZE = 100;

    /// <summary>Java int m_count: the number of rows of the last count query.</summary>
    private int m_count;

    /// <summary>Java int pageNo.</summary>
    private int pageNo { get; set; }

    /// <summary>Java int cacheStart.</summary>
    private int cacheStart { get; set; } = -1;

    /// <summary>Java int cacheEnd.</summary>
    private int cacheEnd { get; set; } = -1;

    /// <summary>Java boolean p_triggerRefresh (true by default: first time always).</summary>
    protected bool p_triggerRefresh = true;

    /// <summary>Java <c>executeQuery()</c>: resets the row buffer and count, tests the count, and either uses database
    /// paging (count &gt; 1000) or reads all rows into <see cref="line"/>.</summary>
    private void executeQuery()
    {
        line = [];
        cacheStart = -1;
        cacheEnd = -1;

        testCount();
        m_useDatabasePaging = m_count > 1000;
        if (m_useDatabasePaging)
        {
            return;
        }
        else
        {
            readLine(0, -1);
        }
    }

    /// <summary>Java private <c>testCount()</c>: runs the count SQL (with the dynamic where clause, translated variables
    /// and role access SQL) through setParameters(pstmt, true); sets m_count (-2 on error).</summary>
    private bool testCount()
    {
        var dynWhere = getSQLWhere() ?? string.Empty;
        var sql = new System.Text.StringBuilder(m_sqlCount ?? string.Empty);

        if (dynWhere.Length > 0)
        {
            sql.Append(dynWhere); //  includes first AND
        }

        var countSql = Compiere.Util.Msg.ParseTranslation(Compiere.Util.Env.GetCtx(), sql.ToString());
        countSql = Compiere.Model.Core.MRole.GetDefault().AddAccessSQL(countSql, getTableName() ?? string.Empty,
            Compiere.Model.Core.MRole.SQL_FULLYQUALIFIED, Compiere.Model.Core.MRole.SQL_RO);
        m_count = -1;

        try
        {
            using var pstmt = Compiere.Util.DB.PrepareStatement(countSql);
            setParameters(pstmt, true);
            var o = pstmt.ExecuteScalar();
            if (o is not null && o is not DBNull)
            {
                m_count = Convert.ToInt32(o);
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("[InfoPanel] testCount: " + exception.Message);
            m_count = -2;
        }

        return m_count >= 0;
    }

    /// <summary>Java private <c>readLine(int start, int end)</c>: runs the main SQL (dynamic where clause, user/order
    /// clause, translated variables, role access SQL, setParameters(pstmt, false)) and reads rows into
    /// <see cref="line"/>: each row is a List of values typed by the layout column class (IDColumn, Boolean, Timestamp,
    /// BigDecimal, Double, Integer, KeyNamePair or String).</summary>
    private List<object?> readLine(int start, int end)
    {
        line = [];

        var dynWhere = getSQLWhere() ?? string.Empty;
        var sql = new System.Text.StringBuilder(m_sqlMain ?? string.Empty);
        if (dynWhere.Length > 0)
        {
            sql.Append(dynWhere); //  includes first AND
        }

        sql.Append(string.IsNullOrWhiteSpace(m_sqlUserOrder) ? m_sqlOrder : m_sqlUserOrder);
        var dataSql = Compiere.Util.Msg.ParseTranslation(Compiere.Util.Env.GetCtx(), sql.ToString());
        dataSql = Compiere.Model.Core.MRole.GetDefault().AddAccessSQL(dataSql, getTableName() ?? string.Empty,
            Compiere.Model.Core.MRole.SQL_FULLYQUALIFIED, Compiere.Model.Core.MRole.SQL_RO);

        try
        {
            using var pstmt = Compiere.Util.DB.PrepareStatement(dataSql);
            setParameters(pstmt, false);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                line.Add(readData(rs));
                if (end > 0 && line.Count > end - start)
                {
                    break;
                }
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("[InfoPanel] readLine: " + exception.Message);
        }

        return line;
    }

    /// <summary>Java private <c>readData(ResultSet rs)</c>: reads one row according to the layout column classes.</summary>
    private List<object?> readData(DbDataReader rs)
    {
        var colOffset = 1; //  columns start with 1 (JDBC); reader ordinals are 0-based
        var data = new List<object?>();
        var layout = p_layout ?? [];
        for (var col = 0; col < layout.Length; col++)
        {
            object? value = null;
            var c = layout[col].GetColClass();
            var colIndex = col + colOffset;
            var ord = colIndex - 1;
            if (c == typeof(Compiere.Util.IDColumn))
            {
                value = new Compiere.Util.IDColumn(rs.IsDBNull(ord) ? 0 : Convert.ToInt32(rs.GetValue(ord)));
            }
            else if (c == typeof(bool))
            {
                value = string.Equals(rs.IsDBNull(ord) ? null : rs.GetString(ord), "Y", StringComparison.Ordinal);
            }
            else if (c == typeof(DateTime))
            {
                value = rs.IsDBNull(ord) ? null : rs.GetDateTime(ord);
            }
            else if (c == typeof(decimal))
            {
                value = rs.IsDBNull(ord) ? null : rs.GetDecimal(ord);
            }
            else if (c == typeof(double))
            {
                value = rs.IsDBNull(ord) ? 0d : rs.GetDouble(ord);
            }
            else if (c == typeof(int))
            {
                value = rs.IsDBNull(ord) ? 0 : rs.GetInt32(ord);
            }
            else if (c == typeof(Compiere.Util.KeyNamePair))
            {
                var display = rs.IsDBNull(ord) ? null : rs.GetString(ord);
                var key = rs.IsDBNull(colIndex) ? 0 : rs.GetInt32(colIndex);
                value = new Compiere.Util.KeyNamePair(key, display);
                colOffset++;
            }
            else
            {
                value = rs.IsDBNull(ord) ? null : rs.GetValue(ord);
            }

            data.Add(value);
        }

        return data;
    }

    /// <summary>Java <c>renderItems()</c>: displays the rows of the last query in the table (page of PAGE_SIZE when
    /// m_count &gt; PAGE_SIZE) through a ListModelTable, then sets the status line ("count SearchRows_EnterQuery") and
    /// the status DB count; clears the table when there are no rows.</summary>
    protected virtual void renderItems()
    {
        var model = new Component.ListModelTable<object?>();
        if (m_count > 0)
        {
            var rows = m_count > PAGE_SIZE ? readLine(0, PAGE_SIZE) : readLine(0, -1);
            var columnCount = p_layout?.Length ?? 0;
            model.setNoColumns(columnCount);
            model.setNoRows(rows.Count);
            for (var row = 0; row < rows.Count; row++)
            {
                if (rows[row] is List<object?> data)
                {
                    for (var col = 0; col < data.Count && col < columnCount; col++)
                    {
                        model.setDataAt(data[col], row, col);
                    }
                }
            }

            pageNo = 0;
        }

        p_table.setData(model, []);

        var no = m_count;
        setStatusLine(no + " " + Compiere.Util.Msg.GetMsg(Compiere.Util.Env.GetCtx(), "SearchRows_EnterQuery"), false);
        setStatusDB(no.ToString());
    }

    /// <summary>Java <c>onQueryCallback()</c>: the query callback - when a refresh is triggered and the columns need a
    /// reset it re-prepares the table (layout/from/where/order + totals), remembers the selected record key, stores the
    /// field old values, runs the count/read query, renders the rows and sets the reset-record flag; the finally block
    /// re-selects the record, refreshes, enables the buttons and clears the busy state.</summary>
    public void onQueryCallback()
    {
        try
        {
            if (p_triggerRefresh) //  Could be false if nothing has changed
            {
                if (p_resetColumns) //  Reset the table
                {
                    prepareTable(getTableLayout() ?? [], getFromClause(), getWhereClause(), getOrderClause());
                    p_table.setShowTotals(getShowTotals());
                    p_resetColumns = false;
                }

                p_triggerRefresh = false;
            }

            //  Find what is currently selected; the re-selection happens after the query is run
            var selectedKey = getSelectedRowKey();
            if (selectedKey is int key && key != 0)
            {
                p_selectedRecordKey = key;
            }

            setFieldOldValues(); // Remember the query criteria values
            executeQuery();      // Run the query
            renderItems();       // Display the table
            //  One query has been performed. From now on, ignore the record_id and use the search criteria.
            m_resetRecordID = true;
        }
        finally
        {
            reselectRecord(); // Try to reselect the same record as was previously selected
            refresh();        // Refresh any subordinate tables or other parts of the info window
            enableButtons();  // Enable buttons based on the type of record selected
            m_busy = false;
        }
    }
}
