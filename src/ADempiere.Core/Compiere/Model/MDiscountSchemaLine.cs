using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for DiscountSchemaLine.
/// Port of <c>org.compiere.model.MDiscountSchemaLine</c>.
/// </summary>
public class MDiscountSchemaLine : X_M_DiscountSchemaLine
{
    /// <summary>Loads the record by ID.</summary>
    public MDiscountSchemaLine(IDictionary<string, object?> ctx, int mDiscountSchemaLineId, string? trxName = null)
        : base(ctx, mDiscountSchemaLineId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MDiscountSchemaLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}