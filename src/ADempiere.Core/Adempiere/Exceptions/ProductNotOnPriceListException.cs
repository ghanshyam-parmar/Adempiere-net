using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>
/// Exception raised when a product has no price in the requested price list.
/// Port of <c>org.adempiere.exceptions.ProductNotOnPriceListException</c> (78 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; the JDK
/// <c>DateFormat</c> from <c>DisplayType.getDateFormat</c> → the ported
/// <see cref="DisplayType.GetDateFormat(int)"/> instance; <c>get_Translation(column)</c> → the two-argument
/// <c>Get_Translation(string, string)</c> with <see cref="Env.GetAD_Language"/>; <c>MProduct.get</c>/<c>MPriceList.get</c>
/// keep their ported names (<see cref="MProduct.Get"/>, <see cref="MPriceList.Get"/>).</para>
/// <para><c>serialVersionUID</c> is omitted (no Java serialization). The AD_Message constant keeps its Java value.</para>
/// </remarks>
public class ProductNotOnPriceListException : AdempiereException
{
    /// <summary>AD_Message code (Java <c>AD_Message</c>).</summary>
    public const string AD_Message = "ProductNotOnPriceList";

    /// <summary>Creates the exception from a pricing record and the document line number.</summary>
    /// <param name="productPricing">pricing (Java <c>MProductPricing</c>).</param>
    /// <param name="documentLineNo">document line number (0 when unknown).</param>
    public ProductNotOnPriceListException(MProductPricing productPricing, int documentLineNo)
        : base(BuildMessage(productPricing, documentLineNo))
    {
    }

    /// <summary>Builds the translated message (Java <c>buildMessage</c>).</summary>
    /// <param name="productPricing">pricing.</param>
    /// <param name="documentLineNo">document line number.</param>
    /// <returns>message.</returns>
    private static string? BuildMessage(MProductPricing productPricing, int documentLineNo)
    {
        var builder = new System.Text.StringBuilder();
        if (documentLineNo > 0)
        {
            if (builder.Length > 0)
            {
                builder.Append(", ");
            }

            builder.Append("@Line@:").Append(documentLineNo);
        }

        if (productPricing.GetM_Product_ID() > 0)
        {
            var product = MProduct.Get(Env.GetCtx(), productPricing.GetM_Product_ID());
            if (builder.Length > 0)
            {
                builder.Append(", ");
            }

            builder.Append("@M_Product_ID@:")
                .Append(product is null
                    ? "?"
                    : product.Get_Translation(MProduct.COLUMNNAME_Name, Env.GetAD_Language(Env.GetCtx())));
        }

        if (productPricing.GetM_PriceList_ID() > 0)
        {
            var priceList = MPriceList.Get(Env.GetCtx(), productPricing.GetM_PriceList_ID(), null);
            if (builder.Length > 0)
            {
                builder.Append(", ");
            }

            builder.Append("@M_PriceList_ID@:")
                .Append(priceList is null
                    ? "?"
                    : priceList.Get_Translation(MPriceList.COLUMNNAME_Name, Env.GetAD_Language(Env.GetCtx())));
        }

        if (productPricing.GetPriceDate() is DateTime priceDate)
        {
            var format = DisplayType.GetDateFormat(DisplayType.Date);
            if (builder.Length > 0)
            {
                builder.Append(", ");
            }

            builder.Append("@Date@:").Append(format.Format(priceDate));
        }

        builder.Insert(0, "@" + AD_Message + "@ - ");
        return builder.ToString();
    }
}
