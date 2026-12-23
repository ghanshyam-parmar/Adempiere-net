using Compiere.Model.Product;

namespace Compiere.Asset.Exceptions;

/// <summary>
/// Thrown when a product that is the asset type is stocked.
/// Port of <c>org.compiere.asset.exceptions.AssetProductStockedException</c> (20 Java lines).
/// </summary>
public class AssetProductStockedException : global::Adempiere.Exceptions.AdempiereException
{
    /// <summary>Creates the exception for the product.</summary>
    /// <param name="product">the stocked asset product.</param>
    public AssetProductStockedException(MProduct product)
        : base("Product " + product.Name + " is the asset type, but is stocked!")
    {
    }
}
