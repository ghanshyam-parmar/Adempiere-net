using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WFilenameEditor</c> (184 J, partial): file name editor.</summary>
public class WFilenameEditor : WEditor
{
    private object? value = null;

    /// <summary>The FilenameBox component (Java getComponent).</summary>
    public Component.FilenameBox? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WFilenameEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.FilenameBox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.FilenameBox? getComponent() => Component;
}

