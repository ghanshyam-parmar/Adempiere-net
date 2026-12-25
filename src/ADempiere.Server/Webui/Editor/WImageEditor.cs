using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WImageEditor</c> (174 J, partial): image editor.</summary>
public class WImageEditor : WEditor
{
    private object? value = null;

    /// <summary>The image component (Java Image; no Image component class in the port - object).</summary>
    public object? Component { get; private set; }

    /// <summary>Mandatory (Java isMandatory/setMandatory).</summary>
    public bool Mandatory { get; private set; }

    /// <summary>Java ctor.</summary>
    public WImageEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? getComponent() => Component;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool IsMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public void SetMandatory(bool mandatory) => Mandatory = mandatory;
}

