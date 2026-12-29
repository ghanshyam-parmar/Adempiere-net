namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Checkbox</c> (124 J): enabled/text (strips '&amp;')/selected helpers.</summary>
public class Checkbox
{
    /// <summary>Java ZK <c>Component.getParent()</c>: the parent component (the list cell for a rendered check box).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>Java ZK <c>setDisabled(boolean)</c>: disables the check box when true.</summary>
    public void setDisabled(bool disabled) => Enabled = !disabled;

    /// <summary>Java ZK <c>Checkbox()</c>.</summary>
    public Checkbox()
    {
    }

    /// <summary>Java <c>Checkbox(String label)</c>: creates a checkbox with the given text.</summary>
    public Checkbox(string? label) => setText(label);

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The text.</summary>
    public string? Text { get; set; }

    /// <summary>Selected (Java isSelected -> isChecked): alias of <see cref="Checked"/> so setSelected/isSelected agree.</summary>
    public bool Selected
    {
        get => Checked;
        set => Checked = value;
    }

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Visibility (Java ZK <c>setVisible(boolean)</c>/<c>isVisible()</c>; the WAcctViewer force-post check box is
    /// shown/hidden with the re-post button).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>The tooltip text (Java ZK setTooltiptext/getTooltiptext).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? text) => Tooltiptext = text;

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setText</c>: '&amp;' removed.</summary>
    public void setText(string? label) => Text = label?.Replace("&", string.Empty);

    /// <summary>Java/ ZK <c>setLabel(String)</c>: sets the label text.</summary>
    public void setLabel(string? label) => Text = label;

    /// <summary>Java/ ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Text;

    /// <summary>Checked state (Java isChecked/setChecked).</summary>
    public bool Checked { get; set; }

    /// <summary>Java <c>isChecked()</c>.</summary>
    public bool isChecked() => Checked;

    /// <summary>Java <c>setChecked(boolean)</c>.</summary>
    public void setChecked(bool value) => Checked = value;

    /// <summary>Java <c>isSelected</c>.</summary>
    public bool isSelected() => Selected;

    /// <summary>Java <c>setSelected(boolean)</c>: alias for setChecked.</summary>
    public void setSelected(bool selected) => setChecked(selected);

    /// <summary>The old value (Java m_oldValue).</summary>
    private object? m_oldValue;

    /// <summary>Java <c>addActionListener(EventListener)</c>: the ON_CHECK listener list.</summary>
    public void addActionListener(object? listener) => ActionListeners.Add(listener);

    /// <summary>Action listeners (Java addEventListener(Events.ON_CHECK, listener)).</summary>
    public List<object?> ActionListeners { get; } = [];

    /// <summary>The registered ZK event listeners by event name (Java ZK <c>addEventListener</c>).</summary>
    private readonly Dictionary<string, List<object?>> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: records the listener under the event name
    /// (the ON_CHECK listeners are the <see cref="ActionListeners"/>).</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is null || listener is null)
        {
            return;
        }

        if (!eventListeners.TryGetValue(evt, out var list))
        {
            list = [];
            eventListeners[evt] = list;
        }

        list.Add(listener);
        if (evt == "onCheck" && !ActionListeners.Contains(listener))
        {
            ActionListeners.Add(listener);
        }
    }

    /// <summary>Java <c>getValue()</c>: Boolean.valueOf(isSelected()).</summary>
    public object getValue() => isSelected();

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public void set_oldValue() => m_oldValue = getValue();

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged()</c>.</summary>
    public bool hasChanged()
    {
        var current = getValue();
        if (m_oldValue is null)
        {
            return current is not null;
        }

        return !m_oldValue.Equals(current);
    }

    /// <summary>The name (Java ZK <c>getName()</c>/<c>setName(String)</c>; used by the payment-select AutoQuery box).</summary>
    public string? Name { get; set; }

    /// <summary>Java ZK <c>getName()</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java ZK <c>setName(String)</c>.</summary>
    public void setName(string? name) => Name = name;

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;
}
