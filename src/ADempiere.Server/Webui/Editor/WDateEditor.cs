using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WDateEditor</c> (264 J, partial): date field editor.</summary>
public class WDateEditor : WEditor
{
    private object? value;

    /// <summary>The date box component (Java getComponent).</summary>
    public Component.Datebox? Component { get; private set; }

    /// <summary>Java <c>WDateEditor()</c>.</summary>
    public WDateEditor() : base(null)
    {
        Component = new Component.Datebox();
    }

    /// <summary>Java <c>WDateEditor(GridField)</c>.</summary>
    public WDateEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Datebox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Datebox? getComponent() => Component;
}

