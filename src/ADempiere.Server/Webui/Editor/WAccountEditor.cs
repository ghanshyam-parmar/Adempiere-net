using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WAccountEditor</c> (227 J, partial): account field editor.</summary>
public class WAccountEditor : WEditor
{
    private object? value;

    /// <summary>The combination box component (Java getComponent).</summary>
    public Component.Combinationbox? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WAccountEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Combinationbox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Combinationbox? getComponent() => Component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => [];
}

