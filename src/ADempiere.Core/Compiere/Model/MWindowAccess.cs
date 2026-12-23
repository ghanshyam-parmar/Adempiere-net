using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for WindowAccess.
/// Port of <c>org.compiere.model.MWindowAccess</c>.
/// </summary>
public class MWindowAccess : X_AD_Window_Access
{
    /// <summary>Loads the record by ID.</summary>
    public MWindowAccess(IDictionary<string, object?> ctx, int mWindowAccessId, string? trxName = null)
        : base(ctx, mWindowAccessId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MWindowAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}