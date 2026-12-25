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

}
