using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WSearchEditor</c> (1206 J, partial): the search (lookup) editor.</summary>
public class WSearchEditor : WEditor
{
    private object? value;

    /// <summary>The Searchbox component (Java getComponent).</summary>
    public Component.Searchbox component { get; } = new();

    /// <summary>The action listeners (Java addActionListener).</summary>
    public List<org.adempiere.webui.@event.ActionListener> ActionListeners { get; } = [];

    /// <summary>Java <c>WSearchEditor(GridField)</c>.</summary>
    public WSearchEditor(GridField GridField) : base(GridField)
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Searchbox getComponent() => component;

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>setValue(Object)</c>: store the value and show the lookup display text (leading '_' stripped).</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        var lookup = gridField?.GetLookup();
        if (newValue is not null && newValue.ToString() is { Length: > 0 })
        {
            var text = lookup?.GetDisplay(newValue) ?? newValue.ToString();
            if (text is not null && text.StartsWith("_", StringComparison.Ordinal))
            {
                text = text[1..];
            }

            getComponent().setText(text);
        }
        else
        {
            getComponent().setText(string.Empty);
        }
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>getDisplay()</c>: the component text.</summary>
    public override string getDisplay() => getComponent().getText() ?? string.Empty;

    /// <summary>Java <c>addActionListener</c>.</summary>
    public void addActionListener(org.adempiere.webui.@event.ActionListener listener) => ActionListeners.Add(listener);

    /// <summary>Java <c>actionZoom()</c>: AEnv.actionZoom(m_lookup, getValue()).</summary>
    public void actionZoom() => org.adempiere.webui.apps.AEnv.actionZoom(gridField?.GetLookup(), getValue());

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;
}

