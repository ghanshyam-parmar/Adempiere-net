using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WBinaryEditor</c> (144 J, partial): binary field editor.</summary>
public class WBinaryEditor : WEditor
{
    private object? value = null;

    /// <summary>The button component (Java getComponent).</summary>
    public Component.Button? Component { get; private set; }

    /// <summary>Mandatory (Java isMandatory/setMandatory).</summary>
    public bool Mandatory { get; private set; }

    /// <summary>Java ctor.</summary>
    public WBinaryEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Button();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool isMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public void setMandatory(bool mandatory) => Mandatory = mandatory;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Button? getComponent() => Component;
}

