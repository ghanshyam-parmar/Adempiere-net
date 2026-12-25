using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of the <c>Info*Panel</c> family initial parts: <c>InfoAssetPanel</c> 365, <c>InfoAssignmentPanel</c> 414, <c>InfoInOutPanel</c> 479.</summary>
public class InfoAssetPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoAssetPanel(int windowNo, int recordId, string? value) => this.windowNo = windowNo;

    /// <summary>Java <c>saveSelectionDetail()</c>.</summary>
    public new void saveSelectionDetail()
    {
    }

    /// <summary>Java <c>zoom(int record_id)</c>.</summary>
    public void zoom(int recordId)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
