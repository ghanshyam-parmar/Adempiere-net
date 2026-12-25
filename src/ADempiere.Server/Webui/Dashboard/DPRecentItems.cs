using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPRecentItems</c> (317 J, partial): the recent-items dashboard panel.</summary>
public class DPRecentItems : DashboardPanel
{
    /// <summary>deleteRecentItems.</summary>
    public const string DELETE_RECENTITEMS_DROPPABLE = "deleteRecentItems";

    /// <summary>The tree (ZK Tree).</summary>
    public object? Tree { get; set; }

    /// <summary>Java ctor.</summary>
    public DPRecentItems()
    {
    }

    /// <summary>Java <c>refresh()</c>.</summary>
    public void refresh()
    {
    }

    /// <inheritdoc />
    public override void refresh(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
