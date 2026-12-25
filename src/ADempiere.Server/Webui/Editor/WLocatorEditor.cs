using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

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
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c> - the EditorBox substitute.</summary>
    public Component.EditorBox? getComponent() => null;

    /// <summary>Java <c>getM_Locator_ID()</c>.</summary>
    public int getM_Locator_ID() => 0;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => [];
}

