using Component = org.adempiere.webui.component;
namespace Adempiere.Server.Webui.Panel;

/// <summary>Port of <c>org.adempiere.webui.panel.StatusBarPanel</c> (369 J, partial): the status bar panel.</summary>
public class StatusBarPanel : Component.Panel
{
    /// <summary>The status DB text (Java setStatusDB).</summary>
    public string? StatusDB { get; private set; }

    /// <summary>The status line (Java setStatusLine).</summary>
    public string? StatusLine { get; private set; }

    /// <summary>The last status line error flag.</summary>
    public bool Error { get; private set; }

    /// <summary>Java <c>StatusBarPanel()</c>.</summary>
    public StatusBarPanel()
    {
    }

    /// <summary>Java <c>StatusBarPanel(boolean embedded)</c>.</summary>
    public StatusBarPanel(bool embedded)
    {
    }

    /// <summary>Java <c>setStatusDB(String)</c>.</summary>
    public void SetStatusDB(string? text) => StatusDB = text;

    /// <summary>Java <c>setStatusDB(String, DataStatusEvent)</c>.</summary>
    public void SetStatusDB(string? text, object? dse) => StatusDB = text;

    /// <summary>Java <c>setStatusLine(String)</c>.</summary>
    public void SetStatusLine(string? text) => StatusLine = text;

    /// <summary>Java <c>setStatusLine(String, boolean error)</c>.</summary>
    public void SetStatusLine(string? text, bool error)
    {
        StatusLine = text;
        Error = error;
    }

    /// <summary>Java <c>setStatusLine(String, boolean, boolean)</c>.</summary>
    public void SetStatusLine(string? text, bool error, bool showPopup)
    {
        StatusLine = text;
        Error = error;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.WDocActionPanel</c> (386 J, partial): the document-action panel.</summary>
public class WDocActionPanel : Component.Window
{
    /// <summary>The grid tab (Java GridTab mgridTab).</summary>
    public Compiere.Model.GridTab? GridTab { get; }

    /// <summary>Start process (Java isStartProcess).</summary>
    public bool StartProcess { get; private set; }

    /// <summary>The selected index (Java getSelectedIndex).</summary>
    public int SelectedIndex { get; private set; }

    /// <summary>Java ctor.</summary>
    public WDocActionPanel(Compiere.Model.GridTab mgridTab) => GridTab = mgridTab;

    /// <summary>Java <c>isStartProcess()</c>.</summary>
    public bool IsStartProcess() => StartProcess;

    /// <summary>Java <c>getSelectedIndex()</c>.</summary>
    public int GetSelectedIndex() => SelectedIndex;

    /// <summary>Java <c>getNumberOfOptions()</c>.</summary>
    public int GetNumberOfOptions() => 0;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of the <c>Info*Panel</c> family initial parts: <c>InfoAssetPanel</c> 365, <c>InfoAssignmentPanel</c> 414, <c>InfoInOutPanel</c> 479.</summary>
public class InfoAssetPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoAssetPanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>saveSelectionDetail()</c>.</summary>
    public void SaveSelectionDetail()
    {
    }

    /// <summary>Java <c>zoom(int record_id)</c>.</summary>
    public void Zoom(int recordId)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>InfoAssignmentPanel</c> (414 J, partial).</summary>
public class InfoAssignmentPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoAssignmentPanel(int windowNo, int recordId = 0, string? value = null) => WindowNo = windowNo;

    /// <summary>Java <c>zoom()</c>.</summary>
    public void Zoom()
    {
    }
}

/// <summary>Port of <c>InfoPAttributeInstancePanel</c> (418 J, partial): the attribute-instance info window.</summary>
public class InfoPAttributeInstancePanel : Component.Window
{
    /// <summary>M_AttributeSetInstance_ID.</summary>
    public int M_AttributeSetInstance_ID { get; private set; }

    /// <summary>The attribute set instance name.</summary>
    public string? M_AttributeSetInstanceName { get; private set; }

    /// <summary>M_Locator_ID.</summary>
    public int M_Locator_ID { get; private set; }

    /// <summary>Cancelled (Java wasCancelled).</summary>
    public bool Cancelled { get; private set; }

    /// <summary>Java ctor.</summary>
    public InfoPAttributeInstancePanel(object? parent, string? title)
    {
        Title = title;
    }

    /// <summary>Java <c>getM_AttributeSetInstance_ID()</c>.</summary>
    public int GetM_AttributeSetInstance_ID() => M_AttributeSetInstance_ID;

    /// <summary>Java <c>getM_AttributeSetInstanceName()</c>.</summary>
    public string? GetM_AttributeSetInstanceName() => M_AttributeSetInstanceName;

    /// <summary>Java <c>getM_Locator_ID()</c>.</summary>
    public int GetM_Locator_ID() => M_Locator_ID;

    /// <summary>Java <c>wasCancelled()</c>.</summary>
    public bool WasCancelled() => Cancelled;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>InfoInOutPanel</c> (479 J, partial).</summary>
public class InfoInOutPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoInOutPanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>zoom()</c>.</summary>
    public void Zoom()
    {
    }
}
