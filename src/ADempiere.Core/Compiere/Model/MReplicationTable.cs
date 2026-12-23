using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Replication table (table/format pairing of a replication).
/// Port of <c>org.compiere.model.MReplicationTable</c>.
/// </summary>
public class MReplicationTable : X_AD_ReplicationTable
{
    /// <summary>Loads a replication table by ID.</summary>
    public MReplicationTable(IDictionary<string, object?> ctx, int adReplicationTableId, string? trxName = null)
        : base(ctx, adReplicationTableId, trxName)
    {
    }

    /// <summary>Creates a replication table from the current reader row.</summary>
    public MReplicationTable(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
        => "MReplicationTable [getAD_ReplicationTable_ID()=" + GetID()
           + ", getAD_Table_ID()=" + Get_ValueAsInt(GetColumnIndex("AD_Table_ID"))
           + ", getEXP_Format_ID()=" + Get_ValueAsInt(GetColumnIndex("EXP_Format_ID")) + "]";
}
