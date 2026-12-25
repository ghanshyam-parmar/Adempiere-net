using org.adempiere.webui.editor;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Col</c> (133 J): the focusable div wrapper around an editor / component,
/// with the anchor input, read-only flag, text and text-align style.</summary>
public class Col
{
    private bool focusState;
    private WEditor? editor;
    private object? component;
    private Textbox? anchorInput;
    private string? text;
    private bool readOnlyFlag;
    private string textAlign = "text-align:";

    /// <summary>The style (Java setStyle).</summary>
    public string? Style { get; private set; }

    /// <summary>Java <c>Col()</c>.</summary>
    public Col()
    {
    }

    /// <summary>Java <c>setFocus(boolean)</c>: focus flag, style border and the anchor input focus.</summary>
    public void setFocus(bool focus)
    {
        focusState = focus;
        if (focusState)
        {
            Style = textAlign + ";border:2px solid #1f9bde;padding: 5px;";
        }
        else
        {
            Style = textAlign + ";border:0px solid;padding: 0px;";
        }

        anchorInput?.setFocus(focus);
    }

    /// <summary>Java <c>setTextAlign(String align)</c>.</summary>
    public void setTextAlign(string? align)
    {
        textAlign += align;
        Style = textAlign;
    }

    /// <summary>Java <c>hasFocus()</c>.</summary>
    public bool hasFocus() => focusState;

    /// <summary>Java <c>addEventListener(String, EventListener)</c> (ZK listener registration not ported).</summary>
    public List<object?> EventListeners { get; } = [];

    public bool addEventListener(string? evtnm, object? listener)
    {
        EventListeners.Add(listener);
        return true;
    }

    /// <summary>Java <c>setComponent(Component comp)</c>.</summary>
    public bool setComponent(object? comp)
    {
        if (comp is null)
        {
            return false;
        }

        component = comp;
        return true;
    }

    /// <summary>Java <c>setEditor(WEditor comp)</c>: set the editor's component, then the editor.</summary>
    public bool setEditor(WEditor? comp)
    {
        if (comp is null)
        {
            return false;
        }

        if (setComponent(comp))
        {
            editor = comp;
            return true;
        }

        return false;
    }

    /// <summary>Java <c>createAnchorInput()</c>: the invisible focus anchor Textbox.</summary>
    public void createAnchorInput()
    {
        anchorInput = new Textbox();
        anchorInput.setValue("");
        anchorInput.setStyle("top: -10px; opacity:0; height: 0px; width: 0px; ");
    }

    /// <summary>Java <c>setReadOnly(boolean readOnly)</c>.</summary>
    public void setReadOnly(bool readOnly) => readOnlyFlag = readOnly;

    /// <summary>Java <c>isReadOnly()</c>.</summary>
    public bool isReadOnly() => readOnlyFlag;

    /// <summary>Java <c>getAnchorInput()</c>.</summary>
    public Textbox? getAnchorInput() => anchorInput;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? getComponent() => component;

    /// <summary>Java <c>getEditor()</c>.</summary>
    public WEditor? getEditor() => editor;

    /// <summary>Java <c>getText()</c>.</summary>
    public string? getText() => text;

    /// <summary>Java <c>setText(String text)</c>.</summary>
    public void setText(string? text) => this.text = text;
}
