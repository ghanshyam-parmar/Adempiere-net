using Compiere.Model;

namespace Adempiere.Eevolution.Freight.Services;

/// <summary>
/// Freight lookup service: reads <c>M_Freight</c> rows for a shipper, freight category and currency, filtered by validity.
/// Port of <c>org.eevolution.freight.services.FreightService</c> (51 Java lines).
/// </summary>
public class FreightService : FreightServiceInterface
{
    /// <inheritdoc />
    public List<MFreight> GetFreight(IDictionary<string, object?> ctx, int shipperId, int freightCategoryId, int currencyId, string? trxName)
    {
        var where = MFreight.COLUMNNAME_M_Shipper_ID + "=? AND "
                    + MFreight.COLUMNNAME_M_FreightCategory_ID + "=? AND "
                    + MFreight.COLUMNNAME_C_Currency_ID + "=?";
        return new Query(ctx, MFreight.Table_Name, where, trxName)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(shipperId, freightCategoryId, currencyId)
            .List<MFreight>();
    }

    /// <inheritdoc />
    public List<MFreight> GetFreightValid(IDictionary<string, object?> ctx, int shipperId, int freightCategoryId, int currencyId,
        DateTime? date, string? trxName)
    {
        return GetFreight(ctx, shipperId, freightCategoryId, currencyId, trxName)
            .Where(freight => freight is not null && (freight.ValidFrom is null || freight.ValidFrom < date))
            .ToList();
    }
}
