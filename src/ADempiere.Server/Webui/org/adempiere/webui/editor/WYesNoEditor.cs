using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WYesNoEditor</c> (175 J, partial): yes/no field editor.</summary>
public class WYesNoEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (Events.ON_CHECK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onCheck"];

    private object? value;

    /// <summary>The checkbox component (Java getComponent).</summary>
    public Component.Checkbox? component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WYesNoEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Checkbox();
    }

    /// <summary>Java <c>WYesNoEditor(String columnName, String label, String description, boolean mandatory,
    /// boolean readonly, boolean updateable)</c>: form constructor. The base WEditor form constructor builds the label
    /// component; as in Java <c>init()</c> the label text moves onto the checkbox and the label is cleared.</summary>
    public WYesNoEditor(string columnName, string? label, string? description, bool mandatory, bool readOnly,
        bool updateable)
        : base(new Component.Checkbox(), columnName, label, description, mandatory, readOnly, updateable)
    {
        component = (Component.Checkbox?)m_component ?? new Component.Checkbox();
        getComponent()?.setText(getLabel()?.getValue());
        getLabel()?.setValue("");
        setReadWrite(!(readOnly || !updateable));
    }

    /// <summary>The old value (Java Boolean oldValue).</summary>
    private bool oldValue;

    /// <summary>Java <c>getDisplay()</c>: Y/N translated.</summary>
    public override string getDisplay()
    {
        var display = getComponent()?.isChecked() == true ? "Y" : "N";
        return Compiere.Util.Msg.Translate(Compiere.Util.Env.GetCtx(), display);
    }

    /// <summary>Java <c>getValue()</c>: the checked state.</summary>
    public override object? getValue() => getComponent()?.isChecked() ?? false;

    /// <summary>Java <c>setValue(Object)</c>: null/bool or "Y"/"N" strings; unknown types log and uncheck.</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        if (newValue is null || newValue is bool)
        {
            var val = newValue is bool b && b;
            getComponent()?.setChecked(val);
            oldValue = val;
        }
        else if (newValue is string text)
        {
            var val = text == "Y";
            getComponent()?.setChecked(val);
            oldValue = val;
        }
        else
        {
            Console.Error.WriteLine("[WYesNoEditor] New field value of unknown type, Type: " + newValue.GetType() + ", Value: " + newValue);
            getComponent()?.setChecked(false);
        }
    }

    /// <summary>Java <c>isReadWrite()</c>: the component's enabled state.</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Checkbox? getComponent() => component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>onEvent(Event event)</c>: onChange of the checkbox (the ZK Event type is not ported).</summary>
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

    /// <summary>Java <c>propertyChange(PropertyChangeEvent evt)</c>: GridField property change sets the value.</summary>
    public override void propertyChange(object? evt)
    {
        if (evt is System.ComponentModel.PropertyChangedEventArgs args && args.PropertyName == GridField.PROPERTY)
        {
            setValue(getValue());
        }
    }
}
