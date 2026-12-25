using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.StatusBarPanel</c> (369 J, partial): the status bar panel.</summary>
public class StatusBarPanel : Component.Panel
{
    /// <summary>The status DB text (Java setStatusDB).</summary>
    public string? statusDB { get; private set; }

    /// <summary>The status line (Java setStatusLine).</summary>
    public string? statusLine { get; private set; }

    /// <summary>The last status line error flag.</summary>
    public bool Error { get; private set; }

    /// <summary>Java embedded.</summary>
    private bool embedded;

    /// <summary>Java infoLine text / visibility.</summary>
    public string? infoText { get; private set; }

    /// <summary>Java infoLine visibility.</summary>
    public bool infoVisible { get; private set; }

    /// <summary>Java east visibility.</summary>
    public bool eastVisible { get; private set; } = true;

    /// <summary>Java north.</summary>
    public object? north { get; private set; }

    /// <summary>Java east panel children.</summary>
    public List<object?> StatusComponents { get; } = [];

    /// <summary>Java <c>StatusBarPanel()</c>.</summary>
    public StatusBarPanel()
    {
    }

    /// <summary>Java <c>StatusBarPanel(boolean embedded)</c>.</summary>
    public StatusBarPanel(bool embedded)
    {
        this.embedded = embedded;
    }

    /// <summary>Java <c>setStatusDB(String)</c>.</summary>
    public void setStatusDB(string? text) => statusDB = text;

    /// <summary>Java <c>setStatusDB(String, DataStatusEvent)</c>.</summary>
    public void setStatusDB(string? text, object? dse) => statusDB = text;

    /// <summary>Java <c>setStatusLine(String)</c>.</summary>
    public void setStatusLine(string? text) => statusLine = text;

    /// <summary>Java <c>setStatusLine(String, boolean error)</c>.</summary>
    public void setStatusLine(string? text, bool error)
    {
        statusLine = text;
        Error = error;
    }

    /// <summary>Java <c>setStatusLine(String, boolean, boolean)</c>.</summary>
    public void setStatusLine(string? text, bool error, bool showPopup)
    {
        statusLine = text;
        Error = error;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>addStatusComponent(Component component)</c>: appends to the east (status) area.</summary>
    public void addStatusComponent(object? component) => StatusComponents.Add(component);

    /// <summary>Java <c>setInfo(String text)</c>: sets the info line text/visibility when not embedded.</summary>
    public void setInfo(string? text)
    {
        if (!embedded)
        {
            infoText = text ?? string.Empty;
            infoVisible = !string.IsNullOrWhiteSpace(text);
        }
    }

    /// <summary>Java <c>setEastVisibility(boolean visible)</c>.</summary>
    public void setEastVisibility(bool visible) => eastVisible = visible;

    /// <summary>Java <c>setNorth(North n)</c>.</summary>
    public void setNorth(object? n) => north = n;

    /// <summary>Java <c>onPageDetached(Page page)</c>: detaches the popup (no ZK page in the port).</summary>
    public void onPageDetached(object? page)
    {
    }
}
