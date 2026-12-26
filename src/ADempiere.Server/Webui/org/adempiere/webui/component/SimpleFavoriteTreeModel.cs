namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.SimpleFavoriteTreeModel</c> (443 J, partial): the favorites tree model
/// (selected folder id, rename, add-with-index, draggable type). ZK TreeitemRenderer/EventListener plumbing and
/// initADTree/createFrom(MTreeNode) not ported yet.
/// </summary>
public class SimpleFavoriteTreeModel : SimpleTreeModel
{
    /// <summary>favoriteItem.</summary>
    public const string USER_FAVORITE_DRAGGABLE_TYPE = "favoriteItem";

    /// <summary>The drop listener (Java static listener).</summary>
    public static object? Listener;

    /// <summary>The selected folder id (Java getSelectedFolderID/setSelectedFolderID).</summary>
    public static int SelectedFolderID { get; private set; }

    /// <summary>Java <c>SimpleFavoriteTreeModel(SimpleTreeNode root)</c>.</summary>
    public SimpleFavoriteTreeModel(SimpleTreeNode? root) : base(root)
    {
    }

    /// <summary>Java <c>getSelectedFolderID()</c>.</summary>
    public static int getSelectedFolderID() => SelectedFolderID;

    /// <summary>Java <c>setSelectedFolderID(int)</c>.</summary>
    public static void setSelectedFolderID(int mtnID) => SelectedFolderID = mtnID;

    /// <summary>Java <c>renameNode(SimpleTreeNode, String)</c>.</summary>
    public void renameNode(SimpleTreeNode simpleTreeNode, string newName) => simpleTreeNode.Name = newName;

    /// <inheritdoc />
    public override void removeNode(SimpleTreeNode treeNode) => base.removeNode(treeNode);

    /// <inheritdoc />
    public override void addNode(SimpleTreeNode newNode) => base.addNode(newNode);

    /// <summary>Java <c>addNode(SimpleTreeNode newParent, SimpleTreeNode newNode, int index)</c>.</summary>
    public void addNode(SimpleTreeNode newParent, SimpleTreeNode newNode, int index)
    {
        if (index < 0 || index > newParent.Children.Count)
        {
            index = newParent.Children.Count;
        }

        newParent.Children.Insert(index, newNode);
    }

    /// <summary>Java <c>addOnDropEventListener(EventListener)</c>.</summary>
    public new void addOnDropEventListener(object? listener) => Listener = listener;

    /// <summary>Java <c>createFrom(MTreeNode root)</c>: builds the favourite tree model from the MTreeNode tree.
    /// The ROOT node keeps the MTreeNode as data; the children are created recursively (populate).</summary>
    public new static SimpleFavoriteTreeModel createFrom(Compiere.Model.Core.MTreeNode root)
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

    /// <summary>Java <c>populate(SimpleTreeNode stNode, MTreeNode root)</c>.</summary>
    private static void populate(SimpleTreeNode stNode, Compiere.Model.Core.MTreeNode root)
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

    /// <summary>Java <c>initADTree(Tree tree, int AD_Tree_Favorite_ID, int windowNo)</c>: loads the MTreeFavorite, creates the
    /// model from its root, registers the drop listener, makes the items draggable and returns the model.</summary>
    public static SimpleFavoriteTreeModel? initADTree(object? tree, int adTreeFavoriteId, int windowNo)
    {
        var mTreeFavorite = new Compiere.Model.MTreeFavorite(Compiere.Util.Env.GetCtx(), adTreeFavoriteId, null);
        var root = mTreeFavorite.GetRoot();
        if (root is null)
        {
            return null;
        }

        SelectedFolderID = root.GetNode_ID();
        var treeModel = createFrom(root);
        var listener = ADTreeFavoriteOnDropListener.create(tree, treeModel, mTreeFavorite);
        treeModel.setItemDraggable(true);
        treeModel.addOnDropEventListener(listener);
        return treeModel;
    }

    /// <summary>Java <c>render(Treeitem ti, Object node)</c>: renders the node (tree cell label + icon, draggable/droppable
    /// attributes). The ZK Treeitem/Treecell are not ported.</summary>
    public new void render(object? ti, object? node)
    {
    }

    /// <summary>Java <c>onEvent(Event event)</c>: drop/right-click are forwarded to the drop listeners; click/select selects
    /// the folder or opens the menu; double-click renames. The ZK Event type is not ported; the drop listeners can be invoked
    /// directly through <see cref="Listener"/>.</summary>
    public new void onEvent(object? evt)
    {
    }
}
