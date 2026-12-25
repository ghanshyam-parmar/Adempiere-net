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

    /// <summary>Java static <c>create(int WindowNo, ...)</c>.</summary>
    public static InfoPanel? Create(int windowNo, bool modal, string? tableName, string? keyColumn, int recordId,
        string? value, bool multipleSelection, bool saveResults, string? whereClause) => null;

    /// <summary>Java static <c>showBPartner(int)</c>.</summary>
    public static void ShowBPartner(int windowNo) { }

    /// <summary>Java static <c>showAsset(int)</c>.</summary>
    public static void ShowAsset(int windowNo) { }

    /// <summary>Java static <c>showProduct(int)</c>.</summary>
    public static void ShowProduct(int windowNo) { }

    /// <summary>Java static <c>showOrder(int, String)</c>.</summary>
    public static void ShowOrder(int windowNo, string? value) { }

    /// <summary>Java static <c>showInvoice(int, String)</c>.</summary>
    public static void ShowInvoice(int windowNo, string? value) { }

    /// <summary>Java static <c>showInOut(int, String)</c>.</summary>
    public static void ShowInOut(int windowNo, string? value) { }

    /// <summary>Java static <c>showPayment(int, String)</c>.</summary>
    public static void ShowPayment(int windowNo, string? value) { }

    /// <summary>Java static <c>showCashLine(int, String)</c>.</summary>
    public static void ShowCashLine(int windowNo, string? value) { }

    /// <summary>Java static <c>showAssignment(int, String)</c>.</summary>
    public static void ShowAssignment(int windowNo, string? value) { }

    /// <summary>Java <c>init()</c>.</summary>
    protected void Init()
    {
    }

    /// <summary>Java <c>onSelect()</c>.</summary>
    public void OnSelect()
    {
    }

}
