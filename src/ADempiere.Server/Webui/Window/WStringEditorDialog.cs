using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.window;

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
