using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoInvoicePanel</c> (652 J, partial): the invoice info panel.</summary>
public class InfoInvoicePanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoInvoicePanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void initInfo()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? getSQLWhere() => null;
}
