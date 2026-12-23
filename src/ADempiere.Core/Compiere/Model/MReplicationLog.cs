using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ReplicationLog.
/// Port of <c>org.compiere.model.MReplicationLog</c>.
/// </summary>
public class MReplicationLog : X_AD_Replication_Log
{
    /// <summary>Loads the record by ID.</summary>
    public MReplicationLog(IDictionary<string, object?> ctx, int mReplicationLogId, string? trxName = null)
        : base(ctx, mReplicationLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MReplicationLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}