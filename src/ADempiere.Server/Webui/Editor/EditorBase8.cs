using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Editor;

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
    public Component.PAttributebox GetComponent() => Component;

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
    public Component.Searchbox GetComponent() => Component;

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

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WSearchEditorAutoComplete</c> (361 J, partial): the autocomplete helper of the search editor.
/// Note: the Java class extends AutoCompleter (component package); the port's AutoCompleter is abstract without the required hooks, so the
/// port extends it as a simple subclass with the constants and overridable stubs.
/// </summary>
public class WSearchEditorAutoComplete : Component.AutoCompleter
{
    /// <summary>unaccent_string.</summary>
    public const string FUNC_unaccent_string = "unaccent_string";

    /// <summary>The editor.</summary>
    public WSearchEditor? Editor { get; }

    /// <summary>Java ctor.</summary>
    public WSearchEditorAutoComplete(WSearchEditor editor, object? lookup)
    {
        Editor = editor;
    }

    /// <summary>Java <c>updateListData()</c>.</summary>
    protected bool UpdateListData() => false;

    /// <summary>Java <c>getSelectSQL(String, List&lt;Object&gt;)</c>.</summary>
    protected string? GetSelectSQL(string? search, List<object?>? parameters) => null;
}
