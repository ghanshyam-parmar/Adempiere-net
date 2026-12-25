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

    /// <summary>Java <c>StatusBarPanel()</c>.</summary>
    public StatusBarPanel()
    {
    }

    /// <summary>Java <c>StatusBarPanel(boolean embedded)</c>.</summary>
    public StatusBarPanel(bool embedded)
    {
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
}
