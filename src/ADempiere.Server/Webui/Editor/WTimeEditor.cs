using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WTimeEditor</c> (219 J, partial): time field editor.</summary>
public class WTimeEditor : WEditor
{
    private object? value;

    /// <summary>The component (Java Timebox; the Component package has no Timebox type yet - object).</summary>
    public object? Component { get; private set; }

    /// <summary>Java <c>WTimeEditor()</c>.</summary>
    public WTimeEditor() : base(null)
    {
    }

    /// <summary>Java <c>WTimeEditor(GridField)</c>.</summary>
    public WTimeEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? getComponent() => Component;
}

