namespace org.adempiere.webui.component;

/// <summary>Common surface of the component package's EditorBox subclasses (Text + the setText of the String constructors).</summary>
public class EditorBox : HtmlBasedComponent
{
    /// <summary>The text (Java getText/setText).</summary>
    public string? Text { get; set; }

    /// <summary>The text box (Java protected Textbox txt).</summary>
    public Textbox? textBox { get; set; }

    /// <summary>The button (Java protected Button btn).</summary>
    public Button? Button { get; set; }

    /// <summary>The button image source (Java setButtonImage).</summary>
    public string? buttonImage { get; private set; }

    /// <summary>Enabled (Java setEnabled/isEnabled).</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>The tooltip (Java setToolTipText).</summary>
    public string? toolTipText { get; set; }

    /// <summary>Java <c>EditorBox()</c>.</summary>
    public EditorBox()
    {
    }

    /// <summary>Java <c>EditorBox(String text)</c>.</summary>
    public EditorBox(string text) => Text = text;

    /// <summary>Java <c>setText(String)</c>.</summary>
    public void setText(string? text) => Text = text;

    /// <summary>Java <c>getText</c>.</summary>
    public string? getText() => Text;

    /// <summary>Java <c>setButtonImage</c>.</summary>
    public void setButtonImage(string? imageSrc) => buttonImage = imageSrc;

    /// <summary>Java <c>getTextbox</c>.</summary>
    public Textbox? getTextbox() => textBox;

    /// <summary>Java <c>getButton</c>.</summary>
    public Button? getButton() => Button;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>setEnabled(boolean, boolean keepButton)</c>.</summary>
    public void setEnabled(bool enabled, bool keepButton) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setToolTipText</c>.</summary>
    public void setToolTipText(string? tooltipText) => toolTipText = tooltipText;

    /// <summary>The context popup id (Java ZK <c>getContext()</c>/<c>setContext(String)</c>).</summary>
    public string? Context { get; private set; }

    /// <summary>Java ZK <c>setContext(String)</c>.</summary>
    public void setContext(string? context) => Context = context;

    /// <summary>Java ZK <c>getContext()</c>.</summary>
    public string? getContext() => Context;

    /// <summary>The focus flag (Java ZK <c>setFocus(boolean)</c>).</summary>
    public bool infocus { get; private set; }

    /// <summary>Java ZK <c>setFocus(boolean)</c>: focus flag (and the anchor text box when present).</summary>
    public void setFocus(bool focus)
    {
        infocus = focus;
        textBox?.setFocus(focus);
    }

    private readonly Dictionary<string, object?> m_eventListeners = [];

    private readonly List<object?> m_propertyChangeListeners = [];

    /// <summary>Java <c>addEventListener(String evtnm, EventListener listener)</c>: registers a component event listener.</summary>
    public new bool addEventListener(string? evtnm, object? listener)
    {
        if (evtnm is null || listener is null)
        {
            return false;
        }

        m_eventListeners[evtnm] = listener;
        return true;
    }

    /// <summary>Java <c>addPropertyChangeListener(PropertyChangeListener l)</c>.</summary>
    public void addPropertyChangeListener(object? l)
    {
        if (l is not null && !m_propertyChangeListeners.Contains(l))
        {
            m_propertyChangeListeners.Add(l);
        }
    }
}
