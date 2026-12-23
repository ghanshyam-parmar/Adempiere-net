using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ChangeNotice.
/// Port of <c>org.compiere.model.MChangeNotice</c>.
/// </summary>
public class MChangeNotice : X_M_ChangeNotice
{
    /// <summary>Loads the record by ID.</summary>
    public MChangeNotice(IDictionary<string, object?> ctx, int mChangeNoticeId, string? trxName = null)
        : base(ctx, mChangeNoticeId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MChangeNotice(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}