using Compiere.Model;

namespace Adempiere.Eevolution.Freight.Services;

/// <summary>
/// Contract of the freight lookup service.
/// Port of <c>org.eevolution.freight.services.FreightServiceInterface</c> (31 Java lines).
/// </summary>
public interface FreightServiceInterface
{
    /// <summary>The freight rows of a shipper/category/currency (Java <c>getFreight</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="shipperId">the shipper.</param>
    /// <param name="freightCategoryId">the freight category.</param>
    /// <param name="currencyId">the currency.</param>
    /// <param name="trxName">the transaction.</param>
    /// <returns>the freight rows.</returns>
    List<MFreight> GetFreight(IDictionary<string, object?> ctx, int shipperId, int freightCategoryId, int currencyId, string? trxName);

    /// <summary>The freight rows valid on a date (Java <c>getFreightValid</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="shipperId">the shipper.</param>
    /// <param name="freightCategoryId">the freight category.</param>
    /// <param name="currencyId">the currency.</param>
    /// <param name="date">the date.</param>
    /// <param name="trxName">the transaction.</param>
    /// <returns>the valid freight rows.</returns>
    List<MFreight> GetFreightValid(IDictionary<string, object?> ctx, int shipperId, int freightCategoryId, int currencyId, DateTime? date, string? trxName);
}
