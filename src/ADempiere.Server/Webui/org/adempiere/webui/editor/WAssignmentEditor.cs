using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WAssignmentEditor</c> (166 J, partial): resource assignment editor.</summary>
public class WAssignmentEditor : WEditor
{
    private object? value = null;

    /// <summary>The EditorBox component (Java getComponent).</summary>
    public Component.EditorBox? component { get; } = null;

    /// <summary>Java ctor.</summary>
    public WAssignmentEditor(GridField GridField) : base(GridField)
    {
    }

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.EditorBox? getComponent() => component;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public override string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public override void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>isReadWrite()</c>: the component's enabled state.</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>onEvent(Event event)</c>.</summary>
    public override void onEvent(object? eventArg)
    {
    }
}

