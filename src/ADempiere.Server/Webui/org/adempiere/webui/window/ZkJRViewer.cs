using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Stub for <c>org.adempiere.webui.window.ZkJRViewer</c> (the full class is 335 J; ported in a later increment).</summary>
public class ZkJRViewer
{
    private readonly Dictionary<string, object?> attributes = new();

    /// <summary>Java ctor.</summary>
    public ZkJRViewer(object? jasperPrint, string? title)
    {
        this.jasperPrint = jasperPrint;
        Title = title;
    }

    /// <summary>The jasperPrint.</summary>
    public object? jasperPrint { get; }

    /// <summary>The title.</summary>
    public string? Title { get; }

    /// <summary>Java <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>Java <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java <c>actionPerformed(Event)</c>.</summary>
    public void actionPerformed(object? e)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
