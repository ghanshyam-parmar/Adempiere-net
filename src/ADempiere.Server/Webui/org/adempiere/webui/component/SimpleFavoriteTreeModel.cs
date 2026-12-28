using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.desktop;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.SimpleFavoriteTreeModel</c> (Java 443 lines): the tree model of the user
/// favourites. It builds the model from the <c>MTreeFavorite</c> root (attaching the favourites drop listener and the
/// tree's renderer/model through <see cref="initADTree(object?, int, int)"/>), renders the favourite nodes (folder or
/// menu icon, draggable/droppable rows, click/select/right-click/drop/double-click listeners when drop listeners are
/// registered, tooltip with the translation of the node name), handles the tree events (menu click opens the menu on the
/// desktop and selects the parent folder; folder click selects the folder; folder double-click opens the rename dialog
/// and renames the node), and implements node rename (MTreeNode + MTreeFavoriteNode save), remove/add with path-based
/// parent resolution, find by MTreeNode id, and draggable-flag/drop-listener management.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>EventListener</c> lists → <c>List&lt;object?&gt;</c> holding the ported
/// <see cref="ADTreeFavoriteOnDropListener"/>; <c>Events.ON_*</c> → the event name strings "onDrop", "onRightClick",
/// "onClick", "onSelect", "onDoubleClick".</item>
/// <item><c>Treeitem/Treerow/Treecell/Tree</c> → the ported component stand-ins (the completed
/// <see cref="Tree"/> supports <c>setPageSize</c>, <c>setTreeitemRenderer</c>, <c>setModel</c> with item
/// materialisation); <c>MenuPanel.MENU_ITEM_DRAGGABLE_TYPE</c> → the ported constant in
/// <see cref="org.adempiere.webui.panel.MenuPanel"/>.</item>
/// <item><c>MTreeNode.getName()</c> → <see cref="MTreeNode.GetName"/> (added on the Core MTreeNode);
/// <c>MTreeFavoriteNode.setNodeName/saveEx</c> → the generated <see cref="Compiere.Model.MTreeFavoriteNode.NodeName"/>
/// property and <see cref="PO.SaveEx()"/>.</item>
/// <item><c>WStringEditorDialog</c> → the ported dialog; the double-click position from the ZK <c>MouseEvent</c>
/// (<c>getX()</c>) is not ported (the ZkEvent carries no coordinates), so the dialog is positioned at "0px"/"0px" —
/// the Java source itself uses <c>getX()</c> for both left and top.</item>
/// <item><c>SessionManager.getAppDesktop().onMenuSelected(menuId)</c>/<c>showWindow(dialog)</c> → the ported
/// <see cref="SessionManager.getAppDesktop"/> / <see cref="IDesktop.onMenuSelected"/> /
/// <see cref="IDesktop.showWindow(object?)"/>.</item>
/// <item><c>fireEvent(parent, index, ...)</c> (TreeDataEvent INTERVAL_ADDED/REMOVED/CONTENTS_CHANGED) is not ported: the
/// ported <see cref="Tree"/> rebuilds its items from the model when its model is set or a path cannot be resolved, so
/// the model operations themselves are complete and the ZK data events are replaced by that rebuild.</item>
/// <item>The port-compatibility <see cref="Listener"/> field and <see cref="SelectedFolderID"/> property are kept; the
/// Java names <c>listener</c> (public static) and <see cref="getSelectedFolderID"/>/<see cref="setSelectedFolderID"/>
/// are implemented as well. <c>initADTree</c> guards a null root (returning null) where Java would NPE.</item>
/// </list>
/// </remarks>
public class SimpleFavoriteTreeModel : SimpleTreeModel
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(SimpleFavoriteTreeModel));

    private static int currFolderID = 0;

    /// <summary>The drop listeners (Java <c>List&lt;EventListener&gt; onDropListners</c>).</summary>
    private readonly List<object?> onDropListners = [];

    /// <summary>"Draggable" identifier used for the tree items.</summary>
    public const string USER_FAVORITE_DRAGGABLE_TYPE = "favoriteItem";

    /// <summary>The last created drop listener (Java <c>public static ADTreeFavoriteOnDropListener listener</c>).</summary>
    public static ADTreeFavoriteOnDropListener? listener;

    /// <summary>Port-compatibility alias of the static <see cref="listener"/>.</summary>
    public static object? Listener;

    /// <summary>The selected folder id (Java <c>currFolderID</c>; port-compatibility property).</summary>
    public static int SelectedFolderID
    {
        get => currFolderID;
        private set => currFolderID = value;
    }

    /// <summary>Java <c>SimpleFavoriteTreeModel(SimpleTreeNode root)</c>.</summary>
    public SimpleFavoriteTreeModel(SimpleTreeNode? root) : base(root)
    {
    }

    /// <summary>Java <c>initADTree(Tree tree, int AD_Tree_Favorite_ID, int windowNo)</c>.</summary>
    public static SimpleFavoriteTreeModel? initADTree(object? tree, int adTreeFavoriteId, int windowNo)
    {
        return initADTree(tree, adTreeFavoriteId, windowNo, true, null);
    }

    /// <summary>
    /// Java private <c>initADTree(Tree tree, int AD_Tree_Favorite_ID, int windowNo, boolean editable, String
    /// trxName)</c>: loads the MTreeFavorite, sets the current folder to the root node, builds the model, creates and
    /// attaches the favourites drop listener, makes the items draggable, sets page size -1 and the tree's
    /// renderer/model.
    /// </summary>
    private static SimpleFavoriteTreeModel? initADTree(object? tree, int adTreeFavoriteId, int windowNo, bool editable, string? trxName)
    {
        _ = editable;
        var mTreeFavorite = new MTreeFavorite(Env.GetCtx(), adTreeFavoriteId, trxName);
        var root = mTreeFavorite.GetRoot();
        if (root is null)
        {
            return null;
        }

        currFolderID = root.GetNode_ID();
        var treeModel = createFrom(root);

        listener = ADTreeFavoriteOnDropListener.create(tree, treeModel, mTreeFavorite, windowNo);
        treeModel.setItemDraggable(true);
        treeModel.addOnDropEventListener(listener);

        if (tree is Tree zkTree)
        {
            zkTree.setPageSize(-1);
            try
            {
                zkTree.setTreeitemRenderer(treeModel);
                zkTree.setModel(treeModel);
                //TODO : Might be need to code here for default expand collapse
            }
            catch (Exception)
            {
                logger.Log(Compiere.Util.LogLevel.Severe, "Failed to setup tree");
            }
        }

        return treeModel;
    }

    /// <summary>Java <c>createFrom(MTreeNode root)</c>: builds the favourite tree model from the MTreeNode tree (root
    /// plus children recursively).</summary>
    public new static SimpleFavoriteTreeModel createFrom(MTreeNode root)
    {
        var stRoot = new SimpleTreeNode(root, root.ToString());
        foreach (var childNode in root.GetChildren())
        {
            var stNode = new SimpleTreeNode(childNode, childNode.ToString());
            stRoot.Children.Add(stNode);
            if (childNode.GetChildCount() > 0)
            {
                populate(stNode, childNode);
            }
        }

        return new SimpleFavoriteTreeModel(stRoot);
    }

    /// <summary>Java private <c>populate(SimpleTreeNode stNode, MTreeNode root)</c>.</summary>
    private static void populate(SimpleTreeNode stNode, MTreeNode root)
    {
        foreach (var childNode in root.GetChildren())
        {
            var stChildNode = new SimpleTreeNode(childNode, childNode.ToString());
            stNode.Children.Add(stChildNode);
            if (childNode.GetChildCount() > 0)
            {
                populate(stChildNode, childNode);
            }
        }
    }

    /// <summary>
    /// Java <c>render(Treeitem ti, Object node)</c>: renders a favourite tree item — a Treecell with the node text and
    /// the menu icon (menu node) or the folder icon ("images/dark/FolderPlain16.png", summary node); the first render
    /// creates the Treerow (draggable = "favoriteItem", droppable = "menu_item,favoriteItem", click/double-click/select/
    /// right-click/drop listeners when drop listeners exist), later renders clear the row; sets the item value and the
    /// translated tooltip.
    /// </summary>
    public override void render(object? ti, object? node)
    {
        if (ti is not Treeitem item || node is not SimpleTreeNode stn || stn.Data is not MTreeNode mtn)
        {
            return;
        }

        Treecell tc;
        if (!mtn.IsSummary())
        {
            tc = new Treecell(node.ToString(), getIconFile(mtn));
        }
        else
        {
            tc = new Treecell(node.ToString(), "images/dark/FolderPlain16.png");
        }

        Treerow tr;
        if (item.getTreerow() == null)
        {
            tr = new Treerow();
            tr.setParent(item);
            if (isItemDraggable())
            {
                tr.setDraggable(USER_FAVORITE_DRAGGABLE_TYPE);
            }

            if (onDropListners.Count > 0)
            {
                item.getTreerow()!.addEventListener("onClick", this);
                item.getTreerow()!.addEventListener("onDoubleClick", this);
                //  Row items will accept drops from the main menu or from within this tree
                tr.setDroppable(MenuPanel.MENU_ITEM_DRAGGABLE_TYPE + "," + USER_FAVORITE_DRAGGABLE_TYPE);
                tr.addEventListener("onSelect", this);
                tr.addEventListener("onRightClick", this);
                tr.addEventListener("onDrop", this);
            }
        }
        else
        {
            tr = item.getTreerow()!;
            tr.getChildren().Clear();
        }

        tc.setParent(tr);
        item.setValue(node);
        item.setTooltiptext(Msg.ParseTranslation(Env.GetCtx(), mtn.GetName() + "\n\n@DPUserFavorite.treeitem.tooltip@"));
    }

    /// <summary>Java private <c>getIconFile(MTreeNode mt)</c>: the menu icon of the node's image indicator.</summary>
    private static string getIconFile(MTreeNode mt)
    {
        return AEnv.getMenuIconFile(mt.GetImageIndiactor());
    }

    /// <summary>Java <c>getSelectedFolderID()</c>: the current selected folder in the tree.</summary>
    public static int getSelectedFolderID()
    {
        return currFolderID;
    }

    /// <summary>Java <c>setSelectedFolderID(int mtnID)</c>.</summary>
    public static void setSelectedFolderID(int mtnID)
    {
        currFolderID = mtnID;
    }

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: drop/right-click events are forwarded to the drop listeners; a click/select on
    /// a menu node selects the parent folder and opens the menu on the desktop, on a folder selects the folder; a
    /// double-click on a folder opens the rename dialog and renames the node when not cancelled.
    /// </summary>
    public override void onEvent(object? eventArg)
    {
        var zkEvent = eventArg as ZkEvent;
        var target = zkEvent?.getTarget() ?? eventArg;
        var eventName = zkEvent?.getName();

        if (eventName == "onDrop" || eventName == "onRightClick")
        {
            foreach (var dropListener in onDropListners)
            {
                if (dropListener is ADTreeFavoriteOnDropListener listenerItem)
                {
                    listenerItem.onEvent(eventArg);
                }
            }
        }

        /**
         * On click of menu to open that window
         */
        if (eventName == "onClick" || eventName == "onSelect")
        {
            if (target is Treerow treerow)
            {
                var treeitem = treerow.getParent();
                var value = treeitem?.getValue();

                var simpleTreeNode = value as SimpleTreeNode;
                var mtn = simpleTreeNode?.Data as MTreeNode;
                if (mtn != null)
                {
                    if (!mtn.IsSummary())
                    {
                        var menuId = mtn.GetMenu_ID();
                        if (SessionManager.getAppDesktop() is IDesktop desktop)
                        {
                            desktop.onMenuSelected(menuId);
                        }

                        setSelectedFolderID(mtn.GetParent_ID());
                    }
                    else
                    {
                        setSelectedFolderID(mtn.GetNode_ID());
                    }
                }
            }
        }
        else if (eventName == "onDoubleClick")
        {
            if (target is Treerow treerow)
            {
                var treeitem = treerow.getParent();
                var value = treeitem?.getValue();

                var simpleTreeNode = value as SimpleTreeNode;
                var mtn = simpleTreeNode?.Data as MTreeNode;
                if (mtn != null && mtn.IsSummary())
                {
                    var dialog = new WStringEditorDialog(Msg.GetMsg(Env.GetCtx(), "SimpleFavoriteTreeModel.rename.folder"),
                        mtn.GetName() ?? "", true, 60);

                    dialog.setAttribute(Window.MODE_KEY, Window.MODE_MODAL);
                    //  Java: ((MouseEvent) event).getX() for both left and top; the ZK MouseEvent coordinates are not
                    //  ported, so the dialog is placed at 0px/0px (same value Java used for both).
                    dialog.setLeft("0px");
                    dialog.setTop("0px");

                    if (SessionManager.getAppDesktop() is IDesktop desktop)
                    {
                        desktop.showWindow(dialog);
                    }

                    if (!dialog.isCancelled())
                    {
                        renameNode(simpleTreeNode!, dialog.getText() ?? "");
                    }
                }
            }
        }
    }

    /// <summary>Java <c>renameNode(SimpleTreeNode simpleTreeNode, String newName)</c>: renames the MTreeNode, saves the
    /// MTreeFavoriteNode's NodeName and (in Java) fires the tree data event for the parent/path (the ported Tree
    /// rebuilds its items from the model).</summary>
    public void renameNode(SimpleTreeNode simpleTreeNode, string newName)
    {
        var mtn = (MTreeNode)simpleTreeNode.Data!;
        mtn.SetName(newName);
        var treeFavNode = new MTreeFavoriteNode(Env.GetCtx(), mtn.GetNode_ID(), null);
        treeFavNode.NodeName = newName;
        treeFavNode.SaveEx();

        var path = this.getPath(getRoot(), simpleTreeNode);
        if (path != null && path.Length > 0)
        {
            var parentNode = getRoot();
            var index = path.Length - 1;
            for (var i = 0; i < index; i++)
            {
                parentNode = getChild(parentNode, path[i]);
            }

            //  Java: fireEvent(parentNode, path[index], path[index], TreeDataEvent.CONTENTS_CHANGED) - the ZK tree
            //  data event is not ported; the ported Tree rebuilds its items from the model.
            _ = parentNode;
        }
    }

    /// <inheritdoc />
    public override void removeNode(SimpleTreeNode treeNode)
    {
        base.removeNode(treeNode);
    }

    /// <inheritdoc />
    public override void addNode(SimpleTreeNode newNode)
    {
        base.addNode(newNode);
    }

    /// <inheritdoc />
    public override void addNode(SimpleTreeNode newParent, SimpleTreeNode newNode, int index)
    {
        base.addNode(newParent, newNode, index);
    }

    /// <summary>Java <c>addOnDropEventListener(EventListener listener)</c>: adds the listener to the favourites' drop
    /// listener list (and the static Java <c>listener</c> field when it is a favourites drop listener).</summary>
    public override void addOnDropEventListener(object? dropListener)
    {
        if (dropListener is null)
        {
            return;
        }

        onDropListners.Add(dropListener);
        Listener = dropListener;
        if (dropListener is ADTreeFavoriteOnDropListener favoriteListener)
        {
            listener = favoriteListener;
        }
    }

    /// <inheritdoc />
    public override void setItemDraggable(bool b) => base.setItemDraggable(b);

    /// <inheritdoc />
    public override bool isItemDraggable() => base.isItemDraggable();

    /// <summary>Java <c>getRoot()</c>: narrows the base root to SimpleTreeNode.</summary>
    public override SimpleTreeNode? getRoot() => base.getRoot();

    /// <summary>Java <c>getParent(SimpleTreeNode)</c>: the parent folder of the node (null for root/unknown).</summary>
    public override SimpleTreeNode? getParent(SimpleTreeNode treeNode) => base.getParent(treeNode);

    /// <summary>Java <c>find(SimpleTreeNode, int recordId)</c>: depth-first search by MTreeNode node id.</summary>
    public override SimpleTreeNode? find(SimpleTreeNode? fromNode, int recordId) => base.find(fromNode, recordId);

    /// <summary>Java <c>getChild(Object parent, int index)</c>: narrows the base child.</summary>
    public override SimpleTreeNode? getChild(object? parent, int index) => base.getChild(parent, index);
}
