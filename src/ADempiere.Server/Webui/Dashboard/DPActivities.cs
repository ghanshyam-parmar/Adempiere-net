using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPActivities</c> (225 J, partial): the activities dashboard panel.</summary>
public class DPActivities : DashboardPanel
{
    /// <summary>Java <c>DPActivities()</c>.</summary>
    public DPActivities()
    {
    }

    /// <summary>Java static <c>getNoticeCount()</c>.</summary>
    public static int GetNoticeCount() => 0;

    /// <summary>Java static <c>getRequestCount()</c>.</summary>
    public static int GetRequestCount() => 0;

    /// <summary>Java static <c>getWorkflowCount()</c>.</summary>
    public static int GetWorkflowCount() => 0;

    /// <inheritdoc />
    public override void Refresh(ServerPushTemplate template)
    {
    }
}
