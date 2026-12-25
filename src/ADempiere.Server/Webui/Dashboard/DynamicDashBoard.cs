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
    public string? PrepareSelectQuery() => null;

    /// <summary>Java <c>createRows()</c>.</summary>
    public object? CreateRows() => null;

    /// <inheritdoc />
    public override void Refresh(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
