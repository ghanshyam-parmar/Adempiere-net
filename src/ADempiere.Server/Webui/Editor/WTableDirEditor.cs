using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WTableDirEditor</c> (470 J, partial): the table-direct lookup editor.</summary>
public class WTableDirEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (ON_SELECT).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onSelect"];

    private object? value;

    /// <summary>The combobox component (Java getComponent).</summary>
    public Component.Combobox Component { get; } = new();

    /// <summary>Java <c>WTableDirEditor(GridField)</c>.</summary>
    public WTableDirEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Combobox getComponent() => Component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>dynamicDisplay()</c>.</summary>
    public void DynamicDisplay()
    {
    }
}

