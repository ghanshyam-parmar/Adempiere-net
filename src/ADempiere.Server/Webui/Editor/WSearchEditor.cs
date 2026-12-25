using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WSearchEditor</c> (1206 J, partial): the search (lookup) editor.</summary>
public class WSearchEditor : WEditor
{
    private object? value;

    /// <summary>The Searchbox component (Java getComponent).</summary>
    public Component.Searchbox Component { get; } = new();

    /// <summary>The action listeners (Java addActionListener).</summary>
    public List<org.adempiere.webui.@event.ActionListener> ActionListeners { get; } = [];

    /// <summary>Java <c>WSearchEditor(GridField)</c>.</summary>
    public WSearchEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Searchbox getComponent() => Component;

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public WEditorPopupMenu? GetPopupMenu() => null;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>addActionListener</c>.</summary>
    public void AddActionListener(org.adempiere.webui.@event.ActionListener listener) => ActionListeners.Add(listener);

    /// <summary>Java <c>actionZoom()</c>.</summary>
    public void ActionZoom()
    {
    }

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];
}

