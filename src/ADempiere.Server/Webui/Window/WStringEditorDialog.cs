using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WStringEditorDialog</c> (120 J, partial): the string editor dialog.</summary>
public class WStringEditorDialog : Component.Window
{
    /// <summary>The text.</summary>
    public string? Text { get; private set; }

    /// <summary>editable.</summary>
    public bool editable { get; }

    /// <summary>Max size.</summary>
    public int maxSize { get; }

    /// <summary>cancelled flag (Java isCancelled).</summary>
    public bool cancelled { get; private set; }

    /// <summary>Java ctor.</summary>
    public WStringEditorDialog(string? title, string? text, bool editable, int maxSize)
    {
        Title = title;
        Text = text;
        this.editable = editable;
        this.maxSize = maxSize;
    }

    /// <summary>Java <c>isCancelled()</c>.</summary>
    public bool isCancelled() => cancelled;

    /// <summary>Java <c>getText()</c>.</summary>
    public string? getText() => Text;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
