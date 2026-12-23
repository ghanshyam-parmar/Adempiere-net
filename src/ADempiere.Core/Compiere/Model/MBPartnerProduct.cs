using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Business partner product information.
/// Port of <c>org.compiere.model.MBPartnerProduct</c>.
/// </summary>
public class MBPartnerProduct : X_C_BPartner_Product
{
    /// <summary>Loads the record by ID.</summary>
    public MBPartnerProduct(IDictionary<string, object?> ctx, int cBPartnerProductId, string? trxName = null)
        : base(ctx, cBPartnerProductId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MBPartnerProduct(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}