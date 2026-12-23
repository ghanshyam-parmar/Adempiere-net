using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for TreeFavoriteNode.
/// Port of <c>org.compiere.model.MTreeFavoriteNode</c>.
/// </summary>
public class MTreeFavoriteNode : X_AD_Tree_Favorite_Node
{
    /// <summary>Loads the record by ID.</summary>
    public MTreeFavoriteNode(IDictionary<string, object?> ctx, int mTreeFavoriteNodeId, string? trxName = null)
        : base(ctx, mTreeFavoriteNodeId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MTreeFavoriteNode(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}