using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using Adempiere.Core.Domains.Models;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.session;
using org.adempiere.webui.theme;
using org.adempiere.webui.util;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.dashboard;

/// <summary>
/// Port of <c>org.adempiere.webui.dashboard.DPRecentItems</c> (Java 317 lines): the "Recent Items" dashboard panel. It
/// builds the panel/toolbar (trash can accepting dropped recent-item rows, refresh button), creates the tree (single
/// selection, 100% width, no fixed layout, "menu-tree" class, this renderer), loads the user/role recent items (deleting
/// stale rows whose label is null and purging extra items) into the tree model, renders each row (label + menu action
/// icon, draggable "deleteRecentItems" row, click/double-click listeners, tooltip) and handles clicking a recent item
/// (window change: open the window with the record's equal query; menu option: select the menu on the desktop), refresh
/// clicks and drops on the trash can (removes the node from the model and deletes the recent item, then refreshes).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK <c>Panel</c>/<c>Panelchildren</c>/<c>Toolbar</c>/<c>Toolbarbutton</c>/<c>Tree</c>/<c>Treerow</c>/
/// <c>Treecell</c>/<c>Treeitem</c>/<c>Vbox</c> → the ported component stand-ins (<see cref="Component.Panel"/>,
/// <see cref="Component.Panelchildren"/>, <see cref="Component.ToolBar"/>, <see cref="Component.ToolBarButton"/>,
/// <see cref="Component.Tree"/>, <see cref="Component.Treeitem"/>); <c>Box bxRecentItems</c> is typed as the ported
/// <see cref="Component.Vbox"/> it is instantiated as.</item>
/// <item><c>ITheme.DASHBOARD_DELETE_IMAGE</c>/<c>DASHBOARD_REFRESH_IMAGE</c> → the ported
/// <see cref="ITheme"/> constants; <c>AEnv.getMenuIconFile(action)</c> → the ported
/// <see cref="AEnv.getMenuIconFile"/>.</item>
/// <item><c>Msgs.parseTranslation</c> → <see cref="Msg.ParseTranslation"/>; <c>MMenu.getFromId(...).getAction()</c> →
/// <see cref="MMenu.GetFromId"/> + the generated <see cref="X_AD_Menu.Action"/> property.</item>
/// <item><c>MRecentItem.deleteEx(force)</c> → <see cref="MRecentItem.Delete(bool)"/>; <c>getFromUserAndRole</c> →
/// <see cref="MRecentItem.GetFromUserAndRole(IDictionary{string,object?})"/>; <c>deleteExtraItems</c> →
/// <see cref="MRecentItem.DeleteExtraItems(IDictionary{string,object?})"/>; recent-item fields <c>getAD_Table_ID()</c>/
/// <c>getRecord_ID()</c>/<c>getAD_Window_ID()</c>/<c>getAD_Menu_ID()</c> → the generated int properties.</item>
/// <item><c>MTable.getTableName</c> → <see cref="MTable.GetTableName"/>; <c>MQuery.getEqualQuery</c> →
/// <see cref="MQuery.GetEqualQuery(string, int)"/>; <c>SessionManager.getAppDesktop().openWindow/onMenuSelected</c> →
/// the ported <see cref="IDesktop.openWindow(int, MQuery?)"/> / <see cref="IDesktop.onMenuSelected(int)"/>.</item>
/// <item><c>DropEvent</c> → the ported <see cref="org.adempiere.webui.@event.DropEvent"/> (<c>getDragged()</c>); the
/// other events are a <see cref="ZkEvent"/> (name + target) or the raw target component.</item>
/// <item><b>Java bug fix:</b> the drop handler calls <c>tModel.getPath(getRoot(), sourceNode)</c> where Java's
/// <c>getRoot()</c> is the ZK component root (a <c>Component</c>), not a <c>SimpleTreeNode</c> (a compile error in the
/// Java source); the port passes the model root <c>tModel.getRoot()</c>, which is what the call needs.</item>
/// <item>The tree model is the ported <see cref="SimpleTreeModel"/> (root node + <see cref="SimpleTreeNode.Children"/>);
/// the <see cref="Component.Tree.setModel"/> call materialises/rebuilds the tree items from the model (ZK tree data
/// events are not ported).</item>
/// </list>
/// </remarks>
public class DPRecentItems : DashboardPanel
{
    /// <summary>deleteRecentItems.</summary>
    public const string DELETE_RECENTITEMS_DROPPABLE = "deleteRecentItems";

    //  Messages
    private const string MSG_RecentItemsTooltip = "@DPRecentItems_RecentItemsTooltip@";
    private const string MSG_ItemTooltip = "@DPRecentItems_ItemTooltip@";
    private const string MSG_TrashcanTooltip = "@DPRecentItems_TrashcanTooltip@";
    private const string MSG_RefreshTooltip = "@DPRecentItems_RefreshToolTip@";

    /// <summary>The tree (Java <c>public Tree tree</c>).</summary>
    public Component.Tree? tree = null;

    private SimpleTreeModel? tModel;

    private SimpleTreeNode? mroot = null;

    private Component.Vbox? bxRecentItems;

    private Component.ToolBarButton? refreshButton = null;

    private Component.ToolBarButton? trashCan = null;

    /// <summary>Java <c>DPRecentItems()</c>: builds the components.</summary>
    public DPRecentItems()
    {
        initCoponents();
    }

    /// <summary>Java private <c>initCoponents()</c>: panel/children/vbox, the toolbar with the trash can (droppable
    /// target for recent-item rows) and the refresh button, then refresh.</summary>
    private void initCoponents()
    {
        var tooltiptext = Msg.ParseTranslation(Env.GetCtx(), MSG_RecentItemsTooltip);

        this.setTooltiptext(tooltiptext);
        var panel = new Component.Panel();
        panel.setTooltiptext(tooltiptext);
        this.appendChild(panel);

        var recentItemContent = new Component.Panelchildren();
        panel.appendChild(recentItemContent);

        bxRecentItems = new Component.Vbox();
        bxRecentItems.setWidth("100%");
        bxRecentItems.setHeight("100%");
        bxRecentItems.setTooltiptext(tooltiptext);

        recentItemContent.appendChild(bxRecentItems);

        var recentItemsToolbar = new Component.ToolBar("horizontal");  //  Align start (left) is the default
        recentItemsToolbar.setTooltiptext(tooltiptext);
        recentItemsToolbar.setHeight("18px");
        this.appendChild(recentItemsToolbar);

        trashCan = new Component.ToolBarButton(null, ITheme.DASHBOARD_DELETE_IMAGE);
        trashCan.setTooltiptext(Msg.ParseTranslation(Env.GetCtx(), MSG_TrashcanTooltip));
        trashCan.setDroppable(DELETE_RECENTITEMS_DROPPABLE);
        trashCan.addEventListener("onDrop", this);
        trashCan.setStyle("margin: 5px");
        recentItemsToolbar.appendChild(trashCan);

        refreshButton = new Component.ToolBarButton(null, ITheme.DASHBOARD_REFRESH_IMAGE);
        refreshButton.setTooltiptext(Msg.ParseTranslation(Env.GetCtx(), MSG_RefreshTooltip));
        refreshButton.addEventListener("onClick", this);
        refreshButton.setStyle("margin: 5px");
        recentItemsToolbar.appendChild(refreshButton);
        //
        refresh();
    }

    /// <summary>Java private <c>initTree()</c>: creates the tree on first use (single selection, 100% width, no fixed
    /// layout, border none, "menu-tree" class, this renderer), clears it, creates the root node/model and sets the
    /// tree's model.</summary>
    private void initTree()
    {
        if (tree == null)
        {
            tree = new Component.Tree();
            tree.setMultiple(false);
            tree.setWidth("100%");
            tree.setFixedLayout(false);
            tree.setStyle("border:none");
            tree.setClass("menu-tree");
            tree.setTreeitemRenderer(this);
            bxRecentItems!.appendChild(tree);
        }

        tree.clear();
        if (tree.getChildren().Count > 0)
        {
            tree.removeChild(tree.getChildren()[0]);
        }

        mroot = new SimpleTreeNode(null, null);
        tModel = new SimpleTreeModel(mroot);
        tree.setModel(tModel);
    }

    /// <summary>Java <c>refresh()</c>: rebuilds the tree, deletes extra recent items, loads the user/role recent items
    /// (deleting rows whose label is null), adds one node per item under the root and sets the model again to force the
    /// redraw.</summary>
    public void refresh()
    {
        initTree();

        //  Delete Unnecessary Items
        MRecentItem.DeleteExtraItems(Env.GetCtx());
        var recentItemList = MRecentItem.GetFromUserAndRole(Env.GetCtx());
        if (recentItemList != null && recentItemList.Count != 0)
        {
            foreach (var recentItem in recentItemList)
            {
                var label = recentItem.GetLabel();
                if (label == null)
                {
                    recentItem.Delete(true);
                    continue;  //  record could have been deleted
                }

                var treeNode = new SimpleTreeNode(recentItem, null);
                mroot!.Children.Add(treeNode);
            }
        }

        tree!.setModel(tModel);  //  Force redraw
    }

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: a click on a recent-item row opens the window with the record's equal query
    /// (window change) or selects the menu on the desktop (menu option); a click on the refresh button refreshes; a drop
    /// on the trash can removes the dragged node from the tree model, deletes the recent item (not forced) and refreshes.
    /// </summary>
    public void onEvent(object? evt)
    {
        var zkEvent = evt as ZkEvent;
        var comp = zkEvent?.getTarget() ?? evt;
        var eventName = zkEvent?.getName();

        /**
         * Click on the menu to open that item
         */
        if (eventName == "onClick")
        {
            if (comp is Component.Treerow treerow)
            {
                var treeitem = treerow.getParent();
                var value = treeitem?.getValue();

                var stn = value as SimpleTreeNode;
                var recentItem = stn?.Data as MRecentItem;
                //  Open
                if (recentItem != null)
                {
                    //  Is a window change
                    if (!recentItem.IsOptionMenu())
                    {
                        var tableName = MTable.GetTableName(Env.GetCtx(), recentItem.AD_Table_ID);
                        var query = MQuery.GetEqualQuery(tableName + "_ID", recentItem.Record_ID);
                        if (SessionManager.getAppDesktop() is IDesktop desktop)
                        {
                            desktop.openWindow(recentItem.AD_Window_ID, query);
                        }
                    }
                    else
                    {
                        if (SessionManager.getAppDesktop() is IDesktop desktop)
                        {
                            desktop.onMenuSelected(recentItem.AD_Menu_ID);
                        }
                    }
                }
            }
        }

        if (eventName == "onClick")
        {
            if (comp is Component.ToolBarButton && ReferenceEquals(comp, refreshButton))  //  Refresh button
            {
                refresh();
            }
        }
        else if (evt is org.adempiere.webui.@event.DropEvent de)
        {
            var tr = de.getDragged() as Component.Treerow;

            //  src.getValue is the SimpleTreeNode
            var src = tr?.getParent();

            if (ReferenceEquals(comp, trashCan) && src != null)
            {
                var sourceNode = src.getValue() as SimpleTreeNode;
                if (sourceNode != null)
                {
                    //  Java: tModel.getPath(getRoot(), sourceNode) - getRoot() there is the ZK component root (a
                    //  compile error); the model root is what the path lookup needs.
                    var path = tModel!.getPath(tModel.getRoot(), sourceNode);

                    if (path != null && path.Length > 0)
                    {
                        var parentNode = tModel.getRoot();
                        var index = path.Length - 1;
                        for (var i = 0; i < index; i++)
                        {
                            parentNode = tModel.getChild(parentNode, path[i]);
                        }

                        parentNode!.Children.RemoveAt(path[index]);
                    }

                    var recentItem = sourceNode.Data as MRecentItem;
                    recentItem?.Delete(false);

                    refresh();
                }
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
        bxRecentItems!.invalidate();
    }

    /// <summary>
    /// Java <c>render(Treeitem ti, Object node)</c>: renders a recent-item row — Treecell with the item label and the
    /// menu action icon (menu icon of the menu's action, or the default when no menu), first render creates the Treerow
    /// with click/double-click listeners, the row is draggable "deleteRecentItems", the tooltip is the translated label
    /// + item tooltip and the node becomes the item value.
    /// </summary>
    public void render(object? ti, object? node)
    {
        if (ti is not Component.Treeitem item || node is not SimpleTreeNode stn
            || stn.Data is not MRecentItem recentItem)
        {
            return;
        }

        var label = recentItem.GetLabel();
        var action = "";
        if (recentItem.AD_Menu_ID != 0)
        {
            var menu = MMenu.GetFromId(Env.GetCtx(), recentItem.AD_Menu_ID);
            action = menu?.Action ?? "";
        }

        var image = AEnv.getMenuIconFile(action);
        var tc = new Component.Treecell(label, image);

        Component.Treerow tr;
        if (item.getTreerow() == null)
        {
            tr = new Component.Treerow();
            tr.setParent(item);
            tr.addEventListener("onClick", this);
            tr.addEventListener("onDoubleClick", this);
        }
        else
        {
            tr = item.getTreerow()!;
            tr.getChildren().Clear();
        }

        tr.setDraggable(DELETE_RECENTITEMS_DROPPABLE);
        tc.setParent(tr);
        item.setTooltiptext(Msg.ParseTranslation(Env.GetCtx(), label + "\n\n" + MSG_ItemTooltip));
        item.setValue(node);
    }
}
