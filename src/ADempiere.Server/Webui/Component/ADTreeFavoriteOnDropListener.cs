using Compiere.Model;

namespace Adempiere.Server.Webui.Component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ADTreeFavoriteOnDropListener</c> (709 J, partial): the favorites-tree drop/menu listener.
/// The ZK EventListener/DropEvent handling and the MTreeFavorite persistence are not ported - constants, factory and nested
/// AddFolderListener skeleton only.
/// </summary>
public class ADTreeFavoriteOnDropListener
{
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

    /// <summary>The tree (ZK Tree).</summary>
    public object? Tree { get; private set; }

    /// <summary>The favorites tree model.</summary>
    public SimpleFavoriteTreeModel? TreeModel { get; private set; }

    /// <summary>The MTreeFavorite (Core type, not ported yet - object).</summary>
    public object? MTreeFavorite { get; private set; }

    /// <summary>Creates the listener (Java static <c>create(Tree, SimpleFavoriteTreeModel, MTreeFavorite, ...)</c>).</summary>
    public static ADTreeFavoriteOnDropListener Create(object? tree, SimpleFavoriteTreeModel treeModel, object? mTreeFavorite)
    {
        return new ADTreeFavoriteOnDropListener
        {
            Tree = tree,
            TreeModel = treeModel,
            MTreeFavorite = mTreeFavorite,
        };
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <summary>Java static <c>insertNodeMenu(int menuID, int parentNodeID, SimpleTreeNode stn, int index)</c>.</summary>
    public static void InsertNodeMenu(int menuID, int parentNodeID, SimpleTreeNode stn, int index)
    {
    }

    /// <summary>Java static <c>deleteNodeMenu(SimpleTreeNode node)</c>.</summary>
    public static void DeleteNodeMenu(SimpleTreeNode node)
    {
    }

    /// <summary>Port of the nested <c>AddFolderListener</c> class.</summary>
    public class AddFolderListener
    {
        private readonly SimpleTreeNode? toNode;

        /// <summary>Java ctor.</summary>
        public AddFolderListener(SimpleTreeNode? toNode)
        {
            this.toNode = toNode;
        }

        /// <summary>The target node.</summary>
        public SimpleTreeNode? ToNode => toNode;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}
