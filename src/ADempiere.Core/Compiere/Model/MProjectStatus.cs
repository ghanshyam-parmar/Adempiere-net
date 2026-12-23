using Adempiere.Core.Domains.Models; using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_C_ProjectStatus</c>.
/// Port of <c>org.compiere.model.MProjectStatus</c>.
/// </summary>
public class MProjectStatus : X_C_ProjectStatus
{
    private static readonly CCache<int, MProjectStatus> Cache = new(Table_Name, 10);

    /// <summary>Loads the record by ID.</summary>
    public MProjectStatus(IDictionary<string, object?> ctx, int mProjectStatusId, string? trxName = null)
        : base(ctx, mProjectStatusId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectStatus(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached record, loading it when needed.</summary>
    public static MProjectStatus Get(IDictionary<string, object?> ctx, int mProjectStatusId)
    {
        var cached = Cache.Get(mProjectStatusId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MProjectStatus(ctx, mProjectStatusId, null);
        if (retValue.GetID() != 0)
        {
            Cache.Put(mProjectStatusId, retValue);
        }

        return retValue;
    }
}