using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Tree node of table <c>AD_TreeNodeBP</c>.
/// Port of <c>org.compiere.model.MTree_NodeBP</c>.
/// </summary>
public class MTree_NodeBP : X_AD_TreeNodeBP
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTree_NodeBP));

    /// <summary>The node of a tree and node id, or <see langword="null"/>.</summary>
    public static MTree_NodeBP? Get(MTree tree, int nodeId)
    {
        const string Sql = "SELECT * FROM AD_TreeNodeBP WHERE AD_Tree_ID=? AND Node_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")), nodeId], tree.Get_TrxName());
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MTree_NodeBP(tree.GetCtx(), reader, tree.Get_TrxName()) : null;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return null;
        }
    }

    /// <summary>Creates a tree node from the current reader row.</summary>
    public MTree_NodeBP(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a new tree node attached to the root.</summary>
    public MTree_NodeBP(MTree tree, int nodeId)
        : base(tree.GetCtx(), 0, tree.Get_TrxName())
    {
        SetClientOrg(tree);
        Set_ValueNoCheck("AD_Tree_ID", tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")));
        Set_ValueNoCheck("Node_ID", nodeId);
        // Add to root.
        Set_ValueNoCheck("Parent_ID", 0);
        Set_ValueNoCheck("SeqNo", 0);
    }
}