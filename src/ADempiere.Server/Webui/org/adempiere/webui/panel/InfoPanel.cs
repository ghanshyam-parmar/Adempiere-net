using Component = org.adempiere.webui.component;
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
    protected virtual void saveSelectionDetail()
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
}
