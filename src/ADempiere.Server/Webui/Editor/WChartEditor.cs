using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WChartEditor</c> (257 J, partial): the chart field editor.</summary>
public class WChartEditor : WEditor
{
    private object? value;

    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>The panel component (Java getComponent).</summary>
    public Component.Panel Component { get; } = new();

    /// <summary>Mandatory (Java isMandatory/setMandatory).</summary>
    public bool Mandatory { get; private set; }

    /// <summary>Java ctor.</summary>
    public WChartEditor(GridField gridField, int windowNo) : base(gridField) => WindowNo = windowNo;

    /// <summary>Java <c>createChart()</c>.</summary>
    public void createChart()
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Panel getComponent() => Component;

    /// <summary>Java <c>chartMouseClicked(String key, String category)</c>.</summary>
    public void chartMouseClicked(string key, string category)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? getValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool isMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public void setMandatory(bool mandatory) => Mandatory = mandatory;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => [];
}

