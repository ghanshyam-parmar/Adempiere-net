using Adempiere.Server.Webui.Util;

namespace Adempiere.Server.Webui.Dashboard;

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

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPFavourites</c> (275 J, partial): the favourites dashboard panel.</summary>
public class DPFavourites : DashboardPanel
{
    /// <summary>favourite.</summary>
    public const string FAVOURITE_DROPPABLE = "favourite";

    /// <summary>deleteFav.</summary>
    public const string DELETE_FAV_DROPPABLE = "deleteFav";

    /// <summary>Java ctor.</summary>
    public DPFavourites()
    {
    }

    /// <summary>Java <c>addItem(Treeitem)</c>.</summary>
    public void AddItem(object? treeitem)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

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
    public void Refresh()
    {
    }

    /// <inheritdoc />
    public override void Refresh(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPUserFavorites</c> (399 J, partial): the user-favourites dashboard panel.</summary>
public class DPUserFavorites : DashboardPanel
{
    /// <summary>The tree (ZK Tree).</summary>
    public object? Tree { get; set; }

    /// <summary>MTreeFavorite.</summary>
    public object? MTreeFav { get; set; }

    /// <summary>Java ctor.</summary>
    public DPUserFavorites()
    {
    }

    /// <summary>Java <c>initTree()</c>.</summary>
    public void InitTree()
    {
    }

    /// <summary>Java <c>reInitTree()</c>.</summary>
    public void ReInitTree()
    {
    }

    /// <summary>Java <c>run(Treeitem)</c>.</summary>
    public void Run(object? treeItem)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPViews</c> (210 J, partial): the views dashboard panel.</summary>
public class DPViews : DashboardPanel
{
    /// <summary>Java ctor.</summary>
    public DPViews()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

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
