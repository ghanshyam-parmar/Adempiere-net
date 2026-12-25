using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Editor;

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
    public Component.Checkbox? GetComponent() => Component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => LISTENER_EVENTS;
}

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

    /// <summary>The number box component (Java getComponent).</summary>
    public Component.NumberBox? Component { get; private set; }

    /// <summary>Java <c>WNumberEditor()</c>.</summary>
    public WNumberEditor() : base(null)
    {
        Component = new Component.NumberBox(false);
    }

    /// <summary>Java <c>WNumberEditor(GridField)</c>.</summary>
    public WNumberEditor(GridField? gridField) : base(gridField)
    {
        Component = new Component.NumberBox(false);
    }

    /// <summary>Java <c>WNumberEditor(GridField, boolean integral)</c>.</summary>
    public WNumberEditor(GridField? gridField, bool integral) : base(gridField)
    {
        Component = new Component.NumberBox(integral);
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.NumberBox? GetComponent() => Component;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WDateEditor</c> (264 J, partial): date field editor.</summary>
public class WDateEditor : WEditor
{
    private object? value;

    /// <summary>The date box component (Java getComponent).</summary>
    public Component.Datebox? Component { get; private set; }

    /// <summary>Java <c>WDateEditor()</c>.</summary>
    public WDateEditor() : base(null)
    {
        Component = new Component.Datebox();
    }

    /// <summary>Java <c>WDateEditor(GridField)</c>.</summary>
    public WDateEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Datebox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Datebox? GetComponent() => Component;
}
