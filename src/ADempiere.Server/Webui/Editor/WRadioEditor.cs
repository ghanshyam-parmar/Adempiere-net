using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WRadioEditor</c> (171 J, partial): radio field editor.</summary>
public class WRadioEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (ON_CHECK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onCheck"];

    private object? value;

    /// <summary>The radio component (Java getComponent).</summary>
    public Component.Radio? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WRadioEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Radio();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Radio? getComponent() => Component;
}

