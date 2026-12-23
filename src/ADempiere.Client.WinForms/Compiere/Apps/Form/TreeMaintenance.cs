using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Tree maintenance controller: lists the tree items and adds/deletes nodes. Port of
/// <c>org.compiere.apps.form.TreeMaintenance</c>.
/// </summary>
/// <remarks>
/// <para>Java is a plain controller (the view <c>VTreeMaintenance</c> drives it); the port keeps the same shape, the
/// nested list item included.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java's public fields <c>m_WindowNo</c> and <c>m_tree</c> become the properties <see cref="WindowNo"/> and
/// <see cref="Tree"/>.</item>
/// <item><c>ArrayList&lt;ListItem&gt;</c> → <see cref="List{T}"/> of <see cref="ListItem"/>.</item>
/// <item>The non-static Java inner class <c>ListItem</c> becomes a nested class; it never touches the outer instance, so
/// no outer reference is kept (the Java inner class only held one because it was not declared <c>static</c>). Its public
/// fields become the properties <see cref="ListItem.Id"/>, <see cref="ListItem.Name"/>,
/// <see cref="ListItem.Description"/>, <see cref="ListItem.IsSummary"/> and
/// <see cref="ListItem.ImageIndicator"/>.</item>
/// <item><c>DB.getSQLValueEx</c> → <see cref="DB.GetSQLValueEx(string?,string,object?[])"/> with a
/// <see langword="null"/> transaction, as in Java; <c>DB.prepareStatement</c>/<c>rs</c> → the port's prepared statement
/// and <see cref="System.Data.Common.DbDataReader"/> (Java's 1-based ordinals become 0-based; <c>DB.close(rs, pstmt)</c>
/// becomes <c>using</c> scopes).</item>
/// <item><c>MRole.SQL_NOTQUALIFIED</c>/<c>SQL_RW</c>/<c>SQL_FULLYQUALIFIED</c>/<c>SQL_RO</c> are the ported
/// <see cref="bool"/> constants of <see cref="MRole"/> (the port models the Java SQL-insert flags as booleans).</item>
/// <item>Java dereferences the (nullable) <c>m_tree</c> field directly, so an unset tree throws a
/// <see cref="NullReferenceException"/>; the port throws <see cref="InvalidOperationException"/> with a message instead
/// (documented deviation, same failure point).</item>
/// </list>
/// <para>The class has one nested type in Java (<c>ListItem</c>), ported as described above.</para>
/// </remarks>
public class TreeMaintenance
{
    /// <summary>Logger (Java <c>public static CLogger log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(TreeMaintenance));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    public int WindowNo { get; set; }

    /// <summary>Active tree (Java <c>m_tree</c>).</summary>
    public MTree? Tree { get; set; }

    /// <summary>
    /// Loads the trees the user may maintain (Java <c>getTreeData</c>).
    /// </summary>
    /// <returns>the tree id/name pairs, ordered by name.</returns>
    public KeyNamePair[] GetTreeData()
    {
        return DB.GetKeyNamePairs(MRole.GetDefault().AddAccessSQL(
                "SELECT AD_Tree_ID, Name FROM AD_Tree WHERE TreeType NOT IN ('BB','PC') ORDER BY 2",
                "AD_Tree", MRole.SQL_NOTQUALIFIED, MRole.SQL_RW), false);
    }

    /// <summary>
    /// Loads the items of the active tree (Java <c>getTreeItemData</c>).
    /// </summary>
    /// <returns>the tree items, ordered by name.</returns>
    public List<ListItem> GetTreeItemData()
    {
        var tree = Tree ?? throw new InvalidOperationException("No active tree selected.");
        var data = new List<ListItem>();
        var tableName = tree.GetSourceTableName();
        var columnNameX = tableName + "_ID";
        var sqlTrl = "SELECT AD_Table_ID from AD_Table WHERE TableName = '" + tableName + "_Trl" + "'";
        var tableId = DB.GetSQLValueEx(null, sqlTrl);
        var existsTranslation = tableId > 0;
        var fromClause = tableName + " t";	//	fully qualified
        if (existsTranslation)
        {
            fromClause = fromClause
                + " LEFT JOIN " + tableName + "_TRL  trl on t." + columnNameX + " = trl." + columnNameX
                + " AND AD_Language = '" + Env.GetAD_Language(Env.GetCtx()) + "'";
        }

        var actionColor = tree.GetActionColorName();
        var nameString = existsTranslation ? "coalesce(trl.name, t.name) as name," : "t.name,";
        var descriptionString = existsTranslation ? "coalesce(trl.description, t.description) as description," : "t.description,";
        var sql = "SELECT t." + columnNameX
                + "," + nameString + descriptionString + "t.IsSummary,"
                + actionColor
                + " FROM " + fromClause
            //	+ " WHERE t.IsActive='Y'"	//	R/O
                + " ORDER BY 2";
        sql = MRole.GetDefault().AddAccessSQL(sql,
            "t", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        log.Config(sql);
        //
        try
        {
            using var statement = DB.PrepareStatement(sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var item = new ListItem(
                    reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                    reader.IsDBNull(1) ? null : reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    !reader.IsDBNull(3) && "Y".Equals(reader.GetString(3), StringComparison.Ordinal),
                    reader.IsDBNull(4) ? null : reader.GetString(4));
                data.Add(item);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return data;
    }

    /// <summary>
    /// Adds the item as a node of the active tree (Java <c>addNode</c>).
    /// </summary>
    /// <param name="item">the item, or <see langword="null"/> (then nothing happens).</param>
    public void AddNode(ListItem? item)
    {
        if (item is null)
        {
            return;
        }

        var tree = Tree ?? throw new InvalidOperationException("No active tree selected.");
        //	May cause Error if in tree
        if (tree.IsProduct())
        {
            var node = new MTree_NodePR(tree, item.Id);
            node.SaveEx();
        }
        else if (tree.IsBPartner())
        {
            var node = new MTree_NodeBP(tree, item.Id);
            node.SaveEx();
        }
        else if (tree.IsMenu())
        {
            var node = new MTree_NodeMM(tree, item.Id);
            node.SaveEx();
        }
        else
        {
            var node = new MTree_Node(tree, item.Id);
            node.SaveEx();
        }
    }	//	addNode

    /// <summary>
    /// Deletes the item's node from the active tree (Java <c>deleteNode</c>).
    /// </summary>
    /// <param name="item">the item, or <see langword="null"/> (then nothing happens).</param>
    public void DeleteNode(ListItem? item)
    {
        if (item is null)
        {
            return;
        }

        var tree = Tree ?? throw new InvalidOperationException("No active tree selected.");
        if (tree.IsProduct())
        {
            var node = MTree_NodePR.Get(tree, item.Id);
            if (node is not null)
            {
                node.Delete(true);
            }
        }
        else if (tree.IsBPartner())
        {
            var node = MTree_NodeBP.Get(tree, item.Id);
            if (node is not null)
            {
                node.Delete(true);
            }
        }
        else if (tree.IsMenu())
        {
            var node = MTree_NodeMM.Get(tree, item.Id);
            if (node is not null)
            {
                node.Delete(true);
            }
        }
        else
        {
            var node = MTree_Node.Get(tree, item.Id);
            if (node is not null)
            {
                node.Delete(true);
            }
        }
    }	//	deleteNode

    /// <summary>
    /// Tree maintenance list item. Port of the Java inner class <c>TreeMaintenance.ListItem</c>.
    /// </summary>
    /// <remarks>
    /// Java's public fields <c>id</c>, <c>name</c>, <c>description</c>, <c>isSummary</c> and <c>imageIndicator</c> become
    /// properties; the constructor and <see cref="ToString"/> are kept verbatim.
    /// </remarks>
    public sealed class ListItem
    {
        /// <summary>
        /// Creates a list item (Java <c>ListItem(int, String, String, boolean, String)</c>).
        /// </summary>
        /// <param name="id">the record id.</param>
        /// <param name="name">the name.</param>
        /// <param name="description">the description, or <see langword="null"/>.</param>
        /// <param name="summary">whether the node is a summary node.</param>
        /// <param name="imageIndicator">the menu action / image indicator, or <see langword="null"/>.</param>
        public ListItem(int id, string? name, string? description, bool summary, string? imageIndicator)
        {
            Id = id;
            Name = name;
            Description = description;
            IsSummary = summary;
            ImageIndicator = imageIndicator;
        }	//	ListItem

        /// <summary>The record id (Java <c>id</c>).</summary>
        public int Id { get; }

        /// <summary>The name (Java <c>name</c>).</summary>
        public string? Name { get; }

        /// <summary>The description (Java <c>description</c>).</summary>
        public string? Description { get; }

        /// <summary>Whether the node is a summary node (Java <c>isSummary</c>).</summary>
        public bool IsSummary { get; }

        /// <summary>The image indicator / menu action (Java <c>imageIndicator</c>).</summary>
        public string? ImageIndicator { get; }

        /// <summary>
        /// Returns the name, with the description in parentheses when present (Java <c>toString</c>).
        /// </summary>
        /// <returns>the display text.</returns>
        public override string ToString()
        {
            var retValue = Name ?? string.Empty;
            if (!string.IsNullOrEmpty(Description))
            {
                retValue += " (" + Description + ")";
            }

            return retValue;
        }	//	toString
    }	//	ListItem
}
