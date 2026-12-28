using System.Globalization;
using Adempiere.Apps.Graph;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;

namespace org.adempiere.webui.apps.graph;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.graph.WGraph</c> (Java 584 lines): the performance goal graph. It owns the
/// shared <see cref="GraphBuilder"/> (loads the chart data as <see cref="GraphColumn"/>s), renders the chart and/or the
/// summary table (target, actual, per-column label/value with zoom links, goal description and colour-schema
/// description) and zooms when a graph column is clicked. With <c>chartSelection</c> it also adds the chart-type
/// lookup selector (reference <c>PA_Goal ChartType</c>).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / gaps:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Div</c>, <c>Panel</c>, <c>Panelchildren</c>, <c>Toolbar</c>, <c>East</c>, <c>Table</c>/<c>Tr</c>/
/// <c>Td</c>/<c>Text</c>/<c>Br</c>/<c>A</c> are the private nested stand-ins below (children, styles, ids, dynamic
/// properties, text).</item>
/// <item><b>JFreeChart is not ported</b>: <c>GraphBuilder.createChart(String)</c>, the <c>JFreeChart</c>/
/// <c>ChartRenderingInfo</c>/<c>BufferedImage</c>/<c>EncoderUtil</c>/<c>AImage</c>/<c>Imagemap</c>/<c>Area</c>
/// rendering (Java <c>render(JFreeChart)</c>) has no C# counterpart in the ported <see cref="GraphBuilder"/>. The
/// chart branch records the request in <see cref="chartRenderRequested"/> and logs that the chart image is not
/// produced; the table, zoom links, lookup selector and data loading are fully ported.</item>
/// <item>The Java anonymous listeners (chart-type value change, zoom link, chart mouse click) are implemented in
/// <see cref="valueChange"/> and <see cref="onEvent"/> because the port has no ZK event bus; the chart-type editor
/// still registers a <see cref="ValueChangeListener"/>.</item>
/// </list>
/// </remarks>
public class WGraph : HtmlBasedComponent
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -975989183542113080L;

    /// <summary>Java <c>ZOOM_KEY</c>.</summary>
    private const string ZOOM_KEY = "queryZoom";

    /// <summary>Java <c>m_hideTitle</c>.</summary>
    private bool m_hideTitle;

    /// <summary>Java <c>Panel panel</c>.</summary>
    private readonly ZkPanel panel;

    /// <summary>Java <c>m_renderTable</c>.</summary>
    private bool m_renderTable;

    /// <summary>Java <c>m_renderChart</c> (default true).</summary>
    private bool m_renderChart = true;

    /// <summary>Java <c>Point m_point0_0</c> (never assigned in Java either; exposed as a property so callers/tests can
    /// set it).</summary>
    public Point? m_point0_0 { get; set; }

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WGraph));

    /// <summary>Java <c>m_Y_TargetLabel</c>.</summary>
    private string? m_Y_TargetLabel;

    /// <summary>Java <c>ArrayList&lt;GraphColumn&gt; list</c>.</summary>
    private List<GraphColumn> list = [];

    /// <summary>Java <c>GraphBuilder builder</c>.</summary>
    private readonly GraphBuilder builder;

    /// <summary>Java <c>m_chartSelection</c>.</summary>
    private bool m_chartSelection;

    /// <summary>Java <c>zoomFactor</c>.</summary>
    private int zoomFactor;

    /// <summary>Whether a chart image was requested (Java calls <c>render(chart)</c>; the JFreeChart image rendering is
    /// the documented gap of the port).</summary>
    public bool chartRenderRequested { get; private set; }

    /// <summary>The goal (the Java <c>builder.getMGoal()</c> result, exposed for callers).</summary>
    public MGoal? Goal => builder.GetMGoal();

    /// <summary>Simple Point substitute (java.awt.Point).</summary>
    public struct Point
    {
        /// <summary>x.</summary>
        public int x;

        /// <summary>y.</summary>
        public int y;
    }

    /// <summary>Java <c>WGraph()</c>: builder + panel.</summary>
    public WGraph()
    {
        builder = new GraphBuilder();
        panel = new ZkPanel();
    }

    /// <summary>Java <c>WGraph(MGoal)</c>: <c>this(goal, 0, false, false, false, true)</c>.</summary>
    public WGraph(MGoal goal)
        : this(goal, 0, false, false, false, true)
    {
    }

    /// <summary>Java <c>WGraph(MGoal, int zoom, boolean chartSelection, boolean hideTitle, boolean renderTable,
    /// boolean renderChart)</c>: stores the goal/flags, loads the data and renders.</summary>
    public WGraph(MGoal goal, int zoom, bool chartSelection, bool hideTitle, bool renderTable, bool renderChart)
        : this()
    {
        setGoal(goal);
        m_chartSelection = chartSelection;
        zoomFactor = zoom;
        m_hideTitle = hideTitle;
        m_renderTable = renderTable;
        m_renderChart = renderChart;

        loadData();
        render();
    }

    /// <summary>Java <c>setGoal(MGoal)</c>: builder goal + y axis label = goal name, x axis label = goal X axis text.
    /// </summary>
    public void setGoal(MGoal goal)
    {
        builder.SetMGoal(goal);
        builder.SetYAxisLabel(goal.Name ?? string.Empty);
        builder.SetXAxisLabel(goal.GetXAxisText() ?? string.Empty);
    }

    /// <summary>Java <c>isChartSelection()</c>: whether the chart type selection control is available.</summary>
    public bool isChartSelection() => m_chartSelection;

    /// <summary>Java <c>setChartSelection(boolean)</c>.</summary>
    public void setChartSelection(bool chartSelection) => m_chartSelection = chartSelection;

    /// <summary>Java <c>render()</c>: render the chart and/or table.</summary>
    public void render()
    {
        Borderlayout? layout = null;

        Children.Clear();

        if (m_renderTable && m_renderChart)
        {
            layout = new Borderlayout();
            appendChild(layout);
            layout.setStyle("height: 100%; width: 100%; position: absolute;");
            var center = new Center();
            layout.appendChild(center);
            center.appendChild(panel);
        }
        else
        {
            appendChild(panel);
        }

        if (m_renderChart)
        {
            //  Java: JFreeChart chart = builder.createChart(builder.getMGoal().getChartType()); render(chart);
            chartRenderRequested = true;
            log.Config("JFreeChart chart rendering is not ported - goal " + builder.GetMGoal()?.Name);
        }

        if (m_renderTable)
        {
            if (m_renderChart)
            {
                var east = new East();
                layout?.appendChild(east);
                if (east is not null)
                {
                    renderTable(east);
                }
            }
            else
            {
                var pc = panel.getPanelchildren();
                if (pc is null)
                {
                    pc = new Panelchildren();
                    panel.appendChild(pc);
                }
                else
                {
                    pc.Children.Clear();
                }

                renderTable(pc);
            }
        }
    }

    /// <summary>Java <c>loadData()</c>: loads the graph columns and, when chart selection is shown, adds the chart
    /// type lookup selector to the panel toolbar.</summary>
    private void loadData()
    {
        list = builder.LoadData() ?? [];

        if (m_renderChart && m_chartSelection)
        {
            var toolbar = new Toolbar();
            panel.appendChild(toolbar);

            var adReferenceValueId = DB.GetSQLValue(null,
                "SELECT AD_Reference_ID FROM AD_Reference WHERE Name = ?",
                "PA_Goal ChartType");
            var info = MLookupFactory.GetLookup_List(Env.GetLanguage(Env.GetCtx()), adReferenceValueId);
            var mLookup = new MLookup(info, 0);
            var editor = new WTableDirEditor("ChartType", false, false, true, mLookup);
            var editorComponent = editor.getComponent();
            if (editorComponent is not null)
            {
                toolbar.appendChild(editorComponent);
            }

            editor.addValueChangeListener(new ChartTypeListener(this));
        }
    }

    /// <summary>Java <c>getPoint0_0()</c>.</summary>
    public Point? getPoint0_0() => m_point0_0;

    /// <summary>Java <c>getX_AxisLabel()</c>.</summary>
    public string getX_AxisLabel() => builder.GetXAxisLabel();

    /// <summary>Java <c>setX_AxisLabel(String)</c>.</summary>
    public void setX_AxisLabel(string? axisLabel) => builder.SetXAxisLabel(axisLabel ?? string.Empty);

    /// <summary>Java <c>getY_AxisLabel()</c>.</summary>
    public string getY_AxisLabel() => builder.GetYAxisLabel();

    /// <summary>Java <c>setY_AxisLabel(String)</c>.</summary>
    public void setY_AxisLabel(string? axisLabel) => builder.SetYAxisLabel(axisLabel ?? string.Empty);

    /// <summary>Java <c>getY_TargetLabel()</c>.</summary>
    public string? getY_TargetLabel() => m_Y_TargetLabel;

    /// <summary>Java <c>setY_TargetLabel(String targetLabel, double target)</c>: stores the label (the target value is
    /// not kept in Java either).</summary>
    public void setY_TargetLabel(string? targetLabel, double target)
    {
        m_Y_TargetLabel = targetLabel;
        _ = target;
    }

    /// <summary>Java <c>getZoomFactor()</c>.</summary>
    public int getZoomFactor() => zoomFactor;

    /// <summary>Java <c>setZoomFactor(int)</c>.</summary>
    public void setZoomFactor(int zoomFactor) => this.zoomFactor = zoomFactor;

    /// <summary>Java <c>isRenderTable()</c>.</summary>
    public bool isRenderTable() => m_renderTable;

    /// <summary>Java <c>setRenderTable(boolean)</c>.</summary>
    public void setRenderTable(bool mRenderTable) => m_renderTable = mRenderTable;

    /// <summary>Java <c>isRenderChart()</c>.</summary>
    public bool isRenderChart() => m_renderChart;

    /// <summary>Java <c>setRenderChart(boolean)</c>.</summary>
    public void setRenderChart(bool mRenderChart) => m_renderChart = mRenderChart;

    /// <summary>Java <c>chartMouseClicked(int index)</c>: zooms to the clicked graph column query.</summary>
    public void chartMouseClicked(int index)
    {
        if (index < 0 || index >= list.Count)
        {
            return;
        }

        var bgc = list[index];
        if (bgc is null)
        {
            return;
        }

        var query = bgc.GetMQuery(builder.GetMGoal()!);
        if (query is not null)
        {
            AEnv.zoom(query);
        }
        else
        {
            log.Warning("Nothing to zoom to - " + bgc);
        }
    }

    /// <summary>Java <c>chartMouseMoved(ChartMouseEvent event)</c> - empty in Java.</summary>
    public void chartMouseMoved(object? chartMouseEvent)
    {
        _ = chartMouseEvent;
    }

    /// <summary>Java <c>getGraphColumnList()</c>: the graph columns as an array.</summary>
    public GraphColumn[] getGraphColumnList() => [.. list];

    /// <summary>Java <c>renderTable(Component parent)</c>: the summary table (Target, Actual, one row per graph column
    /// with a zoom link when the column has a query, then the goal description + colour-schema description).</summary>
    private void renderTable(object parent)
    {
        var div = new Div();
        appendChild(div);
        div.setSclass("pa-content");
        if (parent is HtmlBasedComponent parentComponent)
        {
            parentComponent.appendChild(div);
        }

        var goal = builder.GetMGoal();
        var table = new Table();
        table.setSclass("pa-dataGrid");
        div.appendChild(table);
        var tr = new Tr();
        table.appendChild(tr);
        var td = new Td();
        td.setSclass("pa-label");
        tr.appendChild(td);
        td.appendChild(new Text("Target"));
        td = new Td();
        td.setDynamicProperty("colspan", "2");
        td.setSclass("pa-tdcontent");
        tr.appendChild(td);
        td.appendChild(new Text(FormatAmount(goal?.MeasureTarget)));

        tr = new Tr();
        table.appendChild(tr);
        td = new Td();
        td.setSclass("pa-label");
        tr.appendChild(td);
        td.appendChild(new Text("Actual"));
        td = new Td();
        td.setDynamicProperty("colspan", "2");
        td.setSclass("pa-tdcontent");
        tr.appendChild(td);
        td.appendChild(new Text(FormatAmount(goal?.MeasureActual)));

        var bList = getGraphColumnList();

        tr = new Tr();
        table.appendChild(tr);
        td = new Td();
        tr.appendChild(td);
        td.setDynamicProperty("rowspan", bList.Length.ToString(CultureInfo.InvariantCulture));
        td.setSclass("pa-label");
        td.setDynamicProperty("valign", "top");
        td.appendChild(new Text(goal?.GetXAxisText() ?? string.Empty));

        for (var k = 0; k < bList.Length; k++)
        {
            var bgc = bList[k];
            if (k > 0)
            {
                tr = new Tr();
                table.appendChild(tr);
            }

            td = new Td();
            td.setSclass("pa-tdlabel");
            tr.appendChild(td);
            td.appendChild(new Text(bgc.GetLabel() ?? string.Empty));
            td = new Td();
            td.setSclass("pa-tdvalue");
            tr.appendChild(td);
            var value = Convert.ToDecimal(bgc.GetValue(), CultureInfo.InvariantCulture);
            if (bgc.GetMQuery(builder.GetMGoal()!) is not null)
            {
                var a = new A();
                a.setSclass("pa-hrefNode");
                td.appendChild(a);
                a.setId(ZOOM_KEY + k.ToString(CultureInfo.InvariantCulture));
                a.addEventListener("onClick", this);
                a.setDynamicProperty("href", "javascript:;");
                a.appendChild(new Text(FormatAmount(value)));
            }
            else
            {
                td.appendChild(new Text(FormatAmount(value)));
            }
        }

        tr = new Tr();
        table.appendChild(tr);
        td = new Td();
        td.setDynamicProperty("colspan", "3");
        tr.appendChild(td);
        td.appendChild(new Text(goal?.Description ?? string.Empty));
        td.appendChild(new Br());
        td.appendChild(new Text(stripHtml(goal?.GetColorSchema().Description, true)));
    }

    /// <summary>Java <c>stripHtml(String htmlString, boolean all)</c>: removes the html/body/head tags and, when
    /// <paramref name="all"/>, escapes the remaining angle brackets.</summary>
    private static string stripHtml(string? htmlString, bool all)
    {
        htmlString = (htmlString ?? string.Empty).Replace("<html>", string.Empty).Replace("</html>", string.Empty)
            .Replace("<body>", string.Empty).Replace("</body>", string.Empty).Replace("<head>", string.Empty)
            .Replace("</head>", string.Empty);

        if (all)
        {
            htmlString = htmlString.Replace(">", "&gt;").Replace("<", "&lt;");
        }

        return htmlString;
    }

    /// <summary>Formats a goal amount as Java's <c>setScale(2, RoundingMode.HALF_UP).toPlainString()</c>.</summary>
    private static string FormatAmount(decimal? value)
    {
        var amount = decimal.Round(value ?? 0m, 2, MidpointRounding.AwayFromZero);
        return amount.ToString("0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>Formats a graph-column double the same way (<c>new BigDecimal(bgc.getValue())</c>).</summary>
    private static string FormatAmount(double value) => FormatAmount(Convert.ToDecimal(value, CultureInfo.InvariantCulture));

    /// <summary>Java <c>onEvent(Event)</c> dispatch for the ported listeners: the zoom-link click
    /// (<c>queryZoom&lt;index&gt;</c>) and the chart-image area click (<c>&lt;n&gt;_WG_&lt;label&gt;</c>).</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;
        var id = target switch
        {
            A link => link.getId(),
            Button button => button.getId(),
            string text => text,
            _ => null,
        };
        if (id is null)
        {
            return;
        }

        if (id.StartsWith(ZOOM_KEY, StringComparison.Ordinal))
        {
            var suffix = id[ZOOM_KEY.Length..];
            if (int.TryParse(suffix, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
            {
                var colList = getGraphColumnList();
                if (index >= 0 && index < colList.Length)
                {
                    var query = colList[index].GetMQuery(builder.GetMGoal()!);
                    if (query is not null)
                    {
                        AEnv.zoom(query);
                    }
                }
            }

            return;
        }

        var marker = id.IndexOf("_WG_", StringComparison.Ordinal);
        if (marker >= 0)
        {
            var label = "_WG_" + id[(marker + 4)..];
            for (var i = 0; i < list.Count; i++)
            {
                if (label.EndsWith("_WG_" + list[i].GetLabel(), StringComparison.Ordinal))
                {
                    chartMouseClicked(i);
                    return;
                }
            }
        }
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c> of the chart type lookup: discards a blank value and
    /// otherwise renders the new chart type.</summary>
    public void valueChange(ValueChangeEvent evt)
    {
        var value = evt.getNewValue();
        if (value is null || value.ToString()!.Trim().Length == 0)
        {
            return;
        }

        //  Java: JFreeChart chart = builder.createChart(value.toString()); if (chart != null) render(chart);
        chartRenderRequested = true;
        log.Config("JFreeChart chart rendering is not ported - chart type " + value);
    }

    /// <summary>Java anonymous chart-type <c>ValueChangeListener</c>.</summary>
    private sealed class ChartTypeListener : ValueChangeListener
    {
        private readonly WGraph graph;

        public ChartTypeListener(WGraph graph) => this.graph = graph;

        /// <summary>Java <c>valueChange(ValueChangeEvent)</c>.</summary>
        public void valueChange(ValueChangeEvent evt) => graph.valueChange(evt);
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Div</c>.</summary>
    private sealed class Div : HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zkex.zul.East</c> (the east region of the graph's border layout).</summary>
    private sealed class East : HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Toolbar</c>.</summary>
    private sealed class Toolbar : HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Panelchildren</c>: the body of the graph panel.</summary>
    private sealed class Panelchildren : HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Panel</c>: holds the toolbar and the panel children.</summary>
    private sealed class ZkPanel : HtmlBasedComponent
    {
        private Panelchildren? panelchildren;

        /// <summary>Java <c>getPanelchildren()</c>.</summary>
        public Panelchildren? getPanelchildren() => panelchildren;

        /// <inheritdoc />
        public override void appendChild(object? child)
        {
            base.appendChild(child);
            if (child is Panelchildren children)
            {
                panelchildren = children;
            }
        }
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Table</c>.</summary>
    private sealed class Table : HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Tr</c>.</summary>
    private sealed class Tr : HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Td</c> (dynamic properties such as colspan/rowspan/valign).</summary>
    private sealed class Td : HtmlBasedComponent
    {
        private readonly Dictionary<string, string> dynamicProperties = [];

        /// <summary>Java <c>setDynamicProperty(String, String)</c>.</summary>
        public void setDynamicProperty(string name, string? value) => dynamicProperties[name] = value ?? string.Empty;

        /// <summary>Java <c>getDynamicProperty(String)</c>.</summary>
        public string? getDynamicProperty(string name)
            => dynamicProperties.TryGetValue(name, out var value) ? value : null;
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Text</c>: keeps its text content.</summary>
    private sealed class Text : HtmlBasedComponent
    {
        /// <summary>Java <c>Text(String)</c>.</summary>
        public Text(string? content) => Content = content;

        /// <summary>The text (Java <c>getValue()</c>).</summary>
        public string? Content { get; }

        /// <summary>Java <c>getValue()</c>.</summary>
        public string? getValue() => Content;
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Br</c>.</summary>
    private sealed class Br : HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.A</c> (anchor with id/dynamic properties/listeners).</summary>
    private sealed class A : HtmlBasedComponent
    {
        private readonly Dictionary<string, string> dynamicProperties = [];

        /// <summary>Java <c>setDynamicProperty(String, String)</c>.</summary>
        public void setDynamicProperty(string name, string? value) => dynamicProperties[name] = value ?? string.Empty;

        /// <summary>Java <c>getDynamicProperty(String)</c>.</summary>
        public string? getDynamicProperty(string name)
            => dynamicProperties.TryGetValue(name, out var value) ? value : null;
    }
}
