using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Window;

/// <summary>Port of <c>org.adempiere.webui.window.ZkJRViewerProvider</c> (21 J, partial): opens the Jasper viewer window.</summary>
public class ZkJRViewerProvider
{
    /// <summary>Java <c>openViewer(JasperPrint, String)</c>: embeds a ZkJRViewer next to the desktop.</summary>
    public void OpenViewer(object? jasperPrint, string? title)
    {
        var viewer = new ZkJRViewer(jasperPrint, title);
        viewer.SetAttribute(Component.Window.MODE_KEY, Component.Window.MODE_EMBEDDED);
        viewer.SetAttribute(Component.Window.INSERT_POSITION_KEY, Component.Window.INSERT_NEXT);
        _ = viewer;
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.SimplePDFViewer</c> (59 J, partial): the PDF viewer window.</summary>
public class SimplePDFViewer : Component.Window
{
    /// <summary>The PDF input (Java InputStream -> Stream).</summary>
    public Stream? PdfInput { get; }

    /// <summary>Java ctor: title + pdf input.</summary>
    public SimplePDFViewer(string? title, Stream? pdfInput)
    {
        Title = title;
        PdfInput = pdfInput;
        Shadow = false;
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WAlertDialog</c> (84 J, partial): the alert dialog window.</summary>
public class WAlertDialog : Component.Window
{
    /// <summary>The alert text.</summary>
    public string? Text { get; }

    /// <summary>Java ctor.</summary>
    public WAlertDialog(string? text)
    {
        Title = "Note";
        Text = text;
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WContext</c> (108 J, partial): the context (settings) window.</summary>
public class WContext : Component.Window
{
    /// <summary>Java <c>WContext()</c>.</summary>
    public WContext()
    {
        Shadow = false;
    }
}

/// <summary>
/// Port of <c>org.adempiere.webui.window.ADWindow</c> (101 J, partial): the UI window wrapper (adWindowId, windowNo, title, query,
/// windowPanel). ZK component creation not ported; the fields/ctors only.
/// </summary>
public class ADWindow
{
    /// <summary>AD_Window_ID.</summary>
    public int AdWindowId { get; }

    /// <summary>The window number.</summary>
    public int WindowNo { get; set; }

    /// <summary>The title.</summary>
    public string? Title { get; set; }

    /// <summary>The query.</summary>
    public MQuery? Query { get; set; }

    /// <summary>The window panel (ADWindowPanel).</summary>
    public object? WindowPanel { get; private set; }

    /// <summary>Java ctor.</summary>
    public ADWindow(IDictionary<string, object?> ctx, int adWindowId) : this(ctx, adWindowId, null)
    {
    }

    /// <summary>Java ctor.</summary>
    public ADWindow(IDictionary<string, object?> ctx, int adWindowId, MQuery? query)
    {
        AdWindowId = adWindowId;
        Query = query;
    }
}

/// <summary>Stub for <c>org.adempiere.webui.window.ZkJRViewer</c> (the full class is 335 J; ported in a later increment).</summary>
public class ZkJRViewer
{
    private readonly Dictionary<string, object?> attributes = new();

    /// <summary>Java ctor.</summary>
    public ZkJRViewer(object? jasperPrint, string? title)
    {
        JasperPrint = jasperPrint;
        Title = title;
    }

    /// <summary>The JasperPrint.</summary>
    public object? JasperPrint { get; }

    /// <summary>The title.</summary>
    public string? Title { get; }

    /// <summary>Java <c>setAttribute(String, Object)</c>.</summary>
    public void SetAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>Java <c>getAttribute(String)</c>.</summary>
    public object? GetAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java <c>actionPerformed(Event)</c>.</summary>
    public void ActionPerformed(object? e)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

