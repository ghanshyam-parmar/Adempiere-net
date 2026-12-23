using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Tax postal code range.
/// Port of <c>org.compiere.model.MTaxPostal</c>.
/// </summary>
public class MTaxPostal : X_C_TaxPostal
{
    /// <summary>Loads a tax postal entry by ID.</summary>
    public MTaxPostal(IDictionary<string, object?> ctx, int cTaxPostalId, string? trxName = null)
        : base(ctx, cTaxPostalId, trxName)
    {
    }

    /// <summary>Creates a tax postal entry from the current reader row.</summary>
    public MTaxPostal(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
