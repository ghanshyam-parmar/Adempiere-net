using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WNumberEditor</c> (234 J, partial): number field editor.</summary>
public class WNumberEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (ON_CHANGE, ON_OK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>MAX_DISPLAY_LENGTH.</summary>
    public const int MAX_DISPLAY_LENGTH = 35;

    /// <summary>MIN_DISPLAY_LENGTH.</summary>
    public const int MIN_DISPLAY_LENGTH = 11;

    private object? value;

    /// <summary>Java int displayType: the display type the number format/integral state follows.</summary>
    private int displayType = Compiere.Util.DisplayType.Number;

    /// <summary>The number box component (Java getComponent).</summary>
    public Component.NumberBox? component { get; private set; }

    /// <summary>Java <c>WNumberEditor()</c>.</summary>
    public WNumberEditor() : base(null)
    {
        component = new Component.NumberBox(false);
    }

    /// <summary>Java <c>WNumberEditor(GridField)</c>.</summary>
    public WNumberEditor(GridField? GridField) : base(GridField)
    {
        component = new Component.NumberBox(false);
    }

    /// <summary>Java <c>WNumberEditor(GridField, boolean integral)</c>.</summary>
    public WNumberEditor(GridField? GridField, bool integral) : base(GridField)
    {
        component = new Component.NumberBox(integral);
        displayType = integral ? Compiere.Util.DisplayType.Integer : Compiere.Util.DisplayType.Number;
    }

    /// <summary>Java <c>WNumberEditor(String columnName, boolean mandatory, boolean readonly, boolean updateable,
    /// int displayType, String title)</c>: form constructor; the NumberBox is integral for DisplayType.Integer and the
    /// base WEditor form constructor builds the label from title and applies the read-write state.</summary>
    public WNumberEditor(string columnName, bool mandatory, bool readOnly, bool updateable, int displayType,
        string? title)
        : base(new Component.NumberBox(displayType == Compiere.Util.DisplayType.Integer), columnName, title, null,
            mandatory, readOnly, updateable)
    {
        component = (Component.NumberBox?)m_component ?? new Component.NumberBox(displayType == Compiere.Util.DisplayType.Integer);
        this.displayType = Compiere.Util.DisplayType.IsNumeric(displayType) ? displayType : Compiere.Util.DisplayType.Number;
        setReadWrite(!(readOnly || !updateable));
    }

    /// <summary>The old value (Java oldValue: BigDecimal).</summary>
    private decimal? oldValue;

    /// <summary>Java <c>getDisplay()</c>: the number box text.</summary>
    public override string getDisplay() => getComponent()?.getText() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: the number box value.</summary>
    public override object? getValue() => getComponent()?.getValue();

    /// <summary>Java <c>setValue(Object)</c>: java.math.BigDecimal oldValue conversion, then component.setValue.</summary>
    public override void setValue(object? newValue)
    {
        if (newValue is null)
        {
            oldValue = null;
        }
        else if (newValue is decimal decValue)
        {
            oldValue = decValue;
        }
        else if (newValue is IConvertible)
        {
            oldValue = Convert.ToDecimal(newValue);
        }
        else
        {
            oldValue = decimal.TryParse(newValue.ToString(), System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
        }

        value = newValue;
        getComponent()?.setValue(oldValue);
    }

    /// <summary>Java <c>isReadWrite()</c>: the component's enabled state.</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.NumberBox? getComponent() => component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>onEvent(Event event)</c>: onChange/onOK read the number (the ZK Event type is not ported).</summary>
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
