using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Validate BOM.
/// Port of <c>org.compiere.process.BOMVerify</c> (181 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>BOMVerifyAbstract</c>. That abstract class is not on disk as a separate
/// type in the port: its parameter fields, getters, setters and <c>prepare()</c> are folded into this class (same
/// parameter names) and <see cref="Prepare"/> reads them with the ported <c>GetParameterAs*</c>
/// accessors before running the Java class's own <c>prepare()</c> body.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>ArrayList&lt;MProduct&gt;</c> → <see cref="List{T}"/> of <see cref="MProduct"/>; <c>List&lt;Integer&gt;</c> →
/// <see cref="List{T}"/> of <see cref="int"/>; <c>List&lt;Object&gt;</c> (query parameters) →
/// <see cref="List{T}"/> of <see cref="object"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>AtomicInteger</c>/<c>AtomicBoolean</c> exist only because Java mutates them from lambdas; the port keeps the
/// same control flow with a <c>foreach</c> loop and <see cref="bool"/>/<see cref="int"/> locals.</item>
/// <item><c>Query.setParameters/setClient_ID/setOnlyActiveRecords/setOrderBy/getIDsAsList</c> →
/// <see cref="Query.SetParameters(object?[])"/>/<see cref="Query.SetClient_ID"/>/<see cref="Query.SetOnlyActiveRecords(bool)"/>/
/// <see cref="Query.SetOrderBy(string?)"/>/<see cref="Query.GetIDsAsList"/>.</item>
/// <item><c>MProduct.isBOM()</c> (Java's generated boolean accessor over the <c>IsBOM</c> column) → <c>IsBOM == "Y"</c>
/// because ADempiere stores flags as <c>"Y"</c>/<c>"N"</c>; <c>MProduct.getName()</c>/<c>getValue()</c> → the generated
/// <c>Name</c>/<c>Value</c> properties; <c>log.info/config/finer</c> → <see cref="CLogger.Info(string)"/>/
/// <see cref="CLogger.Config(string)"/>/<see cref="CLogger.Finer(string)"/>.</item>
/// <item><c>product.save()</c> → the ported <see cref="PO.Save()"/>; the Java <c>@SuppressWarnings</c>-style unused result
/// is ignored, exactly as in Java.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the generated abstract setters are not
/// reproduced (the class only calls their getters).</para>
/// </remarks>
public class BOMVerify : SvrProcess
{
    /// <summary>Parameter Name for Product.</summary>
    private const string M_PRODUCT_ID = "M_Product_ID";

    /// <summary>Parameter Name for Product Category.</summary>
    private const string M_PRODUCT_CATEGORY_ID = "M_Product_Category_ID";

    /// <summary>Parameter Name for Re-Validate.</summary>
    private const string ISREVALIDATE = "IsReValidate";

    /// <summary>List of Products.</summary>
    private readonly List<MProduct> foundproducts = [];

    /// <summary>List of valid Products.</summary>
    private readonly List<MProduct> validproducts = [];

    /// <summary>List of invalid Products.</summary>
    private readonly List<MProduct> invalidproducts = [];

    /// <summary>List of Products that contain invalid Products.</summary>
    private readonly List<MProduct> containinvalidproducts = [];

    /// <summary>List of checked Products.</summary>
    private readonly List<MProduct> checkedproducts = [];

    /// <summary>Parameter Value for Product.</summary>
    private int productId;

    /// <summary>Parameter Value for Product Category.</summary>
    private int productCategoryId;

    /// <summary>Parameter Value for Re-Validate.</summary>
    private bool isReValidate;

    /// <summary>Getter Parameter Value for Product.</summary>
    /// <returns>Product id.</returns>
    private int GetProductId() => productId;

    /// <summary>Setter Parameter Value for Product.</summary>
    /// <param name="productId">Product id.</param>
    private void SetProductId(int productId) => this.productId = productId;

    /// <summary>Getter Parameter Value for Product Category.</summary>
    /// <returns>Product category id.</returns>
    private int GetProductCategoryId() => productCategoryId;

    /// <summary>Getter Parameter Value for Re-Validate.</summary>
    /// <returns>Whether the products are re-validated.</returns>
    private bool IsReValidate() => isReValidate;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        //	super.prepare(): the generated BOMVerifyAbstract reads the same parameters.
        productId = GetParameterAsInt(M_PRODUCT_ID);
        productCategoryId = GetParameterAsInt(M_PRODUCT_CATEGORY_ID);
        isReValidate = GetParameterAsBoolean(ISREVALIDATE);
        if (GetProductId() == 0)
        {
            SetProductId(GetRecord_ID());
        }
    }	//	prepare

    /// <summary>
    /// Get Product List from parameters.
    /// </summary>
    /// <returns>BOM Lines.</returns>
    private List<int> GetProductLists()
    {
        var whereClause = new StringBuilder("IsBOM = 'Y'");
        List<object?> parameters = [];
        if (GetProductCategoryId() == 0)
        {
            whereClause.Append(" AND AD_Client_ID = ?");
            parameters.Add(GetAD_Client_ID());
        }
        else
        {
            whereClause.Append(" AND M_Product_Category_ID = ?");
            parameters.Add(GetProductCategoryId());
        }

        //	Re-validate
        if (!IsReValidate())
        {
            whereClause.Append(" AND IsVerified <> 'Y'");
        }

        return new Query(GetCtx(), I_M_Product.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters(parameters.ToArray())
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetOrderBy(I_M_Product.COLUMNNAME_Name)
            .GetIDsAsList();
    }	//	getLines

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        if (GetProductId() != 0)
        {
            log.Info("M_Product_ID=" + GetProductId());
            CheckProduct(new MProduct(GetCtx(), GetProductId(), Get_TrxName()));
            return "Product Checked";
        }

        log.Info("M_Product_Category_ID=" + GetProductCategoryId()
                 + ", IsReValidate=" + IsReValidate());
        //
        var counter = 0;
        foreach (var productId in GetProductLists())
        {
            CheckProduct(new MProduct(GetCtx(), productId, Get_TrxName()));
            counter++;
        }

        return "#" + counter;
    }	//	doIt

    /// <summary>
    /// Check Product.
    /// </summary>
    /// <param name="product">product.</param>
    private void CheckProduct(MProduct product)
    {
        if (product.IsBOM == "Y" && !checkedproducts.Contains(product))
        {
            ValidateProduct(product);
        }
    }

    /// <summary>
    /// Get all the Product BOM line for a Component.
    /// </summary>
    /// <param name="product">Product.</param>
    /// <returns>list of MPPProductBOMLine.</returns>
    public static List<int> GetBOMLinesFromProduct(MProduct product)
    {
        var whereClause = I_PP_Product_BOMLine.COLUMNNAME_PP_Product_BOM_ID
                          + " IN ( SELECT PP_PRODUCT_BOM_ID FROM PP_PRODUCT_BOM WHERE M_PRODUCT_ID = "
                          + product.M_Product_ID + ")";
        return new Query(product.GetCtx(), I_PP_Product_BOMLine.Table_Name, whereClause, product.Get_TrxName())
            .SetClient_ID()
            .GetIDsAsList();
    }

    /// <summary>
    /// Validate Product.
    /// </summary>
    /// <param name="product">product.</param>
    /// <returns>Info.</returns>
    private bool ValidateProduct(MProduct product)
    {
        if (product.IsBOM != "Y")
        {
            return false;
        }

        //	Check Old Product BOM Structure
        log.Config(product.Name ?? "");

        foundproducts.Add(product);
        var containsinvalid = false;
        var invalid = false;
        foreach (var productBomLineId in GetBOMLinesFromProduct(product))
        {
            var productBomLine = new X_PP_Product_BOMLine(GetCtx(), productBomLineId, Get_TrxName());
            var pp = new MProduct(GetCtx(), productBomLine.M_Product_ID, Get_TrxName());
            if (pp.IsBOM != "Y")
            {
                log.Finer(pp.Name ?? "");
            }
            else
            {
                if (validproducts.Contains(pp))
                {
                    //Do nothing, no need to recheck
                }

                if (invalidproducts.Contains(pp))
                {
                    containsinvalid = true;
                }
                else if (foundproducts.Contains(pp))
                {
                    invalid = true;
                    AddLog(0, null, null, product.Value + " recursively contains " + pp.Value);
                }
                else if (!ValidateProduct(pp))
                {
                    containsinvalid = true;
                }
            }
        }

        //
        checkedproducts.Add(product);
        foundproducts.Remove(product);
        if (invalid)
        {
            invalidproducts.Add(product);
            product.SetIsVerified(false);
            product.Save();
            return false;
        }
        else if (containsinvalid)
        {
            containinvalidproducts.Add(product);
            product.SetIsVerified(false);
            product.Save();
            return false;
        }
        else
        {
            validproducts.Add(product);
            product.SetIsVerified(true);
            product.Save();
            return true;
        }
    }	//	validateProduct
}	//	BOMValidate
