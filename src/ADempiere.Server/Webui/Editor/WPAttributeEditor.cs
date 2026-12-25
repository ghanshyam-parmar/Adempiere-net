using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WPAttributeEditor</c> (457 J, partial): the product-attribute lookup editor.</summary>
public class WPAttributeEditor : WEditor
{
    private object? value;
    private object? oldValue;

    /// <summary>The PAttributebox component (Java getComponent).</summary>
    public Component.PAttributebox Component { get; } = new();

    /// <summary>Java <c>WPAttributeEditor(GridTab, GridField)</c>.</summary>
    public WPAttributeEditor(GridTab gridTab, GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.PAttributebox getComponent() => Component;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getAttributeWhere()</c>.</summary>
    public string? getAttributeWhere() => null;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => [];

    /// <summary>Java <c>actionZoom()</c>.</summary>
    public void actionZoom()
    {
    }

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public void set_oldValue() => oldValue = value;

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public object? get_oldValue() => oldValue;

    /// <summary>Java <c>hasChanged()</c>.</summary>
    public bool hasChanged() => !Equals(oldValue, value);
}

