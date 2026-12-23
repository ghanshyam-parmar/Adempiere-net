using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Replication definition.
/// Port of <c>org.compiere.model.MReplication</c>.
/// </summary>
public class MReplication : X_AD_Replication
{
    /// <summary>Loads a replication definition by ID.</summary>
    public MReplication(IDictionary<string, object?> ctx, int adReplicationId, string? trxName = null)
        : base(ctx, adReplicationId, trxName)
    {
    }

    /// <summary>Creates a replication definition from the current reader row.</summary>
    public MReplication(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the last-run timestamp.</summary>
    public void SetDateLastRun(DateTime? dateLastRun) => Set_ValueNoCheck("DateLastRun", dateLastRun);
}
