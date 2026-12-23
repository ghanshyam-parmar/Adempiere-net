using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Cost;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create PriceList by copying purchase prices (M_Product_PO) and applying product category discounts
/// (M_CategoryDiscount).
/// Port of <c>org.compiere.process.M_PriceList_Create</c>.
/// </summary>
/// <remarks>
/// Line-for-line port: the generated base class <c>M_PriceList_CreateAbstract</c> is folded into this class (all six
/// parameters are read in <see cref="Prepare"/> exactly as the generated <c>prepare()</c> did), and the whole of
/// <c>doIt()</c> — including every SQL statement, the nested <c>ProductCombination</c> class and the
/// <c>raiseError</c> helper — is transcribed with the same control flow.
/// <para>
/// Language mappings: <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>BigDecimal</c> → <see cref="decimal"/>/<see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>PreparedStatement</c> → <see cref="SqlStatement"/> from <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>ResultSet.next()</c> → <c>Read()</c>; <c>ResultSet.getInt(name)</c> → <c>GetInt32(GetOrdinal(name))</c>;
/// <c>HashMap</c>/<c>Map</c> → <see cref="Dictionary{TKey,TValue}"/>; <c>ArrayList</c> → <see cref="List{T}"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; the <c>forEach(lambda)</c> calls become <c>foreach</c> loops;
/// <c>Env.ZERO</c>/<c>Env.ONE</c>/<c>Env.ONEHUNDRED</c> → <c>0m</c>/<c>1m</c>/<c>100m</c> (the port's <c>Env</c>
/// declares none of those constants); the explicit <c>rs.close()</c>/<c>pstmt.close()</c>/<c>x = null</c> cleanups become
/// <see cref="IDisposable.Dispose"/> calls (the managed null-assignments are omitted), so the duplicate-product loop keeps
/// Java's close order.
/// </para>
/// <para>
/// Substitutions for model classes that are not on disk (no class was invented; the generated <c>X_*</c> classes expose
/// every column the Java code reads, and the small model helpers are reproduced as private methods):
/// <list type="bullet">
/// <item><c>MPriceListVersion</c> → <see cref="X_M_PriceList_Version"/>. The fields
/// <c>priceListVersion</c> and the base version are loaded with the generated constructor/load, which is the only
/// behaviour <c>MPriceListVersion</c>'s standard constructor adds (it loads by ID; the <c>beforeSave</c> name
/// synchronisation of the model is never hit here because no version is saved).</item>
/// <item><c>MPriceList.get(ctx, id, trxName)</c> → <see cref="X_M_PriceList"/> loaded by ID. Java's <c>MPriceList</c>
/// cache is reproduced by loading the process's price list once in <see cref="Prepare"/> and passing that instance to the
/// price helpers; the columns used (<c>C_Currency_ID</c>, <c>PricePrecision</c>) are the same generated columns.</item>
/// <item><c>MProductPrice.get(ctx, versionId, productId, trxName)</c> → <see cref="GetProductPrice"/>, the same
/// <c>Query(ctx, I_M_ProductPrice.Table_Name, "M_PriceList_Version_ID=? AND M_Product_ID=?", trxName).first()</c>.</item>
/// <item><c>MProductPrice(plv, productId, priceList, priceStd, priceLimit)</c> and <c>MProductPrice.setPrices(...)</c> →
/// <see cref="NewProductPrice"/> and <see cref="SetPrices"/>: same <c>setClientOrg(plv)</c>, same
/// <c>M_PriceList_Version_ID</c>/<c>M_Product_ID</c> keys (written through
/// <see cref="PO.Set_ValueOfColumn(string, object?)"/> because the generated key properties are read-only) and the same
/// precision rounding (<c>BigDecimal.setScale(precision, RoundingMode.HALF_UP)</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>). Java reads
/// the precision through <c>getM_PriceList_Version().getM_PriceList().getPricePrecision()</c>; the version passed to
/// <c>save</c> is the process version, whose parent price list is the <c>priceList</c> field loaded in
/// <see cref="Prepare"/>, so that instance is passed to the helpers instead of reloading it per product.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the port's base exception
/// <see cref="AdempiereException"/> is used for it, exactly as the other ported process batches do.</item>
/// <item><c>X_M_DiscountSchemaLine.LIST_BASE_StandardPrice</c> and the other five list-base constants are not emitted by
/// the port's domain generator, so the same <c>AD_Reference_ID=194</c> values are declared as private constants below.</item>
/// </list>
/// </para>
/// <para>
/// Deviations and quirks:
/// <list type="bullet">
/// <item>Java's inner class <c>ProductCombination</c> holds an implicit reference to the process; the C# nested class
/// takes the process as an explicit <c>owner</c> constructor argument, which is the only way the nested class can reach
/// <c>getCtx()</c>, <c>get_TrxName()</c>, <c>isDeleteOld()</c> and the process logger used by Java.</item>
/// <item>Java's <c>String base</c> comparisons call <c>.equals</c> on the (potentially null) column value, which would
/// throw <c>NullPointerException</c>; the port compares with <see cref="string.Equals(string?, string?, StringComparison)"/>,
/// a null base falling through to the default branch.</item>
/// <item>The discount amounts are nullable columns (for example <c>List_Discount</c>); Java's BigDecimal arithmetic would
/// throw <c>NullPointerException</c> on SQL NULL, the port coerces a NULL amount to <c>0m</c> for the arithmetic. The
/// three fixed amounts (<c>List_AddAmt</c>, <c>Std_AddAmt</c>, <c>Limit_AddAmt</c>) are NOT NULL in the table definition.
/// The same coercion applies to <c>ProductCombination</c>'s price/rate arguments: Java keeps a null conversion rate and
/// would throw in the first <c>multiply</c>, the port stores decimals and uses <c>0m</c> for a null rate (the price
/// arguments are never null after Java's own <c>Optional</c> fallback, which the port reproduces).</item>
/// <item>Java's <c>ProductCombination</c> getters return <c>BigDecimal</c>; the port's return <see cref="decimal"/> and its
/// fields are non-nullable after the constructor, which is the state Java reaches as well.</item>
/// <item>Java's <c>Optional.ofNullable(...).orElseGet(...)</c> price fallback becomes the equivalent <c>??</c> chain in the
/// <c>ProductCombination</c> constructor.</item>
/// <item>Java's redundant <c>StringBuffer querywhereClause = new StringBuffer();</c> before re-assigning it is collapsed to
/// the assignment that is actually used.</item>
/// <item>The SQL of the base-version branch is transcribed unchanged, including Java's own copy/paste quirk: the
/// parameter-driven criteria of that branch (product category/group/class/classification) still reference
/// <c>M_Product_PO</c> in their <c>EXISTS</c> sub-selects even though the queried table is <c>M_ProductPrice</c>. It is
/// kept exactly as Java writes it.</item>
/// <item>Runtime note: the duplicate-vendor loop keeps Java's structure (a second statement/reader on the same process
/// transaction while the outer reader is open). Providers that forbid concurrent readers on one connection — for example
/// Npgsql without multiplexing — would need that inner loop buffered.</item>
/// </list>
/// </para>
/// </remarks>
public class M_PriceList_Create : SvrProcess
{
    //	Reference-list constants of X_M_DiscountSchemaLine (AD_Reference_ID 194) that the port's generator does not emit.
    /// <summary>List base <c>StandardPrice</c> (<c>X_M_DiscountSchemaLine.LIST_BASE_StandardPrice</c>).</summary>
    private const string LIST_BASE_StandardPrice = "S";

    /// <summary>List base <c>LimitPOPrice</c> (<c>X_M_DiscountSchemaLine.LIST_BASE_LimitPOPrice</c>).</summary>
    private const string LIST_BASE_LimitPOPrice = "X";

    /// <summary>Standard base <c>ListPrice</c> (<c>X_M_DiscountSchemaLine.STD_BASE_ListPrice</c>).</summary>
    private const string STD_BASE_ListPrice = "L";

    /// <summary>Standard base <c>LimitPOPrice</c> (<c>X_M_DiscountSchemaLine.STD_BASE_LimitPOPrice</c>).</summary>
    private const string STD_BASE_LimitPOPrice = "X";

    /// <summary>Limit base <c>ListPrice</c> (<c>X_M_DiscountSchemaLine.LIMIT_BASE_ListPrice</c>).</summary>
    private const string LIMIT_BASE_ListPrice = "L";

    /// <summary>Limit base <c>StandardPrice</c> (<c>X_M_DiscountSchemaLine.LIMIT_BASE_StandardPrice</c>).</summary>
    private const string LIMIT_BASE_StandardPrice = "S";

    /// <summary>The Price List Version.</summary>
    private X_M_PriceList_Version priceListVersion = null!;

    /// <summary>Price List.</summary>
    private X_M_PriceList priceList = null!;

    /// <summary>Parameter Value for Delete old/existing records.</summary>
    private bool isDeleteOld;

    /// <summary>Parameter Value for Product.</summary>
    private int productId;

    /// <summary>Parameter Value for Product Category.</summary>
    private int productCategoryId;

    /// <summary>Parameter Value for Product Group.</summary>
    private int productGroupId;

    /// <summary>Parameter Value for Product Class.</summary>
    private int productClassId;

    /// <summary>Parameter Value for Product Classification.</summary>
    private int productClassificationId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    /// <remarks>
    /// Java's <c>prepare()</c> calls the generated <c>M_PriceList_CreateAbstract.prepare()</c> first (the six parameter
    /// assignments below) and then validates the record ID; the generated base is folded in here.
    /// </remarks>
    protected override void Prepare()
    {
        //	M_PriceList_CreateAbstract.prepare()
        isDeleteOld = GetParameterAsBoolean("DeleteOld");
        productId = GetParameterAsInt("M_Product_ID");
        productCategoryId = GetParameterAsInt("M_Product_Category_ID");
        productGroupId = GetParameterAsInt("M_Product_Group_ID");
        productClassId = GetParameterAsInt("M_Product_Class_ID");
        productClassificationId = GetParameterAsInt("M_Product_Classification_ID");
        //	Validate record ID
        if (GetParameterAsInt("PriceList_Version_ID") != 0)
        {
            priceListVersion = new X_M_PriceList_Version(GetCtx(), GetParameterAsInt("PriceList_Version_ID"), Get_TrxName());
        }
        else if (GetRecord_ID() != 0)
        {
            priceListVersion = new X_M_PriceList_Version(GetCtx(), GetRecord_ID(), Get_TrxName());
        }
        //
        if (priceListVersion is null)
        {
            throw new AdempiereException("@PriceList_Version_ID@ @NotFound@");
        }
        //	Get price list
        priceList = new X_M_PriceList(GetCtx(), priceListVersion.M_PriceList_ID, Get_TrxName());
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        string sql;
        string sqlupd;
        string sqldel;
        int cntu = 0;
        int cntd = 0;
        int totu = 0;
        int toti = 0;
        int totd = 0;
        var message = " ";
        //
        //Checking Prerequisites
        //PO Prices must exists
        //
        sqlupd = "UPDATE M_Product_PO " + " SET	PriceList = 0  "
                + " WHERE	PriceList IS NULL ";

        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu == -1)
        {
            RaiseError(
                    "Update The PriceList to zero of M_Product_PO WHERE	PriceList IS NULL",
                    sqlupd);
        }
        totu += cntu;
        log.Fine("Updated " + cntu);

        sqlupd = "UPDATE M_Product_PO " + " SET	PriceLastPO = 0  "
                + " WHERE	PriceLastPO IS NULL ";

        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu == -1)
        {
            RaiseError(
                    "Update  The PriceListPO to zero of  M_Product_PO WHERE	PriceLastPO IS NULL",
                    sqlupd);
        }
        totu += cntu;
        log.Fine("Updated " + cntu);

        sqlupd = "UPDATE M_Product_PO "
                + " SET	    PricePO = PriceLastPO  "
                + " WHERE	(PricePO IS NULL OR PricePO = 0) AND PriceLastPO <> 0 ";

        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu == -1)
        {
            RaiseError(
                    "Update  The PricePO to PriceLastPO of  M_Product_PO WHERE	(PricePO IS NULL OR PricePO = 0) AND PriceLastPO <> 0 ",
                    sqlupd);
        }
        totu += cntu;
        log.Fine("Updated " + cntu);

        sqlupd = "UPDATE M_Product_PO " + " SET	    PricePO = 0  "
                + " WHERE	PricePO IS NULL ";

        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu == -1)
        {
            RaiseError(
                    "Update  The PricePO to Zero of  M_Product_PO WHERE	PricePO IS NULL",
                    sqlupd);
        }
        totu += cntu;
        log.Fine("Updated " + cntu);
        //
        //  Set default current vendor
        //
        sqlupd = "UPDATE M_Product_PO " + " SET	     IsCurrentVendor = 'Y'  "
                + " WHERE	 IsCurrentVendor = 'N' " + " AND NOT   EXISTS "
                + " (SELECT   pp.M_Product_ID " + "  FROM     M_Product_PO pp "
                + "  WHERE    pp.M_Product_ID = M_Product_PO.M_Product_ID"
                + "  GROUP BY pp.M_Product_ID HAVING COUNT(*) > 1) ";

        cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
        if (cntu == -1)
        {
            RaiseError("Update  IsCurrentVendor to Y of  M_Product_PO ", sqlupd);
        }
        totu += cntu;
        log.Fine("Updated " + cntu);

        // let the commit for SvrProcess
        // DB.commit(true, get_TrxName());

        //
        //	Make sure that we have only one active product
        //
        sql = "SELECT DISTINCT M_Product_ID FROM M_Product_PO po "
                + " WHERE	 IsCurrentVendor='Y' AND IsActive='Y' "
                + "   AND    EXISTS (SELECT   M_Product_ID "
                                   + " FROM     M_Product_PO x  "
                                   + " WHERE    x.M_Product_ID=po.M_Product_ID "
                                   + "   AND    IsCurrentVendor='Y' AND IsActive='Y' "
                                   + " GROUP BY M_Product_ID " + " HAVING COUNT(*) > 1 ) ";

        var curDuplicates = DB.PrepareStatement(sql, Get_TrxName());
        var dupl = curDuplicates.ExecuteReader();
        while (dupl.Read())
        {
            sql = "SELECT	M_Product_ID " + "        ,C_BPartner_ID "
                    + " FROM	M_Product_PO " + " WHERE	IsCurrentVendor = 'Y'  "
                    + " AND     IsActive        = 'Y' "
                    + " AND	M_Product_ID    = " + dupl.GetInt32(dupl.GetOrdinal("M_Product_ID"))
                    + " ORDER BY PriceList DESC";

            var curVendors = DB.PrepareStatement(sql, Get_TrxName());
            var vend = curVendors.ExecuteReader();

            //
            //	Leave First
            //
            vend.Read();

            while (vend.Read())
            {
                sqlupd = "UPDATE M_Product_PO "
                        + " SET	IsCurrentVendor = 'N'  "
                        + " WHERE	M_Product_ID= " + vend.GetInt32(vend.GetOrdinal("M_Product_ID"))
                        + " AND     C_BPartner_ID= "
                        + vend.GetInt32(vend.GetOrdinal("C_BPartner_ID"));

                cntu = DB.ExecuteUpdate(sqlupd, parameters: null, trxName: Get_TrxName());
                if (cntu == -1)
                {
                    RaiseError(
                            "Update  IsCurrentVendor to N of  M_Product_PO for a M_Product_ID and C_BPartner_ID ingresed",
                            sqlupd);
                }
                totu += cntu;
                log.Fine("Updated " + cntu);

            }
            vend.Dispose();
            curVendors.Dispose();
            // Cur_Vendors = null;

        }
        log.Fine("Total Updated " + totu);
        log.Fine("Total Insert " + toti);
        log.Fine("Total Updated " + totu);
        dupl.Dispose();
        curDuplicates.Dispose();
        // Cur_Duplicates = null;

        // DB.commit(true, get_TrxName());
        //	Delete Old Data	
        if (isDeleteOld)
        {
            sqldel = "DELETE M_ProductPrice "
                    + " WHERE	M_PriceList_Version_ID = "
                    + priceListVersion.M_PriceList_Version_ID;
            cntd = DB.ExecuteUpdate(sqldel, parameters: null, trxName: Get_TrxName());
            if (cntd == -1)
            {
                RaiseError(" DELETE	M_ProductPrice ", sqldel);
            }
            totd += cntd;
            message = "@Deleted@=" + cntd + " - ";
            log.Fine("Deleted " + cntd);
            log.Fine(message + ": Total Deleted " + totd);
        }
        //
        // Get PriceList Info
        //	Used for all combination products and price list
        var combinationMap = new Dictionary<int, ProductCombination>();
        var conversionRateMap = new Dictionary<string, decimal?>();
        //	Get 
        var whereClause = new StringBuilder("M_DiscountSchema_ID = ?");
        var discountSchemaLineList = new Query(GetCtx(), I_M_DiscountSchemaLine.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters(priceListVersion.M_DiscountSchema_ID)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetOrderBy(I_M_DiscountSchemaLine.COLUMNNAME_SeqNo)
            .List<MDiscountSchemaLine>();
        //	For purchasing product
        if (priceListVersion.M_Pricelist_Version_Base_ID == 0)
        {
            foreach (var discountSchemaLine in discountSchemaLineList)
            {
                List<object?> parameters = [];
                var querywhereClause = new StringBuilder("IsCurrentVendor = 'Y'");
                //	Create where clause
                //	for BBusiness Partner
                if (discountSchemaLine.C_BPartner_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("C_BPartner_ID = ?");
                    parameters.Add(discountSchemaLine.C_BPartner_ID);
                }
                //	for product
                if (discountSchemaLine.M_Product_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("M_Product_ID = ?");
                    parameters.Add(discountSchemaLine.M_Product_ID);
                }
                //	for product category
                if (discountSchemaLine.M_Product_Category_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Category_ID = ?)");
                    parameters.Add(discountSchemaLine.M_Product_Category_ID);
                }
                //	for product group
                if (discountSchemaLine.M_Product_Group_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Group_ID = ?)");
                    parameters.Add(discountSchemaLine.M_Product_Group_ID);
                }
                //	for product class
                if (discountSchemaLine.M_Product_Class_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Class_ID = ?)");
                    parameters.Add(discountSchemaLine.M_Product_Class_ID);
                }
                //	for product classification
                if (discountSchemaLine.M_Product_Classification_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Classification_ID = ?)");
                    parameters.Add(discountSchemaLine.M_Product_Classification_ID);
                }
                //	For Product as Parameter
                if (productId > 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("M_Product_ID = ?");
                    parameters.Add(productId);
                }
                //	for product category
                if (productCategoryId != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Category_ID = ?)");
                    parameters.Add(productCategoryId);
                }
                //	for product group
                if (productGroupId != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Group_ID = ?)");
                    parameters.Add(productGroupId);
                }
                //	for product class
                if (productClassId != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Class_ID = ?)");
                    parameters.Add(productClassId);
                }
                //	for product classification
                if (productClassificationId != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Classification_ID = ?)");
                    parameters.Add(productClassificationId);
                }
                //	Get from Product Purchasing
                var productPurchasingList = new Query(GetCtx(), I_M_Product_PO.Table_Name, querywhereClause.ToString(), Get_TrxName())
                    .SetParameters([.. parameters])
                    .SetClient_ID()
                    .List<MProductPO>();
                foreach (var productPurchasing in productPurchasingList)
                {
                    //	Get conversion for Type
                    var conversionRateKey = discountSchemaLine.C_ConversionType_ID + "|" + productPurchasing.C_Currency_ID + "|" + priceList.C_Currency_ID;
                    decimal? conversionRate = null;
                    if (!conversionRateMap.ContainsKey(conversionRateKey))
                    {
                        conversionRate = MConversionRate.GetRate(productPurchasing.C_Currency_ID,
                                priceList.C_Currency_ID,
                                priceListVersion.ValidFrom,
                                discountSchemaLine.C_ConversionType_ID,
                                GetAD_Client_ID(),
                                priceListVersion.AD_Org_ID);
                        if (conversionRate is null)
                        {
                            conversionRate = 0m;
                        }
                        //	Set
                        conversionRateMap[conversionRateKey] = conversionRate;
                    }
                    else
                    {
                        conversionRate = conversionRateMap[conversionRateKey];
                    }
                    //	Put combination
                    combinationMap[productPurchasing.M_Product_ID] =
                            new ProductCombination(productPurchasing.M_Product_ID,
                                    conversionRate,
                                    productPurchasing.PriceList,
                                    productPurchasing.PricePO,
                                    productPurchasing.PricePO,
                                    discountSchemaLine,
                                    this);
                }
            }
        }
        else
        {
            var baseVersion = new X_M_PriceList_Version(GetCtx(), priceListVersion.M_Pricelist_Version_Base_ID, Get_TrxName());
            var basePriceList = new X_M_PriceList(GetCtx(), baseVersion.M_PriceList_ID, Get_TrxName());
            foreach (var discountSchemaLine in discountSchemaLineList)
            {
                List<object?> parameters = [];
                var querywhereClause = new StringBuilder("M_PriceList_Version_ID = ?");
                parameters.Add(priceListVersion.M_Pricelist_Version_Base_ID);
                //	Create where clause
                //	for product
                if (discountSchemaLine.M_Product_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("M_Product_ID = ?");
                    parameters.Add(discountSchemaLine.M_Product_ID);
                }
                //	for product category
                if (discountSchemaLine.M_Product_Category_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_ProductPrice.M_Product_ID AND p.M_Product_Category_ID = ?)");
                    parameters.Add(discountSchemaLine.M_Product_Category_ID);
                }
                //	for product group
                if (discountSchemaLine.M_Product_Group_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_ProductPrice.M_Product_ID AND p.M_Product_Group_ID = ?)");
                    parameters.Add(discountSchemaLine.M_Product_Group_ID);
                }
                //	for product class
                if (discountSchemaLine.M_Product_Class_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_ProductPrice.M_Product_ID AND p.M_Product_Class_ID = ?)");
                    parameters.Add(discountSchemaLine.M_Product_Class_ID);
                }
                //	for product classification
                if (discountSchemaLine.M_Product_Classification_ID != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_ProductPrice.M_Product_ID AND p.M_Product_Classification_ID = ?)");
                    parameters.Add(discountSchemaLine.M_Product_Classification_ID);
                }
                //	For Product as Parameter
                if (productId > 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("M_Product_ID = ?");
                    parameters.Add(productId);
                }
                //	for product category
                if (productCategoryId != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Category_ID = ?)");
                    parameters.Add(productCategoryId);
                }
                //	for product group
                if (productGroupId != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Group_ID = ?)");
                    parameters.Add(productGroupId);
                }
                //	for product class
                if (productClassId != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Class_ID = ?)");
                    parameters.Add(productClassId);
                }
                //	for product classification
                if (productClassificationId != 0)
                {
                    if (querywhereClause.Length > 0)
                    {
                        querywhereClause.Append(" AND ");
                    }
                    querywhereClause.Append("EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = M_Product_PO.M_Product_ID AND p.M_Product_Classification_ID = ?)");
                    parameters.Add(productClassificationId);
                }
                //	Get from Product Purchasing
                var productPriceList = new Query(GetCtx(), I_M_ProductPrice.Table_Name, querywhereClause.ToString(), Get_TrxName())
                    .SetParameters([.. parameters])
                    .SetClient_ID()
                    .List<X_M_ProductPrice>();
                foreach (var productPrice in productPriceList)
                {
                    //	Get conversion for Type
                    var conversionRateKey = discountSchemaLine.C_ConversionType_ID + "|" + basePriceList.C_Currency_ID + "|" + priceList.C_Currency_ID;
                    decimal? conversionRate = null;
                    if (!conversionRateMap.ContainsKey(conversionRateKey))
                    {
                        conversionRate = MConversionRate.GetRate(basePriceList.C_Currency_ID,
                                priceList.C_Currency_ID,
                                priceListVersion.ValidFrom,
                                discountSchemaLine.C_ConversionType_ID,
                                GetAD_Client_ID(),
                                priceListVersion.AD_Org_ID);
                        if (conversionRate is null)
                        {
                            conversionRate = 0m;
                        }
                        //	Set
                        conversionRateMap[conversionRateKey] = conversionRate;
                    }
                    else
                    {
                        conversionRate = conversionRateMap[conversionRateKey];
                    }
                    //	Put combination
                    combinationMap[productPrice.M_Product_ID] =
                            new ProductCombination(productPrice.M_Product_ID,
                                    conversionRate,
                                    productPrice.PriceList,
                                    productPrice.PriceStd,
                                    productPrice.PriceLimit,
                                    discountSchemaLine,
                                    this);
                }
            }
        }
        //	Calculate and save map
        foreach (var combination in combinationMap.Values)
        {
            combination.Calculate().Save(priceListVersion);
        }
        return "OK";

    } // del doIt


    /// <summary>
    /// Product combination.
    /// </summary>
    /// <remarks>
    /// Java's inner class <c>ProductCombination</c> reaches the process through its implicit outer reference; the port
    /// nested class takes the process as an explicit <c>owner</c> argument (its only deviation).
    /// </remarks>
    private sealed class ProductCombination
    {
        private readonly M_PriceList_Create owner;
        private readonly int productId;
        private readonly decimal priceStandard;
        private readonly decimal priceList;
        private readonly decimal priceLimit;
        private readonly MDiscountSchemaLine discountSchemaLine;
        //	Calculated
        private readonly decimal conversionRate;
        private decimal calculatedPriceStandard = 0m;
        private decimal calculatedPriceList = 0m;
        private decimal calculatedPriceLimit = 0m;

        /// <summary>
        /// Default constructor.
        /// </summary>
        /// <param name="productId">Product.</param>
        /// <param name="conversionRate">Conversion rate.</param>
        /// <param name="priceList">List price.</param>
        /// <param name="priceStandard">Standard price.</param>
        /// <param name="priceLimit">Limit price.</param>
        /// <param name="discountSchemaLine">Discount schema line.</param>
        /// <param name="owner">The process (Java's implicit outer instance).</param>
        public ProductCombination(int productId, decimal? conversionRate, decimal? priceList, decimal? priceStandard,
            decimal? priceLimit, MDiscountSchemaLine discountSchemaLine, M_PriceList_Create owner)
        {
            this.owner = owner;
            this.productId = productId;
            this.conversionRate = conversionRate ?? 0m;
            var defaultPrice = priceList ?? (priceStandard ?? (priceLimit ?? 0m));
            this.priceList = priceList ?? defaultPrice;
            this.priceStandard = priceStandard ?? defaultPrice;
            this.priceLimit = priceLimit ?? defaultPrice;
            this.discountSchemaLine = discountSchemaLine;
        }

        /// <summary>
        /// Calculate priced based on reference.
        /// </summary>
        /// <returns>This instance.</returns>
        public ProductCombination Calculate()
        {
            //	Old code
            //	PriceList = (DECODE( '', 'S', PriceStd, 'X', PriceLimit, PriceList) + ?) * (1 - ?/100), 
            //	PriceStd = (DECODE('', 'L', PriceList, 'X', PriceLimit, PriceStd)  + ?) * (1 - ?/100), 
            //	PriceLimit = (DECODE('', 'L', PriceList, 'S', PriceStd, PriceLimit)  + ?) * (1 - ? /100)
            //	Get discount schema
            var listAddAmt = GetDiscountSchemaLine().List_AddAmt ?? 0m;
            var listDiscount = GetDiscountSchemaLine().List_Discount ?? 0m;
            var stdAddAmt = GetDiscountSchemaLine().Std_AddAmt ?? 0m;
            var stdDiscount = GetDiscountSchemaLine().Std_Discount ?? 0m;
            var limitAddAmt = GetDiscountSchemaLine().Limit_AddAmt ?? 0m;
            var limitDiscount = GetDiscountSchemaLine().Limit_Discount ?? 0m;
            //	For price list
            if (string.Equals(GetDiscountSchemaLine().List_Base, M_PriceList_Create.LIST_BASE_StandardPrice, StringComparison.Ordinal))
            {
                calculatedPriceList = GetPriceStandard();
            }
            else if (string.Equals(GetDiscountSchemaLine().List_Base, M_PriceList_Create.LIST_BASE_LimitPOPrice, StringComparison.Ordinal))
            {
                calculatedPriceList = GetPriceLimit();
            }
            else
            {
                calculatedPriceList = GetPriceList();
            }
            calculatedPriceList = calculatedPriceList * GetConversionRate();
            calculatedPriceList = calculatedPriceList + listAddAmt;
            calculatedPriceList = calculatedPriceList * (1m - listDiscount / 100m);
            //	For Price Standard
            if (string.Equals(GetDiscountSchemaLine().Std_Base, M_PriceList_Create.STD_BASE_ListPrice, StringComparison.Ordinal))
            {
                calculatedPriceStandard = GetPriceList();
            }
            else if (string.Equals(GetDiscountSchemaLine().Std_Base, M_PriceList_Create.STD_BASE_LimitPOPrice, StringComparison.Ordinal))
            {
                calculatedPriceStandard = GetPriceLimit();
            }
            else
            {
                calculatedPriceStandard = GetPriceStandard();
            }
            calculatedPriceStandard = calculatedPriceStandard * GetConversionRate();
            calculatedPriceStandard = calculatedPriceStandard + stdAddAmt;
            calculatedPriceStandard = calculatedPriceStandard * (1m - stdDiscount / 100m);
            //	For Price Limit
            if (string.Equals(GetDiscountSchemaLine().Limit_Base, M_PriceList_Create.LIMIT_BASE_ListPrice, StringComparison.Ordinal))
            {
                calculatedPriceLimit = GetPriceList();
            }
            else if (string.Equals(GetDiscountSchemaLine().Limit_Base, M_PriceList_Create.LIMIT_BASE_StandardPrice, StringComparison.Ordinal))
            {
                calculatedPriceLimit = GetPriceStandard();
            }
            else
            {
                calculatedPriceLimit = GetPriceLimit();
            }
            calculatedPriceLimit = calculatedPriceLimit * GetConversionRate();
            calculatedPriceLimit = calculatedPriceLimit + limitAddAmt;
            calculatedPriceLimit = calculatedPriceLimit * (1m - limitDiscount / 100m);
            return this;
        }

        /// <summary>
        /// Save price list, use it after calculate.
        /// </summary>
        /// <param name="priceListVersion">Price list version.</param>
        /// <returns><see langword="true"/>.</returns>
        public bool Save(X_M_PriceList_Version priceListVersion)
        {
            try
            {
                X_M_ProductPrice? productPrice = null;
                if (!owner.isDeleteOld)
                {
                    productPrice = M_PriceList_Create.GetProductPrice(owner.GetCtx(),
                            priceListVersion.M_PriceList_Version_ID,
                            GetProductId(),
                            owner.Get_TrxName());
                }
                if (productPrice is not null)
                {
                    M_PriceList_Create.SetPrices(productPrice,
                            owner.priceList,
                            GetCalculatedPriceList(),
                            GetCalculatedPriceStandard(),
                            GetCalculatedPriceLimit());
                }
                else
                {
                    productPrice = M_PriceList_Create.NewProductPrice(priceListVersion,
                            owner.priceList,
                            GetProductId(),
                            GetCalculatedPriceList(),
                            GetCalculatedPriceStandard(),
                            GetCalculatedPriceLimit());
                }
                //	Save
                productPrice.SaveEx();
            }
            catch (Exception e)
            {
                owner.LogSevere(e.Message);
            }
            return true;
        }

        /// <summary>
        /// Returns the product ID.
        /// </summary>
        /// <returns>The product.</returns>
        public int GetProductId()
        {
            return productId;
        }

        /// <summary>
        /// Returns the discount schema line.
        /// </summary>
        /// <returns>The discount schema line.</returns>
        public MDiscountSchemaLine GetDiscountSchemaLine()
        {
            return discountSchemaLine;
        }

        /// <summary>
        /// Returns the standard price.
        /// </summary>
        /// <returns>The standard price.</returns>
        public decimal GetPriceStandard()
        {
            return priceStandard;
        }

        /// <summary>
        /// Returns the list price.
        /// </summary>
        /// <returns>The list price.</returns>
        public decimal GetPriceList()
        {
            return priceList;
        }

        /// <summary>
        /// Returns the limit price.
        /// </summary>
        /// <returns>The limit price.</returns>
        public decimal GetPriceLimit()
        {
            return priceLimit;
        }

        /// <summary>
        /// Returns the calculated standard price.
        /// </summary>
        /// <returns>The calculated standard price.</returns>
        public decimal GetCalculatedPriceStandard()
        {
            return calculatedPriceStandard;
        }

        /// <summary>
        /// Returns the calculated list price.
        /// </summary>
        /// <returns>The calculated list price.</returns>
        public decimal GetCalculatedPriceList()
        {
            return calculatedPriceList;
        }

        /// <summary>
        /// Returns the calculated limit price.
        /// </summary>
        /// <returns>The calculated limit price.</returns>
        public decimal GetCalculatedPriceLimit()
        {
            return calculatedPriceLimit;
        }

        /// <summary>
        /// Returns the conversion rate.
        /// </summary>
        /// <returns>The conversion rate.</returns>
        public decimal GetConversionRate()
        {
            return conversionRate;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return "ProductCombination [productId=" + productId + ", priceStandard=" + priceStandard + ", priceList="
                    + priceList + ", priceLimit=" + priceLimit + ", discountSchemaLine=" + discountSchemaLine
                    + ", conversionRate=" + conversionRate + ", calculatedPriceStandard=" + calculatedPriceStandard
                    + ", calculatedPriceList=" + calculatedPriceList + ", calculatedPriceLimit=" + calculatedPriceLimit
                    + "]";
        }
    }

    /// <summary>
    /// Logs a severe message through the process logger.
    /// </summary>
    /// <remarks>
    /// Java's inner class writes to the outer <c>log</c> field directly; the port routes that one call through this
    /// private helper so the nested class only uses an ordinary outer member.
    /// </remarks>
    /// <param name="message">Message.</param>
    private void LogSevere(string message)
    {
        log.Severe(message);
    }

    /// <summary>
    /// Throws the process error after prefixing the last logger error, exactly as Java's <c>raiseError</c>.
    /// </summary>
    /// <param name="text">Message.</param>
    /// <param name="sql">SQL text.</param>
    /// <exception cref="AdempiereException">Always.</exception>
    private void RaiseError(string text, string sql)
    {

        // DB.rollback(false, get_TrxName());
        var msg = text;
        var pp = CLogger.RetrieveError();
        if (pp is not null)
        {
            msg = pp.Name + " - ";
        }
        msg += sql;
        throw new AdempiereException(msg);
    }

    /// <summary>
    /// Port of <c>MProductPrice.get(ctx, priceListVersionId, productId, trxName)</c> (the model class is not on disk).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="priceListVersionId">Price list version.</param>
    /// <param name="productId">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The product price, or <see langword="null"/>.</returns>
    private static X_M_ProductPrice? GetProductPrice(IDictionary<string, object?> ctx, int priceListVersionId,
        int productId, string? trxName)
    {
        var whereClause = I_M_ProductPrice.COLUMNNAME_M_PriceList_Version_ID + "=? AND "
                          + I_M_ProductPrice.COLUMNNAME_M_Product_ID + "=?";
        return new Query(ctx, I_M_ProductPrice.Table_Name, whereClause, trxName)
            .SetParameters(priceListVersionId, productId)
            .First<X_M_ProductPrice>();
    }

    /// <summary>
    /// Port of <c>new MProductPrice(priceListVersion, productId, priceList, priceStd, priceLimit)</c> (the model class is
    /// not on disk): sets the client/organization from the version, the two keys and the rounded prices.
    /// </summary>
    /// <param name="priceListVersion">Price list version.</param>
    /// <param name="priceList">Parent price list (the version's price list; Java reads it back through
    /// <c>getM_PriceList_Version().getM_PriceList()</c> from the <c>MPriceList</c> cache).</param>
    /// <param name="productId">Product.</param>
    /// <param name="listPrice">List price.</param>
    /// <param name="stdPrice">Standard price.</param>
    /// <param name="limitPrice">Limit price.</param>
    /// <returns>The new, unsaved product price.</returns>
    private static X_M_ProductPrice NewProductPrice(X_M_PriceList_Version priceListVersion, X_M_PriceList priceList,
        int productId, decimal? listPrice, decimal? stdPrice, decimal? limitPrice)
    {
        var productPrice = new X_M_ProductPrice(priceListVersion.GetCtx(), 0, priceListVersion.Get_TrxName());
        productPrice.SetClientOrg(priceListVersion);
        productPrice.Set_ValueOfColumn(X_M_ProductPrice.COLUMNNAME_M_PriceList_Version_ID,
            priceListVersion.M_PriceList_Version_ID);
        productPrice.Set_ValueOfColumn(X_M_ProductPrice.COLUMNNAME_M_Product_ID, productId);
        SetPrices(productPrice, priceList, listPrice, stdPrice, limitPrice);
        return productPrice;
    }

    /// <summary>
    /// Port of <c>MProductPrice.setPrices(priceList, priceStd, priceLimit)</c> (the model class is not on disk): rounds
    /// each price to the parent price list's precision with HALF_UP, in the same order as Java.
    /// </summary>
    /// <param name="productPrice">Product price to update.</param>
    /// <param name="priceList">Parent price list (the version's price list).</param>
    /// <param name="listPrice">List price.</param>
    /// <param name="stdPrice">Standard price.</param>
    /// <param name="limitPrice">Limit price.</param>
    private static void SetPrices(X_M_ProductPrice productPrice, X_M_PriceList priceList,
        decimal? listPrice, decimal? stdPrice, decimal? limitPrice)
    {
        var pricePrecision = priceList.PricePrecision;
        productPrice.PriceLimit = RoundPrice(limitPrice, pricePrecision);
        productPrice.PriceList = RoundPrice(listPrice, pricePrecision);
        productPrice.PriceStd = RoundPrice(stdPrice, pricePrecision);
    }

    /// <summary>
    /// Port of <c>BigDecimal.setScale(precision, RoundingMode.HALF_UP)</c> on a nullable price.
    /// </summary>
    /// <param name="price">Price, or <see langword="null"/> (Java would throw on null; treated as zero here).</param>
    /// <param name="pricePrecision">Scale.</param>
    /// <returns>The rounded price.</returns>
    private static decimal RoundPrice(decimal? price, int pricePrecision)
    {
        var value = price ?? 0m;
        return pricePrecision is >= 0 and <= 28
            ? Math.Round(value, pricePrecision, MidpointRounding.AwayFromZero)
            : value;
    }
} // M_PriceList_Create
