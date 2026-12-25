using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoPaymentPanel</c> (601 J, partial): the payment info panel.</summary>
public class InfoPaymentPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoPaymentPanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>zoom()</c>.</summary>
    public void Zoom()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;
}
