using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>
/// Thrown when no tax matches the transaction parameters.
/// Port of <c>org.compiere.model.TaxNotFoundException</c>.
/// </summary>
public class TaxNotFoundException : AdempiereException
{
    private const string AD_Message = "TaxNotFound";

    /// <summary>Creates the exception with the full context of the lookup.</summary>
    public TaxNotFoundException(int cTaxCategoryId, bool isSoTrx,
        DateTime? shipDate, int shipFromCLocationId, int shipToCLocationId,
        DateTime? billDate, int billFromCLocationId, int billToCLocationId)
        : base(BuildMessage(cTaxCategoryId, isSoTrx,
            shipDate, shipFromCLocationId, shipToCLocationId,
            billDate, billFromCLocationId, billToCLocationId))
    {
    }

    private static string BuildMessage(int cTaxCategoryId, bool isSoTrx,
        DateTime? shipDate, int shipFromCLocationId, int shipToCLocationId,
        DateTime? billDate, int billFromCLocationId, int billToCLocationId)
    {
        var df = DisplayType.GetDateFormat();
        var msg = new System.Text.StringBuilder("@").Append(AD_Message).Append('@');
        //
        msg.Append(" - @C_TaxCategory_ID@:").Append(GetTaxCategoryString(cTaxCategoryId));
        msg.Append(", @IsSOTrx@:@").Append(isSoTrx ? "Y" : "N").Append('@');
        //
        msg.Append(", @Shipment@ (").Append(shipDate is null ? "" : df.Format(shipDate.Value)).Append(", ")
            .Append(GetLocationString(shipFromCLocationId))
            .Append(" -> ")
            .Append(GetLocationString(shipToCLocationId))
            .Append(')');
        //
        msg.Append(", @Invoice@ (").Append(billDate is null ? "" : df.Format(billDate.Value)).Append(", ")
            .Append(GetLocationString(billFromCLocationId))
            .Append(" -> ")
            .Append(GetLocationString(billToCLocationId))
            .Append(')');
        return msg.ToString();
    }

    private static string GetTaxCategoryString(int cTaxCategoryId)
    {
        if (cTaxCategoryId <= 0)
        {
            return "?";
        }

        var cat = new MTaxCategory(Env.GetCtx(), cTaxCategoryId, null);
        if (cat.GetID() != cTaxCategoryId)
        {
            return "?";
        }

        return cat.Name ?? "";
    }

    private static string GetLocationString(int cLocationId)
    {
        if (cLocationId <= 0)
        {
            return "?";
        }

        var loc = MLocation.Get(Env.GetCtx(), cLocationId, null);
        if (loc is null || loc.GetID() != cLocationId)
        {
            return "?";
        }

        return loc.ToString();
    }
}
