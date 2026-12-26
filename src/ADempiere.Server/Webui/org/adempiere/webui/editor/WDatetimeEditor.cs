using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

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

    /// <summary>The old value (Java oldValue).</summary>
    private DateTime? oldValue;

    /// <summary>Java <c>getDisplay()</c>: the datetime box text.</summary>
    public override string getDisplay() => getComponent()?.getText() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: the component's value as DateTime (null when none).</summary>
    public override object? getValue()
    {
        var componentValue = getComponent()?.getValue();
        if (componentValue is null)
        {
            return null;
        }

        return componentValue is DateTime dateTime ? dateTime : Convert.ToDateTime(componentValue);
    }

    /// <summary>Java <c>setValue(Object)</c>: null/empty clears; DateTime copies the value; else setText.</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        if (newValue is null || newValue.ToString()?.Trim().Length == 0)
        {
            oldValue = null;
            getComponent()?.setValue(null);
        }
        else if (newValue is DateTime dateTime)
        {
            //	ADEMPIERE-30: new object copy
            getComponent()?.setValue(dateTime);
            oldValue = dateTime;
        }
        else
        {
            try
            {
                getComponent()?.setText(newValue.ToString());
            }
            catch (Exception)
            {
                //	Java swallows the exception here as well
            }

            oldValue = getComponent()?.getValue() is DateTime parsed ? parsed : null;
        }
    }

    /// <summary>Java <c>isReadWrite()</c>: the component's enabled state.</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.DatetimeBox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>getPopupMenu()</c> - null (no popup menu in the base date editor).</summary>
    public override WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>onEvent(Event event)</c>: onChange/onOK read the value (the ZK Event type is not ported).</summary>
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

