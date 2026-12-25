using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoBPartnerPanel</c> (864 J, partial): the business-partner info panel.</summary>
public class InfoBPartnerPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoBPartnerPanel(int recordId, string? value, int windowNo) => WindowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void initInfo()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
