using Component = org.adempiere.webui.component;
namespace Adempiere.Server.Webui.Window;

/// <summary>Port of <c>org.adempiere.webui.window.WStringEditorDialog</c> (120 J, partial): the string editor dialog.</summary>
public class WStringEditorDialog : Component.Window
{
    /// <summary>The text.</summary>
    public string? Text { get; private set; }

    /// <summary>Editable.</summary>
    public bool Editable { get; }

    /// <summary>Max size.</summary>
    public int MaxSize { get; }

    /// <summary>Cancelled flag (Java isCancelled).</summary>
    public bool Cancelled { get; private set; }

    /// <summary>Java ctor.</summary>
    public WStringEditorDialog(string? title, string? text, bool editable, int maxSize)
    {
        Title = title;
        Text = text;
        Editable = editable;
        MaxSize = maxSize;
    }

    /// <summary>Java <c>isCancelled()</c>.</summary>
    public bool IsCancelled() => Cancelled;

    /// <summary>Java <c>getText()</c>.</summary>
    public string? GetText() => Text;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.ZkReportViewerProvider</c> (125 J, partial): the report viewer provider.</summary>
public class ZkReportViewerProvider
{
    /// <summary>Java <c>openViewer(ReportEngine)</c>.</summary>
    public void OpenViewer(object? report)
    {
    }

    /// <summary>Java <c>openViewer(ReportEngine, Object desktop)</c>.</summary>
    public void OpenViewer(object? report, object? desktop)
    {
    }

    /// <summary>Java <c>openViewer(String title, FileInputStream input)</c>.</summary>
    public void OpenViewer(string? title, Stream? input)
    {
        _ = new SimplePDFViewer(title, input);
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WDeleteSelection</c> (139 J, partial): the delete-selection dialog.</summary>
public class WDeleteSelection
{
    /// <summary>The grid tab.</summary>
    public Compiere.Model.GridTab? Tab { get; }

    /// <summary>Java ctor.</summary>
    public WDeleteSelection(Compiere.Model.GridTab tab) => Tab = tab;

    /// <summary>Java <c>showDialog()</c>.</summary>
    public void ShowDialog()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WPreference</c> (140 J, partial): the preference popup.</summary>
public class WPreference
{
    /// <summary>Java <c>WPreference()</c>.</summary>
    public WPreference()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
