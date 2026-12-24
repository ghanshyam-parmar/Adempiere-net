namespace Adempiere.Server.Webui.Component;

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
    public static int GetSelectedFolderID() => SelectedFolderID;

    /// <summary>Java <c>setSelectedFolderID(int)</c>.</summary>
    public static void SetSelectedFolderID(int mtnID) => SelectedFolderID = mtnID;

    /// <summary>Java <c>renameNode(SimpleTreeNode, String)</c>.</summary>
    public void RenameNode(SimpleTreeNode simpleTreeNode, string newName) => simpleTreeNode.Name = newName;

    /// <inheritdoc />
    public override void RemoveNode(SimpleTreeNode treeNode) => base.RemoveNode(treeNode);

    /// <inheritdoc />
    public override void AddNode(SimpleTreeNode newNode) => base.AddNode(newNode);

    /// <summary>Java <c>addNode(SimpleTreeNode newParent, SimpleTreeNode newNode, int index)</c>.</summary>
    public void AddNode(SimpleTreeNode newParent, SimpleTreeNode newNode, int index)
    {
        if (index < 0 || index > newParent.Children.Count)
        {
            index = newParent.Children.Count;
        }

        newParent.Children.Insert(index, newNode);
    }

    /// <summary>Java <c>addOnDropEventListener(EventListener)</c>.</summary>
    public void AddOnDropEventListener(object? listener) => Listener = listener;
}
