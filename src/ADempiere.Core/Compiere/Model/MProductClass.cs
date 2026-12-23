using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_M_Product_Class</c>.
/// Port of <c>org.compiere.model.MProductClass</c>.
/// </summary>
public class MProductClass : X_M_Product_Class
{
    /// <summary>Loads the record by ID.</summary>
    public MProductClass(IDictionary<string, object?> ctx, int mProductClassId, string? trxName = null)
        : base(ctx, mProductClassId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProductClass(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}