using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_Product_Classification</c>.
/// Port of <c>org.compiere.model.MProductClassification</c>.
/// </summary>
public class MProductClassification : X_M_Product_Classification
{
    /// <summary>Loads the record by ID.</summary>
    public MProductClassification(IDictionary<string, object?> ctx, int mProductClassificationId, string? trxName = null)
        : base(ctx, mProductClassificationId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProductClassification(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}