using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoOrderPanel</c> (575 J, partial): the order info panel.</summary>
public class InfoOrderPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoOrderPanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>initComponents()</c>.</summary>
    public void initComponents()
    {
    }

    /// <summary>Java <c>statInit()</c>.</summary>
    public void statInit()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? getSQLWhere() => null;
}
