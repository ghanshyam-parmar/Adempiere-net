using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoInOutPanel</c> (479 J, partial).</summary>
public class InfoInOutPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoInOutPanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>zoom()</c>.</summary>
    public void zoom()
    {
    }
}
