namespace org.adempiere.webui.apps.graph;

    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WGraph</c> (584 J, partial): the goal graph.</summary>
    public class WGraph
    {
        /// <summary>The goal (Java setGoal).</summary>
        public Compiere.Model.MGoal? Goal { get; private set; }

        /// <summary>The zoom.</summary>
        public int Zoom { get; private set; }

        /// <summary>Chart selection (Java isChartSelection/setChartSelection).</summary>
        public bool chartSelection { get; private set; }

        /// <summary>Java <c>WGraph()</c>.</summary>
        public WGraph()
        {
        }

        /// <summary>Java <c>WGraph(MGoal)</c>.</summary>
        public WGraph(Compiere.Model.MGoal goal) => Goal = goal;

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
    }
