namespace org.adempiere.webui.component;

/// <summary>Common surface of the component package's EditorBox subclasses (Text + the setText of the String constructors).</summary>
public abstract class EditorBox
{
    /// <summary>The text (Java getText/setText).</summary>
    public string? Text { get; set; }

    /// <summary>The text box (Java protected Textbox txt).</summary>
    public Textbox? TextBox { get; set; }

    /// <summary>The button (Java protected Button btn).</summary>
    public Button? Button { get; set; }

    /// <summary>The button image source (Java setButtonImage).</summary>
    public string? ButtonImage { get; private set; }

    /// <summary>Enabled (Java setEnabled/isEnabled).</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>The tooltip (Java setToolTipText).</summary>
    public string? ToolTipText { get; set; }

    /// <summary>Java <c>EditorBox()</c>.</summary>
    protected EditorBox()
    {
    }

    /// <summary>Java <c>EditorBox(String text)</c>.</summary>
    protected EditorBox(string text) => Text = text;

    /// <summary>Java <c>setText(String)</c>.</summary>
    public void SetText(string? text) => Text = text;

    /// <summary>Java <c>getText</c>.</summary>
    public string? GetText() => Text;

    /// <summary>Java <c>setButtonImage</c>.</summary>
    public void SetButtonImage(string? imageSrc) => ButtonImage = imageSrc;

    /// <summary>Java <c>getTextbox</c>.</summary>
    public Textbox? GetTextbox() => TextBox;

    /// <summary>Java <c>getButton</c>.</summary>
    public Button? GetButton() => Button;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>setEnabled(boolean, boolean keepButton)</c>.</summary>
    public void SetEnabled(bool enabled, bool keepButton) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setToolTipText</c>.</summary>
    public void SetToolTipText(string? tooltipText) => ToolTipText = tooltipText;
}
