using Component = org.adempiere.webui.component;
using Compiere.Model;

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

    /// <summary>The old value (Java oldValue).</summary>
    private DateTime? oldValue;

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
    public Component.Datebox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;
}

