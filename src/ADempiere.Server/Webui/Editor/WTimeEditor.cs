using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WTimeEditor</c> (219 J, partial): time field editor.</summary>
public class WTimeEditor : WEditor
{
    private object? value;

    /// <summary>The component (Java Timebox; the component package has no Timebox type yet - object).</summary>
    public object? component { get; private set; }

    /// <summary>Java <c>WTimeEditor()</c>.</summary>
    public WTimeEditor() : base(null)
    {
    }

    /// <summary>Java <c>WTimeEditor(GridField)</c>.</summary>
    public WTimeEditor(GridField GridField) : base(GridField)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;
}

