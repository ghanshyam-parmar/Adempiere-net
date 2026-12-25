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
    public string[] getEvents() => [];

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.EditorBox? getComponent() => Component;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;
}

