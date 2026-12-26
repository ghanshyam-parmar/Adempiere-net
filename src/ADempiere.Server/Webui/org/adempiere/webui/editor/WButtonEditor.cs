using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WButtonEditor</c> (278 J, partial): the button field editor.</summary>
public class WButtonEditor : WEditor
{
    private object? value;

    /// <summary>The process id (Java getProcess_ID).</summary>
    public int Process_ID { get; set; }

    /// <summary>mandatory (Java isMandatory/setMandatory).</summary>
    public bool mandatory { get; private set; }

    /// <summary>The button component (Java getComponent).</summary>
    public Component.Button? component { get; private set; }

    /// <summary>The values (Java getValues).</summary>
    public Dictionary<string, string> Values { get; } = [];

    /// <summary>The action listeners (Java addActionListener).</summary>
    public List<org.adempiere.webui.@event.ActionListener> ActionListeners { get; } = [];

    /// <summary>Java ctor.</summary>
    public WButtonEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Button();
    }

    /// <summary>Java <c>getProcess_ID</c>.</summary>
    public int getProcess_ID() => Process_ID;

    /// <summary>Java <c>getGridField()</c>: the editor's grid field.</summary>
    public override GridField? getGridField() => gridField;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public override string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public override bool isMandatory() => mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public override void setMandatory(bool mandatory) => this.mandatory = mandatory;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public override void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Button? getComponent() => component;

    /// <summary>Java <c>getValues()</c>.</summary>
    public Dictionary<string, string> getValues() => Values;

    /// <summary>Java <c>addActionListener</c>.</summary>
    public void addActionListener(org.adempiere.webui.@event.ActionListener actionListener) => ActionListeners.Add(actionListener);

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>isReadWrite()</c> - true.</summary>
    public override bool isReadWrite() => true;

    /// <summary>Java <c>setReadWrite(boolean)</c>: sets the button enabled state.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>onEvent(Event event)</c>: button click (the ZK Event type is not ported).</summary>
    public override void onEvent(object? eventArg)
    {
    }
}
