using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Editor;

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
    public void CreateChart()
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Panel GetComponent() => Component;

    /// <summary>Java <c>chartMouseClicked(String key, String category)</c>.</summary>
    public void ChartMouseClicked(string key, string category)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool IsMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public void SetMandatory(bool mandatory) => Mandatory = mandatory;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];
}

/// <summary>Port of <c>org.adempiere.webui.editor.WLocationEditor</c> (262 J, partial): the location field editor.</summary>
public class WLocationEditor : WEditor
{
    private object? value;

    /// <summary>The location box component (Java getComponent).</summary>
    public Component.Locationbox? Component { get; private set; }

    /// <summary>Java <c>WLocationEditor(GridField)</c>.</summary>
    public WLocationEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Locationbox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Locationbox? GetComponent() => Component;

    /// <summary>Java <c>getC_Location_ID()</c>.</summary>
    public int GetC_Location_ID() => 0;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];
}
