using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPRecentItems</c> (317 J, partial): the recent-items dashboard panel.</summary>
public class DPRecentItems : DashboardPanel
{
    /// <summary>deleteRecentItems.</summary>
    public const string DELETE_RECENTITEMS_DROPPABLE = "deleteRecentItems";

    /// <summary>The tree (ZK tree).</summary>
    public object? tree { get; set; }

    /// <summary>Java ctor.</summary>
    public DPRecentItems()
    {
    }

    /// <summary>The recent items loaded by <c>refresh()</c>.</summary>
    private readonly List<MRecentItem> recentItems = [];

    /// <summary>Java <c>refresh()</c>: delete extra items, load the user/role recent items (MRecentItem).</summary>
    public void refresh()
    {
        recentItems.Clear();
        MRecentItem.DeleteExtraItems(Env.GetCtx());
        var recentItemList = MRecentItem.GetFromUserAndRole(Env.GetCtx());
        if (recentItemList is not null)
        {
            foreach (var recentItem in recentItemList)
            {
                if (recentItem.GetLabel() is null)
                {
                    //	record could have been deleted
                    recentItem.Delete(true);
                    continue;
                }

                recentItems.Add(recentItem);
            }
        }
    }

    /// <inheritdoc />
    public override void refresh(ServerPushTemplate template)
    {
        template.execute(this);
    }

    /// <inheritdoc />
    public override void updateUI()
    {
        refresh();
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>render(Treeitem ti, Object node)</c>: renders a recent-item tree row (the ZK tree render is not ported).</summary>
    public void render(object? ti, object? node)
    {
    }
}
