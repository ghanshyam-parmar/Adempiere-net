namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Col</c> (133 J, partial): the text/align/focus parts of the Div-based grid column.</summary>
public class Col
{
    /// <summary>The text.</summary>
    public string? Text { get; set; }

    /// <summary>Read-only.</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>The text-align style prefix (Java textAlign = "text-align:").</summary>
    public string textAlignPrefix { get; private set; } = "text-align:";

    /// <summary>The aligned value (Java setTextAlign).</summary>
    public string? textAlign { get; private set; }

    /// <summary>The focus flag.</summary>
    public bool hasFocus { get; private set; }

    /// <summary>Java <c>setFocus(boolean)</c>.</summary>
    public void setFocus(bool focus) => hasFocus = focus;

    /// <summary>Java <c>hasFocus()</c>.</summary>
    public bool hasFocusMethod() => hasFocus;

    /// <summary>Java <c>setTextAlign(String align)</c>.</summary>
    public void setTextAlign(string? align) => textAlign = align;
}
