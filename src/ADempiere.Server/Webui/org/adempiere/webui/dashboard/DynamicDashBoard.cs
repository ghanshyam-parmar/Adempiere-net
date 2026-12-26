using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DynamicDashBoard</c> (553 J, partial): the SQL-driven dashboard.</summary>
public class DynamicDashBoard : DashboardPanel
{
    /// <summary>Java ctor.</summary>
    public DynamicDashBoard()
    {
    }

    /// <summary>Java <c>prepareSelectQuery()</c>.</summary>
    public string? prepareSelectQuery() => null;

    /// <summary>Java <c>createRows()</c>.</summary>
    public object? createRows() => null;

    /// <inheritdoc />
    public override void refresh(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>updateUI()</c>: refreshes the dashboard rows (the ZK panels are not ported).</summary>
    public override void updateUI()
    {
    }
}
