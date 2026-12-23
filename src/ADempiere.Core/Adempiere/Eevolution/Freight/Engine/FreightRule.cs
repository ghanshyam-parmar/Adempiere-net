using Adempiere.Eevolution.Freight.Services;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Eevolution.Freight.Engine;

/// <summary>
/// Default freight rule: finds the applicable <c>M_Freight</c> row by shipper, freight category, currency, validity, origin/destination
/// country and region, and computes the freight amount from the category's calculation type (weight, volume or none).
/// Port of <c>org.eevolution.freight.engine.FreightRule</c> (187 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java's <c>Optional&lt;Integer&gt;</c> country/region ids derived from nullable
/// <c>getC_Country_ID()</c>/<c>getC_Region_ID()</c> → <c>int?</c> with 0 treated as unset (the port's generated location columns are non-nullable
/// <c>int</c>); Java streams → LINQ; <c>BigDecimal</c> → <c>decimal</c>; the freight calculation type constants (Java
/// <c>MFreightCategory.FREIGHTCALCULATIONTYPE_*</c>) are declared here with the Java values <c>"W"</c>/<c>"V"</c> because the ported generated
/// <see cref="X_M_FreightCategory"/> does not carry them.</para>
/// </remarks>
public class FreightRule : FreightRuleInterface
{
    /// <summary>Freight calculation type: weight based (Java <c>X_M_FreightCategory.FREIGHTCALCULATIONTYPE_WeightBased</c>).</summary>
    public const string FREIGHTCALCULATIONTYPE_WeightBased = "W";

    /// <summary>Freight calculation type: volume based (Java <c>X_M_FreightCategory.FREIGHTCALCULATIONTYPE_VolumeBased</c>).</summary>
    public const string FREIGHTCALCULATIONTYPE_VolumeBased = "V";

    /// <inheritdoc />
    public decimal GetFreightRate(
        IDictionary<string, object?> ctx,
        int shipperId,
        int freightCategoryId,
        int currencyId,
        int locationFromId,
        int locationToId,
        DateTime? date,
        string? trxName,
        Dictionary<string, object?> parameters)
    {
        _ = parameters;
        FreightServiceInterface freightService = new FreightService();
        var maybeFreight = FindFreight(freightService, ctx, shipperId, freightCategoryId, currencyId, locationFromId, locationToId, date, trxName);
        return maybeFreight?.FreightAmt ?? 0m;
    }

    /// <inheritdoc />
    public FreightInfo Calculate(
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
        Dictionary<string, object?> parameters)
    {
        _ = parameters;
        FreightServiceInterface freightService = new FreightService();
        var maybeFreight = FindFreight(freightService, ctx, shipperId, freightCategoryId, currencyId, locationId, locationToId, date, trxName);
        if (maybeFreight is null)
        {
            return new FreightInfo();
        }

        var value = 0m;
        var freightCategory = MFreightCategory.GetById(ctx, freightCategoryId, trxName);
        if (string.IsNullOrEmpty(freightCategory?.FreightCalculationType)
            || freightCategory.FreightCalculationType == FREIGHTCALCULATIONTYPE_WeightBased)
        {
            value = weight ?? 0m;
        }
        else if (freightCategory.FreightCalculationType == FREIGHTCALCULATIONTYPE_VolumeBased)
        {
            value = volume ?? 0m;
        }

        var freightRate = maybeFreight.FreightAmt ?? 0m;
        return new FreightInfo()
            .WithFreightId(maybeFreight.M_Freight_ID)
            .WithFreightRate(freightRate)
            .WithFreightAmount(value * freightRate);
    }

    /// <summary>Finds the first valid freight row matching country and region (Java's stream filters in both methods).</summary>
    private static MFreight? FindFreight(FreightServiceInterface freightService, IDictionary<string, object?> ctx, int shipperId,
        int freightCategoryId, int currencyId, int locationFromId, int locationToId, DateTime? date, string? trxName)
    {
        var locationFrom = MLocation.Get(ctx, locationFromId, trxName);
        var locationTo = MLocation.Get(ctx, locationToId, trxName);
        int? countryFrom = locationFrom is not null && locationFrom.GetID() > 0 && locationFrom.C_Country_ID != 0 ? locationFrom.C_Country_ID : null;
        int? regionFrom = locationFrom is not null && locationFrom.GetID() > 0 && locationFrom.C_Region_ID != 0 ? locationFrom.C_Region_ID : null;
        int? countryTo = locationTo is not null && locationTo.GetID() > 0 && locationTo.C_Country_ID != 0 ? locationTo.C_Country_ID : null;
        int? regionTo = locationTo is not null && locationTo.GetID() > 0 && locationTo.C_Region_ID != 0 ? locationTo.C_Region_ID : null;

        return freightService.GetFreightValid(ctx, shipperId, freightCategoryId, currencyId, date, trxName)
            .Where(freight =>
            {
                if (freight.C_Country_ID == 0 && freight.To_Country_ID == 0)
                {
                    return true;
                }

                if (freight.C_Country_ID == 0 && countryTo.HasValue && countryTo.Value == freight.To_Country_ID)
                {
                    return true;
                }

                if (countryFrom.HasValue && countryFrom.Value == freight.C_Country_ID
                    && countryTo.HasValue && countryTo.Value == freight.To_Country_ID)
                {
                    return true;
                }

                return false;
            })
            .Where(freight =>
            {
                if (freight.C_Region_ID == 0 && freight.To_Region_ID == 0)
                {
                    return true;
                }

                if (freight.C_Region_ID == 0 && regionTo.HasValue && regionTo.Value == freight.To_Region_ID)
                {
                    return true;
                }

                if (regionFrom.HasValue && regionFrom.Value == freight.C_Region_ID
                    && regionTo.HasValue && regionTo.Value == freight.To_Region_ID)
                {
                    return true;
                }

                return false;
            })
            .FirstOrDefault();
    }
}
