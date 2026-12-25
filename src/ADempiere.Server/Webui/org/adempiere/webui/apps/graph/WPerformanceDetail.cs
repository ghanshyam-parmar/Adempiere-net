using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.graph;

    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WPerformanceDetail</c> (39 J, partial): the performance-detail window.</summary>
    public class WPerformanceDetail : Component.Window
    {
        /// <summary>The goal.</summary>
        public MGoal? Goal { get; }

        /// <summary>Java ctor: title = goal name; embedded window with the graph.</summary>
        public WPerformanceDetail(MGoal? goal)
        {
            Goal = goal;
            Title = goal?.Name;
        }
    }
