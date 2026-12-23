using System.Data.Common;
using System.Globalization;
using Adempiere.Core.Domains.Models;
using Adempiere.Engine;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Model.Product;
using Compiere.Util;
using System.Reflection;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model.Cost;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Cost;

/// <summary>
/// Product cost model: one <c>M_Cost</c> record per cost dimension (product, organization, warehouse, attribute set
/// instance, cost type, cost element, accounting schema).
/// Port of <c>org.compiere.model.MCost</c> (2,048 lines), split into <c>MCost.cs</c> and <c>MCost.PartB.cs</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. The Java members, constants and comments are kept in the original order; the only changes are the
/// language mappings below.
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><description><c>BigDecimal</c> → <see cref="decimal"/> (nullable where Java can return <c>null</c>);
/// <c>Timestamp</c> → <see cref="DateTime"/>; <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to <see cref="object"/>.</description></item>
/// <item><description><c>org.adempiere.engine.CostDimension</c> is not ported. <see cref="GetByElement"/> builds the
/// equivalent <see cref="Query"/> directly: the same <c>AD_Client_ID</c>, <c>C_AcctSchema_ID</c>, <c>AD_Org_ID</c>,
/// <c>M_Warehouse_ID</c> (<c>IS NULL OR</c> form), <c>M_Product_ID</c>, <c>M_AttributeSetInstance_ID</c>,
/// <c>M_CostElement_ID</c> and <c>M_CostType_ID</c> conditions, preceded by
/// <c>CostDimension.updateForProduct</c>'s costing-level normalization of the organization and attribute-set-instance
/// ids.</description></item>
/// <item><description><c>Compiere.Model.Cost.MConversionRate</c>, <c>MCostQueue</c> and <c>MProductPO</c> are staged in
/// the same namespace and are called with their ported signatures: <c>MConversionRate.Convert(ctx, amt, curFrom, curTo,
/// adClientId, adOrgId)</c>, <c>MConversionRate.Convert(ctx, amt, curFrom, curTo, convDate, conversionTypeId,
/// adClientId, adOrgId)</c>, <c>MCostQueue.GetCostLayers(MCost, decimal?, DateTime?, string?)</c> and
/// <c>MCostQueue.GetCosts(MProduct, int, MAcctSchema, int, int, MCostElement, decimal?, string?)</c>.</description></item>
/// <item><description><c>MProductPO</c> is staged in the same <c>Compiere.Model.Cost</c> namespace; the Java
/// <c>MProductPO.getOfProduct(ctx, M_Product_ID, trxName)</c> call is kept, with the <see langword="null"/> transaction
/// Java passes.</description></item>
/// <item><description><c>getM_CostElement()</c> (Java <c>MTable.getPO</c>) has no generated navigation property; the
/// record is loaded with <c>new MCostElement(ctx, M_CostElement_ID, trxName)</c>, which is the same uncached load (the
/// Java comment requires the cost element not to be cached inside a transaction). <c>MCostElement.isCalculated()</c> is
/// the generated <c>IsCalculated</c> flag compared to <c>"Y"</c>.</description></item>
/// <item><description>The generated <see cref="X_M_Cost"/> exposes setters only for some columns, so the key columns and
/// the cumulative columns (<c>CumulatedAmt</c>/<c>CumulatedQty</c> are read-only there) of this instance are written with
/// <c>Set_ValueNoCheck</c> — on this instance only, never on another PO (the Java generated class does the same through
/// its setters).</description></item>
/// <item><description>Java overrides <c>setCurrentCostPrice(BigDecimal)</c>; a generated C# property cannot be overridden,
/// so the same null-to-zero behavior is provided by the <see cref="SetCurrentCostPrice"/> method.</description></item>
/// <item><description><c>Env.ZERO</c>/<c>Env.ONEHUNDRED</c> are written as <c>0m</c>/<c>100m</c> (the port's
/// <see cref="Env"/> declares neither); <c>Env.getCtx()</c> → <see cref="Env.GetCtx"/>.</description></item>
/// <item><description><c>PreparedStatement</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c> with positional
/// parameters bound from an <see cref="object"/> array; <c>ResultSet</c> → <c>DbDataReader</c>. The private
/// <c>GetBigDecimal</c>/<c>GetInt</c>/<c>GetString</c>/<c>GetTimestamp</c> accessors keep the 1-based Java ordinals and
/// give the JDBC accessor semantics: <c>getBigDecimal</c> converts any numeric column type (ADO.NET <c>GetDecimal</c>
/// would throw for an integer column), and NULL becomes <see langword="null"/> or 0 exactly as JDBC does.</description></item>
/// <item><description>Java's instance logger <c>log</c> is the static <see cref="CLogger"/> <see cref="s_log"/> here;
/// <c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>.</description></item>
/// <item><description><c>PO.deleteEx(true)</c> → <c>DeleteEx(true, null)</c>: the port has no single-argument
/// overload.</description></item>
/// <item><description>Not ported because Java already comments them out: the deprecated
/// <c>getCurrentCost(MProduct, …)</c> (Java lines 464-498) and <c>create(MClient)</c> (Java lines 1017-1080). Not ported
/// because it has no C# counterpart: <c>main(String[])</c> (Java lines 2024-2046), which only starts the Java engine and
/// runs a Java-only smoke test.</description></item>
/// <item><description>The private deprecated <c>getCurrentCost(…)</c> at Java lines 515-650 is ported although it is
/// unused in the Java file as well.</description></item>
/// <item><description>Java's <c>s_log.finer/finest/fine</c> logging calls are kept verbatim (they carry no logic).</description></item>
/// </list>
/// </remarks>
public partial class MCost : X_M_Cost
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCost));

    /// <summary>Returns the decimal at <paramref name="ordinal"/>, or <see langword="null"/> (JDBC <c>getBigDecimal</c>).</summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">1-based column ordinal.</param>
    /// <returns>The value converted to <see cref="decimal"/>, or <see langword="null"/> for SQL NULL.</returns>
    /// <remarks>
    /// JDBC <c>getBigDecimal</c> converts any numeric column type; ADO.NET <c>GetDecimal</c> throws for an integer
    /// column, so the value is fetched with <c>GetValue</c> and converted the way JDBC would convert it.
    /// </remarks>
    private static decimal? GetBigDecimal(DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal - 1)
            ? null
            : Convert.ToDecimal(reader.GetValue(ordinal - 1), CultureInfo.InvariantCulture);

    /// <summary>Returns the scale (number of decimal places) of a value, like <c>BigDecimal.scale()</c>.</summary>
    /// <param name="value">Value whose scale is returned.</param>
    /// <returns>The scale, 0 through 28.</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>
    /// Returns the integer at the 1-based <paramref name="ordinal"/>, or 0 for NULL (JDBC <c>getInt</c>).
    /// </summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">1-based column ordinal, as in the Java source.</param>
    /// <returns>The integer, or 0 for SQL NULL.</returns>
    private static int GetInt(DbDataReader reader, int ordinal) => JdbcRead.GetInt(reader, ordinal - 1);

    /// <summary>Returns the string at the 1-based <paramref name="ordinal"/>, or <see langword="null"/>.</summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">1-based column ordinal, as in the Java source.</param>
    /// <returns>The string, or <see langword="null"/> for SQL NULL.</returns>
    private static string? GetString(DbDataReader reader, int ordinal)
        => JdbcRead.GetString(reader, ordinal - 1);

    /// <summary>Returns the timestamp at the 1-based <paramref name="ordinal"/>, or <see langword="null"/>.</summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">1-based column ordinal, as in the Java source.</param>
    /// <returns>The timestamp, or <see langword="null"/> for SQL NULL.</returns>
    private static DateTime? GetTimestamp(DbDataReader reader, int ordinal)
        => JdbcRead.GetTimestamp(reader, ordinal - 1);

    /// <summary>
    /// Returns the cost records of a cost dimension (Java's <c>CostDimension.toQuery(MCost.class, trxName)</c>).
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="adOrgId">Organization (costing level).</param>
    /// <param name="mWarehouseId">Warehouse (costing level).</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance (costing level).</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <returns>The active cost records of the dimension.</returns>
    /// <remarks>
    /// <c>org.adempiere.engine.CostDimension</c> is not ported. This method applies
    /// <c>CostDimension.updateForProduct(product, as)</c> (normalize organization and attribute set instance to the
    /// product's costing level) and then builds the query <c>CostDimension.toQuery</c> would have built:
    /// <c>AD_Client_ID=?</c> (the accounting schema's client), <c>C_AcctSchema_ID=?</c>, <c>AD_Org_ID=?</c>,
    /// <c>(M_Warehouse_ID IS NULL OR M_Warehouse_ID=?)</c>, <c>M_Product_ID=?</c>,
    /// <c>M_AttributeSetInstance_ID=?</c>, <c>M_CostElement_ID=?</c> and <c>M_CostType_ID=?</c>, active records only.
    /// </remarks>
    public static List<MCost> GetByElement(MProduct product, MAcctSchema as_, int mCostTypeId, int adOrgId,
        int mWarehouseId, int mAttributeSetInstanceId, int mCostElementId)
    {
        // CostDimension.updateForProduct(product, as): normalize the dimension to the product's costing level.
        var costingLevel = product.GetCostingLevel(as_, adOrgId);
        if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
        {
            //	Ignore organization, warehouse, asi (warehouse is left as passed, as CostDimension does).
            adOrgId = 0;
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            adOrgId = 0;
        }

        const string whereClause = "AD_Client_ID=? AND C_AcctSchema_ID=? AND AD_Org_ID=?"
                                   + " AND (M_Warehouse_ID IS NULL OR M_Warehouse_ID=?)"
                                   + " AND M_Product_ID=? AND M_AttributeSetInstance_ID=?"
                                   + " AND M_CostElement_ID=? AND M_CostType_ID=?";
        return new Query(Env.GetCtx(), Table_Name, whereClause, product.Get_TrxName())
            .SetParameters(as_.GetAD_Client_ID(), as_.C_AcctSchema_ID, adOrgId, mWarehouseId, product.M_Product_ID,
                mAttributeSetInstanceId, mCostElementId, mCostTypeId)
            .SetOnlyActiveRecords(true)
            .List<MCost>();
    }

    /// <summary>Returns the cost record of a dimension, or <see langword="null"/> when it does not exist.</summary>
    /// <param name="product">Product.</param>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    /// <param name="adOrgId">Organization (costing level).</param>
    /// <param name="mWarehouseId">Warehouse (costing level).</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance (costing level).</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="mCostElementId">Cost element; zero is rejected.</param>
    /// <returns>The matching cost record, or <see langword="null"/>.</returns>
    public static MCost? GetDimension(MProduct product, int cAcctSchemaId, int adOrgId, int mWarehouseId,
        int mAttributeSetInstanceId, int mCostTypeId, int mCostElementId)
    {
        var acctSchema = new MAcctSchema(product.GetCtx(), cAcctSchemaId, product.Get_TrxName());

        var parameters = new List<object?>
        {
            cAcctSchemaId,
            product.M_Product_ID,
            mCostTypeId,
            mCostElementId,
        };
        var whereClause = new System.Text.StringBuilder();

        whereClause.Append(COLUMNNAME_C_AcctSchema_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_Product_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_CostType_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_M_CostElement_ID).Append("=? ");

        if (mCostElementId == 0)
        {
            throw new ArgumentException("No Costing Element Material Type");
        }

        if (mCostTypeId == 0)
        {
            throw new AdempiereException(
                "Error do not exist material cost element for method cost " + acctSchema.CostingMethod);
        }

        var costingLevel = product.GetCostingLevel(acctSchema, adOrgId);
        var costType = new MCostType(product.GetCtx(), mCostTypeId, product.Get_TrxName());
        var costingMethod = costType.CostingMethod;

        if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
        {
            //	Ignore organization, warehouse, asi
            adOrgId = 0;
            mWarehouseId = 0;
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            if (adOrgId <= 0)
            {
                throw new AdempiereException("@AD_Org_ID@ @NotFound@");
            }

            //	Ignore warehouse, asi
            mWarehouseId = 0;
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            if (mWarehouseId <= 0)
            {
                throw new AdempiereException("@M_Warehouse_ID@ @NotFound@");
            }

            //	Ignore organization, asi
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            //	Ignore organization, warehouse
            adOrgId = 0;
            mWarehouseId = 0;
        }

        // Costing Method
        if (costingMethod is null)
        {
            costingMethod = product.GetCostingMethod(acctSchema, adOrgId);
            if (costingMethod is null)
            {
                throw new ArgumentException("No Costing Method");
            }
        }

        if (adOrgId > 0)
        {
            whereClause.Append(" AND ").Append(COLUMNNAME_AD_Org_ID).Append("=? ");
            parameters.Add(adOrgId);
        }

        if (mWarehouseId > 0)
        {
            whereClause.Append(" AND ").Append(COLUMNNAME_M_Warehouse_ID).Append("=? ");
            parameters.Add(mWarehouseId);
        }

        if (mAttributeSetInstanceId > 0)
        {
            whereClause.Append(" AND ").Append(COLUMNNAME_M_AttributeSetInstance_ID).Append("=? ");
            parameters.Add(mAttributeSetInstanceId);
        }

        return new Query(product.GetCtx(), Table_Name, whereClause.ToString(), product.Get_TrxName())
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(parameters.ToArray())
            .First<MCost>();
    }

    /// <summary>Validates a cost dimension for a cost type and returns the cost record, creating it when missing.</summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="ct">Cost type; <see langword="null"/> is rejected.</param>
    /// <param name="ce">Cost element; <see langword="null"/> is rejected.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="adOrgId">Organization (costing level).</param>
    /// <param name="mWarehouseId">Warehouse (costing level).</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance (costing level).</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The cost record of the validated dimension.</returns>
    public static MCost ValidateCostForCostType(MAcctSchema as_, MCostType? ct, MCostElement? ce, int mProductId,
        int adOrgId, int mWarehouseId, int mAttributeSetInstanceId, string? trxName)
    {
        if (ce is null)
        {
            throw new ArgumentException("No Costing Element Material Type");
        }

        if (ct is null)
        {
            throw new AdempiereException(
                "Error do not exist material cost element for method cost " + as_.CostingMethod);
        }

        var product = new MProduct(ct.GetCtx(), mProductId, trxName);

        var costingLevel = product.GetCostingLevel(as_, adOrgId);
        var costingMethod = ct.CostingMethod;

        if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
        {
            //	Ignore organization, warehouse, asi
            adOrgId = 0;
            mWarehouseId = 0;
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            if (adOrgId <= 0)
            {
                throw new AdempiereException("@AD_Org_ID@ @NotFound@");
            }

            //	Ignore warehouse, asi
            mWarehouseId = 0;
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            //	Ignore organization asi
            if (mWarehouseId <= 0)
            {
                throw new AdempiereException("@M_Warehouse_ID@ @NotFound@");
            }

            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            //	Ignore organization, warehouse
            adOrgId = 0;
            mWarehouseId = 0;
        }

        // Costing Method
        if (costingMethod is null)
        {
            costingMethod = product.GetCostingMethod(as_, adOrgId);
            if (costingMethod is null)
            {
                throw new ArgumentException("No Costing Method");
            }
        }

        // Get or Create MCost
        return GetOrCreate(product, mAttributeSetInstanceId, as_, adOrgId, mWarehouseId, ct.M_CostType_ID,
            ce.M_CostElement_ID);
    }

    /// <summary>Returns the cost records (cost dimensions) of a document line's product.</summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="model">Document line model.</param>
    /// <returns>The cost dimension list for this product.</returns>
    public static List<MCost> GetForProduct(MAcctSchema as_, IDocumentLine model)
    {
        var adOrgId = 0;
        var mWarehouseId = 0;
        var mAttributeSetInstanceId = 0;
        var costingLevel = MProduct.Get(as_.GetCtx(), model.M_Product_ID)!.GetCostingLevel(as_, model.AD_Org_ID);
        if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
        {
            adOrgId = 0;
            mAttributeSetInstanceId = 0;
            mWarehouseId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            adOrgId = model.AD_Org_ID;
            mWarehouseId = 0;
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Warehouse.Equals(costingLevel))
        {
            adOrgId = model.M_Locator_ID;
            mWarehouseId = MLocator.Get(model.GetCtx(), model.M_Locator_ID)!.M_Warehouse_ID;
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            adOrgId = model.AD_Org_ID;
            mWarehouseId = 0;
            mAttributeSetInstanceId = model.M_AttributeSetInstance_ID;
        }

        const string whereClause =
            "M_Product_ID=?  AND AD_Org_ID=? AND (M_Warehouse_ID=? or m_Warehouse_ID IS NULL) AND M_AttributeSetInstance_ID=?";

        return new Query(as_.GetCtx(), Table_Name, whereClause, model.Get_TrxName())
            .SetParameters(model.M_Product_ID, adOrgId, mWarehouseId, mAttributeSetInstanceId)
            .SetClient_ID()
            .SetOrderBy("AD_Client_ID, AD_Org_ID, M_Warehouse_ID , M_AttributeSetInstance_ID")
            .List<MCost>();
    }

    /// <summary>Returns the current cost components of a product dimension (Java's private overload).</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAsiId">Attribute set instance (costing level).</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="orgId">Organization (costing level).</param>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="costingMethod">Costing method.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="cOrderLineId">Optional order line.</param>
    /// <param name="zeroCostsOk">Zero/no costs are OK.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <param name="cost">Cost record the layers belong to.</param>
    /// <returns>The cost components, <see langword="null"/> when no material cost can be determined, or an empty list
    /// when <paramref name="zeroCostsOk"/> and there are no costs.</returns>
    private static List<CostComponent>? GetCurrentCostLayers(MProduct product, int mAsiId, MAcctSchema as_, int orgId,
        int mWarehouseId, int mCostTypeId, string? costingMethod, decimal? qty, int cOrderLineId, bool zeroCostsOk,
        string? trxName, MCost cost)
    {
        var list = new List<CostComponent>();
        decimal? currentCostPrice = null;
        decimal? currentCostPriceLL = null;
        string? costElementType = null;
        //int M_CostElement_ID = 0;
        decimal? percent = null;
        //
        decimal? materialCostEach = 0m;
        decimal? otherCostEach = 0m;
        decimal? percentage = 0m;
        var count = 0;
        //
        const string sql = "SELECT SUM(c.CurrentCostPrice), ce.CostElementType, c.CostingMethod,"
                           + " c.Percent, c.M_CostElement_ID , SUM(c.CurrentCostPriceLL)" //	4..5
                           + "FROM M_Cost c"
                           + " LEFT OUTER JOIN M_CostElement ce ON (c.M_CostElement_ID=ce.M_CostElement_ID) "
                           + "WHERE c.AD_Client_ID=? AND c.AD_Org_ID=?" //	#1/2
                           + " AND c.M_Product_ID=?" //	#3
                           + " AND (c.M_AttributeSetInstance_ID=? OR c.M_AttributeSetInstance_ID=0)" //	#4
                           + " AND c.M_CostType_ID=? AND c.C_AcctSchema_ID=?" //	#5/6
                           //    			+ " AND (ce.CostingMethod IS NULL OR ce.CostingMethod=?) "	//	#7
                           + " AND c.CostingMethod=? " //	#7
                           + "GROUP BY ce.CostElementType, c.CostingMethod, c.Percent, c.M_CostElement_ID";
        var parameters = new object?[]
        {
            product.GetAD_Client_ID(),
            orgId,
            product.M_Product_ID,
            mAsiId,
            mCostTypeId,
            as_.C_AcctSchema_ID,
            costingMethod,
        };
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                currentCostPrice = GetBigDecimal(rs, 1);
                currentCostPriceLL = GetBigDecimal(rs, 6);
                costElementType = GetString(rs, 2);
                var cm = GetString(rs, 3);
                percent = GetBigDecimal(rs, 4);
                //	M_CostElement_ID = reader.GetInt(5);
                s_log.Finest("CurrentCostPrice=" + currentCostPrice
                                                   + ", CostElementType=" + costElementType
                                                   + ", CostingMethod=" + cm
                                                   + ", Percent=" + percent);
                //
                if (currentCostPrice is not null && currentCostPrice.Value != 0m)
                {
                    if (cm is not null)
                    {
                        materialCostEach = (materialCostEach ?? 0m) + (currentCostPrice ?? 0m) + (currentCostPriceLL ?? 0m);
                    }
                    else
                    {
                        otherCostEach = (otherCostEach ?? 0m) + (currentCostPrice ?? 0m) + (currentCostPriceLL ?? 0m);
                    }
                }

                if (percent is not null && percent.Value != 0m)
                {
                    percentage = percentage.Value + percent.Value;
                }

                count++;
            }
        }
        catch (Exception e) when (e is not DBException)
        {
            throw new DBException(e, sql, parameters);
        }

        if (count > 1) //	Print summary
        {
            s_log.Finest("MaterialCost=" + materialCostEach
                                           + ", OtherCosts=" + otherCostEach
                                           + ", Percentage=" + percentage);
        }

        //	Seed Initial Costs
        if (materialCostEach.Value == 0m) //	no costs
        {
            if (zeroCostsOk)
            {
                return new List<CostComponent>();
            }

            materialCostEach = GetSeedCosts(product, mAsiId, as_, orgId, mWarehouseId, costingMethod, cOrderLineId);
        }

        if (materialCostEach is null)
        {
            return null;
        }

        list.Add(new CostComponent((qty ?? 0m), (materialCostEach ?? 0m)));
        list.Add(new CostComponent((qty ?? 0m), (otherCostEach ?? 0m)));

        //	Standard costs - just Material Costs
        if (MCostElement.COSTINGMETHOD_StandardCosting.Equals(costingMethod))
        {
            return list;
        }

        if (MCostElement.COSTINGMETHOD_Fifo.Equals(costingMethod)
            || MCostElement.COSTINGMETHOD_Lifo.Equals(costingMethod))
        {
            list = MCostQueue.GetCostLayers(cost, qty, null, trxName)!;
        }

        //
        foreach (var cc in list)
        {
            cc.SetScale(as_.GetCostingPrecision());
            cc.SetPercent(percentage.Value);
        }

        return list;
    }

    /// <summary>Returns the current cost components of a cost record.</summary>
    /// <param name="cost">Cost record.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="cOrderLineId">Optional order line.</param>
    /// <param name="zeroCostsOk">Zero/no costs are OK.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The cost components, <see langword="null"/> when no cost can be determined.</returns>
    public static List<CostComponent>? GetCurrentCostLayers(MCost cost, decimal? qty, int cOrderLineId,
        bool zeroCostsOk, string? trxName)
    {
        var product = MProduct.Get(cost.GetCtx(), cost.M_Product_ID)!;
        var as_ = MAcctSchema.Get(cost.GetCtx(), cost.C_AcctSchema_ID);
        var adOrgId = cost.AD_Org_ID;
        var mWarehouseId = cost.M_Warehouse_ID;
        var mAttributeSetInstanceId = cost.M_AttributeSetInstance_ID;
        var costingMethod = cost.CostingMethod;

        var costingLevel = product.GetCostingLevel(as_, product.AD_Org_ID);
        if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
        {
            adOrgId = 0;
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(costingLevel))
        {
            mAttributeSetInstanceId = 0;
        }
        else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
        {
            adOrgId = 0;
        }

        //	Costing Method
        if (costingMethod is null)
        {
            costingMethod = product.GetCostingMethod(as_, adOrgId);
            if (costingMethod is null)
            {
                throw new ArgumentException("No Costing Method");
            }
        }

        //	Create/Update Costs
        //	MCostDetail.processProduct (product, trxName);

        return GetCurrentCostLayers(product, mAttributeSetInstanceId, as_, adOrgId, mWarehouseId,
            as_.M_CostType_ID, costingMethod, qty, cOrderLineId, zeroCostsOk, trxName, cost);
    }

    /// <summary>Retrieves/calculates the current cost price of a product dimension (deprecated in Java).</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAsiId">Costing level attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="orgId">Costing level organization.</param>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="costingMethod">Costing method.</param>
    /// <param name="qty">Quantity.</param>
    /// <param name="cOrderLineId">Optional order line.</param>
    /// <param name="zeroCostsOk">Zero/no costs are OK.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The cost price, zero when <paramref name="zeroCostsOk"/> and there are no costs, or <see langword="null"/>.</returns>
    /// <remarks>
    /// Kept although it is unused in the Java file as well (the public overload that called it is commented out there).
    /// </remarks>
    private static decimal? GetCurrentCost(MProduct product, int mAsiId, MAcctSchema as_, int orgId, int mWarehouseId,
        int mCostTypeId, string? costingMethod, decimal? qty, int cOrderLineId, bool zeroCostsOk, string? trxName)
    {
        string? costElementType = null;
        decimal? percent = null;
        //
        decimal? materialCostEach = 0m;
        decimal? otherCostEach = 0m;
        decimal? percentage = 0m;
        var count = 0;
        //
        const string sql = "SELECT"
                           + " COALESCE(SUM(c.CurrentCostPrice),0)," // 1
                           + " ce.CostElementType, ce.CostingMethod," // 2,3
                           + " c.Percent, c.M_CostElement_ID ," // 4,5
                           + " COALESCE(SUM(c.CurrentCostPriceLL),0) " // 6
                           + " FROM M_Cost c"
                           + " LEFT OUTER JOIN M_CostElement ce ON (c.M_CostElement_ID=ce.M_CostElement_ID) "
                           + "WHERE c.AD_Client_ID=? AND c.AD_Org_ID=?" //	#1/2
                           + " AND c.M_Product_ID=?" //	#3
                           + " AND (c.M_AttributeSetInstance_ID=? OR c.M_AttributeSetInstance_ID=0)" //	#4
                           + " AND c.M_CostType_ID=? AND c.C_AcctSchema_ID=?" //	#5/6
                           + " AND (ce.CostingMethod IS NULL OR ce.CostingMethod=?) " //	#7
                           + "GROUP BY ce.CostElementType, ce.CostingMethod, c.Percent, c.M_CostElement_ID";
        var parameters = new object?[]
        {
            product.GetAD_Client_ID(),
            orgId,
            product.M_Product_ID,
            mAsiId,
            mCostTypeId,
            as_.C_AcctSchema_ID,
            costingMethod,
        };
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var currentCostPrice = GetBigDecimal(rs, 1);
                var currentCostPriceLL = GetBigDecimal(rs, 6);
                costElementType = GetString(rs, 2);
                var cm = GetString(rs, 3);
                percent = GetBigDecimal(rs, 4);
                //M_CostElement_ID = reader.GetInt(5);
                s_log.Finest("CurrentCostPrice=" + currentCostPrice
                                                   + ", CurrentCostPriceLL=" + currentCostPriceLL
                                                   + ", CostElementType=" + costElementType
                                                   + ", CostingMethod=" + cm
                                                   + ", Percent=" + percent);
                //
                if ((currentCostPrice ?? 0m) != 0m || (currentCostPriceLL ?? 0m) != 0m)
                {
                    if (cm is not null)
                    {
                        materialCostEach = (materialCostEach ?? 0m) + (currentCostPrice ?? 0m) + (currentCostPriceLL ?? 0m);
                    }
                    else
                    {
                        otherCostEach = (otherCostEach ?? 0m) + (currentCostPrice ?? 0m) + (currentCostPriceLL ?? 0m);
                    }
                }

                if (percent is not null && percent.Value != 0m)
                {
                    percentage = percentage.Value + percent.Value;
                }

                count++;
            }
        }
        catch (Exception e) when (e is not DBException)
        {
            throw new DBException(e, sql, parameters);
        }

        if (count > 1) //	Print summary
        {
            s_log.Finest("MaterialCost=" + materialCostEach
                                           + ", OtherCosts=" + otherCostEach
                                           + ", Percentage=" + percentage);
        }

        //	Seed Initial Costs
        if (materialCostEach.Value == 0m) //	no costs
        {
            if (zeroCostsOk)
            {
                return 0m;
            }

            materialCostEach = GetSeedCosts(product, mAsiId, as_, orgId, mWarehouseId, costingMethod, cOrderLineId);
        }

        if (materialCostEach is null)
        {
            return null;
        }

        //	Material Costs
        var materialCost = (materialCostEach ?? 0m) * (qty ?? 0m);
        //	Standard costs - just Material Costs
        if (MCostElement.COSTINGMETHOD_StandardCosting.Equals(costingMethod))
        {
            s_log.Finer("MaterialCosts = " + materialCost);
            return materialCost;
        }

        if (MCostElement.COSTINGMETHOD_Fifo.Equals(costingMethod)
            || MCostElement.COSTINGMETHOD_Lifo.Equals(costingMethod))
        {
            var ce = MCostElement.GetMaterialCostElement(product);
            materialCost = MCostQueue.GetCosts(product, mAsiId, as_, orgId, mWarehouseId, ce, qty, trxName) ?? 0m;
        }

        //	Other Costs
        var otherCost = (otherCostEach ?? 0m) * (qty ?? 0m);

        //	Costs
        var costs = otherCost + materialCost;
        if (costs == 0m)
        {
            return null;
        }

        s_log.Finer("Sum Costs = " + costs);
        var precision = as_.GetCostingPrecision();
        if (percentage.Value == 0m) //	no percentages
        {
            if (DecimalScale(costs) > precision)
            {
                costs = Math.Round(costs, precision, MidpointRounding.AwayFromZero);
            }

            return costs;
        }

        //
        var percentCost = costs * percentage.Value;
        percentCost = Math.Round(percentCost / 100m, precision, MidpointRounding.AwayFromZero);
        costs += percentCost;
        if (DecimalScale(costs) > precision)
        {
            costs = Math.Round(costs, precision, MidpointRounding.AwayFromZero);
        }

        s_log.Finer("Sum Costs = " + costs + " (Add=" + percentCost + ")");
        return costs;
    }

    /// <summary>Returns the seed cost of a product for a costing method.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAsiId">Costing level attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="orgId">Costing level organization.</param>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="costingMethod">Costing method.</param>
    /// <param name="cOrderLineId">Optional order line.</param>
    /// <returns>The price, or <see langword="null"/> when no source price exists.</returns>
    public static decimal? GetSeedCosts(MProduct product, int mAsiId, MAcctSchema as_, int orgId, int mWarehouseId,
        string? costingMethod, int cOrderLineId)
    {
        decimal? retValue = null;
        //	Direct Data
        if (MCostElement.COSTINGMETHOD_AverageInvoice.Equals(costingMethod))
        {
            retValue = CalculateAverageInv(product, mAsiId, as_, orgId);
        }
        else if (MCostElement.COSTINGMETHOD_AveragePO.Equals(costingMethod))
        {
            retValue = CalculateAveragePO(product, mAsiId, as_, orgId);
        }
        else if (MCostElement.COSTINGMETHOD_Fifo.Equals(costingMethod))
        {
            retValue = CalculateFiFo(product, mAsiId, as_, orgId);
        }
        else if (MCostElement.COSTINGMETHOD_Lifo.Equals(costingMethod))
        {
            retValue = CalculateLiFo(product, mAsiId, as_, orgId);
        }
        else if (MCostElement.COSTINGMETHOD_LastInvoice.Equals(costingMethod))
        {
            retValue = GetLastInvoicePrice(product, mAsiId, orgId, as_.C_Currency_ID);
        }
        else if (MCostElement.COSTINGMETHOD_LastPOPrice.Equals(costingMethod))
        {
            if (cOrderLineId != 0)
            {
                retValue = GetPOPrice(product, cOrderLineId, as_.C_Currency_ID);
            }

            if (retValue is null || retValue.Value == 0m)
            {
                retValue = GetLastPOPrice(product, mAsiId, orgId, as_.C_Currency_ID);
            }
        }
        else if (MCostElement.COSTINGMETHOD_StandardCosting.Equals(costingMethod))
        {
            //	migrate old costs
            var pc = MProductCosting.Get(product.GetCtx(), product.M_Product_ID, as_.C_AcctSchema_ID, null);
            if (pc is not null)
            {
                retValue = pc.CurrentCostPrice;
            }
        }
        else if (MCostElement.COSTINGMETHOD_UserDefined.Equals(costingMethod))
        {
            //	do nothing
        }
        else
        {
            throw new ArgumentException("Unknown Costing Method = " + costingMethod);
        }

        if (retValue is not null && retValue.Value != 0m)
        {
            s_log.Fine(product.Name + ", CostingMethod=" + costingMethod + " - " + retValue);
            return retValue;
        }

        //	Look for exact Order Line
        if (cOrderLineId != 0)
        {
            retValue = GetPOPrice(product, cOrderLineId, as_.C_Currency_ID);
            if (retValue is not null && retValue.Value != 0m)
            {
                s_log.Fine(product.Name + ", PO - " + retValue);
                return retValue;
            }
        }

        //	Look for Standard Costs first
        if (!MCostElement.COSTINGMETHOD_StandardCosting.Equals(costingMethod))
        {
            /*
            MCostElement ce = MCostElement.getMaterialCostElement(as, MCostElement.COSTINGMETHOD_StandardCosting);
            MCost cost = get(product, M_ASI_ID, as, Org_ID, ce.getM_CostElement_ID());
            if (cost != null && cost.getCurrentCostPrice().signum() != 0)
            {
                s_log.fine(product.getName() + ", Standard - " + cost);
                return cost.getCurrentCostPrice();
            }*/

            var ce = MCostElement.GetByMaterialCostElementType(as_);
            var costtypes = MCostType.Get(product.GetCtx(), product.Get_TrxName());
            foreach (var mc in costtypes)
            {
                var cost = GetOrCreate(product, mAsiId, as_, orgId, mWarehouseId, mc.M_CostType_ID,
                    ce!.M_CostElement_ID);
                if (cost is not null && (cost.CurrentCostPrice ?? 0m) != 0m)
                {
                    s_log.Fine(product.Name + ", Standard - " + retValue);
                    return cost.CurrentCostPrice;
                }
            }
        }

        //	We do not have a price
        //	PO first
        if (MCostElement.COSTINGMETHOD_AveragePO.Equals(costingMethod)
            || MCostElement.COSTINGMETHOD_LastPOPrice.Equals(costingMethod)
            || MCostElement.COSTINGMETHOD_StandardCosting.Equals(costingMethod))
        {
            //	try Last PO
            retValue = GetLastPOPrice(product, mAsiId, orgId, as_.C_Currency_ID);
            if (orgId != 0 && (retValue is null || retValue.Value == 0m))
            {
                retValue = GetLastPOPrice(product, mAsiId, 0, as_.C_Currency_ID);
            }

            if (retValue is not null && retValue.Value != 0m)
            {
                s_log.Fine(product.Name + ", LastPO = " + retValue);
                return retValue;
            }
        }
        else //	Inv first
        {
            //	try last Inv
            retValue = GetLastInvoicePrice(product, mAsiId, orgId, as_.C_Currency_ID);
            if (orgId != 0 && (retValue is null || retValue.Value == 0m))
            {
                retValue = GetLastInvoicePrice(product, mAsiId, 0, as_.C_Currency_ID);
            }

            if (retValue is not null && retValue.Value != 0m)
            {
                s_log.Fine(product.Name + ", LastInv = " + retValue);
                return retValue;
            }
        }

        //	Still Nothing
        //	Inv second
        if (MCostElement.COSTINGMETHOD_AveragePO.Equals(costingMethod)
            || MCostElement.COSTINGMETHOD_LastPOPrice.Equals(costingMethod)
            || MCostElement.COSTINGMETHOD_StandardCosting.Equals(costingMethod))
        {
            //	try last Inv
            retValue = GetLastInvoicePrice(product, mAsiId, orgId, as_.C_Currency_ID);
            if (orgId != 0 && (retValue is null || retValue.Value == 0m))
            {
                retValue = GetLastInvoicePrice(product, mAsiId, 0, as_.C_Currency_ID);
            }

            if (retValue is not null && retValue.Value != 0m)
            {
                s_log.Fine(product.Name + ", LastInv = " + retValue);
                return retValue;
            }
        }
        else //	PO second
        {
            //	try Last PO
            retValue = GetLastPOPrice(product, mAsiId, orgId, as_.C_Currency_ID);
            if (orgId != 0 && (retValue is null || retValue.Value == 0m))
            {
                retValue = GetLastPOPrice(product, mAsiId, 0, as_.C_Currency_ID);
            }

            if (retValue is not null && retValue.Value != 0m)
            {
                s_log.Fine(product.Name + ", LastPO = " + retValue);
                return retValue;
            }
        }

        //	Still nothing try ProductPO
        var pos = MProductPO.GetOfProduct(product.GetCtx(), product.M_Product_ID, null);
        foreach (var productPO in pos)
        {
            var price = productPO.PricePO;
            if (price is null || price.Value == 0m)
            {
                price = productPO.PriceList;
            }

            if (price is not null && price.Value != 0m)
            {
                price = MConversionRate.Convert(product.GetCtx(), price,
                    productPO.C_Currency_ID, as_.C_Currency_ID,
                    as_.GetAD_Client_ID(), orgId);
                if (price is not null && price.Value != 0m)
                {
                    if (productPO.C_UOM_ID != product.C_UOM_ID)
                    {
                        price = MUOMConversion.ConvertProductTo(Env.GetCtx(), product.M_Product_ID,
                            productPO.C_UOM_ID, price);
                    }
                }

                if (price is not null && price.Value != 0m)
                {
                    retValue = price;
                    s_log.Fine(product.Name + ", Product_PO = " + retValue);
                    return retValue;
                }
            }
        }

        //	Still nothing try Purchase Price List
        //	....

        s_log.Fine(product.Name + " = " + retValue);
        return retValue;
    }

    /// <summary>Returns the last invoice price of a product in a currency.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAsiId">Attribute set instance.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="cCurrencyId">Accounting currency.</param>
    /// <returns>The last invoice price in the currency, or <see langword="null"/>.</returns>
    public static decimal? GetLastInvoicePrice(MProduct product, int mAsiId, int adOrgId, int cCurrencyId)
    {
        decimal? retValue = null;
        var sql = "SELECT currencyConvert(il.PriceActual, i.C_Currency_ID, ?, i.DateAcct, i.C_ConversionType_ID, il.AD_Client_ID, il.AD_Org_ID) "
                  // ,il.PriceActual, il.QtyInvoiced, i.DateInvoiced, il.Line
                  + "FROM C_InvoiceLine il "
                  + " INNER JOIN C_Invoice i ON (il.C_Invoice_ID=i.C_Invoice_ID) "
                  + "WHERE il.M_Product_ID=?"
                  + " AND i.IsSOTrx='N'";
        var parameters = new List<object?> { cCurrencyId, product.M_Product_ID };
        if (adOrgId != 0)
        {
            sql += " AND il.AD_Org_ID=?";
            parameters.Add(adOrgId);
        }
        else if (mAsiId != 0)
        {
            sql += " AND il.M_AttributeSetInstance_ID=?";
            parameters.Add(mAsiId);
        }

        sql += " ORDER BY i.DateInvoiced DESC, il.Line DESC";
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, product.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = GetBigDecimal(rs, 1);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (retValue is not null)
        {
            s_log.Finer(product.Name + " = " + retValue);
            return retValue;
        }

        return null;
    }

    /// <summary>Returns the last purchase order price of a product in a currency.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAsiId">Attribute set instance.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="cCurrencyId">Accounting currency.</param>
    /// <returns>The last PO price in the currency, or <see langword="null"/>.</returns>
    public static decimal? GetLastPOPrice(MProduct product, int mAsiId, int adOrgId, int cCurrencyId)
    {
        decimal? retValue = null;
        var sql = "SELECT currencyConvert(ol.PriceCost, o.C_Currency_ID, ?, o.DateAcct, o.C_ConversionType_ID, ol.AD_Client_ID, ol.AD_Org_ID),"
                  + " currencyConvert(ol.PriceActual, o.C_Currency_ID, ?, o.DateAcct, o.C_ConversionType_ID, ol.AD_Client_ID, ol.AD_Org_ID) "
                  //	,ol.PriceCost,ol.PriceActual, ol.QtyOrdered, o.DateOrdered, ol.Line
                  + "FROM C_OrderLine ol"
                  + " INNER JOIN C_Order o ON (ol.C_Order_ID=o.C_Order_ID) "
                  + "WHERE ol.M_Product_ID=?"
                  + " AND o.IsSOTrx='N'";
        var parameters = new List<object?> { cCurrencyId, cCurrencyId, product.M_Product_ID };
        if (adOrgId != 0)
        {
            sql += " AND ol.AD_Org_ID=?";
            parameters.Add(adOrgId);
        }
        else if (mAsiId != 0)
        {
            sql += " AND ol.M_AttributeSetInstance_ID=?";
            parameters.Add(mAsiId);
        }

        sql += " ORDER BY o.DateOrdered DESC, ol.Line DESC";
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, product.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = GetBigDecimal(rs, 1);
                if (retValue is null || retValue.Value == 0m)
                {
                    retValue = GetBigDecimal(rs, 2);
                }
            }
        }
        catch (Exception e) when (e is not DBException)
        {
            throw new DBException(e, sql, parameters);
        }

        if (retValue is not null)
        {
            s_log.Finer(product.Name + " = " + retValue);
            return retValue;
        }

        return null;
    }

    /// <summary>Returns the purchase order price of an order line in a currency.</summary>
    /// <param name="product">Product.</param>
    /// <param name="cOrderLineId">Order line.</param>
    /// <param name="cCurrencyId">Accounting currency.</param>
    /// <returns>The last PO price in the currency, or <see langword="null"/>.</returns>
    public static decimal? GetPOPrice(MProduct product, int cOrderLineId, int cCurrencyId)
    {
        decimal? retValue = null;
        var sql = "SELECT currencyConvert(ol.PriceCost, o.C_Currency_ID, ?, o.DateAcct, o.C_ConversionType_ID, ol.AD_Client_ID, ol.AD_Org_ID),"
                  + " currencyConvert(ol.PriceActual, o.C_Currency_ID, ?, o.DateAcct, o.C_ConversionType_ID, ol.AD_Client_ID, ol.AD_Org_ID) "
                  //	,ol.PriceCost,ol.PriceActual, ol.QtyOrdered, o.DateOrdered, ol.Line
                  + "FROM C_OrderLine ol"
                  + " INNER JOIN C_Order o ON (ol.C_Order_ID=o.C_Order_ID) "
                  + "WHERE ol.C_OrderLine_ID=?"
                  + " AND o.IsSOTrx='N'";
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [cCurrencyId, cCurrencyId, cOrderLineId], product.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = GetBigDecimal(rs, 1);
                if (retValue is null || retValue.Value == 0m)
                {
                    retValue = GetBigDecimal(rs, 2);
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (retValue is not null)
        {
            s_log.Finer(product.Name + " = " + retValue);
            return retValue;
        }

        return null;
    }
}

/// <summary>
/// Product cost model — part B: standard-cost creation/deletion, the average/FIFO/LIFO calculations, the quantity/cost
/// pair, the constructors and the persistence hooks.
/// Port of <c>org.compiere.model.MCost</c> (continuation of <c>MCost.cs</c>).
/// </summary>
public partial class MCost
{
    /// <summary>Creates the standard costing records for a product.</summary>
    /// <param name="product">Product.</param>
    internal static void Create(MProduct product)
    {
        s_log.Config(product.Name ?? "");

        //	Cost Elements
        var ces = MCostElement.GetDefaultElements(product);

        var mass = MAcctSchema.GetClientAcctSchema(product.GetCtx(),
            product.GetAD_Client_ID(), product.Get_TrxName());
        MOrg[]? orgs = null;

        const int mAsiId = 0; //	No Attribute
        foreach (var as_ in mass)
        {
            var cl = product.GetCostingLevel(as_);
            //	Create Std Costing
            if (MAcctSchema.COSTINGLEVEL_Client.Equals(cl))
            {
                foreach (var ct in MCostType.Get(product.GetCtx(), product.Get_TrxName()))
                {
                    foreach (var ce in ces)
                    {
                        var cost = GetOrCreate(product, mAsiId,
                            as_, 0, 0, ct.M_CostType_ID, ce.M_CostElement_ID);
                        if (cost.Is_New())
                        {
                            if (cost.Save())
                            {
                                s_log.Config("Std.Cost for " + product.Name
                                                              + " - " + as_.Name);
                            }
                            else
                            {
                                s_log.Warning("Not created: Std.Cost for " + product.Name
                                                                             + " - " + as_.Name);
                            }
                        }
                    }
                }
            }
            else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(cl))
            {
                orgs ??= MOrg.GetOfClient(product);
                foreach (var o in orgs)
                {
                    foreach (var ct in MCostType.Get(product.GetCtx(), product.Get_TrxName()))
                    {
                        foreach (var ce in ces)
                        {
                            var cost = GetOrCreate(product, mAsiId,
                                as_, o.AD_Org_ID, 0, ct.M_CostType_ID, ce.M_CostElement_ID);
                            if (cost.Is_New())
                            {
                                if (cost.Save())
                                {
                                    s_log.Config("Std.Cost for " + product.Name
                                                                  + " - " + o.Name
                                                                  + " - " + as_.Name);
                                }
                                else
                                {
                                    s_log.Warning("Not created: Std.Cost for " + product.Name
                                                                                 + " - " + o.Name
                                                                                 + " - " + as_.Name);
                                }
                            }
                        }
                    }
                } //	for all orgs
            }
            else
            {
                s_log.Warning("Not created: Std.Cost for " + product.Name
                                                             + " - Costing Level on Batch/Lot");
            }
        } //	accounting schema loop
    }

    /// <summary>Deletes the standard costing records of a product.</summary>
    /// <param name="product">Product.</param>
    internal static void Delete(MProduct product)
    {
        s_log.Config(product.Name ?? "");
        //	Cost Elements
        var ces = MCostElement.GetCostElement(product.GetCtx(), product.Get_TrxName());

        var mass = MAcctSchema.GetClientAcctSchema(product.GetCtx(),
            product.GetAD_Client_ID(), product.Get_TrxName());
        MOrg[]? orgs = null;

        const int mAsiId = 0; //	No Attribute
        foreach (var as_ in mass)
        {
            var cl = product.GetCostingLevel(as_);
            //	Create Std Costing
            if (MAcctSchema.COSTINGLEVEL_Client.Equals(cl))
            {
                foreach (var ct in MCostType.Get(product.GetCtx(), product.Get_TrxName()))
                {
                    foreach (var ce in ces)
                    {
                        var cost = GetOrCreate(product, mAsiId,
                            as_, 0, 0, ct.M_CostType_ID, ce.M_CostElement_ID);
                        if (cost is not null)
                        {
                            cost.DeleteEx(true, null);
                        }
                    }
                }
            }
            else if (MAcctSchema.COSTINGLEVEL_Organization.Equals(cl))
            {
                orgs ??= MOrg.GetOfClient(product);
                foreach (var o in orgs)
                {
                    foreach (var ct in MCostType.Get(product.GetCtx(), product.Get_TrxName()))
                    {
                        foreach (var ce in ces)
                        {
                            var cost = GetOrCreate(product, mAsiId,
                                as_, o.AD_Org_ID, 0, ct.M_CostType_ID, ce.M_CostElement_ID);
                            if (cost is not null)
                            {
                                cost.DeleteEx(true, null);
                            }
                        }
                    }
                } //	for all orgs
            }
            else
            {
                s_log.Warning("Not created: Std.Cost for " + product.Name
                                                             + " - Costing Level on Batch/Lot");
            }
        } //	accounting schema loop
    }

    /// <summary>Calculates the average invoice cost of a product from the transactions.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Optional attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Optional organization.</param>
    /// <returns>The average costs, or <see langword="null"/>.</returns>
    public static decimal? CalculateAverageInv(MProduct product, int mAttributeSetInstanceId, MAcctSchema as_,
        int adOrgId)
    {
        var sql = "SELECT t.MovementQty, mi.Qty, il.QtyInvoiced, il.PriceActual,"
                  + " i.C_Currency_ID, i.DateAcct, i.C_ConversionType_ID, i.AD_Client_ID, i.AD_Org_ID, t.M_Transaction_ID "
                  + "FROM M_Transaction t"
                  + " INNER JOIN M_MatchInv mi ON (t.M_InOutLine_ID=mi.M_InOutLine_ID)"
                  + " INNER JOIN C_InvoiceLine il ON (mi.C_InvoiceLine_ID=il.C_InvoiceLine_ID)"
                  + " INNER JOIN C_Invoice i ON (il.C_Invoice_ID=i.C_Invoice_ID) "
                  + "WHERE t.M_Product_ID=?";
        var parameters = new List<object?> { product.M_Product_ID };
        if (adOrgId != 0)
        {
            sql += " AND t.AD_Org_ID=?";
            parameters.Add(adOrgId);
        }
        else if (mAttributeSetInstanceId != 0)
        {
            sql += " AND t.M_AttributeSetInstance_ID=?";
            parameters.Add(mAttributeSetInstanceId);
        }

        sql += " ORDER BY t.M_Transaction_ID";

        decimal? newStockQty = 0m;
        //
        decimal? newAverageAmt = 0m;
        var oldTransactionId = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var oldStockQty = newStockQty;
                var movementQty = GetBigDecimal(rs, 1);
                var mTransactionId = GetInt(rs, 10);
                if (mTransactionId != oldTransactionId)
                {
                    newStockQty = oldStockQty + (movementQty ?? 0m);
                }

                mTransactionId = oldTransactionId;
                //
                var matchQty = GetBigDecimal(rs, 2);
                if (matchQty is null)
                {
                    s_log.Finer("Movement=" + movementQty + ", StockQty=" + newStockQty);
                    continue;
                }

                //	Assumption: everything is matched
                var price = GetBigDecimal(rs, 4);
                var cCurrencyId = GetInt(rs, 5);
                var dateAcct = GetTimestamp(rs, 6);
                var cConversionTypeId = GetInt(rs, 7);
                var clientId = GetInt(rs, 8);
                var orgId = GetInt(rs, 9);
                var cost = MConversionRate.Convert(product.GetCtx(), price,
                    cCurrencyId, as_.C_Currency_ID,
                    dateAcct, cConversionTypeId, clientId, orgId);
                //
                var oldAverageAmt = newAverageAmt;
                var averageCurrent = oldStockQty.Value * oldAverageAmt.Value;
                var averageIncrease = (matchQty ?? 0m) * (cost ?? 0m);
                var newAmt = averageCurrent + averageIncrease;
                newAmt = Math.Round(newAmt, as_.GetCostingPrecision(), MidpointRounding.AwayFromZero);
                newAverageAmt = Math.Round(newAmt / newStockQty.Value, as_.GetCostingPrecision(),
                    MidpointRounding.AwayFromZero);
                s_log.Finer("Movement=" + movementQty + ", StockQty=" + newStockQty
                                                          + ", Match=" + matchQty + ", Cost=" + cost
                                                          + ", NewAvg=" + newAverageAmt);
            }
        }
        catch (Exception e) when (e is not DBException)
        {
            throw new DBException(e, sql, parameters);
        }

        //
        if (newAverageAmt is not null && newAverageAmt.Value != 0m)
        {
            s_log.Finer(product.Name + " = " + newAverageAmt);
            return newAverageAmt;
        }

        return null;
    }

    /// <summary>Calculates the average purchase order cost of a product from the transactions.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <returns>The costs, or <see langword="null"/>.</returns>
    public static decimal? CalculateAveragePO(MProduct product, int mAttributeSetInstanceId, MAcctSchema as_,
        int adOrgId)
    {
        var sql = "SELECT t.MovementQty, mp.Qty, ol.QtyOrdered, ol.PriceCost, ol.PriceActual," //	1..5
                  + " o.C_Currency_ID, o.DateAcct, o.C_ConversionType_ID," //	6..8
                  + " o.AD_Client_ID, o.AD_Org_ID, t.M_Transaction_ID " //	9..11
                  + "FROM M_Transaction t"
                  + " INNER JOIN M_MatchPO mp ON (t.M_InOutLine_ID=mp.M_InOutLine_ID)"
                  + " INNER JOIN C_OrderLine ol ON (mp.C_OrderLine_ID=ol.C_OrderLine_ID)"
                  + " INNER JOIN C_Order o ON (ol.C_Order_ID=o.C_Order_ID) "
                  + "WHERE t.M_Product_ID=?";
        var parameters = new List<object?> { product.M_Product_ID };
        if (adOrgId != 0)
        {
            sql += " AND t.AD_Org_ID=?";
            parameters.Add(adOrgId);
        }
        else if (mAttributeSetInstanceId != 0)
        {
            sql += " AND t.M_AttributeSetInstance_ID=?";
            parameters.Add(mAttributeSetInstanceId);
        }

        sql += " ORDER BY t.M_Transaction_ID";

        decimal? newStockQty = 0m;
        //
        decimal? newAverageAmt = 0m;
        var oldTransactionId = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var oldStockQty = newStockQty;
                var movementQty = GetBigDecimal(rs, 1);
                var mTransactionId = GetInt(rs, 11);
                if (mTransactionId != oldTransactionId)
                {
                    newStockQty = oldStockQty + (movementQty ?? 0m);
                }

                mTransactionId = oldTransactionId;
                //
                var matchQty = GetBigDecimal(rs, 2);
                if (matchQty is null)
                {
                    s_log.Finer("Movement=" + movementQty + ", StockQty=" + newStockQty);
                    continue;
                }

                //	Assumption: everything is matched
                var price = GetBigDecimal(rs, 4);
                if (price is null || price.Value == 0m) //	PO Cost
                {
                    price = GetBigDecimal(rs, 5); //	Actual
                }

                var cCurrencyId = GetInt(rs, 6);
                var dateAcct = GetTimestamp(rs, 7);
                var cConversionTypeId = GetInt(rs, 8);
                var clientId = GetInt(rs, 9);
                var orgId = GetInt(rs, 10);
                var cost = MConversionRate.Convert(product.GetCtx(), price,
                    cCurrencyId, as_.C_Currency_ID,
                    dateAcct, cConversionTypeId, clientId, orgId);
                //
                var oldAverageAmt = newAverageAmt;
                var averageCurrent = oldStockQty.Value * oldAverageAmt.Value;
                var averageIncrease = (matchQty ?? 0m) * (cost ?? 0m);
                var newAmt = averageCurrent + averageIncrease;
                newAmt = Math.Round(newAmt, as_.GetCostingPrecision(), MidpointRounding.AwayFromZero);
                newAverageAmt = Math.Round(newAmt / newStockQty.Value, as_.GetCostingPrecision(),
                    MidpointRounding.AwayFromZero);
                s_log.Finer("Movement=" + movementQty + ", StockQty=" + newStockQty
                                                          + ", Match=" + matchQty + ", Cost=" + cost
                                                          + ", NewAvg=" + newAverageAmt);
            }
        }
        catch (Exception e) when (e is not DBException)
        {
            throw new DBException(e, sql, parameters);
        }

        //
        if (newAverageAmt is not null && newAverageAmt.Value != 0m)
        {
            s_log.Finer(product.Name + " = " + newAverageAmt);
            return newAverageAmt;
        }

        return null;
    }

    /// <summary>Calculates the FIFO cost of a product from the transactions.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <returns>The costs, or <see langword="null"/>.</returns>
    public static decimal? CalculateFiFo(MProduct product, int mAttributeSetInstanceId, MAcctSchema as_, int adOrgId)
    {
        var sql = "SELECT t.MovementQty, mi.Qty, il.QtyInvoiced, il.PriceActual,"
                  + " i.C_Currency_ID, i.DateAcct, i.C_ConversionType_ID, i.AD_Client_ID, i.AD_Org_ID, t.M_Transaction_ID "
                  + "FROM M_Transaction t"
                  + " INNER JOIN M_MatchInv mi ON (t.M_InOutLine_ID=mi.M_InOutLine_ID)"
                  + " INNER JOIN C_InvoiceLine il ON (mi.C_InvoiceLine_ID=il.C_InvoiceLine_ID)"
                  + " INNER JOIN C_Invoice i ON (il.C_Invoice_ID=i.C_Invoice_ID) "
                  + "WHERE t.M_Product_ID=?";
        var parameters = new List<object?> { product.M_Product_ID };
        if (adOrgId != 0)
        {
            sql += " AND t.AD_Org_ID=?";
            parameters.Add(adOrgId);
        }
        else if (mAttributeSetInstanceId != 0)
        {
            sql += " AND t.M_AttributeSetInstance_ID=?";
            parameters.Add(mAttributeSetInstanceId);
        }

        sql += " ORDER BY t.M_Transaction_ID";

        //
        var oldTransactionId = 0;
        var fifo = new List<QtyCost>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var movementQty = GetBigDecimal(rs, 1);
                var mTransactionId = GetInt(rs, 10);
                if (mTransactionId == oldTransactionId)
                {
                    continue; //	assuming same price for receipt
                }

                mTransactionId = oldTransactionId;
                //
                var matchQty = GetBigDecimal(rs, 2);
                if (matchQty is null) //	out (negative)
                {
                    if (fifo.Count > 0)
                    {
                        var firstCost = fifo[0];
                        firstCost.Qty = (firstCost.Qty ?? 0m) + (movementQty ?? 0m);
                        var remainder = firstCost.Qty.Value;
                        if (remainder == 0m)
                        {
                            fifo.RemoveAt(0);
                        }
                        else
                        {
                            while (remainder != 0m)
                            {
                                if (fifo.Count == 1) //	Last
                                {
                                    firstCost.Cost = 0m;
                                    remainder = 0m;
                                }
                                else
                                {
                                    fifo.RemoveAt(0);
                                    firstCost = fifo[0];
                                    firstCost.Qty = (firstCost.Qty ?? 0m) + (movementQty ?? 0m);
                                    remainder = firstCost.Qty.Value;
                                }
                            }
                        }
                    }
                    else
                    {
                        var negativeCost = new QtyCost(movementQty, 0m);
                        fifo.Add(negativeCost);
                    }

                    s_log.Finer("Movement=" + movementQty + ", Size=" + fifo.Count);
                    continue;
                }

                //	Assumption: everything is matched
                var price = GetBigDecimal(rs, 4);
                var cCurrencyId = GetInt(rs, 5);
                var dateAcct = GetTimestamp(rs, 6);
                var cConversionTypeId = GetInt(rs, 7);
                var clientId = GetInt(rs, 8);
                var orgId = GetInt(rs, 9);
                var cost = MConversionRate.Convert(product.GetCtx(), price,
                    cCurrencyId, as_.C_Currency_ID,
                    dateAcct, cConversionTypeId, clientId, orgId);

                //	Add Stock
                var used = false;
                if (fifo.Count == 1)
                {
                    var lastCost = fifo[0];
                    if ((lastCost.Qty ?? 0m) < 0m)
                    {
                        lastCost.Qty = (lastCost.Qty ?? 0m) + (movementQty ?? 0m);
                        if (lastCost.Qty.Value == 0m)
                        {
                            fifo.RemoveAt(0);
                        }
                        else
                        {
                            lastCost.Cost = cost;
                        }

                        used = true;
                    }
                }

                if (!used)
                {
                    var newCost = new QtyCost(movementQty, cost);
                    fifo.Add(newCost);
                }

                s_log.Finer("Movement=" + movementQty + ", Size=" + fifo.Count);
            }
        }
        catch (Exception e) when (e is not DBException)
        {
            throw new DBException(e, sql, parameters);
        }

        if (fifo.Count == 0)
        {
            return null;
        }

        var result = fifo[0];
        s_log.Finer(product.Name + " = " + result.Cost);
        return result.Cost;
    }

    /// <summary>Calculates the LIFO cost of a product from the transactions.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <returns>The costs, or <see langword="null"/>.</returns>
    public static decimal? CalculateLiFo(MProduct product, int mAttributeSetInstanceId, MAcctSchema as_, int adOrgId)
    {
        var sql = "SELECT t.MovementQty, mi.Qty, il.QtyInvoiced, il.PriceActual,"
                  + " i.C_Currency_ID, i.DateAcct, i.C_ConversionType_ID, i.AD_Client_ID, i.AD_Org_ID, t.M_Transaction_ID "
                  + "FROM M_Transaction t"
                  + " INNER JOIN M_MatchInv mi ON (t.M_InOutLine_ID=mi.M_InOutLine_ID)"
                  + " INNER JOIN C_InvoiceLine il ON (mi.C_InvoiceLine_ID=il.C_InvoiceLine_ID)"
                  + " INNER JOIN C_Invoice i ON (il.C_Invoice_ID=i.C_Invoice_ID) "
                  + "WHERE t.M_Product_ID=?";
        var parameters = new List<object?> { product.M_Product_ID };
        if (adOrgId != 0)
        {
            sql += " AND t.AD_Org_ID=?";
            parameters.Add(adOrgId);
        }
        else if (mAttributeSetInstanceId != 0)
        {
            sql += " AND t.M_AttributeSetInstance_ID=?";
            parameters.Add(mAttributeSetInstanceId);
        }

        //	Starting point?
        sql += " ORDER BY t.M_Transaction_ID DESC";

        //
        var oldTransactionId = 0;
        var lifo = new List<QtyCost>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var movementQty = GetBigDecimal(rs, 1);
                var mTransactionId = GetInt(rs, 10);
                if (mTransactionId == oldTransactionId)
                {
                    continue; //	assuming same price for receipt
                }

                mTransactionId = oldTransactionId;
                //
                var matchQty = GetBigDecimal(rs, 2);
                if (matchQty is null) //	out (negative)
                {
                    if (lifo.Count > 0)
                    {
                        var lastCost = lifo[lifo.Count - 1];
                        lastCost.Qty = (lastCost.Qty ?? 0m) + (movementQty ?? 0m);
                        var remainder = lastCost.Qty.Value;
                        if (remainder == 0m)
                        {
                            lifo.RemoveAt(lifo.Count - 1);
                        }
                        else
                        {
                            while (remainder != 0m)
                            {
                                if (lifo.Count == 1) //	Last
                                {
                                    lastCost.Cost = 0m;
                                    remainder = 0m;
                                }
                                else
                                {
                                    lifo.RemoveAt(lifo.Count - 1);
                                    lastCost = lifo[lifo.Count - 1];
                                    lastCost.Qty = (lastCost.Qty ?? 0m) + (movementQty ?? 0m);
                                    remainder = lastCost.Qty.Value;
                                }
                            }
                        }
                    }
                    else
                    {
                        var negativeCost = new QtyCost(movementQty, 0m);
                        lifo.Add(negativeCost);
                    }

                    s_log.Finer("Movement=" + movementQty + ", Size=" + lifo.Count);
                    continue;
                }

                //	Assumption: everything is matched
                var price = GetBigDecimal(rs, 4);
                var cCurrencyId = GetInt(rs, 5);
                var dateAcct = GetTimestamp(rs, 6);
                var cConversionTypeId = GetInt(rs, 7);
                var clientId = GetInt(rs, 8);
                var orgId = GetInt(rs, 9);
                var cost = MConversionRate.Convert(product.GetCtx(), price,
                    cCurrencyId, as_.C_Currency_ID,
                    dateAcct, cConversionTypeId, clientId, orgId);
                //
                var newCost = new QtyCost(movementQty, cost);
                lifo.Add(newCost);
                s_log.Finer("Movement=" + movementQty + ", Size=" + lifo.Count);
            }
        }
        catch (Exception e) when (e is not DBException)
        {
            throw new DBException(e, sql, parameters);
        }

        if (lifo.Count == 0)
        {
            return null;
        }

        var result = lifo[lifo.Count - 1];
        s_log.Finer(product.Name + " = " + result.Cost);
        return result.Cost;
    }

    /// <summary>Quantity/cost pair used by the FIFO and LIFO calculations (Java's <c>MCost.QtyCost</c>).</summary>
    public class QtyCost
    {
        /// <summary>Creates a pair.</summary>
        /// <param name="qty">Quantity.</param>
        /// <param name="cost">Cost.</param>
        public QtyCost(decimal? qty, decimal? cost)
        {
            Qty = qty;
            Cost = cost;
        }

        /// <summary>Quantity.</summary>
        public decimal? Qty;

        /// <summary>Cost.</summary>
        public decimal? Cost;

        /// <inheritdoc />
        public override string ToString() => "Qty=" + Qty + ",Cost=" + Cost;
    }

    /// <summary>Get/create a cost record (costing level is not validated). Deprecated in Java.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Costing level attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Costing level organization.</param>
    /// <param name="mWarehouseId">Costing level warehouse.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <param name="trxName">Transaction name (unused, as in Java: the product's transaction is used).</param>
    /// <returns>The cost record.</returns>
    public static MCost Get(MProduct product, int mAttributeSetInstanceId, MAcctSchema as_, int adOrgId,
        int mWarehouseId, int mCostElementId, string? trxName)
        => GetOrCreate(product, mAttributeSetInstanceId, as_, adOrgId, mWarehouseId, as_.M_CostType_ID,
            mCostElementId);

    /// <summary>Get/create a cost record (costing level is not validated).</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Costing level attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Costing level organization.</param>
    /// <param name="mWarehouseId">Costing level warehouse.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <returns>The existing or newly created cost record.</returns>
    public static MCost GetOrCreate(MProduct product, int mAttributeSetInstanceId, MAcctSchema as_, int adOrgId,
        int mWarehouseId, int mCostTypeId, int mCostElementId)
    {
        var cost = GetDimension(product, as_.C_AcctSchema_ID, adOrgId, mWarehouseId, mAttributeSetInstanceId,
            mCostTypeId, mCostElementId);
        if (cost is null)
        {
            cost = new MCost(product, mAttributeSetInstanceId,
                as_.C_AcctSchema_ID, adOrgId, mWarehouseId, mCostTypeId, mCostElementId, product.Get_TrxName());
            cost.SaveEx();
            s_log.Fine("No cost records found.  Creating cost: " + cost.ToString());
        }
        else
        {
            s_log.Fine("Cost exists: " + cost.ToString());
        }

        return cost;
    }

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="ignored">Multi-key; only zero is accepted.</param>
    /// <param name="trxName">Transaction name.</param>
    public MCost(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, ignored, trxName)
    {
        if (ignored == 0)
        {
            //	setC_AcctSchema_ID (0);
            //	setM_CostElement_ID (0);
            //	setM_CostType_ID (0);
            //	setM_Product_ID (0);
            Set_ValueNoCheck("M_AttributeSetInstance_ID", 0);
            //
            CurrentCostPrice = 0m;
            FutureCostPrice = 0m;
            CurrentQty = 0m;
            //	The generated class exposes CumulatedAmt/CumulatedQty read-only; write the columns of this instance.
            Set_ValueNoCheck(COLUMNNAME_CumulatedAmt, 0m);
            Set_ValueNoCheck(COLUMNNAME_CumulatedQty, 0m);
        }
        else
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current reader row.</param>
    /// <param name="trxName">Transaction name.</param>
    public MCost(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        m_manual = false;
    }

    /// <summary>Parent constructor.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mCostElementId">Cost element.</param>
    public MCost(MProduct product, int mAttributeSetInstanceId,
        MAcctSchema as_, int adOrgId, int mCostElementId)
        : this(product.GetCtx(), 0, product.Get_TrxName())
    {
        SetClientOrg(product.GetAD_Client_ID(), adOrgId);
        Set_ValueNoCheck("C_AcctSchema_ID", as_.C_AcctSchema_ID);
        Set_ValueNoCheck("M_CostType_ID", as_.M_CostType_ID);
        Set_ValueNoCheck("M_Product_ID", product.M_Product_ID);
        Set_ValueNoCheck("M_AttributeSetInstance_ID", mAttributeSetInstanceId);
        Set_ValueNoCheck("M_CostElement_ID", mCostElementId);
        //
        m_manual = false;
    }

    /// <summary>Parent constructor.</summary>
    /// <param name="product">Product.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="cAcctSchemaId">Accounting schema.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mWarehouseId">Warehouse.</param>
    /// <param name="mCostTypeId">Cost type.</param>
    /// <param name="mCostElementId">Cost element.</param>
    /// <param name="trxName">Transaction name.</param>
    public MCost(MProduct product, int mAttributeSetInstanceId,
        int cAcctSchemaId, int adOrgId, int mWarehouseId, int mCostTypeId, int mCostElementId, string? trxName)
        : this(product.GetCtx(), 0, trxName)
    {
        SetClientOrg(product.GetAD_Client_ID(), adOrgId);
        Set_ValueNoCheck("M_Warehouse_ID", mWarehouseId);
        Set_ValueNoCheck("C_AcctSchema_ID", cAcctSchemaId);
        Set_ValueNoCheck("M_CostType_ID", mCostTypeId);
        Set_ValueNoCheck("M_Product_ID", product.M_Product_ID);
        Set_ValueNoCheck("M_AttributeSetInstance_ID", mAttributeSetInstanceId);
        Set_ValueNoCheck("M_CostElement_ID", mCostElementId);
        //
        m_manual = false;
    }

    /// <summary>Data is entered manually.</summary>
    private bool m_manual = true;

    /// <summary>Adds cumulative amount/quantity and the current quantity.</summary>
    /// <param name="amt">Amount.</param>
    /// <param name="qty">Quantity.</param>
    public void Add(decimal? amt, decimal? qty)
    {
        Set_ValueNoCheck(COLUMNNAME_CumulatedAmt, (CumulatedAmt ?? 0m) + (amt ?? 0m));
        Set_ValueNoCheck(COLUMNNAME_CumulatedQty, (CumulatedQty ?? 0m) + (qty ?? 0m));
        CurrentQty = (CurrentQty ?? 0m) + (qty ?? 0m);
    }

    /// <summary>
    /// Adds amount/quantity and calculates the weighted average:
    /// ((OldAvg*OldQty)+(Price*Qty)) / (OldQty+Qty).
    /// </summary>
    /// <param name="amt">Total amount (price × qty).</param>
    /// <param name="qty">Quantity.</param>
    public void SetWeightedAverage(decimal? amt, decimal? qty)
    {
        var oldSum = (CurrentCostPrice ?? 0m) * (CurrentQty ?? 0m);
        var newSum = amt; //	is total already
        var sumAmt = oldSum + (newSum ?? 0m);
        var sumQty = (CurrentQty ?? 0m) + (qty ?? 0m);
        if (sumQty != 0m)
        {
            var cost = Math.Round(sumAmt / sumQty, GetPrecision(), MidpointRounding.AwayFromZero);
            CurrentCostPrice = cost;
        }

        //
        Set_ValueNoCheck(COLUMNNAME_CumulatedAmt, (CumulatedAmt ?? 0m) + (amt ?? 0m));
        Set_ValueNoCheck(COLUMNNAME_CumulatedQty, (CumulatedQty ?? 0m) + (qty ?? 0m));
        CurrentQty = (CurrentQty ?? 0m) + (qty ?? 0m);
    }

    /// <summary>Returns the costing precision of the accounting schema, or 6.</summary>
    /// <returns>The precision (6).</returns>
    private int GetPrecision()
    {
        var as_ = MAcctSchema.Get(GetCtx(), C_AcctSchema_ID);
        if (as_ is not null)
        {
            return as_.GetCostingPrecision();
        }

        return 6;
    }

    /// <summary>Sets the current cost price; a <see langword="null"/> value is stored as zero.</summary>
    /// <param name="currentCostPrice">Current cost price.</param>
    /// <remarks>
    /// Java overrides <c>setCurrentCostPrice(BigDecimal)</c>. The generated C# property cannot be overridden, so this
    /// method carries Java's null-to-zero behavior and callers of <c>MCost</c> use it instead of the raw setter.
    /// </remarks>
    public void SetCurrentCostPrice(decimal? currentCostPrice)
    {
        if (currentCostPrice is not null)
        {
            CurrentCostPrice = currentCostPrice;
        }
        else
        {
            CurrentCostPrice = 0m;
        }
    }

    /// <summary>Returns the history average (amount/quantity), or <see langword="null"/> when either is zero.</summary>
    /// <returns>The average if amount/quantity is non-zero, otherwise <see langword="null"/>.</returns>
    public decimal? GetHistoryAverage()
    {
        decimal? retValue = null;
        if ((CumulatedQty ?? 0m) != 0m
            && (CumulatedAmt ?? 0m) != 0m)
        {
            retValue = Math.Round((CumulatedAmt ?? 0m) / (CumulatedQty ?? 0m), GetPrecision(),
                MidpointRounding.AwayFromZero);
        }

        return retValue;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MCost[");
        sb.Append("AD_Client_ID=").Append(GetAD_Client_ID());
        if (AD_Org_ID != 0)
        {
            sb.Append(",AD_Org_ID=").Append(AD_Org_ID);
        }

        if (M_Warehouse_ID != 0)
        {
            sb.Append(",M_Warehouse_ID=").Append(M_Warehouse_ID);
        }

        sb.Append(",M_Product_ID=").Append(M_Product_ID);
        if (M_AttributeSetInstance_ID != 0)
        {
            sb.Append(",AD_ASI_ID=").Append(M_AttributeSetInstance_ID);
        }

        //	sb.append (",C_AcctSchema_ID=").append (getC_AcctSchema_ID());
        //	sb.append (",M_CostType_ID=").append (getM_CostType_ID());
        sb.Append(",M_CostElement_ID=").Append(M_CostElement_ID);
        //
        sb.Append(", CurrentCost=").Append(CurrentCostPrice)
            .Append(", C.Amt=").Append(CumulatedAmt)
            .Append(",C.Qty=").Append(CumulatedQty)
            .Append("]");
        return sb.ToString();
    }

    /// <summary>Returns the cost element of this record, or <see langword="null"/> when none is set.</summary>
    /// <returns>The cost element.</returns>
    /// <remarks>
    /// Java's <c>MTable.getPO</c> navigation property does not exist in the generated class; the uncached load
    /// <c>new MCostElement(ctx, M_CostElement_ID, trxName)</c> is the same record load.
    /// </remarks>
    public MCostElement? GetCostElement()
    {
        var mCostElementId = M_CostElement_ID;
        if (mCostElementId == 0)
        {
            return null;
        }

        return MCostElement.Get(GetCtx(), mCostElementId);
    }

    /// <summary>Before save: validates the costing level and the percentage rules.</summary>
    /// <param name="newRecord">Whether the record is new.</param>
    /// <returns>True when the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //The method getCostElement() not should be cached because is a transaction
        //MCostElement ce = getCostElement();
        //	Java loads the cost element with MTable.getPO (uncached); the generated class has no navigation property.
        MCostElement? ce = M_CostElement_ID == 0 ? null : new MCostElement(GetCtx(), M_CostElement_ID, Get_TrxName());
        //	Check if data entry makes sense
        if (m_manual)
        {
            var as_ = new MAcctSchema(GetCtx(), C_AcctSchema_ID, null);
            var product = MProduct.Get(GetCtx(), M_Product_ID)!;
            var costingLevel = product.GetCostingLevel(as_);
            if (MAcctSchema.COSTINGLEVEL_Client.Equals(costingLevel))
            {
                if (AD_Org_ID != 0 || M_AttributeSetInstance_ID != 0)
                {
                    s_log.SaveError("CostingLevelClient", "");
                    return false;
                }
            }
            else if (MAcctSchema.COSTINGLEVEL_BatchLot.Equals(costingLevel))
            {
                if (M_AttributeSetInstance_ID == 0
                    && ce!.IsCostingMethod())
                {
                    s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "M_AttributeSetInstance_ID"));
                    return false;
                }

                if (AD_Org_ID != 0)
                {
                    Set_ValueNoCheck("AD_Org_ID", 0);
                }
            }
        }

        //	Cannot enter calculated
        if (m_manual && ce is not null && "Y".Equals(ce.IsCalculated))
        {
            s_log.SaveError("Error", Msg.GetElement(GetCtx(), "IsCalculated"));
            return false;
        }

        //	Percentage
        if (ce is not null)
        {
            if ("Y".Equals(ce.IsCalculated)
                || (MCostElement.COSTELEMENTTYPE_Material.Equals(ce.CostElementType)
                    && Percent != 0))
            {
                Percent = 0;
            }
        }

        if (Percent != 0)
        {
            if ((CurrentCostPrice ?? 0m) != 0m)
            {
                CurrentCostPrice = 0m;
            }

            if ((FutureCostPrice ?? 0m) != 0m)
            {
                FutureCostPrice = 0m;
            }

            if ((CumulatedAmt ?? 0m) != 0m)
            {
                Set_ValueNoCheck(COLUMNNAME_CumulatedAmt, 0m);
            }

            if ((CumulatedQty ?? 0m) != 0m)
            {
                Set_ValueNoCheck(COLUMNNAME_CumulatedQty, 0m);
            }
        }

        return true;
    }

    /// <summary>Before delete.</summary>
    /// <returns>Always true.</returns>
    protected override bool BeforeDelete() => true;
}
