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
    public Component.Checkbox? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WYesNoEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Checkbox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue() switch
    {
        bool b => b ? "Y" : "N",
        null => string.Empty,
        _ => GetValue()!.ToString() ?? string.Empty,
    };

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Checkbox? getComponent() => Component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => LISTENER_EVENTS;
}

