using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Replication strategy (which tables/documents are replicated, and for which orgs/roles).
/// Port of <c>org.compiere.model.MReplicationStrategy</c>.
/// </summary>
/// <remarks>
/// Java adds <c>setApplyAccessFilter(false)</c> to each query. The port's <see cref="Query"/> does not implement the
/// access filter (documented gap), so those calls are omitted; the resulting SQL is unchanged when the filter is off,
/// which is exactly what the Java code requests.
/// </remarks>
public class MReplicationStrategy : X_AD_ReplicationStrategy
{
    /// <summary>Replication type: table.</summary>
    public const int REPLICATION_TABLE = 0;

    /// <summary>Replication type: document.</summary>
    public const int REPLICATION_DOCUMENT = 1;

    /// <summary>Loads a replication strategy by ID.</summary>
    public MReplicationStrategy(IDictionary<string, object?> ctx, int adReplicationStrategyId, string? trxName = null)
        : base(ctx, adReplicationStrategyId, trxName)
    {
    }

    /// <summary>Creates a replication strategy from the current reader row.</summary>
    public MReplicationStrategy(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The active replication tables of this strategy.</summary>
    public List<X_AD_ReplicationTable> GetReplicationTables()
    {
        const string WhereClause = I_AD_ReplicationTable.COLUMNNAME_AD_ReplicationStrategy_ID + "=?";
        return new Query(GetCtx(), I_AD_ReplicationTable.Table_Name, WhereClause, Get_TrxName())
            .SetClient_ID()
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_ReplicationStrategy_ID")))
            .SetOnlyActiveRecords(true)
            .List<X_AD_ReplicationTable>();
    }

    /// <summary>The active replication documents of this strategy.</summary>
    public List<X_AD_ReplicationDocument> GetReplicationDocuments()
    {
        const string WhereClause = I_AD_ReplicationDocument.COLUMNNAME_AD_ReplicationStrategy_ID + "=?";
        return new Query(GetCtx(), I_AD_ReplicationDocument.Table_Name, WhereClause, Get_TrxName())
            .SetClient_ID()
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_ReplicationStrategy_ID")))
            .SetOnlyActiveRecords(true)
            .List<X_AD_ReplicationDocument>();
    }

    /// <summary>The replication table of a table in a strategy, or <see langword="null"/>.</summary>
    public static MReplicationTable? GetReplicationTable(IDictionary<string, object?> ctx, int adReplicationStrategyId,
        int adTableId)
    {
        const string WhereClause = I_AD_ReplicationTable.COLUMNNAME_AD_ReplicationStrategy_ID + "=? AND "
                                   + I_AD_ReplicationTable.COLUMNNAME_AD_Table_ID + "=?";
        return new Query(ctx, MReplicationTable.Table_Name, WhereClause, null)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(adReplicationStrategyId, adTableId)
            .First<MReplicationTable>();
    }

    /// <summary>The replication document of a table in a strategy, or <see langword="null"/>.</summary>
    public static MReplicationDocument? GetReplicationDocument(IDictionary<string, object?> ctx,
        int adReplicationStrategyId, int adTableId)
    {
        const string WhereClause = I_AD_ReplicationDocument.COLUMNNAME_AD_ReplicationStrategy_ID + "=? AND "
                                   + I_AD_ReplicationDocument.COLUMNNAME_AD_Table_ID + "=?";
        return new Query(ctx, MReplicationDocument.Table_Name, WhereClause, null)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(adReplicationStrategyId, adTableId)
            .First<MReplicationDocument>();
    }

    /// <summary>The replication document of a table and document type, or <see langword="null"/>.</summary>
    public static MReplicationDocument? GetReplicationDocument(IDictionary<string, object?> ctx,
        int adReplicationStrategyId, int adTableId, int cDocTypeId)
    {
        const string WhereClause = I_AD_ReplicationDocument.COLUMNNAME_AD_ReplicationStrategy_ID + "=? AND "
                                   + I_AD_ReplicationDocument.COLUMNNAME_AD_Table_ID + "=? AND "
                                   + I_AD_ReplicationDocument.COLUMNNAME_C_DocType_ID + "=?";
        return new Query(ctx, X_AD_ReplicationDocument.Table_Name, WhereClause, null)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(adReplicationStrategyId, adTableId, cDocTypeId)
            .First<MReplicationDocument>();
    }

    /// <summary>The replication strategies of the current client.</summary>
    public static List<MReplicationStrategy> GetByClient(IDictionary<string, object?> ctx, string? trxName)
        => new Query(ctx, Table_Name, null, trxName).SetClient_ID().List<MReplicationStrategy>();

    /// <summary>The strategies valid for an organization and role.</summary>
    public static List<MReplicationStrategy> GetByOrgAndRole(IDictionary<string, object?> ctx, int orgId, int roleId,
        string? trxName)
        => [.. GetByClient(ctx, trxName)
            .Where(strategy => strategy.ValidateOrganization(orgId) && strategy.ValidateRole(roleId))];

    /// <summary>Whether the strategy is valid for an organization.</summary>
    public bool ValidateOrganization(int orgId)
        => GetOrgAccess().Any(access => access.AD_Org_ID == orgId);

    /// <summary>Whether the strategy is valid for a role.</summary>
    public bool ValidateRole(int roleId)
        => GetRoleAccess().Any(access => access.Get_ValueAsInt(access.GetColumnIndex("AD_Role_ID")) == roleId);

    /// <summary>The organization-access rows of this strategy.</summary>
    public List<MReplicationOrgAccess> GetOrgAccess()
        => new Query(GetCtx(), MReplicationOrgAccess.Table_Name,
                MReplicationOrgAccess.COLUMNNAME_AD_ReplicationStrategy_ID + "=?", Get_TrxName())
            .SetClient_ID()
            .SetParameters(GetID())
            .List<MReplicationOrgAccess>();

    /// <summary>The role-access rows of this strategy.</summary>
    public List<MReplicationRoleAccess> GetRoleAccess()
        => new Query(GetCtx(), MReplicationRoleAccess.Table_Name,
                MReplicationRoleAccess.COLUMNNAME_AD_ReplicationStrategy_ID + "=?", Get_TrxName())
            .SetClient_ID()
            .SetParameters(GetID())
            .List<MReplicationRoleAccess>();

    /// <inheritdoc />
    public override string ToString()
        => "MReplicationStrategy [getAD_ReplicationStrategy_ID()="
           + Get_ValueAsInt(GetColumnIndex("AD_ReplicationStrategy_ID"))
           + ", getName()=" + Name
           + ", getValue()=" + Value + "]";
}
