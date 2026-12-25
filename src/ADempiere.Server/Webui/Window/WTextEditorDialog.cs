using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WTextEditorDialog</c> (231 J, partial): the text editor dialog.</summary>
public class WTextEditorDialog : Component.Window
{
    /// <summary>The text.</summary>
    public string? Text { get; private set; }

    /// <summary>Editable.</summary>
    public bool Editable { get; }

    /// <summary>Max size.</summary>
    public int MaxSize { get; }

    /// <summary>Whether the HTML tab is shown.</summary>
    public bool ShowHtmlTab { get; }

    /// <summary>Cancelled flag.</summary>
    public bool Cancelled { get; private set; }

    /// <summary>Java ctor (with the HTML tab flag).</summary>
    public WTextEditorDialog(string? title, string? text, bool editable, int maxSize, bool isShowHtmlTab)
    {
        Title = title;
        Text = text;
        Editable = editable;
        MaxSize = maxSize;
        ShowHtmlTab = isShowHtmlTab;
    }

    /// <summary>Java ctor (without the HTML tab flag).</summary>
    public WTextEditorDialog(string? title, string? text, bool editable, int maxSize)
        : this(title, text, editable, maxSize, false)
    {
    }

    /// <summary>Java <c>isCancelled()</c>.</summary>
    public bool isCancelled() => Cancelled;

    /// <summary>Java <c>getText()</c>.</summary>
    public string? getText() => Text;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
