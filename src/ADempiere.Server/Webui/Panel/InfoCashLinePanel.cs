using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoCashLinePanel</c> (710 J, partial): the cash-line info panel.</summary>
public class InfoCashLinePanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoCashLinePanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void initInfo()
    {
    }

    /// <summary>Java <c>zoom()</c>.</summary>
    public void zoom()
    {
    }
}
