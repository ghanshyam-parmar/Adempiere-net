using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WTimeEditor</c> (219 J, partial): time field editor.</summary>
public class WTimeEditor : WEditor
{
    private object? value;

    /// <summary>The time box component (Java getComponent: the ZK Timebox substitute).</summary>
    public Component.Timebox? component { get; private set; }

    /// <summary>The old value (Java oldValue).</summary>
    private DateTime? oldValue;

    /// <summary>Java <c>WTimeEditor()</c>.</summary>
    public WTimeEditor() : base(null)
    {
        component = new Component.Timebox();
    }

    /// <summary>Java <c>WTimeEditor(GridField)</c>.</summary>
    public WTimeEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Timebox();
    }

    /// <summary>Java <c>getDisplay()</c>: the time box text.</summary>
    public override string getDisplay() => getComponent()?.getText() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: the component value as DateTime (null when none).</summary>
    public override object? getValue()
    {
        var componentValue = getComponent()?.getValue();
        if (componentValue is null)
        {
            return null;
        }

        return componentValue is DateTime dateTime ? dateTime : Convert.ToDateTime(componentValue);
    }

    /// <summary>Java <c>setValue(Object)</c>: null clears; DateTime sets the value; anything else is logged and ignored.</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        if (newValue is null)
        {
            oldValue = null;
            getComponent()?.setValue(null);
        }
        else if (newValue is DateTime dateTime)
        {
            getComponent()?.setValue(dateTime);
            oldValue = dateTime;
        }
        else
        {
            //	Java: logger.log(Level.SEVERE, "New field value is not of type timestamp");
            Console.Error.WriteLine("[WTimeEditor] New field value is not of type timestamp");
        }
    }

    /// <summary>Java <c>isReadWrite()</c>: !isReadonly().</summary>
    public override bool isReadWrite() => !(getComponent()?.isReadonly() ?? false);

    /// <summary>Java <c>setReadWrite(boolean)</c>: setReadonly(!readWrite).</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setReadonly(!readWrite);

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Timebox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>fillHorizontal()</c>: the editor fills its container (the ZK layout is not ported).</summary>
    public override void fillHorizontal()
    {
    }

    /// <summary>Java <c>getPopupMenu()</c> - null (no popup menu).</summary>
    public override WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>onEvent(Event event)</c>: onChange/onOK read the time (the ZK Event type is not ported).</summary>
    public override void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: change log action.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            _ = new org.adempiere.webui.window.WRecordInfo(gridField);
        }
    }
}

