using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for Freight.
/// Port of <c>org.compiere.model.MFreight</c>.
/// </summary>
public class MFreight : X_M_Freight
{
    /// <summary>Loads the record by ID.</summary>
    public MFreight(IDictionary<string, object?> ctx, int mFreightId, string? trxName = null)
        : base(ctx, mFreightId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MFreight(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}