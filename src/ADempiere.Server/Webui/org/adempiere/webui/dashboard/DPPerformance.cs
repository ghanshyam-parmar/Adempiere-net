using Component = org.adempiere.webui.component;
using org.adempiere.webui.apps.graph;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPPerformance</c> (37 J).</summary>
public class DPPerformance : DashboardPanel
{
    /// <summary>The performance-analysis panel (Java <c>WPAPanel.get()</c>).</summary>
    public WPAPanel? paPanel { get; }

    /// <summary>Java ctor: appends the singleton WPAPanel.</summary>
    public DPPerformance()
    {
        paPanel = WPAPanel.get();
    }
}

