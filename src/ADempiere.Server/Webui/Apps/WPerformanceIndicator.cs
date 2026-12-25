using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.graph;

    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WPerformanceIndicator</c> (206 J, partial): the goal performance indicator.</summary>
    public class WPerformanceIndicator
    {
        /// <summary>The goal (Java getGoal).</summary>
        public MGoal? Goal { get; }

        /// <summary>Java ctor.</summary>
        public WPerformanceIndicator(MGoal? goal) => Goal = goal;

        /// <summary>Java <c>getGoal()</c>.</summary>
        public MGoal? GetGoal() => Goal;

        /// <summary>Java <c>updateDisplay()</c>.</summary>
        public void UpdateDisplay()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
