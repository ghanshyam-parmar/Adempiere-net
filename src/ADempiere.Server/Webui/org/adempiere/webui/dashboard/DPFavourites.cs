using System.Text;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.session;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPFavourites</c> (275 J, partial): the favourites dashboard panel.</summary>
public class DPFavourites : DashboardPanel
{
    /// <summary>favourite.</summary>
    public const string FAVOURITE_DROPPABLE = "favourite";

    /// <summary>deleteFav.</summary>
    public const string DELETE_FAV_DROPPABLE = "deleteFav";

    private int m_AD_Tree_ID;

    /// <summary>Java ctor: resolves the role's menu tree id (as Java createFavouritesPanel does).</summary>
    public DPFavourites()
    {
        var adRoleId = Env.GetAD_Role_ID(Env.GetCtx());
        var treeId = DB.GetSQLValue(null,
            "SELECT COALESCE(r.AD_Tree_Menu_ID, ci.AD_Tree_Menu_ID) FROM AD_ClientInfo ci INNER JOIN AD_Role r ON (ci.AD_Client_ID=r.AD_Client_ID) WHERE AD_Role_ID=?",
            adRoleId);
        m_AD_Tree_ID = treeId <= 0 ? 10 : treeId;
    }

    /// <summary>Java <c>barDBupdate(boolean add, int Node_ID)</c>: insert/delete the AD_TreeBar row for the user.</summary>
    private bool barDBupdate(bool add, int nodeId)
    {
        var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
        var adOrgId = Env.GetContextAsInt(Env.GetCtx(), "#AD_Org_ID");
        var adUserId = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");
        var sql = new StringBuilder();
        if (add)
        {
            sql.Append("INSERT INTO AD_TreeBar (AD_Tree_ID,AD_User_ID,Node_ID, AD_Client_ID,AD_Org_ID, IsActive,Created,CreatedBy,Updated,UpdatedBy) VALUES (")
                .Append(m_AD_Tree_ID).Append(",").Append(adUserId).Append(",").Append(nodeId).Append(",")
                .Append(adClientId).Append(",").Append(adOrgId).Append(",")
                .Append("'Y',SysDate,").Append(adUserId).Append(",SysDate,").Append(adUserId).Append(")");
        }
        else
        {
            sql.Append("DELETE AD_TreeBar WHERE AD_Tree_ID=").Append(m_AD_Tree_ID)
                .Append(" AND AD_User_ID=").Append(adUserId)
                .Append(" AND Node_ID=").Append(nodeId);
        }

        var no = DB.ExecuteUpdate(sql.ToString(), null, null);
        return no == 1;
    }

    /// <summary>Java <c>addItem(Treeitem)</c> - Treeitem is ZK; the drag-drop side is not ported.</summary>
    public void addItem(object? treeitem)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>: a ToolBarButton click opens the menu node via the application desktop.</summary>
    public void onEvent(object? e)
    {
        if (e is not ZkEvent evt || evt.getName() != "onClick" || evt.getTarget() is not ToolBarButton btn)
        {
            return;
        }

        var menuId = 0;
        try
        {
            menuId = int.Parse(btn.getName() ?? string.Empty);
        }
        catch (Exception)
        {
            //	Java: ignore non-numeric names
        }

        if (menuId > 0 && SessionManager.getAppDesktop() is IDesktop desktop)
        {
            desktop.onMenuSelected(menuId);
        }
    }
}
