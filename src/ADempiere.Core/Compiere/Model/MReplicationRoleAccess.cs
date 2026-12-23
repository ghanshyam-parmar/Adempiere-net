using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ReplicationRoleAccess.
/// Port of <c>org.compiere.model.MReplicationRoleAccess</c>.
/// </summary>
public class MReplicationRoleAccess : X_AD_ReplicationRoleAccess
{
    /// <summary>Loads the record by ID.</summary>
    public MReplicationRoleAccess(IDictionary<string, object?> ctx, int mReplicationRoleAccessId, string? trxName = null)
        : base(ctx, mReplicationRoleAccessId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MReplicationRoleAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}