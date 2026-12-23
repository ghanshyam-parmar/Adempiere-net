using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for TaxDeclarationAcct.
/// Port of <c>org.compiere.model.MTaxDeclarationAcct</c>.
/// </summary>
public class MTaxDeclarationAcct : X_C_TaxDeclarationAcct
{
    /// <summary>Loads the record by ID.</summary>
    public MTaxDeclarationAcct(IDictionary<string, object?> ctx, int mTaxDeclarationAcctId, string? trxName = null)
        : base(ctx, mTaxDeclarationAcctId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MTaxDeclarationAcct(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}