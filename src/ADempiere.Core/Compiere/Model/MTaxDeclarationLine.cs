using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for TaxDeclarationLine.
/// Port of <c>org.compiere.model.MTaxDeclarationLine</c>.
/// </summary>
public class MTaxDeclarationLine : X_C_TaxDeclarationLine
{
    /// <summary>Loads the record by ID.</summary>
    public MTaxDeclarationLine(IDictionary<string, object?> ctx, int mTaxDeclarationLineId, string? trxName = null)
        : base(ctx, mTaxDeclarationLineId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MTaxDeclarationLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}