using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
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

    /// <summary>Java chkExpand: the expand/collapse check box (the panel UI construction is not ported).</summary>
    private readonly Checkbox chkExpand = new();

    /// <summary>Java hint: the hint box shown while the tree has no children (ZK Div not ported).</summary>
    private object? hint = null;

    /// <summary>Java trashCan: the delete drop target (ZK Image not ported).</summary>
    private object? trashCan = null;

    /// <summary>Java tModel: the favourites tree model built by <see cref="initTree"/>.</summary>
    private SimpleFavoriteTreeModel? tModel = null;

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

        //	The ZK Tree construction is not ported; the model is built through SimpleFavoriteTreeModel.initADTree as in
        //	Java. The ZK tree open/collapse traversal of initTree and the tree data listener registration are not ported.
        tModel = SimpleFavoriteTreeModel.initADTree(tree, m_AD_FavTree_ID, 0);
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

    /// <summary>Java <c>onEvent(Event event)</c>: handles the expand check box and the hint/trash-can drop targets.
    /// The ZK Event is the <see cref="ZkEvent"/> stand-in; the right-click (MouseEvent + Menupopup) and drop
    /// (DropEvent with a dragged Treerow/Treeitem) branches are kept with their Java behaviour documented because those
    /// ZK types are not ported (see ADTreeFavoriteOnDropListener for the drop actions).</summary>
    public void onEvent(object? eventArg)
    {
        if (eventArg is not ZkEvent evt)
        {
            return;
        }

        var comp = evt.getTarget();
        var eventName = evt.getName();

        if (eventName == "onCheck" && ReferenceEquals(comp, chkExpand))
        {
            expandOnCheck();
        }

        if (eventName == "onRightClick" && ReferenceEquals(comp, hint))
        {
            // Java: builds a Menupopup with the add-folder Menuitem
            // (ADTreeFavoriteOnDropListener.MENU_ITEM_ADD_FOLDER) whose click listener is
            // SimpleFavoriteTreeModel.listener.new AddFolderListener(tModel.getRoot()), then opens it after the pointer.
            // The ZK Menupopup/Menuitem wiring is not ported.
        }

        if (eventName == "onDrop" && (ReferenceEquals(comp, hint) || ReferenceEquals(comp, trashCan)))
        {
            // Java: DropEvent.getDragged() is a Treerow whose parent Treeitem's value is either the main-menu ID
            // (on the hint) or a SimpleTreeNode (on the trash can):
            //   hint     -> ADTreeFavoriteOnDropListener.insertNodeMenu(sourceID, 0, null, 0) (when dragged != target)
            //   trashCan -> ADTreeFavoriteOnDropListener.deleteNodeMenu(sourceNode)
            // The ZK DropEvent/Treerow/Treeitem types are not ported.
        }
    }

    /// <summary>Java <c>expandAll()</c>: checks the expand check box and expands every node (TreeUtils.expandAll).</summary>
    public void expandAll()
    {
        if (!chkExpand.isChecked())
        {
            chkExpand.setChecked(true);
        }

        if (tree is ITree itree && itree.GetTreechildren() is not null)
        {
            TreeUtils.expandAll(itree);
        }
    }

    /// <summary>Java <c>collapseAll()</c>: unchecks the expand check box and collapses every node (TreeUtils.collapseAll).</summary>
    public void collapseAll()
    {
        if (chkExpand.isChecked())
        {
            chkExpand.setChecked(false);
        }

        if (tree is ITree itree && itree.GetTreechildren() is not null)
        {
            TreeUtils.collapseAll(itree);
        }
    }

    /// <summary>Java private <c>expandOnCheck()</c>: the expand check box drives expandAll/collapseAll.</summary>
    private void expandOnCheck()
    {
        if (chkExpand.isChecked())
        {
            expandAll();
        }
        else
        {
            collapseAll();
        }
    }

    /// <summary>Java <c>onChange(TreeDataEvent event)</c>: shows the hint box while the favourites tree has no children
    /// and hides it otherwise. The ZK <c>TreeDataEvent</c> is adapted to the <see cref="ZkListDataEvent"/> stand-in
    /// (same INTERVAL_ADDED / INTERVAL_REMOVED constants); the child count comes from the model built in <see cref="initTree"/>.</summary>
    public void onChange(ZkListDataEvent eventArg)
    {
        if (eventArg.Type == ZkListDataEvent.INTERVAL_ADDED
            || eventArg.Type == ZkListDataEvent.INTERVAL_REMOVED)
        {
            var childCount = tModel?.getRoot()?.Children.Count ?? 0;
            if (childCount == 0)
            {
                // The tree is empty and won't occupy screen space so it can't serve as a drop target.
                // Make the hint box visible to provide a drop target and give the user a text
                // hint as to what they can do.
                showHint();
            }
            else
            {
                hideHint();
            }
        }
    }

    /// <summary>Java private <c>hideHint()</c>: hides the hint box and left-aligns the favourites panel. The ZK Div/Box
    /// widgets are not constructed by the partial port, so only the hint presence check is kept.</summary>
    private void hideHint()
    {
        if (hint is not null)
        {
            // Java: bxFav.setAlign("left"); hint.setVisible(false);
        }
    }

    /// <summary>Java private <c>showHint()</c>: shows the hint box and centres it in the favourites panel. The ZK Div/Box
    /// widgets are not constructed by the partial port, so only the hint presence check is kept.</summary>
    private void showHint()
    {
        if (hint is not null)
        {
            // Java: bxFav.setAlign("center"); hint.setVisible(true);
        }
    }
}
