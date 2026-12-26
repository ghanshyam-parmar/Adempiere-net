using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WDateEditor</c> (264 J, partial): date field editor.</summary>
public class WDateEditor : WEditor
{
    private object? value;

    /// <summary>The date box component (Java getComponent).</summary>
    public Component.Datebox? component { get; private set; }

    /// <summary>Java <c>WDateEditor()</c>.</summary>
    public WDateEditor() : base(null)
    {
        component = new Component.Datebox();
    }

    /// <summary>Java <c>WDateEditor(GridField)</c>.</summary>
    public WDateEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Datebox();
    }

    /// <summary>Java <c>WDateEditor(String columnName, boolean mandatory, boolean readOnly, boolean updateable,
    /// String title)</c>: the form-field constructor (no grid field).</summary>
    public WDateEditor(string columnName, bool mandatory, bool readOnly, bool updateable, string? title)
        : base(new Component.Datebox(), columnName, title, null, mandatory, readOnly, updateable)
    {
        component = (Component.Datebox?)m_component ?? new Component.Datebox();
    }

    /// <summary>The old value (Java oldValue).</summary>
    private DateTime? oldValue;

    /// <summary>Java Object m_oldValue (for hasChanged).</summary>
    private object? m_oldValue;

    /// <summary>Java popupMenu (WEditorPopupMenu).</summary>
    public WEditorPopupMenu? popupMenu { get; set; }

    /// <summary>Java <c>getDisplay()</c>: the date box text.</summary>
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

    /// <summary>Java <c>setValue(Object)</c>.</summary>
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
    public override Component.Datebox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => popupMenu;

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public override void set_oldValue() => m_oldValue = getValue();

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public override object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged()</c>: true when the current value differs from the stored old value.</summary>
    public override bool hasChanged()
    {
        var current = getValue();
        if (current is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>Java <c>onEvent(Event event)</c>: onChange / onOK read the date box value and fire the value change event.
    /// The ZK Event type is not ported.</summary>
    public override void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: CHANGE_LOG_EVENT opens the record info.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            _ = new org.adempiere.webui.window.WRecordInfo(gridField);
        }
    }
}
