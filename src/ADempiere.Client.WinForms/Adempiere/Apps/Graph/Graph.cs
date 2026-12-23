using System.Drawing.Drawing2D;
using System.Text;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Apps.Graph;

/// <summary>
/// Performance graph of a goal: loads the goal's measure data, draws it as a category chart and, on a double click,
/// zooms to the rows behind the clicked column. Port of <c>org.adempiere.apps.graph.Graph</c> (312 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Absent dependency — JFreeChart. This class is the one place where the port replaces the chart library with
/// GDI+ drawing instead of only reporting the gap.</b> Java holds a <c>GraphBuilder</c> that builds an
/// <c>org.jfree.chart.JFreeChart</c>, wraps it in a <c>ChartPanel</c>, registers itself as a
/// <c>ChartMouseListener</c> and lets JFreeChart paint the category plot (bars, value axis, category axis, axis labels,
/// the chart title, the tooltips and the chart-entity hit testing). The port has no charting library, so:</para>
/// <list type="bullet">
/// <item><description>the <c>ChartPanel</c> is reproduced as a private nested <see cref="ChartPanel"/> control whose
/// <c>OnPaint</c> draws the <b>same bars, axes, tick labels, category labels, axis titles, chart title and
/// target line</b> with <see cref="Graphics.FillRectangle(Brush, Rectangle)"/> / <see cref="Graphics.DrawString(string?, Font, Brush, RectangleF, StringFormat)"/>
/// and <see cref="Graphics.DrawLine(Pen, int, int, int, int)"/>;</description></item>
/// <item><description>the JFreeChart <b>chart-entity</b> hit test (<c>CategoryItemEntity</c>/<c>PieSectionEntity</c>) is
/// replaced by an equivalent rectangle hit test over the bars the renderer laid out (<see cref="ChartPanel.FindColumn"/>)
/// — the same double-click → <see cref="GraphColumn"/> mapping Java performs;</description></item>
/// <item><description>the <c>GraphBuilder.createChart(String)</c> call is not available (documented gap of the ported
/// <c>GraphBuilder</c>), so the chart type is passed to the renderer and only the <b>category/bar</b> rendering is
/// produced: <c>PC</c> (pie), <c>RC</c> (ring), <c>LC</c> (line), <c>AC</c> (area) and <c>WC</c> (waterfall) are drawn with
/// the bar renderer and a note is painted, because those JFreeChart renderers are absent. No chart library is invented
/// and no JFreeChart type is referenced.</description></item>
/// </list>
/// <para><b>JFreeChart behaviours NOT reproduced (explicit list):</b> (1) <b>tooltips</b> — Java passes
/// <c>tooltips=true</c> and JFreeChart shows a hover tooltip per category item; the port paints no tooltip and sets no
/// <see cref="Control.ToolTipText"/> per bar; (2) <b>URL generation</b> — Java passes <c>urls=true</c>; nothing is clickable
/// as an HTML image map; (3) <b>chart borders</b> — JFreeChart's default plot/chart outlines and the panel border are not
/// drawn; (4) <b>plot styling</b> — the 3D bar effect of <c>createBarChart3D</c>, the series paint palette installed by
/// <c>GraphBuilder.setupCategoryChart</c> (the port colours each column with <see cref="GraphUtil.GetBackground(int)"/>,
/// the palette Java's own class provides), grid lines, tick marks, anti-aliased text metrics and the category-axis label
/// rotation; (5) <b>zoom</b> — JFreeChart's chart zoom (a <c>ChartPanel</c> feature) is absent; the port keeps Java's
/// double-click drill-down instead; (6) <b>legends</b> — not a behaviour here: every Java chart factory call in
/// <c>GraphBuilder</c> passes <c>include legend = false</c>; (7) <b>chart mouse moved</b> events are delivered by the
/// port's own <see cref="Control.MouseMove"/> instead of <c>ChartMouseEvent</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>BorderLayout</c> → <see cref="Control.Dock"/>; Java's
/// <c>setLayout(new BorderLayout())</c> has no WinForms layout-manager value and is dropped (the same substitution the
/// ported <c>VChart</c> documents).</item>
/// <item><c>Dimension</c> → <see cref="Size"/>; <c>Point</c> → <see cref="Point"/>; <c>java.awt.Cursor</c> →
/// <see cref="Cursor"/>; <c>remove(Component)</c>/<c>add(Component, …)</c> → <see cref="Control.Controls"/>.</item>
/// <item><c>MLookup</c>/<c>VLookup</c> (the user chart-type selector) → a <see cref="CComboBox"/> of
/// <see cref="ValueNamePair"/> over the same <c>AD_Ref_List</c> rows of the <c>PA_Goal ChartType</c> reference. The ported
/// client has no <c>VLookup</c> control, so the lookup's vetoable-change notification becomes
/// <see cref="ComboBox.SelectedIndexChanged"/>: the selected value is the chart type string Java's lookup returned.
/// <c>MLookupFactory.getLookup_List</c> is not needed for a list of four columns.</item>
/// <item><c>ActionListener</c>/<c>VetoableChangeListener</c> of the Java <c>VLookup</c> → the .NET combo event (see
/// above).</item>
/// <item><c>AEnv.zoom(MQuery)</c> → <see cref="Zoom(MQuery?)"/>, a local behaviour-verbatim copy of the Java helper: the
/// ported <see cref="AEnv"/> exposes no query-aware zoom (the same gap <c>VChart</c> and <c>VTreePanel</c> record). One
/// difference is forced: Java re-reads the document's <c>IsSOTrx</c> with <c>DB.isSOTrx</c>, which the port does not
/// implement, so the <c>AD_Window_ID</c> is always used and the <c>PO_Window_ID</c> branch of Java's zoom is not
/// reproduced (documented, exactly as the ported <c>WFActivity.ZoomTo</c> does).</item>
/// <item><c>MGoal.getChartType()</c> → <see cref="Adempiere.Core.Domains.Models.X_PA_Goal.ChartType"/>; Java's
/// <c>X_PA_Goal.CHARTTYPE_*</c> constants are declared by the generated Java model, which the C# generator does not emit,
/// so they are declared here with the Java values and the Java reference id (<see cref="CHARTTYPE_AD_Reference_ID"/>).</item>
/// <item><c>getGraphColumnList()</c> returns <c>GraphColumn[]</c> exactly as in Java (via
/// <see cref="List{T}.ToArray"/>, which is Java's <c>list.toArray(new GraphColumn[list.size()])</c>).</item>
/// </list>
/// <para><b>Data gap and its local bridge (reported, not hidden).</b> Java calls
/// <c>GraphBuilder.loadData()</c> for the column list. The ported <c>GraphBuilder.LoadData</c> is a documented gap that
/// always returns <see langword="null"/> (it cannot produce columns because <c>MMeasure.getGraphColumnList</c> was not
/// ported). To keep the component functional — the graph would otherwise be an empty frame — this file contains
/// <see cref="LoadGraphColumns"/>, a behaviour-verbatim reproduction of <c>MMeasure.getGraphColumnList</c> restricted to the
/// branches whose dependencies exist in the port: <b>calculated</b> (through the ported
/// <c>MMeasureCalc.GetSqlBarChart</c>), <b>achievements</b> (both the single-achievement and the truncated-in-time branch,
/// through the ported <c>MAchievement.Get</c> and the same SQL Java builds) and <b>project</b> (through the ported
/// <c>MProjectType.GetSqlBarChart</c>). The <b>request</b> branch is not reproduced because the ported
/// <c>MRequestType</c> omits <c>getSqlBarChart</c> (documented there); a request measure therefore produces no columns.
/// Manual, ratio and user-defined measures have no branch in Java either and also produce none. The local bridge is used
/// only when <c>GraphBuilder.LoadData()</c> returns <see langword="null"/> and is documented here rather than duplicated
/// silently.</para>
/// <para><b>Null handling:</b> Java's <c>getXAxisText()</c>/<c>getName()</c> can return <see langword="null"/> and are
/// stored as the axis labels; the ported <c>GraphBuilder</c> setter takes a non-null <see cref="string"/>, so a null
/// becomes the empty string (the only observable deviation, and only for null dictionary columns). A null date in the
/// calculated branch would throw a <c>NullPointerException</c> in Java; the port keeps the column but does not insert it
/// into the ordering list.</para>
/// </remarks>
public class Graph : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -4150122585550132822L;

    /// <summary><c>AD_Reference_ID</c> of the chart-type list (Java <c>X_PA_Goal.CHARTTYPE_AD_Reference_ID</c>).</summary>
    public const int CHARTTYPE_AD_Reference_ID = 53315;

    /// <summary>Chart type: bar chart ("BC"; Java <c>X_PA_Goal.CHARTTYPE_BarChart</c>).</summary>
    public const string CHARTTYPE_BarChart = "BC";

    /// <summary>Chart type: pie chart ("PC"; Java <c>X_PA_Goal.CHARTTYPE_PieChart</c>).</summary>
    public const string CHARTTYPE_PieChart = "PC";

    /// <summary>Chart type: ring chart ("RC"; Java <c>X_PA_Goal.CHARTTYPE_RingChart</c>).</summary>
    public const string CHARTTYPE_RingChart = "RC";

    /// <summary>Chart type: line chart ("LC"; Java <c>X_PA_Goal.CHARTTYPE_LineChart</c>).</summary>
    public const string CHARTTYPE_LineChart = "LC";

    /// <summary>Chart type: area chart ("AC"; Java <c>X_PA_Goal.CHARTTYPE_AreaChart</c>).</summary>
    public const string CHARTTYPE_AreaChart = "AC";

    /// <summary>Chart type: waterfall chart ("WC"; Java <c>X_PA_Goal.CHARTTYPE_WaterfallChart</c>).</summary>
    public const string CHARTTYPE_WaterfallChart = "WC";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Graph));

    /// <summary>Panel dimension used as the minimum chart size (Java <c>paneldimension</c>).</summary>
    private static readonly Size PanelDimension = new(180, 150);

    /// <summary>Zero/zero coordinate point (Java <c>m_point0_0</c>; never assigned in Java either).</summary>
    private Point? m_point0_0 = null;

    /// <summary>Y axis target line value (Java <c>m_Y_Target</c>).</summary>
    private double m_Y_Target;

    /// <summary>Y axis target line label (Java <c>m_Y_TargetLabel</c>).</summary>
    private string? m_Y_TargetLabel;

    /// <summary>The graph data builder (Java <c>builder</c>).</summary>
    private GraphBuilder builder = new();

    /// <summary>The graph columns (Java <c>list</c>).</summary>
    private List<GraphColumn> list = [];

    /// <summary>Whether the user may switch the chart type (Java <c>m_userSelection</c>).</summary>
    private bool m_userSelection;

    /// <summary>The chart renderer (Java <c>chartPanel</c>).</summary>
    private ChartPanel? m_chartPanel;

    /// <summary>The chart-type selector, or <see langword="null"/> (Java's local <c>VLookup</c> variable).</summary>
    private CComboBox? m_chartTypeBox;

    /// <summary>Creates an empty graph (Java <c>Graph()</c>).</summary>
    public Graph()
        : base()
    {
        //	Java: this.setLayout(new BorderLayout()) - WinForms has no layout-manager value; children use Dock.
        builder = new GraphBuilder();
    }   //	BarGraph

    /// <summary>Creates the graph of a goal (Java <c>Graph(MGoal)</c>).</summary>
    /// <param name="goal">The goal.</param>
    public Graph(MGoal goal)
        : this(goal, false)
    {
    }

    /// <summary>Creates the graph of a goal, optionally with the user chart-type selector (Java <c>Graph(MGoal, boolean)</c>).</summary>
    /// <param name="goal">The goal.</param>
    /// <param name="userSelection">Whether to show the chart-type selector.</param>
    public Graph(MGoal goal, bool userSelection)
        : this()
    {
        builder = new GraphBuilder();
        builder.SetMGoal(goal);
        builder.SetYAxisLabel(goal.Name ?? string.Empty);
        builder.SetXAxisLabel(goal.GetXAxisText() ?? string.Empty);
        m_userSelection = userSelection;
        LoadData();
        //	addComponentListener(this);	//	commented out in Java as well
    }   //	BarGraph

    /// <summary>Gets the zero/zero coordinate point (Java <c>getPoint0_0</c>).</summary>
    /// <returns>Always <see langword="null"/>, as in Java (the field is never assigned there either).</returns>
    public Point? GetPoint0_0()
    {
        return m_point0_0;
    }   //	getPoint0_0

    /// <summary>Gets the X axis label (Java <c>getX_AxisLabel</c>).</summary>
    /// <returns>The X axis label.</returns>
    public string GetX_AxisLabel()
    {
        return builder.GetXAxisLabel();
    }   //	getX_AxisLabel

    /// <summary>Sets the X axis label (Java <c>setX_AxisLabel</c>).</summary>
    /// <param name="axisLabel">The label to set.</param>
    public void SetX_AxisLabel(string? axisLabel)
    {
        builder.SetXAxisLabel(axisLabel ?? string.Empty);
    }   //	setX_AxisLabel

    /// <summary>Gets the Y axis label (Java <c>getY_AxisLabel</c>).</summary>
    /// <returns>The Y axis label.</returns>
    public string GetY_AxisLabel()
    {
        return builder.GetYAxisLabel();
    }   //	getY_AxisLabel

    /// <summary>Sets the Y axis label (Java <c>setY_AxisLabel</c>).</summary>
    /// <param name="axisLabel">The label to set.</param>
    public void SetY_AxisLabel(string? axisLabel)
    {
        builder.SetYAxisLabel(axisLabel ?? string.Empty);
    }   //	setY_AxisLabel

    /// <summary>Gets the Y axis target label (Java <c>getY_TargetLabel</c>).</summary>
    /// <returns>The target label, or <see langword="null"/>.</returns>
    public string? GetY_TargetLabel()
    {
        return m_Y_TargetLabel;
    }   //	getY_TargetLabel

    /// <summary>Sets the Y axis target line and its label (Java <c>setY_TargetLabel</c>).</summary>
    /// <param name="targetLabel">The label to set.</param>
    /// <param name="target">The target value.</param>
    public void SetY_TargetLabel(string? targetLabel, double target)
    {
        m_Y_TargetLabel = targetLabel;
        m_Y_Target = target;
        m_chartPanel?.Invalidate();
    }   //	setY_TargetLabel

    /// <summary>
    /// Gets the column behind a point of the chart (port of Java's <c>getGraphColumn(ChartMouseEvent)</c>).
    /// </summary>
    /// <param name="point">The point in chart coordinates.</param>
    /// <returns>The column, or <see langword="null"/> when no bar covers the point.</returns>
    /// <remarks>Java mapped a JFreeChart <c>ChartEntity</c> (<c>CategoryItemEntity.getColumnKey()</c> or
    /// <c>PieSectionEntity.getSectionKey()</c>) to the column whose label equals the key. The port's renderer knows the
    /// rectangle of every bar it painted, so the same mapping is a rectangle test (see <see cref="ChartPanel.FindColumn"/>).
    /// </remarks>
    private GraphColumn? GetGraphColumn(Point point)
        => m_chartPanel?.FindColumn(point);

    /// <summary>
    /// Handles a chart click: a double click zooms to the rows of the clicked column
    /// (Java <c>chartMouseClicked</c>).
    /// </summary>
    /// <param name="e">The mouse event.</param>
    /// <remarks>Java's <c>event.getEntity() != null &amp;&amp; event.getTrigger().getClickCount() &gt; 1</c> becomes the
    /// <see cref="MouseEventArgs.Clicks"/> test; the wait cursor is restored in a <c>finally</c> block exactly as in
    /// Java.</remarks>
    public void ChartMouseClicked(MouseEventArgs e)
    {
        if (e.Clicks > 1)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                var bgc = GetGraphColumn(new Point(e.X, e.Y));
                if (bgc is null)
                {
                    return;
                }

                var query = bgc.GetMQuery(builder.GetMGoal()!);
                if (query is not null)
                {
                    Zoom(query);
                }
                else
                {
                    Log.Warning("Nothing to zoom to - " + bgc);
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }

    /// <summary>
    /// Handles a chart mouse move — empty, as in Java (Java <c>chartMouseMoved</c>).
    /// </summary>
    /// <param name="e">The mouse event.</param>
    public void ChartMouseMoved(MouseEventArgs e)
    {
        _ = e;
    }

    /// <summary>Gets the graph columns (Java <c>getGraphColumnList</c>).</summary>
    /// <returns>The columns.</returns>
    public GraphColumn[] GetGraphColumnList()
    {
        return [.. list];
    }

    /// <summary>
    /// Loads the graph data and builds the chart (Java <c>loadData</c>).
    /// </summary>
    /// <remarks>Java: <c>list = builder.loadData(); JFreeChart chart = builder.createChart(goal.getChartType());</c> then
    /// the chart panel is replaced and, with <c>m_userSelection</c>, the chart-type lookup is added on top. The chart panel
    /// is replaced here as well, so a chart-type change has the same replace semantics as Java's
    /// <c>remove(chartPanel)</c>/<c>new ChartPanel(chart)</c> pair. The data comes from the ported
    /// <c>GraphBuilder.LoadData</c> when it can deliver and from <see cref="LoadGraphColumns"/> otherwise (see the type
    /// remarks).</remarks>
    private void LoadData()
    {
        list = builder.LoadData() ?? LoadGraphColumns();
        CreateChart(builder.GetMGoal()?.ChartType);
        if (m_userSelection)
        {
            InitChartTypeSelector();
        }

        MinimumSize = PanelDimension;
    }   //	loadData

    /// <summary>Creates/replaces the chart renderer (the port of Java's <c>new ChartPanel(chart)</c> block).</summary>
    /// <param name="chartType">The chart type to render.</param>
    private void CreateChart(string? chartType)
    {
        if (m_chartPanel is not null)
        {
            Controls.Remove(m_chartPanel);
        }

        var panel = new ChartPanel(this, chartType)
        {
            //	Java: chartPanel.setSize(getSize()).
            Size = this.Size,
        };
        //	Java: chartPanel.addChartMouseListener(this).
        panel.MouseDoubleClick += (_, e) => ChartMouseClicked(e);
        panel.MouseMove += (_, e) => ChartMouseMoved(e);
        m_chartPanel = panel;
        Controls.Add(panel);
        panel.Dock = DockStyle.Fill;
        //	WinForms docks in reverse z-order; the fill control must be laid out last so the selector stays on top.
        Controls.SetChildIndex(panel, 0);
    }

    /// <summary>
    /// Creates the chart-type selector (the port of Java's <c>VLookup</c> block in <c>loadData</c>).
    /// </summary>
    /// <remarks>Java builds the lookup list through <c>MLookupFactory.getLookup_List(…, AD_Reference_ID)</c> from
    /// <c>SELECT AD_Reference_ID FROM AD_Reference WHERE Name = 'PA_Goal ChartType'</c>; the port reads the same reference
    /// and its <c>AD_Ref_List</c> entries into a <see cref="CComboBox"/> (the ported client has no <c>VLookup</c>).</remarks>
    private void InitChartTypeSelector()
    {
        var adReferenceId = DB.GetSQLValue(null,
            "SELECT AD_Reference_ID FROM AD_Reference WHERE Name = ?", "PA_Goal ChartType");
        if (adReferenceId <= 0)
        {
            Log.Warning("ChartType reference not found - PA_Goal ChartType");
            return;
        }

        var items = new List<object?>();
        try
        {
            const string sql = "SELECT Value, Name FROM AD_Ref_List WHERE AD_Reference_ID=? AND IsActive='Y' ORDER BY Name";
            using var statement = DB.PrepareStatement(sql, new object?[] { adReferenceId }, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var value = reader.IsDBNull(0) ? null : reader.GetString(0);
                var name = reader.IsDBNull(1) ? null : reader.GetString(1);
                items.Add(new ValueNamePair(value, name));
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "ChartType list", exception);
        }

        if (items.Count == 0)
        {
            return;
        }

        var currentType = builder.GetMGoal()?.ChartType ?? CHARTTYPE_BarChart;
        var combo = new CComboBox(items);
        combo.SetSelectedItem(items.FirstOrDefault(item => item is ValueNamePair pair && pair.Value == currentType));
        combo.SelectedIndexChanged += (_, _) =>
        {
            if (m_chartTypeBox?.GetValue() is ValueNamePair selected && selected.Value is { } chartType)
            {
                CreateChart(chartType);
            }
        };
        Controls.Add(combo);
        combo.Dock = DockStyle.Top;
        m_chartTypeBox = combo;
    }

    /// <summary>
    /// Behaviour-verbatim reproduction of <c>MMeasure.getGraphColumnList(MGoal)</c> for the branches the port supports
    /// (see the type remarks). Returns the columns Java would build, or an empty list when the branch is unavailable.
    /// </summary>
    /// <returns>The graph columns of the builder's goal.</returns>
    private List<GraphColumn> LoadGraphColumns()
    {
        var columns = new List<GraphColumn>();
        var goal = builder.GetMGoal();
        if (goal is null)
        {
            return columns;
        }

        var measure = goal.GetMeasure();
        if (measure is null)
        {
            Log.Warning("No Measure for " + goal);
            return columns;
        }

        //	Java Graph.loadData(): list = builder.loadData(), and MMeasure.getGraphColumnList(goal) builds the columns. The method lives in
        //	the model now (the port used to keep a copy here because MMeasure did not have it), so this is a direct call like Java's.
        try
        {
            columns.AddRange(measure.GetGraphColumnList(goal));
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "Graph data - PA_Goal_ID=" + goal.PA_Goal_ID, exception);
        }

        return columns;
    }

    /// <summary>
    /// Zoom to a query — the local port of Java's <c>AEnv.zoom(MQuery)</c> (the ported <see cref="AEnv"/> has no
    /// query-aware zoom).
    /// </summary>
    /// <param name="query">The query.</param>
    /// <remarks>Java reads <c>AD_Table.AD_Window_ID</c>/<c>PO_Window_ID</c> for the query's table name, switches to the
    /// <c>PO_Window_ID</c> when the document is not an SO transaction (<c>DB.isSOTrx</c>, which the port does not
    /// implement) and opens <c>AWindow</c> with the query. The port keeps everything but the <c>IsSOTrx</c> switch (see the
    /// type remarks).</remarks>
    private static void Zoom(MQuery? query)
    {
        var tableName = query?.GetTableName();
        if (string.IsNullOrEmpty(tableName))
        {
            return;
        }

        var adWindowId = DB.GetSQLValue(null, "SELECT AD_Window_ID FROM AD_Table WHERE TableName=?", tableName);
        //	Java: AEnv.zoom(MQuery) also reads PO_Window_ID and DB.isSOTrx; neither is available in the port.
        if (adWindowId == 0)
        {
            return; //	Nothing to zoom to
        }

        Log.Config(query + " (AD_Window_ID=" + adWindowId + ")");
        var frame = new AWindow();
        if (!frame.InitWindow(adWindowId, query))
        {
            return;
        }

        AEnv.AddToWindowManager(frame);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            AEnv.ShowMaximized(frame);
        }
        else
        {
            AEnv.ShowCenterScreen(frame);
        }
    }

    /// <summary>
    /// The chart renderer: the GDI+ replacement of Java's <c>ChartPanel</c> (see the type remarks for the exact list of
    /// JFreeChart behaviours that are not reproduced).
    /// </summary>
    /// <remarks>The renderer paints the same category-plot content as JFreeChart's category charts: title, value axis with
    /// tick labels, category axis with the column labels, both axis titles, one bar per graph column and the
    /// <c>Y_Target</c> line with its label. It also performs the entity hit test Java delegated to JFreeChart.</remarks>
    private sealed class ChartPanel : CPanel
    {
        /// <summary>Left margin reserved for the value-axis tick labels.</summary>
        private const int LeftMargin = 52;

        /// <summary>Right margin.</summary>
        private const int RightMargin = 12;

        /// <summary>Top margin reserved for the title.</summary>
        private const int TopMargin = 26;

        /// <summary>Bottom margin reserved for the category labels and the X axis title.</summary>
        private const int BottomMargin = 38;

        /// <summary>Number of value-axis divisions.</summary>
        private const int TickCount = 4;

        /// <summary>The owning graph (Java's listener target).</summary>
        private readonly Graph m_graph;

        /// <summary>The chart type (Java <c>JFreeChart</c> passed to the constructor).</summary>
        private readonly string m_chartType;

        /// <summary>The bars painted in the last layout, for the entity hit test.</summary>
        private readonly List<(GraphColumn Column, Rectangle Bounds)> m_bars = [];

        /// <summary>Creates the renderer (the port of <c>new ChartPanel(JFreeChart)</c>).</summary>
        /// <param name="graph">The owning graph.</param>
        /// <param name="chartType">The chart type.</param>
        public ChartPanel(Graph graph, string? chartType)
        {
            m_graph = graph;
            m_chartType = chartType ?? CHARTTYPE_BarChart;
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        /// <summary>
        /// Finds the graph column whose bar covers a point — the port of Java's chart-entity lookup.
        /// </summary>
        /// <param name="point">The point in control coordinates.</param>
        /// <returns>The column, or <see langword="null"/>.</returns>
        public GraphColumn? FindColumn(Point point)
        {
            LayoutChart();
            foreach (var (column, bounds) in m_bars)
            {
                if (bounds.Contains(point))
                {
                    return column;
                }
            }

            return null;
        }

        /// <summary>Paints the chart (the replacement of JFreeChart's <c>draw</c>).</summary>
        /// <param name="e">The paint event.</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var area = ClientRectangle;
            if (area.Width <= 0 || area.Height <= 0)
            {
                return;
            }

            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var background = new SolidBrush(Color.White))
            {
                graphics.FillRectangle(background, area);
            }

            LayoutChart();
            var plot = PlotArea(area);
            if (plot.Width <= 0 || plot.Height <= 0)
            {
                return;
            }

            DrawTitle(graphics, area);
            if (m_graph.list.Count == 0)
            {
                DrawEmptyMessage(graphics, plot);
                return;
            }

            var (minValue, maxValue) = ValueRange();
            DrawValueAxis(graphics, plot, minValue, maxValue);
            DrawBars(graphics, plot);
            DrawTarget(graphics, plot, minValue, maxValue);
            DrawAxisTitles(graphics, area, plot);
            DrawChartTypeNote(graphics, area);
        }

        /// <summary>The plot rectangle inside the control (the replacement of JFreeChart's plot area).</summary>
        /// <param name="area">The control bounds.</param>
        /// <returns>The plot rectangle.</returns>
        private static Rectangle PlotArea(Rectangle area)
            => new(LeftMargin,
                TopMargin,
                area.Width - LeftMargin - RightMargin,
                area.Height - TopMargin - BottomMargin);

        /// <summary>Computes the bar rectangles for the current size (the port of JFreeChart's plot layout).</summary>
        private void LayoutChart()
        {
            m_bars.Clear();
            var plot = PlotArea(ClientRectangle);
            if (plot.Width <= 0 || plot.Height <= 0 || m_graph.list.Count == 0)
            {
                return;
            }

            var (minValue, maxValue) = ValueRange();
            var zeroY = ValueToY(0, plot, minValue, maxValue);
            var slot = (double)plot.Width / m_graph.list.Count;
            var barWidth = Math.Max(1, (int)(slot * 0.7));
            for (var i = 0; i < m_graph.list.Count; i++)
            {
                var column = m_graph.list[i];
                var center = plot.Left + (int)((i * slot) + (slot / 2));
                var valueY = ValueToY(column.GetValue(), plot, minValue, maxValue);
                var top = Math.Min(valueY, zeroY);
                var height = Math.Max(1, Math.Abs(zeroY - valueY));
                m_bars.Add((column, new Rectangle(center - (barWidth / 2), top, barWidth, height)));
            }
        }

        /// <summary>Computes the value range of the plot, always including the zero baseline and the target.</summary>
        /// <returns>The minimum and maximum value.</returns>
        private (double Min, double Max) ValueRange()
        {
            var min = 0.0;
            var max = 0.0;
            foreach (var column in m_graph.list)
            {
                min = Math.Min(min, column.GetValue());
                max = Math.Max(max, column.GetValue());
            }

            if (m_graph.m_Y_Target != 0)
            {
                min = Math.Min(min, m_graph.m_Y_Target);
                max = Math.Max(max, m_graph.m_Y_Target);
            }

            if (max - min == 0)
            {
                max = min + 1;
            }

            return (min, max);
        }

        /// <summary>Maps a value to a Y coordinate.</summary>
        /// <param name="value">The value.</param>
        /// <param name="plot">The plot rectangle.</param>
        /// <param name="min">The range minimum.</param>
        /// <param name="max">The range maximum.</param>
        /// <returns>The Y coordinate.</returns>
        private static int ValueToY(double value, Rectangle plot, double min, double max)
            => plot.Bottom - (int)Math.Round((value - min) / (max - min) * plot.Height);

        /// <summary>Draws the chart title (JFreeChart's chart title; the port draws it with GDI+).</summary>
        /// <param name="graphics">The graphics.</param>
        /// <param name="area">The control bounds.</param>
        private void DrawTitle(Graphics graphics, Rectangle area)
        {
            var title = m_graph.builder.GetMGoal()?.GetMeasure()?.Name;
            if (string.IsNullOrEmpty(title))
            {
                title = m_graph.m_Y_TargetLabel;
            }

            if (string.IsNullOrEmpty(title))
            {
                return;
            }

            var font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
            using var brush = new SolidBrush(Color.FromArgb(0x33, 0x33, 0x33));
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap,
            };
            graphics.DrawString(title, font, brush, new RectangleF(0, 2, area.Width, TopMargin - 4), format);
        }

        /// <summary>Draws the value axis with its tick labels (the port of JFreeChart's range axis).</summary>
        /// <param name="graphics">The graphics.</param>
        /// <param name="plot">The plot rectangle.</param>
        /// <param name="min">The range minimum.</param>
        /// <param name="max">The range maximum.</param>
        private static void DrawValueAxis(Graphics graphics, Rectangle plot, double min, double max)
        {
            using var axisPen = new Pen(Color.FromArgb(0x99, 0x99, 0x99));
            var font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
            using var brush = new SolidBrush(Color.FromArgb(0x33, 0x33, 0x33));
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Far,
                LineAlignment = StringAlignment.Center,
            };
            graphics.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
            var numberFormat = DisplayType.GetNumberFormat(DisplayType.Integer);
            for (var tick = 0; tick <= TickCount; tick++)
            {
                var value = min + ((max - min) * tick / TickCount);
                var y = ValueToY(value, plot, min, max);
                graphics.DrawLine(axisPen, plot.Left - 3, y, plot.Left, y);
                graphics.DrawString(numberFormat.Format((decimal)value), font, brush,
                    new RectangleF(0, y - 8, plot.Left - 5, 16), format);
            }
        }

        /// <summary>Draws the category axis and the bars (the port of JFreeChart's category plot).</summary>
        /// <param name="graphics">The graphics.</param>
        /// <param name="plot">The plot rectangle.</param>
        private void DrawBars(Graphics graphics, Rectangle plot)
        {
            using var axisPen = new Pen(Color.FromArgb(0x99, 0x99, 0x99));
            var labelFont = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
            using var labelBrush = new SolidBrush(Color.FromArgb(0x33, 0x33, 0x33));
            using var labelFormat = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap,
            };
            graphics.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
            var slot = (double)plot.Width / Math.Max(1, m_graph.list.Count);
            for (var i = 0; i < m_bars.Count; i++)
            {
                var (column, bounds) = m_bars[i];
                var color = GraphUtil.GetBackground(i);
                using (var brush = new SolidBrush(color))
                {
                    graphics.FillRectangle(brush, bounds);
                }

                using (var pen = new Pen(GraphUtil.Darker(color, 0.7)))
                {
                    graphics.DrawRectangle(pen, bounds);
                }

                //	Value on top of the bar (JFreeChart's category item tooltip/label area; the port prints the value).
                graphics.DrawString(DisplayType.GetNumberFormat(DisplayType.Integer).Format((decimal)column.GetValue()),
                    labelFont, labelBrush,
                    new RectangleF(bounds.Left - (float)slot, bounds.Top - 12, (float)slot * 2, 12),
                    labelFormat);

                //	Category label.
                var label = column.GetLabel() ?? string.Empty;
                var labelRect = new RectangleF(plot.Left + (float)(i * slot), plot.Bottom + 3,
                    (float)slot, BottomMargin - 16);
                graphics.DrawString(label, labelFont, labelBrush, labelRect, labelFormat);
            }
        }

        /// <summary>Draws the Y target line and its label (Java's Y target line fields).</summary>
        /// <param name="graphics">The graphics.</param>
        /// <param name="plot">The plot rectangle.</param>
        /// <param name="min">The range minimum.</param>
        /// <param name="max">The range maximum.</param>
        private void DrawTarget(Graphics graphics, Rectangle plot, double min, double max)
        {
            if (m_graph.m_Y_Target == 0)
            {
                return;
            }

            var y = ValueToY(m_graph.m_Y_Target, plot, min, max);
            using var pen = new Pen(Color.FromArgb(0xF2, 0x46, 0x4E)) { DashStyle = DashStyle.Dash };
            graphics.DrawLine(pen, plot.Left, y, plot.Right, y);
            if (m_graph.m_Y_TargetLabel is { Length: > 0 } label)
            {
                var font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
                using var brush = new SolidBrush(Color.FromArgb(0xF2, 0x46, 0x4E));
                graphics.DrawString(label, font, brush, plot.Left + 2, y - 12);
            }
        }

        /// <summary>Draws both axis titles (the port of the JFreeChart axis labels).</summary>
        /// <param name="graphics">The graphics.</param>
        /// <param name="area">The control bounds.</param>
        /// <param name="plot">The plot rectangle.</param>
        private void DrawAxisTitles(Graphics graphics, Rectangle area, Rectangle plot)
        {
            var font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
            using var brush = new SolidBrush(Color.FromArgb(0x33, 0x33, 0x33));
            var xLabel = m_graph.builder.GetXAxisLabel();
            if (xLabel.Length > 0)
            {
                using var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                };
                graphics.DrawString(xLabel, font, brush,
                    new RectangleF(plot.Left, area.Height - 16, plot.Width, 14), format);
            }

            var yLabel = m_graph.builder.GetYAxisLabel();
            if (yLabel.Length > 0)
            {
                //	JFreeChart draws the range-axis title rotated 90° counter-clockwise.
                var state = graphics.Save();
                graphics.TranslateTransform(12, plot.Top + (plot.Height / 2f));
                graphics.RotateTransform(-90);
                using var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                };
                graphics.DrawString(yLabel, font, brush, new RectangleF(-plot.Height / 2f, -8, plot.Height, 16), format);
                graphics.Restore(state);
            }
        }

        /// <summary>Notes that only the bar renderer exists for a non-bar chart type (the JFreeChart renderer gap).</summary>
        /// <param name="graphics">The graphics.</param>
        /// <param name="area">The control bounds.</param>
        private void DrawChartTypeNote(Graphics graphics, Rectangle area)
        {
            if (m_chartType == CHARTTYPE_BarChart)
            {
                return;
            }

            var font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
            using var brush = new SolidBrush(Color.FromArgb(0x99, 0x99, 0x99));
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Far,
                LineAlignment = StringAlignment.Near,
            };
            graphics.DrawString("Chart type " + m_chartType + " - bar rendering (JFreeChart gap)", font, brush,
                new RectangleF(0, area.Height - 12, area.Width - 4, 12), format);
        }

        /// <summary>Draws the "no data" message and, for an <c>AD_Chart</c> goal, the renderer gap.</summary>
        /// <param name="graphics">The graphics.</param>
        /// <param name="plot">The plot rectangle.</param>
        private void DrawEmptyMessage(Graphics graphics, Rectangle plot)
        {
            var goal = m_graph.builder.GetMGoal();
            var chartId = goal?.AD_Chart_ID ?? 0;
            var message = chartId > 0
                ? "AD_Chart chart is not rendered (JFreeChart/MChart gap): AD_Chart_ID=" + chartId
                : "No graph data";
            var font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
            using var brush = new SolidBrush(Color.FromArgb(0x99, 0x99, 0x99));
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
            };
            graphics.DrawString(message, font, brush, plot, format);
        }
    }
}
