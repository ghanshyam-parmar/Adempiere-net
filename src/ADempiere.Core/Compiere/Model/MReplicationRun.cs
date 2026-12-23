using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Replication run.
/// Port of <c>org.compiere.model.MReplicationRun</c>.
/// </summary>
public class MReplicationRun : X_AD_Replication_Run
{
    /// <summary>Creates a run for a replication at the given time.</summary>
    public MReplicationRun(IDictionary<string, object?> ctx, int adReplicationId, DateTime? dateRun, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck("AD_Replication_ID", adReplicationId);
        Name = dateRun?.ToString();
        Set_ValueNoCheck("IsReplicated", "N");
    }

    /// <summary>Creates a replication run from the current reader row.</summary>
    public MReplicationRun(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the replicated flag.</summary>
    public void SetIsReplicated(bool isReplicated) => Set_ValueNoCheck("IsReplicated", isReplicated ? "Y" : "N");
}
