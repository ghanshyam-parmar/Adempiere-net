using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoAssignmentPanel</c> (414 J, partial).</summary>
public class InfoAssignmentPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoAssignmentPanel(int windowNo, int recordId = 0, string? value = null) => this.windowNo = windowNo;

    /// <summary>Java <c>zoom()</c>.</summary>
    public void zoom()
    {
    }
}
