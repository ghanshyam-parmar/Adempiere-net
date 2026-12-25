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
    public WEditorPopupMenu? GetPopupMenu() => null;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.PAttributebox getComponent() => Component;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getAttributeWhere()</c>.</summary>
    public string? GetAttributeWhere() => null;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];

    /// <summary>Java <c>actionZoom()</c>.</summary>
    public void ActionZoom()
    {
    }

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public void Set_oldValue() => oldValue = value;

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public object? Get_oldValue() => oldValue;

    /// <summary>Java <c>hasChanged()</c>.</summary>
    public bool HasChanged() => !Equals(oldValue, value);
}

