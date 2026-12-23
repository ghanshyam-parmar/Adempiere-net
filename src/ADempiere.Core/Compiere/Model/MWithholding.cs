using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Withholding definition.
/// Port of <c>org.compiere.model.MWithholding</c>.
/// </summary>
/// <remarks>
/// Java's <c>afterSave</c>/<c>beforeDelete</c> call <c>insert_Accounting</c>/<c>delete_Accounting</c>, which the port's
/// <see cref="PO"/> does not provide yet (gated on <c>MAcctSchema</c>); those two hooks are documented deviations.
/// </remarks>
public class MWithholding : X_C_Withholding
{
    /// <summary>Loads a withholding by ID.</summary>
    public MWithholding(IDictionary<string, object?> ctx, int cWithholdingId, string? trxName = null)
        : base(ctx, cWithholdingId, trxName)
    {
    }

    /// <summary>Creates a withholding from the current reader row.</summary>
    public MWithholding(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
