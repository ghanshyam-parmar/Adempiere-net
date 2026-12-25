using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WDatetimeEditor</c> (223 J, partial): date+time field editor.</summary>
public class WDatetimeEditor : WEditor
{
    private object? value;

    /// <summary>The datetime box component (Java getComponent).</summary>
    public Component.DatetimeBox? component { get; private set; }

    /// <summary>Java <c>WDatetimeEditor()</c>.</summary>
    public WDatetimeEditor() : base(null)
    {
        component = new Component.DatetimeBox();
    }

    /// <summary>Java <c>WDatetimeEditor(GridField)</c>.</summary>
    public WDatetimeEditor(GridField GridField) : base(GridField)
    {
        component = new Component.DatetimeBox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.DatetimeBox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;
}

