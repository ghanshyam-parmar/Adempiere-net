using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ReplicationOrgAccess.
/// Port of <c>org.compiere.model.MReplicationOrgAccess</c>.
/// </summary>
public class MReplicationOrgAccess : X_AD_ReplicationOrgAccess
{
    /// <summary>Loads the record by ID.</summary>
    public MReplicationOrgAccess(IDictionary<string, object?> ctx, int mReplicationOrgAccessId, string? trxName = null)
        : base(ctx, mReplicationOrgAccessId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MReplicationOrgAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}