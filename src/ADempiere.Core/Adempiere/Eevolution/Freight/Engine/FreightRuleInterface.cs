namespace Adempiere.Eevolution.Freight.Engine;

/// <summary>
/// Freight calculation rule contract.
/// Port of <c>org.eevolution.freight.engine.FreightRuleInterface</c> (80 Java lines).
/// </summary>
public interface FreightRuleInterface
{
    /// <summary>Gets the freight rate.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="shipperId">the shipper.</param>
    /// <param name="freightCategoryId">the freight category.</param>
    /// <param name="currencyId">the currency.</param>
    /// <param name="locationFromId">the origin location.</param>
    /// <param name="locationToId">the destination location.</param>
    /// <param name="date">the date.</param>
    /// <param name="trxName">the transaction.</param>
    /// <param name="parameters">extra parameters.</param>
    /// <returns>the rate.</returns>
    decimal GetFreightRate(
        IDictionary<string, object?> ctx,
        int shipperId,
        int freightCategoryId,
        int currencyId,
        int locationFromId,
        int locationToId,
        DateTime? date,
        string? trxName,
        Dictionary<string, object?> parameters);

    /// <summary>Calculates the freight: reference, rate applied and amount.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="shipperId">the shipper.</param>
    /// <param name="locationId">the origin location.</param>
    /// <param name="locationToId">the destination location.</param>
    /// <param name="freightCategoryId">the freight category.</param>
    /// <param name="currencyId">the currency.</param>
    /// <param name="date">the date.</param>
    /// <param name="weight">the weight (weight-based categories).</param>
    /// <param name="volume">the volume (volume-based categories).</param>
    /// <param name="trxName">the transaction.</param>
    /// <param name="parameters">extra parameters.</param>
    /// <returns>the freight info.</returns>
    FreightInfo Calculate(
        IDictionary<string, object?> ctx,
        int shipperId,
        int locationId,
        int locationToId,
        int freightCategoryId,
        int currencyId,
        DateTime? date,
        decimal? weight,
        decimal? volume,
        string? trxName,
        Dictionary<string, object?> parameters);
}
