using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WFileDirectoryEditor</c> (122 J, partial): file directory editor.</summary>
public class WFileDirectoryEditor : WEditor
{
    private object? value = null;

    /// <summary>The FilenameBox component (Java getComponent).</summary>
    public Component.FilenameBox? component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WFileDirectoryEditor(GridField GridField) : base(GridField)
    {
        component = new Component.FilenameBox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.FilenameBox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;
}

