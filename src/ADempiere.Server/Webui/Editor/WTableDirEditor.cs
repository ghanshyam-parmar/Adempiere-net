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
    public Component.Combobox component { get; } = new();

    /// <summary>Java <c>WTableDirEditor(GridField)</c>.</summary>
    public WTableDirEditor(GridField GridField) : base(GridField)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Combobox getComponent() => component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>dynamicDisplay()</c>.</summary>
    public void dynamicDisplay()
    {
    }
}

