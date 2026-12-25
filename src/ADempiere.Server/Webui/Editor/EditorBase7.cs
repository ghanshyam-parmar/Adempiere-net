using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Editor;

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
    public Component.Combobox GetComponent() => Component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>dynamicDisplay()</c>.</summary>
    public void DynamicDisplay()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.editor.WLocatorEditor</c> (526 J, partial): the locator lookup editor.</summary>
public class WLocatorEditor : WEditor
{
    private object? value;

    /// <summary>Java <c>WLocatorEditor()</c>.</summary>
    public WLocatorEditor() : base(null)
    {
    }

    /// <summary>Java <c>WLocatorEditor(GridField)</c>.</summary>
    public WLocatorEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c> - the EditorBox substitute.</summary>
    public Component.EditorBox? GetComponent() => null;

    /// <summary>Java <c>getM_Locator_ID()</c>.</summary>
    public int GetM_Locator_ID() => 0;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];
}
