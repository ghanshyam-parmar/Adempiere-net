using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WTimeEditor</c> (219 J, partial): time field editor.</summary>
public class WTimeEditor : WEditor
{
    private object? value;

    /// <summary>The component (Java Timebox; the Component package has no Timebox type yet - object).</summary>
    public object? Component { get; private set; }

    /// <summary>Java <c>WTimeEditor()</c>.</summary>
    public WTimeEditor() : base(null)
    {
    }

    /// <summary>Java <c>WTimeEditor(GridField)</c>.</summary>
    public WTimeEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? GetComponent() => Component;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WDatetimeEditor</c> (223 J, partial): date+time field editor.</summary>
public class WDatetimeEditor : WEditor
{
    private object? value;

    /// <summary>The datetime box component (Java getComponent).</summary>
    public Component.DatetimeBox? Component { get; private set; }

    /// <summary>Java <c>WDatetimeEditor()</c>.</summary>
    public WDatetimeEditor() : base(null)
    {
        Component = new Component.DatetimeBox();
    }

    /// <summary>Java <c>WDatetimeEditor(GridField)</c>.</summary>
    public WDatetimeEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.DatetimeBox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.DatetimeBox? GetComponent() => Component;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WAccountEditor</c> (227 J, partial): account field editor.</summary>
public class WAccountEditor : WEditor
{
    private object? value;

    /// <summary>The combination box component (Java getComponent).</summary>
    public Component.Combinationbox? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WAccountEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Combinationbox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Combinationbox? GetComponent() => Component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];
}

/// <summary>Port of <c>org.adempiere.webui.editor.WRadioEditor</c> (171 J, partial): radio field editor.</summary>
public class WRadioEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (ON_CHECK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onCheck"];

    private object? value;

    /// <summary>The radio component (Java getComponent).</summary>
    public Component.Radio? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WRadioEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Radio();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Radio? GetComponent() => Component;
}
