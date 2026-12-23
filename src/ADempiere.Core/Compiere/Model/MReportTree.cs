using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Report tree: wraps a dictionary tree for a reporting dimension and turns a node into a SQL restriction.
/// Port of <c>org.compiere.model.MReportTree</c>.
/// </summary>
public class MReportTree
{
    private static readonly CCache<string, MReportTree> reportTreeCCache = new("MReportTree", 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MReportTree));

    private readonly int hierarchyId;
    private readonly string? elementType;
    private readonly IDictionary<string, object?> ctx;
    private readonly string? treeType;
    private readonly MTree tree;

    /// <summary>The cached report tree for a hierarchy and element type.</summary>
    public static MReportTree Get(IDictionary<string, object?> ctx, int hierarchyId, string? elementType)
    {
        var key = hierarchyId + elementType;
        var tree = reportTreeCCache.Get(key);
        if (tree is null)
        {
            tree = new MReportTree(ctx, hierarchyId, elementType);
            reportTreeCCache.Put(key, tree);
        }

        return tree;
    }

    /// <summary>The where clause for a dimension value in a hierarchy.</summary>
    public static string GetWhereClause(IDictionary<string, object?> ctx, int hierarchyId, string? elementType,
        int dimensionId)
    {
        var tree = Get(ctx, hierarchyId, elementType);
        return tree.GetWhereClause(dimensionId);
    }

    /// <summary>The child ids of a dimension value in a hierarchy.</summary>
    public static int[] GetChildIDs(IDictionary<string, object?> ctx, int hierarchyId, string? elementType, int id)
    {
        var tree = Get(ctx, hierarchyId, elementType);
        return tree.GetChildIDs(id);
    }

    /// <summary>Creates a report tree.</summary>
    public MReportTree(IDictionary<string, object?> ctx, int paHierarchyId, string? elementType)
    {
        this.elementType = elementType;
        treeType = elementType;
        if (MAcctSchemaElement.ELEMENTTYPE_Account.Equals(elementType))
        {
            treeType = MTree.TREETYPE_ElementValue;
        }

        if (MAcctSchemaElement.ELEMENTTYPE_OrgTrx.Equals(elementType))
        {
            treeType = MTree.TREETYPE_Organization;
        }

        hierarchyId = paHierarchyId;
        this.ctx = ctx;
        //
        var treeId = GetAD_Tree_ID();
        // Not found.
        if (treeId == 0)
        {
            throw new ArgumentException("No AD_Tree_ID for TreeType=" + treeType
                                        + ", PA_Hierarchy_ID=" + paHierarchyId);
        }

        //
        tree = new MTree(ctx, treeId, true, null); // include inactive and empty summary nodes
        // Remove summary nodes without children.
        tree.TrimTree();
    }

    /// <summary>The tree id of this dimension (hierarchy or default).</summary>
    protected int GetAD_Tree_ID()
    {
        if (hierarchyId == 0)
        {
            return GetDefaultAD_Tree_ID();
        }

        var hierarchy = MHierarchy.Get(ctx, hierarchyId);
        var treeId = hierarchy.GetAD_Tree_ID(treeType);
        if (treeId == 0)
        {
            return GetDefaultAD_Tree_ID();
        }

        return treeId;
    }

    /// <summary>The client's default tree id for the tree type.</summary>
    protected int GetDefaultAD_Tree_ID()
    {
        var treeId = 0;
        var clientId = Env.GetAD_Client_ID(ctx);
        const string Sql = "SELECT AD_Tree_ID, Name FROM AD_Tree "
                           + "WHERE AD_Client_ID=? AND TreeType=? AND IsActive='Y' AND IsAllNodes='Y' "
                           + "ORDER BY IsDefault DESC, AD_Tree_ID"; // assumes first is primary tree
        try
        {
            using var statement = DB.PrepareStatement(Sql, [clientId, treeType]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                treeId = reader.GetInt32(0);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return treeId;
    }

    /// <summary>The element type.</summary>
    public string? GetElementType() => elementType;

    /// <summary>The tree type.</summary>
    public string? GetTreeType() => treeType;

    /// <summary>The wrapped tree.</summary>
    public MTree GetTree() => tree;

    /// <summary>The SQL restriction for a dimension value (summary nodes expand to their children).</summary>
    public string GetWhereClause(int id)
    {
        Log.Fine("(" + elementType + ") ID=" + id);
        var columnName = MAcctSchemaElement.GetColumnName(elementType);
        //
        var node = tree.GetRoot()?.FindNode(id);
        Log.Finest("Root=" + node);
        //
        string result;
        if (node is not null && node.IsSummary())
        {
            var sb = new System.Text.StringBuilder();
            foreach (var treeNode in node.PreorderEnumeration())
            {
                if (!treeNode.IsSummary())
                {
                    if (sb.Length > 0)
                    {
                        sb.Append(", ");
                    }

                    sb.Append(treeNode.GetNode_ID());
                    Log.Finest("- " + treeNode);
                }
                else
                {
                    Log.Finest("- skipped parent (" + treeNode + ")");
                }
            }

            result = " " + columnName + " IN(" + sb + ") ";
        }
        else // not found or not summary
        {
            result = columnName + "=" + id;
        }

        //
        Log.Finest(result);
        return result;
    }

    /// <summary>The child ids of a dimension value (summary nodes expand to their children).</summary>
    public int[] GetChildIDs(int id)
    {
        Log.Fine("(" + elementType + ") ID=" + id);
        var list = new List<int>();
        //
        var node = tree.GetRoot()?.FindNode(id);
        Log.Finest("Root=" + node);
        //
        if (node is not null && node.IsSummary())
        {
            foreach (var treeNode in node.PreorderEnumeration())
            {
                if (!treeNode.IsSummary())
                {
                    list.Add(treeNode.GetNode_ID());
                    Log.Finest("- " + treeNode);
                }
                else
                {
                    Log.Finest("- skipped parent (" + treeNode + ")");
                }
            }
        }
        else // not found or not summary
        {
            list.Add(id);
        }

        return [.. list];
    }

    /// <inheritdoc />
    public override string ToString()
        => "MReportTree[ElementType=" + elementType + ",TreeType=" + treeType + "," + tree + "]";
}
