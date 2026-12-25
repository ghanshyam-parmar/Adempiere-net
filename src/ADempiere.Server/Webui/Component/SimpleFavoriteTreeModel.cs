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
    public void addOnDropEventListener(object? listener) => Listener = listener;
}
