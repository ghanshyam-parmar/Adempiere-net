using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Apps.Graph
{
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
}

namespace Adempiere.Server.Webui.Apps.Form
{
    /// <summary>Port of <c>org.adempiere.webui.apps.form.WMergeUI</c> (41 J, partial): the merge form wrapper.</summary>
    public class WMergeUI
    {
        private readonly WMerge? merge;

        /// <summary>Java ctor.</summary>
        public WMergeUI(WMerge merge) => this.merge = merge;

        /// <summary>Java <c>runProcess()</c>.</summary>
        public void RunProcess() => merge?.RunProcess();

        /// <summary>Java <c>onAfterProcess()</c>.</summary>
        public void OnAfterProcess() => merge?.OnAfterProcess();
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromFactory</c> (91 J, partial): the create-from registry.</summary>
    public static class WCreateFromFactory
    {
        private static readonly Dictionary<int, Type> RegisteredClasses = [];

        /// <summary>Java <c>registerClass(int ad_table_id, Class)</c>.</summary>
        public static void RegisterClass(int adTableId, Type type) => RegisteredClasses[adTableId] = type;

        /// <summary>The registered class for a table (Java getClass).</summary>
        public static Type? GetClass(int adTableId) => RegisteredClasses.TryGetValue(adTableId, out var type) ? type : null;
    }

    /// <summary>Stub for the Javadoc-deprecated <c>WMerge</c> methods called by WMergeUI (the full class is a later increment).</summary>
    public class WMerge
    {
        /// <summary>Java <c>runProcess()</c>.</summary>
        public void RunProcess()
        {
        }

        /// <summary>Java <c>onAfterProcess()</c>.</summary>
        public void OnAfterProcess()
        {
        }
    }
}
