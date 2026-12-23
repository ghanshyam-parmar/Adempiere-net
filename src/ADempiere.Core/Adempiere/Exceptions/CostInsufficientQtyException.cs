using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>
/// Thrown when the on-hand quantity is insufficient for a costing layer.
/// Port of <c>org.adempiere.exceptions.CostInsufficientQtyException</c>.
/// </summary>
public class CostInsufficientQtyException : AdempiereException
{
    /// <summary>Creates the exception for a product/attribute-set instance and quantity.</summary>
    public CostInsufficientQtyException(int productId, int asiId, decimal? qty, decimal? remainingQty)
        : base(CreateMessage(productId, asiId, qty, remainingQty))
    {
    }

    private static string CreateMessage(int productId, int asiId, decimal? qty, decimal? remainingQty)
    {
        var product = MProduct.Get(Env.GetCtx(), productId);
        var productValue = product is not null ? product.Value : "?";
        var productName = product is not null ? product.Name : "?";
        //
        return "@M_Product_ID@ : " + productValue + " - " + productName
               + ", @Qty@ : " + qty
               + ", @RemainingQty@ : " + remainingQty
               + " (ASI:" + asiId + ")";
    }
}
