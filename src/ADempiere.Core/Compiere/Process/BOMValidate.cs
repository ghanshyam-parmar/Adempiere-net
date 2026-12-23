using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Validate BOM.
/// Port of <c>org.compiere.process.BOMValidate</c> (259 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>ArrayList&lt;MProduct&gt;</c> → <see cref="List{T}"/> of <see cref="MProduct"/>.</item>
/// <item><c>(BigDecimal)para[i].getParameter()).intValue()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>;
/// <c>"Y".equals(para[i].getParameter())</c> → <see cref="string.Equals(object?)"/> on the same parameter object.</item>
/// <item><c>Env.getAD_Client_ID(getCtx())</c> → <see cref="Env.GetAD_Client_ID(IDictionary{string,object?}?)"/>;
/// <c>DB.prepareStatement(sql, null)</c> + <c>pstmt.setInt(1, …)</c> → the JDBC-parameter substitution the port uses
/// everywhere: <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> binds the same single
/// parameter at prepare time; <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/> with the JDBC-NULL
/// coercing <see cref="JdbcRead"/> accessors (<c>rs.getInt(1)</c> → <see cref="JdbcRead.GetInt(System.Data.Common.DbDataReader, int)"/>
/// at the zero-based ordinal 0). The Java <c>finally</c> block's <c>DB.close(rs, pstmt)</c> becomes the
/// <c>using</c> declarations, which dispose the pair exactly once.</item>
/// <item><c>addLog(0, null, null, info)</c> → <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/>;
/// <c>log.info/config/fine/finer/warning</c> → <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Config(string)"/>/
/// <see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Finer(string)"/>/<see cref="CLogger.Warning(string)"/>;
/// <c>log.log(Level.SEVERE, sql, e)</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item><c>MProduct.isBOM()</c> (Java's generated boolean accessor over the <c>IsBOM</c> column) → <c>IsBOM == "Y"</c>
/// because ADempiere stores flags as <c>"Y"</c>/<c>"N"</c> strings; <c>MProduct.getName()</c> → the generated
/// <c>Name</c> property; <c>MBOM.getBOMType()/getBOMUse()/getName()</c> → the generated <c>BOMType</c>/<c>BOMUse</c>/
/// <c>Name</c> properties.</item>
/// <item><c>MBOM.getOfProduct(ctx, id, trxName, whereClause)</c> → <see cref="MBOM.GetOfProduct"/> with the same four
/// arguments (including the Java call's <c>null</c> where clause, and its use of the <c>p_M_Product_ID</c> field rather
/// than the passed product, which is reproduced unchanged); <c>MBOMProduct.getOfBOM(bom)</c> →
/// <see cref="MBOMProduct.GetOfBOM"/>; <c>MProductBOM.getBOMLines(product)</c> →
/// <see cref="MProductBOM.GetBOMLines(MProduct)"/>.</item>
/// <item>The two mutable working fields are declared nullable with Java's <c>null</c> initial value; every Java read of
/// them follows an assignment on the same path, so the null-forgiving operator is used where Java would dereference.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). Java's <c>String + null</c> renders
/// <c>"null"</c> while C# string concatenation renders the empty string, and the two log calls that take a nullable
/// product/BOM name use <c>?? ""</c> (the same substitution the sibling <c>BOMVerify</c> port documents); this can only
/// change diagnostic text.</para>
/// </remarks>
public class BOMValidate : SvrProcess
{
    /// <summary>The Product.</summary>
    private int p_M_Product_ID;

    /// <summary>Product Category.</summary>
    private int p_M_Product_Category_ID;

    /// <summary>Re-Validate.</summary>
    private bool p_IsReValidate;

    /// <summary>Product.</summary>
    private MProduct? m_product;

    /// <summary>List of Products.</summary>
    private List<MProduct>? m_products;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do.
            }
            else if ("M_Product_Category_ID".Equals(name, StringComparison.Ordinal))
            {
                p_M_Product_Category_ID = para[i].GetParameterAsInt();
            }
            else if ("IsReValidate".Equals(name, StringComparison.Ordinal))
            {
                p_IsReValidate = "Y".Equals(para[i].GetParameter());
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_M_Product_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        if (p_M_Product_ID != 0)
        {
            log.Info("M_Product_ID=" + p_M_Product_ID);
            return ValidateProduct(new MProduct(GetCtx(), p_M_Product_ID, Get_TrxName()));
        }

        log.Info("M_Product_Category_ID=" + p_M_Product_Category_ID
                 + ", IsReValidate=" + p_IsReValidate);
        //
        var counter = 0;
        var sql = "SELECT * FROM M_Product "
                  + "WHERE IsBOM='Y' AND ";
        if (p_M_Product_Category_ID == 0)
        {
            sql += "AD_Client_ID=? ";
        }
        else
        {
            sql += "M_Product_Category_ID=? ";
        }

        if (!p_IsReValidate)
        {
            sql += "AND IsVerified<>'Y' ";
        }

        sql += "ORDER BY Name";
        var AD_Client_ID = Env.GetAD_Client_ID(GetCtx());
        try
        {
            var parameter = p_M_Product_Category_ID == 0
                ? AD_Client_ID
                : p_M_Product_Category_ID;
            using var preparedStatement = DB.PrepareStatement(sql, new object?[] { parameter }, null);
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var info = ValidateProduct(new MProduct(GetCtx(), JdbcRead.GetInt(resultSet, 0), Get_TrxName()));
                AddLog(0, null, null, info);
                counter++;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //	Java's finally block called DB.close(rs, pstmt); the using declarations above dispose both exactly once.
        return "#" + counter;
    }	//	doIt

    /// <summary>
    /// Validate Product.
    /// </summary>
    /// <param name="product">product.</param>
    /// <returns>Info.</returns>
    private string ValidateProduct(MProduct product)
    {
        if (product.IsBOM != "Y")
        {
            return product.Name + " @NotValid@ @M_BOM_ID@";
        }

        m_product = product;

        //	Check Old Product BOM Structure
        log.Config(m_product.Name ?? "");
        m_products = [];
        if (!ValidateOldProduct(m_product))
        {
            m_product.SetIsVerified(false);
            m_product.SaveEx();
            return m_product.Name + " @NotValid@";
        }

        //	New Structure
        var boms = MBOM.GetOfProduct(GetCtx(), p_M_Product_ID, Get_TrxName(), null);
        for (var i = 0; i < boms.Length; i++)
        {
            m_products = [];
            if (!ValidateBOM(boms[i]))
            {
                m_product.SetIsVerified(false);
                m_product.SaveEx();
                return m_product.Name + " " + boms[i].Name + " @NotValid@";
            }
        }

        //	OK
        m_product.SetIsVerified(true);
        m_product.SaveEx();
        return m_product.Name + " @IsValid@";
    }	//	validateProduct

    /// <summary>
    /// Validate Old BOM Product structure.
    /// </summary>
    /// <param name="product">product.</param>
    /// <returns>true if valid.</returns>
    private bool ValidateOldProduct(MProduct product)
    {
        if (product.IsBOM != "Y")
        {
            return true;
        }

        //
        if (m_products!.Contains(product))
        {
            log.Warning(m_product!.Name + " recursively includes " + product.Name);
            return false;
        }

        m_products.Add(product);
        log.Fine(product.Name ?? "");
        //
        var productsBOMs = MProductBOM.GetBOMLines(product);
        for (var i = 0; i < productsBOMs.Length; i++)
        {
            var productsBOM = productsBOMs[i];
            var pp = new MProduct(GetCtx(), productsBOM.M_ProductBOM_ID, Get_TrxName());
            if (pp.IsBOM != "Y")
            {
                log.Finer(pp.Name ?? "");
            }
            else if (!ValidateOldProduct(pp))
            {
                return false;
            }
        }

        return true;
    }	//	validateOldProduct

    /// <summary>
    /// Validate BOM.
    /// </summary>
    /// <param name="bom">bom.</param>
    /// <returns>true if valid.</returns>
    private bool ValidateBOM(MBOM bom)
    {
        var BOMproducts = MBOMProduct.GetOfBOM(bom);
        for (var i = 0; i < BOMproducts.Length; i++)
        {
            var BOMproduct = BOMproducts[i];
            var pp = new MProduct(GetCtx(), BOMproduct.M_BOMProduct_ID, Get_TrxName());
            if (pp.IsBOM == "Y")
            {
                return ValidateProduct(pp, bom.BOMType, bom.BOMUse);
            }
        }

        return true;
    }	//	validateBOM

    /// <summary>
    /// Validate Product.
    /// </summary>
    /// <param name="product">product.</param>
    /// <param name="BOMType">type.</param>
    /// <param name="BOMUse">use.</param>
    /// <returns>true if valid.</returns>
    private bool ValidateProduct(MProduct product, string? BOMType, string? BOMUse)
    {
        if (product.IsBOM != "Y")
        {
            return true;
        }

        //
        var restriction = "BOMType='" + BOMType + "' AND BOMUse='" + BOMUse + "'";
        var boms = MBOM.GetOfProduct(GetCtx(), p_M_Product_ID, Get_TrxName(),
            restriction);
        if (boms.Length != 1)
        {
            log.Warning(restriction + " - Length=" + boms.Length);
            return false;
        }

        if (m_products!.Contains(product))
        {
            log.Warning(m_product!.Name + " recursively includes " + product.Name);
            return false;
        }

        m_products.Add(product);
        log.Fine(product.Name ?? "");
        //
        var bom = boms[0];
        var BOMproducts = MBOMProduct.GetOfBOM(bom);
        for (var i = 0; i < BOMproducts.Length; i++)
        {
            var BOMproduct = BOMproducts[i];
            var pp = new MProduct(GetCtx(), BOMproduct.M_BOMProduct_ID, Get_TrxName());
            if (pp.IsBOM == "Y")
            {
                return ValidateProduct(pp, bom.BOMType, bom.BOMUse);
            }
        }

        return true;
    }	//	validateProduct
}	//	BOMValidate
