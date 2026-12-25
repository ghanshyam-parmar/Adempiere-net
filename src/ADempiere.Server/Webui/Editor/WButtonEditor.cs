using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WButtonEditor</c> (278 J, partial): the button field editor.</summary>
public class WButtonEditor : WEditor
{
    private object? value;

    /// <summary>The process id (Java getProcess_ID).</summary>
    public int Process_ID { get; set; }

    /// <summary>Mandatory (Java isMandatory/setMandatory).</summary>
    public bool Mandatory { get; private set; }

    /// <summary>The button component (Java getComponent).</summary>
    public Component.Button? Component { get; private set; }

    /// <summary>The values (Java getValues).</summary>
    public Dictionary<string, string> Values { get; } = [];

    /// <summary>The action listeners (Java addActionListener).</summary>
    public List<org.adempiere.webui.@event.ActionListener> ActionListeners { get; } = [];

    /// <summary>Java ctor.</summary>
    public WButtonEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Button();
    }

    /// <summary>Java <c>getProcess_ID</c>.</summary>
    public int getProcess_ID() => Process_ID;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool isMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public void setMandatory(bool mandatory) => Mandatory = mandatory;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Button? getComponent() => Component;

    /// <summary>Java <c>getValues()</c>.</summary>
    public Dictionary<string, string> getValues() => Values;

    /// <summary>Java <c>addActionListener</c>.</summary>
    public void addActionListener(org.adempiere.webui.@event.ActionListener actionListener) => ActionListeners.Add(actionListener);

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => [];
}

