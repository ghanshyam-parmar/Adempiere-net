using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Cheque black list entry.
/// Port of <c>org.compiere.model.MBlackListCheque</c>.
/// </summary>
public class MBlackListCheque : X_U_BlackListCheque
{
    /// <summary>Loads the record by ID.</summary>
    public MBlackListCheque(IDictionary<string, object?> ctx, int uBlackListChequeId, string? trxName = null)
        : base(ctx, uBlackListChequeId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MBlackListCheque(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}