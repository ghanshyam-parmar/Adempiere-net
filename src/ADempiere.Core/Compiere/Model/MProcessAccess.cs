using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ProcessAccess.
/// Port of <c>org.compiere.model.MProcessAccess</c>.
/// </summary>
public class MProcessAccess : X_AD_Process_Access
{
    /// <summary>Loads the record by ID.</summary>
    public MProcessAccess(IDictionary<string, object?> ctx, int mProcessAccessId, string? trxName = null)
        : base(ctx, mProcessAccessId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProcessAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}