using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoOrderPanel</c> (575 J, partial): the order info panel.</summary>
public class InfoOrderPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoOrderPanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>initComponents()</c>.</summary>
    public void InitComponents()
    {
    }

    /// <summary>Java <c>statInit()</c>.</summary>
    public void StatInit()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;
}
