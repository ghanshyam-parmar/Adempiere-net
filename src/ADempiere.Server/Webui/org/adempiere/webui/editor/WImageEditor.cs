using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WImageEditor</c> (174 J, partial): image editor.</summary>
public class WImageEditor : WEditor
{
    private object? value = null;

    /// <summary>The image component (Java Image; no Image component class in the port - object).</summary>
    public object? component { get; private set; }

    /// <summary>mandatory (Java isMandatory/setMandatory).</summary>
    public bool mandatory { get; private set; }

    /// <summary>Java ctor.</summary>
    public WImageEditor(GridField GridField) : base(GridField)
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override object? getComponent() => component;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public override string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public override bool isMandatory() => mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public override void setMandatory(bool mandatory) => this.mandatory = mandatory;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>isReadWrite()</c> - true.</summary>
    public override bool isReadWrite() => true;

    /// <summary>Java <c>setReadWrite(boolean)</c>: sets the component enabled state.</summary>
    public override void setReadWrite(bool readWrite)
    {
        if (component is Component.Button button)
        {
            button.setEnabled(readWrite);
        }
    }

    /// <summary>Java <c>setValue(Object value)</c>.</summary>
    public override void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>onEvent(Event event)</c>: opens the image dialog (the ZK Event type is not ported).</summary>
    public override void onEvent(object? eventArg)
    {
    }
}

