using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WUrlEditor</c> (173 J, partial): URL editor.</summary>
public class WUrlEditor : WEditor
{
    private object? value = null;

    /// <summary>The Urlbox component (Java getComponent).</summary>
    public Component.Urlbox? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WUrlEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Urlbox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Urlbox? getComponent() => Component;
}

