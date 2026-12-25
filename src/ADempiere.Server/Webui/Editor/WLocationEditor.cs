using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WLocationEditor</c> (262 J, partial): the location field editor.</summary>
public class WLocationEditor : WEditor
{
    private object? value;

    /// <summary>The location box component (Java getComponent).</summary>
    public Component.Locationbox? component { get; private set; }

    /// <summary>Java <c>WLocationEditor(GridField)</c>.</summary>
    public WLocationEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Locationbox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Locationbox? getComponent() => component;

    /// <summary>Java <c>getC_Location_ID()</c>.</summary>
    public int getC_Location_ID() => 0;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;
}

