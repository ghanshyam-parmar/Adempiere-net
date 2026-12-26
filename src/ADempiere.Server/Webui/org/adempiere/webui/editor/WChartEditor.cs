using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WChartEditor</c> (257 J, partial): the chart field editor.</summary>
public class WChartEditor : WEditor
{
    private object? value;

    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>The panel component (Java getComponent).</summary>
    public Component.Panel component { get; } = new();

    /// <summary>mandatory (Java isMandatory/setMandatory).</summary>
    public bool mandatory { get; private set; }

    /// <summary>Java ctor.</summary>
    public WChartEditor(GridField gridField, int windowNo) : base(gridField) => this.windowNo = windowNo;

    /// <summary>Java <c>createChart()</c>.</summary>
    public void createChart()
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Panel getComponent() => component;

    /// <summary>Java <c>chartMouseClicked(String key, String category)</c>.</summary>
    public void chartMouseClicked(string key, string category)
    {
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public override string getDisplay() => getValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public override bool isMandatory() => mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public override void setMandatory(bool mandatory) => this.mandatory = mandatory;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public override void setValue(object? newValue) => value = newValue;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>dynamicDisplay()</c>: rebuilds the chart display (the chart is not ported).</summary>
    public override void dynamicDisplay()
    {
    }

    /// <summary>Java <c>isReadWrite()</c> - true.</summary>
    public override bool isReadWrite() => true;

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite)
    {
    }

    /// <summary>Java <c>onEvent(Event event)</c>: chart mouse events (the ZK Event type is not ported).</summary>
    public override void onEvent(object? eventArg)
    {
    }
}

