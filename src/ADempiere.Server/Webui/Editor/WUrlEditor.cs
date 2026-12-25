using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WUrlEditor</c> (173 J, partial): URL editor.</summary>
public class WUrlEditor : WEditor
{
    private object? value = null;

    /// <summary>The Urlbox component (Java getComponent).</summary>
    public Component.Urlbox? component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WUrlEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Urlbox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Urlbox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;
}

