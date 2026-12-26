using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WBinaryEditor</c> (144 J): binary field editor over a Button.</summary>
public class WBinaryEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    /// <summary>Java m_mandatory.</summary>
    private bool m_mandatory;

    /// <summary>Java m_data.</summary>
    private object? m_data;

    /// <summary>The button component (Java getComponent).</summary>
    public Component.Button? component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WBinaryEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Button();
        init();
    }

    /// <summary>Java <c>init()</c>: sets the label, the button text and tooltip.</summary>
    private void init()
    {
        label = new Component.Label();
        label.setValue(" ");
        getComponent()?.setLabel("-");
        getComponent()?.setTooltiptext(gridField?.GetDescription());
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public override string getDisplay() => getComponent()?.getLabel() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => m_data;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public override bool isMandatory() => m_mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public override void setMandatory(bool mandatory) => m_mandatory = mandatory;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Button? getComponent() => component;

    /// <summary>Java <c>isReadWrite()</c>.</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>setValue(Object)</c>: null shows "-", a byte[] shows "#length", otherwise the simple type name.</summary>
    public override void setValue(object? value)
    {
        m_data = value;
        if (m_data == null)
        {
            getComponent()?.setLabel("-");
        }
        else
        {
            string text;
            if (m_data is byte[] bb)
            {
                text = "#" + bb.Length;
            }
            else
            {
                text = m_data.GetType().Name;
                var index = text.LastIndexOf('.');
                if (index != -1)
                {
                    text = text.Substring(index + 1);
                }
            }

            getComponent()?.setLabel(text);
        }
    }

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>onEvent(Event event)</c>: onClick opens WMediaDialog; when changed, fires a ValueChangeEvent and
    /// stores the new data. The ZK Event is not ported; the event name is passed as a string.</summary>
    public override void onEvent(object? eventArg)
    {
        if (eventArg is string eventName && eventName == "onClick")
        {
            var dialog = new org.adempiere.webui.window.WMediaDialog(gridField?.GetHeader(), m_data);
            if (!dialog.isCancel() && dialog.isChange())
            {
                var oldValue = m_data;
                var newValue = dialog.getData();
                if (oldValue != null && newValue != null && oldValue.Equals(newValue))
                {
                    return;
                }

                if (oldValue == null && newValue == null)
                {
                    return;
                }

                fireValueChange(new ValueChangeEvent(this, getColumnName(), newValue, oldValue));
                setValue(newValue);
            }
        }
    }
}
