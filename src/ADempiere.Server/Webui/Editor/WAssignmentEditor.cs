using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WAssignmentEditor</c> (166 J, partial): resource assignment editor.</summary>
public class WAssignmentEditor : WEditor
{
    private object? value = null;

    /// <summary>The EditorBox component (Java getComponent).</summary>
    public Component.EditorBox? Component { get; } = null;

    /// <summary>Java ctor.</summary>
    public WAssignmentEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.EditorBox? getComponent() => Component;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;
}

