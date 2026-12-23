using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>
/// Thrown when no UOM conversion exists for a product.
/// Port of <c>org.compiere.model.NoUOMConversionException</c>.
/// </summary>
public class NoUOMConversionException : AdempiereException
{
    /// <summary>The AD_Message key.</summary>
    public const string AD_Message = "NoUOMConversion";

    /// <summary>Creates the exception for the product and unit pair.</summary>
    public NoUOMConversionException(int mProductId, int cUomId, int cUomToId)
        : base(BuildMessage(mProductId, cUomId, cUomToId))
    {
    }

    private static string BuildMessage(int mProductId, int cUomId, int cUomToId)
    {
        var sb = new System.Text.StringBuilder("@" + AD_Message + "@ - ");
        //
        sb.Append("@M_Product_ID@:");
        var product = MProduct.Get(Env.GetCtx(), mProductId);
        if (product is not null)
        {
            sb.Append(product.Value).Append('_').Append(product.Name);
        }

        //
        if (cUomId > 0 || product is null)
        {
            sb.Append("  @C_UOM_ID@:");
            var uom = MUOM.Get(Env.GetCtx(), cUomId);
            if (uom is not null)
            {
                sb.Append(uom.UOMSymbol);
            }
        }

        //
        sb.Append("  @C_UOM_To_ID@:");
        var uomTo = MUOM.Get(Env.GetCtx(), cUomToId);
        if (uomTo is not null)
        {
            sb.Append(uomTo.UOMSymbol);
        }

        //
        return sb.ToString();
    }
}
