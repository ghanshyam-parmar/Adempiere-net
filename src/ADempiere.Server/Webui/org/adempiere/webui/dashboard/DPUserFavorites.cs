using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPUserFavorites</c> (399 J, partial): the user-favourites dashboard panel.</summary>
public class DPUserFavorites : DashboardPanel
{
    /// <summary>The tree (ZK tree).</summary>
    public object? tree { get; set; }

    /// <summary>MTreeFavorite.</summary>
    public object? mTreeFav { get; set; }

    private int m_AD_FavTree_ID = -1;
    private int AD_Role_ID;
    private int AD_Client_ID;
    private int AD_Org_ID;
    private int AD_User_ID;

    /// <summary>Java ctor: env ids + initTree().</summary>
    public DPUserFavorites()
    {
        AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
        AD_Role_ID = Env.GetAD_Role_ID(Env.GetCtx());
        AD_User_ID = Env.GetAD_User_ID(Env.GetCtx());
        AD_Org_ID = Env.GetAD_Org_ID(Env.GetCtx());
        initTree();
    }

    /// <summary>Java <c>initTree()</c>: resolve or create the AD_Tree_Favorite (MTreeFavorite.getTreeID).</summary>
    public void initTree()
    {
        if (m_AD_FavTree_ID == -1)
        {
            mTreeFav = new MTreeFavorite(Env.GetCtx(), 0, null);
            m_AD_FavTree_ID = ((MTreeFavorite)mTreeFav).GetTreeID(AD_Role_ID, AD_User_ID, AD_Client_ID);
        }

        if (m_AD_FavTree_ID == -1)
        {
            var fav = (MTreeFavorite)mTreeFav!;
            fav.Set_ValueOfColumn("AD_Client_ID", AD_Client_ID);
            fav.Set_ValueOfColumn("AD_Org_ID", AD_Org_ID);
            fav.Set_ValueOfColumn("AD_Role_ID", AD_Role_ID);
            fav.Set_ValueOfColumn("AD_User_ID", AD_User_ID);
            if (!fav.Save())
            {
                throw new Exception("Could not create Tree.");
            }

            m_AD_FavTree_ID = fav.AD_Tree_Favorite_ID;
        }

        //	The ZK Tree / SimpleFavoriteTreeModel.initADTree part is not ported (no ZK).
    }

    /// <summary>Java <c>reInitTree()</c>: recreate the tree (ZK tree clear is not ported).</summary>
    public void reInitTree()
    {
        initTree();
    }

    /// <summary>Java <c>run(Treeitem)</c>.</summary>
    public void run(object? treeItem)
    {
    }
}
