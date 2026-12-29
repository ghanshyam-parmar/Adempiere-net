using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.desktop;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using org.zkoss.zk.ui.@event;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ADTreeFavoriteOnDropListener</c> (Java 709 lines): the controller for the
/// DPUserFavorite dashboard panel, handling drag, drop and context-menu events of the user-favorite tree. On a right
/// click on a row it selects the item, sends the tree onRightClick event and opens the popup menu with Delete (all
/// nodes), StartExpanded/StartCollapsed and Rename (folder nodes, from the MTreeFavoriteNode's collapsible flag) and
/// add.folder. On a drop it moves a favorite node (duplicate checks through MTreeFavorite.isMenuAvailable; duplicate
/// -> "its.already.there" warning; drop onto a folder shows the insert-after/move-into popup; otherwise the move is
/// applied) or inserts a menu dragged from the menu panel (as a new favorite node after the target or into the folder,
/// with duplicate checks). The move/insert/delete operations update the tree model, select and send onSelect, and
/// persist to AD_Tree_Favorite_Node (insert/delete node via MTreeFavoriteNode/DB, move updates Parent_ID/SeqNo in an
/// ADTreeFavoriteNode transaction). Folder rename uses WStringEditorDialog and the model rename; expand/collapse
/// toggles the node's IsCollapsible flag. The listener is created once per login through create(Tree, model,
/// MTreeFavorite, windowNo), which resolves the tree-favorite id for the current role/user/client.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The Java static fields <c>tree</c>/<c>treeModel</c>/<c>windowNo</c> are kept as private static fields named
/// <c>s_tree</c>/<c>s_treeModel</c>/<c>s_windowNo</c> (the instance compatibility properties <see cref="Tree"/>/
/// <see cref="treeModel"/> keep the stub's API; a static field and instance property cannot share a name in C#). The
/// role/client/org/user ids are static readonly fields initialised from the context as in Java.</item>
/// <item>Events are read from the ported <see cref="Event"/> / <see cref="ZkEvent"/> / <see cref="DropEvent"/> (or a
/// raw event-name string); the ZK <c>MouseEvent</c> is not ported and the right-click target is the event target
/// (a <see cref="Treerow"/>). <c>Events.sendEvent</c> records the event (no ZK event queue).</item>
/// <item>ZK <c>Menuitem(label, image)</c> and <c>Menupopup.open(target, position)</c> are the ported stand-ins that
/// record the label/image/value and the opened target/position.</item>
/// <item><c>SimpleTreeNode(mtn, new ArrayList())</c> → <see cref="SimpleTreeNode"/> constructed with the MTreeNode
/// and its name (the ported node holds the children list itself); the child-at loops use
/// <see cref="SimpleTreeNode.getChildAt"/> (the ported MTreeNode has no child-at accessor).</item>
/// <item><c>MTreeFavoriteNode</c> is the generated model: <c>setAD_Org_ID/setIsSummary/setNodeName/setParent_ID/
/// setSeqNo</c> become the generated properties; the read-only generated columns AD_Tree_Favorite_ID and AD_Menu_ID
/// use <c>Set_ValueOfColumn</c>; <c>isCollapsible()/setIsCollapsible(boolean)</c> read/write the generated string
/// flag as "Y"/"N"; <c>save()</c> → <see cref="PO.Save(string?)"/> (null trx), <c>saveEx()</c> →
/// <see cref="PO.SaveEx()"/>.</item>
/// <item><c>MTreeFavorite.getTreeID/isMenuAvailable</c> → <see cref="MTreeFavorite.GetTreeID"/> /
/// <see cref="MTreeFavorite.IsMenuAvailable"/>; <c>MMenu.getName()/getAction()</c> → the generated
/// <see cref="X_AD_Menu.Name"/>/<see cref="X_AD_Menu.Action"/>; <c>MTreeNode.getName()</c> →
/// <see cref="MTreeNode.GetName"/>.</item>
/// <item><c>WStringEditorDialog</c> is the ported dialog (title, text, editable, max size; isCancelled/getText) shown
/// through <see cref="IDesktop.showWindow(object?)"/>; <c>FDialog.warn/error</c> are the ported recorders.</item>
/// <item><c>DB.executeUpdate(sql, nodeID, null)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?,
/// string?, int)"/> with a positional parameter list; <c>DB.executeUpdate(sql, trxName)</c> uses the named
/// parameters; <c>trx.getTrxName()</c> → <see cref="Trx.TrxName"/>.</item>
/// <item>Upstream quirks kept: the right-click menu labels use <c>Msg.getMsg(ctx, MENU_ITEM_EXPAND/...)</c> with the
/// menu-item constants as message keys; duplicate checks compare <c>nd_target.getNode_ID() != nd_src.getParent_ID()</c>
/// etc.; drop on a same-folder favorite just moves it.</item>
/// </list>
/// </remarks>
public class ADTreeFavoriteOnDropListener
{
    private static SimpleFavoriteTreeModel? s_treeModel;
    private static int s_windowNo;
    private static Tree? s_tree;
    private static int s_mTreeFavoriteID;
    private static readonly int AD_Role_ID = Env.GetAD_Role_ID(Env.GetCtx());
    private static readonly int AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
    private static readonly int AD_Org_ID = Env.GetContextAsInt(Env.GetCtx(), "#AD_Org_ID");
    private static readonly int AD_User_ID = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");

    /// <summary>Logger (Java static logger).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ADTreeFavoriteOnDropListener));

    /// <summary>DELETE.</summary>
    public const string MENU_ITEM_DELETE = "DELETE";

    /// <summary>StartExpanded.</summary>
    public const string MENU_ITEM_EXPAND = "StartExpanded";

    /// <summary>StartCollapsed.</summary>
    public const string MENU_ITEM_COLLAPSE = "StartCollapsed";

    /// <summary>add.folder.</summary>
    public const string MENU_ITEM_ADD_FOLDER = "add.folder";

    /// <summary>SimpleFavoriteTreeModel.rename.</summary>
    public const string MENU_ITEM_RENAME_FOLDER = "SimpleFavoriteTreeModel.rename";

    /// <summary>The tree (Java static tree; compatibility property).</summary>
    public object? Tree => s_tree;

    /// <summary>The favorites tree model (Java static treeModel; compatibility property).</summary>
    public SimpleFavoriteTreeModel? treeModel => s_treeModel;

    /// <summary>The MTreeFavorite passed to <see cref="create"/> (compatibility property; the Java code only uses it to
    /// resolve the tree-favorite id).</summary>
    public object? mTreeFavorite { get; private set; }

    /// <summary>The window number (Java static windowNo; compatibility property).</summary>
    public int WindowNo => s_windowNo;

    /// <summary>Java static <c>create(Tree, SimpleFavoriteTreeModel, MTreeFavorite, int windowNo)</c>: stores the tree,
    /// model and window number, resolves the tree-favorite id for the current role/user/client and returns the
    /// listener instance.</summary>
    public static ADTreeFavoriteOnDropListener create(object? tree, SimpleFavoriteTreeModel treeModel, MTreeFavorite mTreeFavorite,
        int windowNo)
    {
        s_tree = tree as Tree;
        s_treeModel = treeModel;
        s_windowNo = windowNo;
        s_mTreeFavoriteID = mTreeFavorite.GetTreeID(AD_Role_ID, AD_User_ID, AD_Client_ID);

        return new ADTreeFavoriteOnDropListener { mTreeFavorite = mTreeFavorite };
    }

    /// <summary>Events for right click and menu item dragged source to target folder.</summary>
    public void onEvent(object? eventArg)
    {
        string? eventName = null;
        object? eventTarget = null;
        if (eventArg is ZkEvent zkEvent)
        {
            eventName = zkEvent.getName();
            eventTarget = zkEvent.getTarget();
        }
        else if (eventArg is Event zkUiEvent)
        {
            eventName = zkUiEvent.getName();
            eventTarget = zkUiEvent.getTarget();
        }
        else if (eventArg is string name)
        {
            eventName = name;
        }

        if (Events.ON_RIGHT_CLICK.Equals(eventName))
        {
            Treeitem? target = (eventTarget as Treerow)?.getParent();
            SimpleTreeNode? toNode = target?.getValue() as SimpleTreeNode;
            if (toNode != null)
            {
                menuItemList(toNode);
            }
        }

        if (eventArg is DropEvent de)
        {
            log.Fine("Source=" + de.getDragged() + " Target=" + de.getTarget());

            if (!ReferenceEquals(de.getDragged(), de.getTarget()))
            {
                Treeitem? src = (de.getDragged() as Treerow)?.getParent();
                Treeitem? target = (de.getTarget() as Treerow)?.getParent();
                if (src == null || target == null || s_treeModel == null)
                {
                    return;
                }

                var tr = de.getDragged() as Treerow;
                string? strDraggable = tr?.getDraggable();

                var mTreeFavorite = new MTreeFavorite(Env.GetCtx(), 0, null);

                /*
                 *  Here Condition True when Node Moving Internally, False when Node Drag from Menu Bar to User Favorite Panel
                 */
                if (strDraggable == SimpleFavoriteTreeModel.USER_FAVORITE_DRAGGABLE_TYPE)
                {
                    var stn_src = src.getValue() as SimpleTreeNode;
                    var stn_target = target.getValue() as SimpleTreeNode;
                    var nd_src = stn_src?.Data as MTreeNode;
                    var nd_target = stn_target?.Data as MTreeNode;
                    if (stn_src == null || stn_target == null || nd_src == null || nd_target == null)
                    {
                        return;
                    }

                    /*
                     * True When Source is a Menu Item, Otherwise its Folder Item.
                     */
                    if (!nd_src.IsSummary())
                    {
                        int menuID = nd_src.GetMenu_ID();
                        bool menuAvailable;
                        /*
                         * True when Target is Menu Item, Otherwise its Folder Item.
                         */
                        if (!nd_target.IsSummary())
                        {
                            // The target is a folder item
                            // menuAvailable = true if the item already exists within the target parent folder
                            menuAvailable = mTreeFavorite.IsMenuAvailable(menuID, nd_target.GetParent_ID(), s_mTreeFavoriteID);

                            // If moving within the same folder, just move the node.
                            if (nd_src.GetParent_ID() == nd_target.GetParent_ID())
                            {
                                moveNode(stn_src, stn_target);
                            }
                            else if (menuAvailable)
                            {
                                // If not the same folder and the item already exists here, show a dialog.
                                showDialog();
                            }
                            else
                            {
                                moveNode(stn_src, stn_target);
                            }
                        }
                        else
                        {
                            // Target is a folder
                            // If the folder is the same as the current on, move the node
                            // otherwise, check if the node already exists in the target folder
                            menuAvailable = mTreeFavorite.IsMenuAvailable(menuID, nd_target.GetNode_ID(), s_mTreeFavoriteID);
                            if (menuAvailable && nd_target.GetNode_ID() != nd_src.GetParent_ID())
                            {
                                showDialog(); // Don't allow the duplicate.
                            }
                            else
                            {
                                moveNode(stn_src, stn_target);
                            }
                        }
                    }
                    else
                    {
                        moveNode(stn_src, stn_target);
                    }
                }
                else if (strDraggable == MenuPanel.MENU_ITEM_DRAGGABLE_TYPE)
                {
                    int mID = int.Parse(src.getValue()?.ToString() ?? "0");
                    var stn_target = target.getValue() as SimpleTreeNode;
                    var nd = stn_target?.Data as MTreeNode;
                    if (stn_target == null || nd == null)
                    {
                        return;
                    }

                    /*
                     * True when Target is Folder, Otherwise its Menu item.
                     */
                    if (nd.IsSummary())
                    {
                        if (mTreeFavorite.IsMenuAvailable(mID, nd.GetNode_ID(), s_mTreeFavoriteID))
                        {
                            showDialog();
                        }
                        else
                        {
                            // Add after last child
                            int index = stn_target.getChildCount();
                            insertNodeMenu(mID, nd.GetNode_ID(), stn_target, index);
                        }
                    }
                    else
                    {
                        SimpleTreeNode? stn_target_parent = s_treeModel.getParent(stn_target);
                        if (stn_target_parent == null)
                        {
                            return;
                        }

                        int pID = (stn_target_parent.Data as MTreeNode)?.GetNode_ID() ?? 0;

                        if (mTreeFavorite.IsMenuAvailable(mID, pID, s_mTreeFavoriteID))
                        {
                            showDialog();
                        }
                        else
                        {
                            int index = stn_target_parent.Children.IndexOf(stn_target);
                            insertNodeMenu(mID, pID, stn_target_parent, index + 1);
                        }
                    }
                }
            }
        }
    }

    /// <summary>Show dialog for warning.</summary>
    private static void showDialog()
    {
        FDialog.warn(0, "its.already.there"); // Don't need to translate - the dialog does it.
    }

    /// <summary>When right click on item show the popup menu (delete; expand/collapse and rename for folders;
    /// add.folder).</summary>
    private static void menuItemList(SimpleTreeNode toNode)
    {
        if (s_treeModel == null || s_tree == null)
        {
            return;
        }

        int[]? path = s_treeModel.getPath(s_treeModel.getRoot(), toNode);
        Treeitem? toItem = s_tree.renderItemByPath(path);

        s_tree.setSelectedItem(toItem);
        Events.sendEvent(s_tree, new Event(Events.ON_RIGHT_CLICK, s_tree));

        var popup = new Menupopup();
        var menuItem = new Menuitem(Msg.GetMsg(Env.GetCtx(), "delete"), "/images/dark/Delete16.png");
        menuItem.setValue(MENU_ITEM_DELETE);
        menuItem.setParent(popup);
        menuItem.addEventListener(Events.ON_CLICK, new DeleteListener(toNode));

        var mtn = toNode.Data as MTreeNode;
        if (mtn != null && mtn.IsSummary())
        {
            var favNode = new MTreeFavoriteNode(Env.GetCtx(), mtn.GetNode_ID(), null);
            if ("Y".Equals(favNode.IsCollapsible, StringComparison.OrdinalIgnoreCase))
            {
                menuItem = new Menuitem(Msg.GetMsg(Env.GetCtx(), MENU_ITEM_EXPAND), "/images/Minus16.png");
                menuItem.setValue(MENU_ITEM_EXPAND);
            }
            else
            {
                menuItem = new Menuitem(Msg.GetMsg(Env.GetCtx(), MENU_ITEM_COLLAPSE), "/images/Plus16.png");
                menuItem.setValue(MENU_ITEM_COLLAPSE);
            }

            menuItem.setParent(popup);
            menuItem.addEventListener(Events.ON_CLICK, new CollExpdListener(favNode));

            menuItem = new Menuitem(Msg.GetMsg(Env.GetCtx(), MENU_ITEM_RENAME_FOLDER), "/images/dark/FolderPlain16.png");
            menuItem.setValue(MENU_ITEM_RENAME_FOLDER);
            menuItem.setParent(popup);
            menuItem.addEventListener(Events.ON_CLICK, new RenameFolderListener(toNode));
        }

        menuItem = new Menuitem(Msg.GetMsg(Env.GetCtx(), MENU_ITEM_ADD_FOLDER), "/images/dark/FolderAdd16.png");
        menuItem.setValue(MENU_ITEM_ADD_FOLDER);
        menuItem.setParent(popup);
        menuItem.addEventListener(Events.ON_CLICK, new AddFolderListener(toNode));

        popup.setPage(s_tree.getPage());
        popup.open(toItem?.getTreerow(), "after_pointer");
    }

    /// <summary>Resolves the clicked menu item from an event (name, target) or returns null when the event is not a
    /// menu-item click.</summary>
    private static Menuitem? clickedMenuItem(object? eventArg)
    {
        string? name = null;
        object? target = null;
        if (eventArg is ZkEvent zkEvent)
        {
            name = zkEvent.getName();
            target = zkEvent.getTarget();
        }
        else if (eventArg is Event zkUiEvent)
        {
            name = zkUiEvent.getName();
            target = zkUiEvent.getTarget();
        }
        else if (eventArg is string eventName)
        {
            name = eventName;
            target = eventArg;
        }

        return Events.ON_CLICK.Equals(name) ? target as Menuitem : null;
    }

    /// <summary>Listener for deleting a node on right click.</summary>
    private sealed class DeleteListener
    {
        private readonly SimpleTreeNode toNode;

        /// <summary>Java ctor.</summary>
        public DeleteListener(SimpleTreeNode toNode)
        {
            this.toNode = toNode;
        }

        /// <summary>Java <c>onEvent(Event event)</c>.</summary>
        public void onEvent(object? eventArg)
        {
            var menuItem = clickedMenuItem(eventArg);
            if (menuItem != null && MENU_ITEM_DELETE.Equals(menuItem.getValue()))
            {
                deleteNodeMenu(toNode);
            }
        }
    }

    /// <summary>Listener for adding folders on right click.</summary>
    public class AddFolderListener
    {
        private readonly SimpleTreeNode? toNode;

        /// <summary>Java ctor.</summary>
        public AddFolderListener(SimpleTreeNode? toNode)
        {
            this.toNode = toNode;
        }

        /// <summary>The target node (compatibility property).</summary>
        public SimpleTreeNode? ToNode => toNode;

        /// <summary>Java <c>onEvent(Event event)</c>: an add.folder menu item adds a folder under the node; a click on
        /// another component (the hint box) adds a root folder.</summary>
        public void onEvent(object? eventArg)
        {
            var menuItem = clickedMenuItem(eventArg);
            if (menuItem != null)
            {
                if (MENU_ITEM_ADD_FOLDER.Equals(menuItem.getValue()))
                {
                    ADTreeFavoriteOnDropListener.addNewFolder(toNode);
                }
            }
            else if (eventArg is Event or ZkEvent)
            {
                // The DPUserFavorites hint box (Div): add as root.
                ADTreeFavoriteOnDropListener.addNewFolder(null);
            }
        }
    }

    /// <summary>Listener for renaming folders on right click.</summary>
    private sealed class RenameFolderListener
    {
        private readonly SimpleTreeNode toNode;

        /// <summary>Java ctor.</summary>
        public RenameFolderListener(SimpleTreeNode toNode)
        {
            this.toNode = toNode;
        }

        /// <summary>Java <c>onEvent(Event event)</c>: opens the string editor dialog and renames the node.</summary>
        public void onEvent(object? eventArg)
        {
            if (s_treeModel == null)
            {
                return;
            }

            var menuItem = clickedMenuItem(eventArg);
            if (menuItem != null && MENU_ITEM_RENAME_FOLDER.Equals(menuItem.getValue()))
            {
                var mtn = toNode.Data as MTreeNode;
                var dialog = new WStringEditorDialog("Edit folder text",
                    mtn?.GetName() ?? "", true, 60);

                dialog.setAttribute(Window.MODE_KEY, Window.MODE_MODAL);
                if (SessionManager.getAppDesktop() is IDesktop desktop)
                {
                    desktop.showWindow(dialog);
                }

                if (!dialog.isCancelled())
                {
                    s_treeModel.renameNode(toNode, dialog.getText() ?? "");
                }
            }
        }
    }

    /// <summary>Listener for the default start-collapsed/expanded flag of a folder node.</summary>
    private sealed class CollExpdListener
    {
        private readonly MTreeFavoriteNode favNode;

        /// <summary>Java ctor.</summary>
        public CollExpdListener(MTreeFavoriteNode favNode)
        {
            this.favNode = favNode;
        }

        /// <summary>Java <c>onEvent(Event event)</c>: sets IsCollapsible from the chosen menu item and saves.</summary>
        public void onEvent(object? eventArg)
        {
            var menuItem = clickedMenuItem(eventArg);
            if (menuItem == null)
            {
                return;
            }

            if (MENU_ITEM_EXPAND.Equals(menuItem.getValue()))
            {
                favNode.IsCollapsible = "N";
            }
            else if (MENU_ITEM_COLLAPSE.Equals(menuItem.getValue()))
            {
                favNode.IsCollapsible = "Y";
            }

            favNode.SaveEx();
        }
    }

    /// <summary>Insert folder as node in the tree.</summary>
    private static void addNewFolder(SimpleTreeNode? toNode)
    {
        if (s_treeModel == null || s_tree == null)
        {
            return;
        }

        if (toNode == null)
        {
            toNode = s_treeModel.getRoot();
        }

        if (toNode == null)
        {
            return;
        }

        SimpleTreeNode? parentNode;

        var mTreeFavoriteNode = new MTreeFavoriteNode(Env.GetCtx(), 0, null);
        mTreeFavoriteNode.Set_ValueOfColumn(MTreeFavoriteNode.COLUMNNAME_AD_Client_ID, AD_Client_ID);
        mTreeFavoriteNode.AD_Org_ID = AD_Org_ID;
        mTreeFavoriteNode.Set_ValueOfColumn(MTreeFavoriteNode.COLUMNNAME_AD_Tree_Favorite_ID, s_mTreeFavoriteID);
        mTreeFavoriteNode.IsSummary = "Y";
        mTreeFavoriteNode.NodeName = Msg.GetMsg(Env.GetCtx(), "new.folder");

        if ((toNode.Data as MTreeNode)?.IsSummary() == true)
        {
            parentNode = toNode;
        }
        else
        {
            parentNode = s_treeModel.getParent(toNode);
        }

        mTreeFavoriteNode.Parent_ID = (toNode.Data as MTreeNode)?.GetNode_ID() ?? 0;

        mTreeFavoriteNode.SeqNo = 0;

        if (!mTreeFavoriteNode.Save(trxName: null))
        {
            throw new AdempiereException(Msg.GetMsg(Env.GetCtx(), "could.not.create.node"));
        }
        else
        {
            var mtnNew = new MTreeNode(mTreeFavoriteNode.AD_Tree_Favorite_Node_ID,
                mTreeFavoriteNode.SeqNo, mTreeFavoriteNode.NodeName, "",
                mTreeFavoriteNode.Parent_ID, "Y".Equals(mTreeFavoriteNode.IsSummary, StringComparison.OrdinalIgnoreCase),
                mTreeFavoriteNode.AD_Menu_ID, null, false);
            var newNode = new SimpleTreeNode(mtnNew, mtnNew.GetName());

            int index = 0;
            if (parentNode != null && ReferenceEquals(parentNode, s_treeModel.getParent(toNode)))
            {
                index = parentNode.Children.IndexOf(toNode); // Add Before
            }

            try
            {
                if (parentNode != null)
                {
                    s_treeModel.addNode(parentNode, newNode, index);
                }

                int[]? path = s_treeModel.getPath(s_treeModel.getRoot(), newNode);
                Treeitem? ti = s_tree.renderItemByPath(path);
                s_tree.setSelectedItem(ti);
                Events.sendEvent(s_tree, new Event(Events.ON_SELECT, s_tree));
            }
            catch (Exception)
            {
                FDialog.warn(0, Msg.GetMsg(Env.GetCtx(), "SelectMenuItem"));
            }
        }
    }

    /// <summary>Insert a menu node (dragged from the menu tab) into the favorites tree.</summary>
    public static void insertNodeMenu(int menuID, int parentNodeID, SimpleTreeNode? stn, int index)
    {
        if (s_treeModel == null || s_tree == null)
        {
            return;
        }

        var mTreeFavoriteNode = new MTreeFavoriteNode(Env.GetCtx(), 0, null);
        mTreeFavoriteNode.Set_ValueOfColumn(MTreeFavoriteNode.COLUMNNAME_AD_Client_ID, AD_Client_ID);
        mTreeFavoriteNode.AD_Org_ID = AD_Org_ID;
        mTreeFavoriteNode.Set_ValueOfColumn(MTreeFavoriteNode.COLUMNNAME_AD_Tree_Favorite_ID, s_mTreeFavoriteID);
        mTreeFavoriteNode.SeqNo = 0;
        mTreeFavoriteNode.Parent_ID = parentNodeID;
        mTreeFavoriteNode.IsSummary = "N";
        mTreeFavoriteNode.Set_ValueOfColumn(MTreeFavoriteNode.COLUMNNAME_AD_Menu_ID, menuID);
        if (!mTreeFavoriteNode.Save(trxName: null))
        {
            throw new AdempiereException(Msg.GetMsg(Env.GetCtx(), "could.not.create.node"));
        }

        var menu = new MMenu(Env.GetCtx(), menuID, null);
        var mNode = new MTreeNode(mTreeFavoriteNode.AD_Tree_Favorite_Node_ID, mTreeFavoriteNode.SeqNo,
            menu.Name, menu.Name, mTreeFavoriteNode.Parent_ID,
            "Y".Equals(mTreeFavoriteNode.IsSummary, StringComparison.OrdinalIgnoreCase),
            mTreeFavoriteNode.AD_Menu_ID, menu.Action, false);

        var node = new SimpleTreeNode(mNode, mNode.GetName());

        SimpleTreeNode? parentNode;
        if (stn == null)
        {
            parentNode = s_treeModel.getRoot();
        }
        else
        {
            parentNode = stn;
        }

        if (parentNode == null)
        {
            return;
        }

        int existing = parentNode.Children.IndexOf(node);
        if (existing != -1)
        {
            index = existing + 1;
        }

        s_treeModel.addNode(parentNode, node, index);
        int[]? path = s_treeModel.getPath(s_treeModel.getRoot(), node);
        Treeitem? ti = s_tree.renderItemByPath(path);
        s_tree.setSelectedItem(ti);
        Events.sendEvent(s_tree, new Event(Events.ON_SELECT, s_tree));
    }

    /// <summary>Delete a specific node from the tree as well as the database (recursive delete of the node and its
    /// descendants).</summary>
    public static void deleteNodeMenu(SimpleTreeNode node)
    {
        if (node?.Data is not MTreeNode mtn || s_treeModel == null)
        {
            return;
        }

        int nodeID = mtn.GetNode_ID();
        string deleteNodeQuery = "DELETE FROM ad_tree_favorite_node " + "WHERE ad_tree_favorite_node_id IN ( "
            + "	WITH RECURSIVE supplytree(ad_tree_favorite_node_id) AS ("
            + " 	SELECT ad_tree_favorite_node_id, parent_id 		FROM ad_tree_favorite_node "
            + "		WHERE ad_tree_favorite_node_id = ?"
            + "		UNION ALL "
            + "		SELECT si.ad_tree_favorite_node_id, si.parent_id 	FROM ad_tree_favorite_node As si "
            + "		INNER JOIN supplytree AS sp	ON (si.parent_id = sp.ad_tree_favorite_node_id) "
            + ") SELECT  ad_tree_favorite_node_id 	FROM supplytree "
            + "  ORDER BY ad_tree_favorite_node_id)";

        int noOfRowsDeleted = DB.ExecuteUpdate(deleteNodeQuery, new object?[] { nodeID }, null);
        if (noOfRowsDeleted > 0)
        {
            s_treeModel.removeNode(node);
        }
    }

    /// <summary>Internally movement of a tree node.</summary>
    private static void moveNode(SimpleTreeNode? movingNode, SimpleTreeNode? toNode)
    {
        if (movingNode == null || toNode == null || s_treeModel == null || s_tree == null)
        {
            return;
        }

        log.Info(movingNode + " to " + toNode);

        if (ReferenceEquals(movingNode, toNode))
        {
            return;
        }

        var toMNode = toNode.Data as MTreeNode;
        if (toMNode == null)
        {
            return;
        }

        if (!toMNode.IsSummary()) // drop on a child node
        {
            moveNode(movingNode, toNode, false);
        }
        else // drop on a summary node
        {
            // prompt user to select insert after or drop into the summary node
            int[]? path = s_treeModel.getPath(s_treeModel.getRoot(), toNode);
            Treeitem? toItem = s_tree.renderItemByPath(path);

            s_tree.setSelectedItem(toItem);
            Events.sendEvent(s_tree, new Event(Events.ON_SELECT, s_tree));

            var listener = new MenuListener(movingNode, toNode);

            var popup = new Menupopup();
            var menuItem = new Menuitem(Msg.GetMsg(Env.GetCtx(), "insert.after"));
            menuItem.setValue("InsertAfter");
            menuItem.setParent(popup);
            menuItem.addEventListener(Events.ON_CLICK, listener);

            menuItem = new Menuitem(Msg.GetMsg(Env.GetCtx(), "move.into"));
            menuItem.setValue("MoveInto");
            menuItem.setParent(popup);
            menuItem.addEventListener(Events.ON_CLICK, listener);
            popup.setPage(s_tree.getPage());
            popup.open(toItem?.getTreerow(), "overlap");
        }
    }

    /// <summary>Moves the node after the target or into the target folder, then persists the old and new parent
    /// child order in an ADTreeFavoriteNode transaction.</summary>
    private static void moveNode(SimpleTreeNode? movingNode, SimpleTreeNode? toNode, bool moveInto)
    {
        if (movingNode == null || toNode == null || s_treeModel == null || s_tree == null)
        {
            return;
        }

        SimpleTreeNode? newParent;
        int index;

        // remove
        SimpleTreeNode? oldParent = s_treeModel.getParent(movingNode);
        s_treeModel.removeNode(movingNode);
        if (oldParent == null)
        {
            return;
        }

        // get new index
        if (!moveInto)
        {
            newParent = s_treeModel.getParent(toNode);
            if (newParent == null)
            {
                return;
            }

            index = newParent.Children.IndexOf(toNode) + 1; // the next node
        }
        else
        // drop on a summary node
        {
            newParent = toNode;
            index = 0; // the first node
        }

        // insert
        s_treeModel.addNode(newParent, movingNode, index);

        int[]? path = s_treeModel.getPath(s_treeModel.getRoot(), movingNode);
        Treeitem? movingItem = s_tree.renderItemByPath(path);
        s_tree.setSelectedItem(movingItem);
        Events.sendEvent(s_tree, new Event(Events.ON_SELECT, s_tree));

        // *** Save changes to disk
        Trx? trx = Trx.Get(Trx.CreateTrxName("ADTreeFavoriteNode"), true);
        try
        {
            var oldMParent = oldParent.Data as MTreeNode;
            if (oldMParent != null)
            {
                for (int i = 0; i < oldParent.getChildCount(); i++)
                {
                    SimpleTreeNode? nd = oldParent.getChildAt(i);
                    var md = nd?.Data as MTreeNode;
                    if (md == null)
                    {
                        continue;
                    }

                    var sql = new StringBuilder("UPDATE ");
                    sql.Append(" AD_Tree_Favorite_Node ").Append(" SET Parent_ID=").Append(oldMParent.GetNode_ID())
                        .Append(", SeqNo=").Append(i).Append(", Updated=SysDate")
                        .Append(" WHERE AD_Tree_Favorite_Node_ID=").Append(md.GetNode_ID());
                    log.Fine(sql.ToString());
                    DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trx?.TrxName);
                    md.SetParent_ID(oldMParent.GetNode_ID());
                }
            }

            if (!ReferenceEquals(oldParent, newParent))
            {
                var newMParent = newParent.Data as MTreeNode;
                if (newMParent != null)
                {
                    for (int i = 0; i < newParent.getChildCount(); i++)
                    {
                        SimpleTreeNode? nd = newParent.getChildAt(i);
                        var md = nd?.Data as MTreeNode;
                        if (md == null)
                        {
                            continue;
                        }

                        var sql = new StringBuilder("UPDATE ");
                        sql.Append(" AD_Tree_Favorite_Node ").Append(" SET Parent_ID=").Append(newMParent.GetNode_ID())
                            .Append(", SeqNo=").Append(i).Append(", Updated=SysDate")
                            .Append(" WHERE AD_Tree_Favorite_Node_ID=").Append(md.GetNode_ID());
                        log.Fine(sql.ToString());
                        DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trx?.TrxName);
                        md.SetParent_ID(newMParent.GetNode_ID());
                    }
                }
            }

            // COMMIT *********************
            trx?.Commit(true);
        }
        catch (Exception e)
        {
            trx?.Rollback();
            FDialog.error(s_windowNo, s_tree, "Tree Update Error", e.Message);
        }
        finally
        {
            trx?.Close();
        }
    }

    /// <summary>Listener for the movement of a node (insert after / move into).</summary>
    private sealed class MenuListener
    {
        private readonly SimpleTreeNode movingNode;
        private readonly SimpleTreeNode toNode;

        /// <summary>Java ctor.</summary>
        public MenuListener(SimpleTreeNode movingNode, SimpleTreeNode toNode)
        {
            this.movingNode = movingNode;
            this.toNode = toNode;
        }

        /// <summary>Java <c>onEvent(Event event)</c>.</summary>
        public void onEvent(object? eventArg)
        {
            var menuItem = clickedMenuItem(eventArg);
            if (menuItem == null)
            {
                return;
            }

            if ("InsertAfter".Equals(menuItem.getValue()))
            {
                ADTreeFavoriteOnDropListener.moveNode(movingNode, toNode, false);
            }
            else if ("MoveInto".Equals(menuItem.getValue()))
            {
                ADTreeFavoriteOnDropListener.moveNode(movingNode, toNode, true);
            }
        }
    }
}
