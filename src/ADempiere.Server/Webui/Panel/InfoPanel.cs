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
