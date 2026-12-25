using Component = org.adempiere.webui.component;
using Compiere.Model;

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
    public Component.Checkbox? getComponent() => component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;
}

