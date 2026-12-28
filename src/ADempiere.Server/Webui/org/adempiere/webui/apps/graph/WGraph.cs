using org.adempiere.webui.@event;

namespace org.adempiere.webui.apps.graph;

    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WGraph</c> (584 J, partial): the goal graph.</summary>
    public class WGraph
    {
        /// <summary>The goal (Java setGoal).</summary>
        public Compiere.Model.MGoal? Goal { get; private set; }

        /// <summary>The zoom.</summary>
        public int Zoom { get; private set; }

        /// <summary>Java boolean m_hideTitle.</summary>
        public bool m_hideTitle { get; set; }

        /// <summary>Java boolean m_renderTable.</summary>
        private bool m_renderTable;

        /// <summary>Java boolean m_renderChart (default true).</summary>
        private bool m_renderChart = true;

        /// <summary>Java m_point0_0 (a Point).</summary>
        public Point? m_point0_0 { get; set; }

        /// <summary>Java String m_Y_TargetLabel.</summary>
        private string? m_Y_TargetLabel;

        /// <summary>Java builder axis labels (GraphBuilder is not ported; the labels are stored directly).</summary>
        private string? m_X_AxisLabel;

        private string? m_Y_AxisLabel;

        /// <summary>Java int zoomFactor.</summary>
        private int zoomFactor;

        /// <summary>Java GraphColumn[] list (not ported; objects).</summary>
        private object?[] list = [];

        /// <summary>Simple Point substitute (java.awt.Point).</summary>
        public struct Point
        {
            /// <summary>x.</summary>
            public int x;

            /// <summary>y.</summary>
            public int y;
        }

        /// <summary>Chart selection (Java isChartSelection/setChartSelection).</summary>
        public bool chartSelection { get; private set; }

        /// <summary>Java <c>WGraph()</c>.</summary>
        public WGraph()
        {
        }

        /// <summary>Java <c>WGraph(MGoal)</c>.</summary>
        public WGraph(Compiere.Model.MGoal goal) => Goal = goal;

        /// <summary>
        /// Java <c>WGraph(MGoal goal, int zoom, boolean chartSelection, boolean hideTitle, boolean renderTable,
        /// boolean renderChart)</c>: stores the goal/zoom/flags and renders. Java also calls <c>loadData()</c> (the
        /// JFreeChart GraphBuilder is not ported; <c>loadData</c> is the documented gap), so only <see cref="render"/>
        /// runs here.
        /// </summary>
        public WGraph(Compiere.Model.MGoal goal, int zoom, bool chartSelection, bool hideTitle, bool renderTable,
            bool renderChart)
            : this(goal)
        {
            this.chartSelection = chartSelection;
            zoomFactor = zoom;
            m_hideTitle = hideTitle;
            m_renderTable = renderTable;
            m_renderChart = renderChart;

            render();
        }

        /// <summary>Java <c>setGoal(MGoal)</c>.</summary>
        public void setGoal(Compiere.Model.MGoal goal) => Goal = goal;

        /// <summary>Java <c>isChartSelection</c>.</summary>
        public bool isChartSelection() => chartSelection;

        /// <summary>Java <c>setChartSelection</c>.</summary>
        public void setChartSelection(bool chartSelection) => this.chartSelection = chartSelection;

        /// <summary>Java <c>render()</c>.</summary>
        public void render()
        {
        }
    
        /// <summary>Java <c>getPoint0_0()</c>.</summary>
        public Point? getPoint0_0() => m_point0_0;

        /// <summary>Java <c>getX_AxisLabel()</c>.</summary>
        public string? getX_AxisLabel() => m_X_AxisLabel;

        /// <summary>Java <c>setX_AxisLabel(String)</c>.</summary>
        public void setX_AxisLabel(string? axisLabel) => m_X_AxisLabel = axisLabel;

        /// <summary>Java <c>getY_AxisLabel()</c>.</summary>
        public string? getY_AxisLabel() => m_Y_AxisLabel;

        /// <summary>Java <c>setY_AxisLabel(String)</c>.</summary>
        public void setY_AxisLabel(string? axisLabel) => m_Y_AxisLabel = axisLabel;

        /// <summary>Java <c>getY_TargetLabel()</c>.</summary>
        public string? getY_TargetLabel() => m_Y_TargetLabel;

        /// <summary>Java <c>setY_TargetLabel(String targetLabel, double target)</c>.</summary>
        public void setY_TargetLabel(string? targetLabel, double target) => m_Y_TargetLabel = targetLabel;

        /// <summary>Java <c>getZoomFactor()</c>.</summary>
        public int getZoomFactor() => zoomFactor;

        /// <summary>Java <c>setZoomFactor(int)</c>.</summary>
        public void setZoomFactor(int zoomFactor) => this.zoomFactor = zoomFactor;

        /// <summary>Java <c>isRenderTable()</c>.</summary>
        public bool isRenderTable() => m_renderTable;

        /// <summary>Java <c>setRenderTable(boolean)</c>.</summary>
        public void setRenderTable(bool mRenderTable) => this.m_renderTable = mRenderTable;

        /// <summary>Java <c>isRenderChart()</c>.</summary>
        public bool isRenderChart() => m_renderChart;

        /// <summary>Java <c>setRenderChart(boolean)</c>.</summary>
        public void setRenderChart(bool mRenderChart) => m_renderChart = mRenderChart;

        /// <summary>Java <c>chartMouseClicked(int index)</c>: zooms to the clicked graph column query (GraphColumn is not
        /// ported).</summary>
        public void chartMouseClicked(int index)
        {
            if (index < 0 || index >= list.Length)
            {
                return;
            }
        }

        /// <summary>Java <c>chartMouseMoved(ChartMouseEvent event)</c> - empty in Java.</summary>
        public void chartMouseMoved(object? chartMouseEvent)
        {
        }

        /// <summary>Java <c>getGraphColumnList()</c>: the graph columns.</summary>
        public object?[] getGraphColumnList() => list;

        /// <summary>Java <c>onEvent(Event event)</c>: chart mouse events (the ZK Event type is not ported).</summary>
        public void onEvent(object? eventArg)
        {
        }

        /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: rebuilds the chart for the selected value (the JFreeChart
        /// builder is not ported).</summary>
        public void valueChange(ValueChangeEvent evt)
        {
            var value = evt.getNewValue();
            if (value is null || value.ToString()!.Trim().Length == 0)
            {
                return;
            }
        }
}
