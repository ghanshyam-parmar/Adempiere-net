using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Tree node of table <c>AD_TreeNodeCMS</c>.
/// Port of <c>org.compiere.model.MTree_NodeCMS</c>.
/// </summary>
public class MTree_NodeCMS : X_AD_TreeNodeCMS
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTree_NodeCMS));

    /// <summary>All nodes of a tree, ordered by node id.</summary>
    public static MTree_NodeCMS[] GetTree(IDictionary<string, object?> ctx, int adTreeId, string? trxName)
    {
        const string Sql = "SELECT * FROM AD_TreeNodeCMS WHERE AD_Tree_ID=? ORDER BY Node_ID";
        var list = new List<MTree_NodeCMS>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, [adTreeId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MTree_NodeCMS(ctx, reader, trxName));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }

    /// <summary>The node of a tree and node id, or <see langword="null"/>.</summary>
    public static MTree_NodeCMS? Get(MTree tree, int nodeId)
    {
        const string Sql = "SELECT * FROM AD_TreeNodeCMS WHERE AD_Tree_ID=? AND Node_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")), nodeId], tree.Get_TrxName());
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MTree_NodeCMS(tree.GetCtx(), reader, tree.Get_TrxName()) : null;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "get", e);
            return null;
        }
    }

    /// <summary>Creates a tree node from the current reader row.</summary>
    public MTree_NodeCMS(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a new tree node attached to the root.</summary>
    public MTree_NodeCMS(MTree tree, int nodeId)
        : base(tree.GetCtx(), 0, tree.Get_TrxName())
    {
        SetClientOrg(tree);
        Set_ValueNoCheck("AD_Tree_ID", tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")));
        Set_ValueNoCheck("Node_ID", nodeId);
        // Add to root.
        Set_ValueNoCheck("Parent_ID", 0);
        Set_ValueNoCheck("SeqNo", 0);
    }

    /// <summary>Sets the parent id (cross-instance write helper for this table).</summary>
    public void SetParent_ID(int parentId) => Set_ValueNoCheck("Parent_ID", parentId);
}
