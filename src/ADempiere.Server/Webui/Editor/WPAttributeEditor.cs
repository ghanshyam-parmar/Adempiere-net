using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WPAttributeEditor</c> (457 J, partial): the product-attribute lookup editor.</summary>
public class WPAttributeEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (Events.ON_CLICK, ON_CHANGE, ON_OK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    private object? value;
    private object? oldValue;
    private string? attributeWhere = null;

    /// <summary>The PAttributebox component (Java getComponent).</summary>
    public Component.PAttributebox component { get; } = new();

    /// <summary>Java <c>WPAttributeEditor(GridTab, GridField)</c>.</summary>
    public WPAttributeEditor(GridTab gridTab, GridField GridField) : base(GridField)
    {
    }

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.PAttributebox getComponent() => component;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getAttributeWhere()</c>.</summary>
    public string? getAttributeWhere() => attributeWhere;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;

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


