using System.Data.Common;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Product Price Calculations.
/// Port of <c>org.compiere.model.MProductPricing</c> (932 lines).
/// </summary>
/// <remarks>
/// <para>Placement: the Java class lives in <c>org.compiere.model</c>; it is staged in <c>Compiere.Model.Documents</c>,
/// and <c>ADempiere.Core.csproj</c> currently excludes <c>Compiere/Model/Documents/**</c> from compilation, so this
/// file is staged rather than built.</para>
/// <para>Dependencies: <c>MDiscountSchema</c> (both the integrated <c>Compiere.Model.MDiscountSchema</c> and the copy
/// staged in this folder exist; the nearer namespace wins and they are ports of the same Java class), the price-list
/// closure staged in parallel into this folder (<c>MPriceList</c>, <c>MPriceListVersion</c>, <c>MProductPrice</c>),
/// <see cref="MProduct"/> (ported, <c>Compiere.Model.Product</c>) and <see cref="Trace"/> (ported).
/// <see cref="SetPrecision"/> calls Java's static <c>MPriceList.getPricePrecision(ctx, id)</c> as
/// <c>MPriceList.GetPricePrecision</c>. Price-list and vendor-break rows themselves are read through the same raw SQL
/// as Java (the price-list models are not used for the calculations).</para>
/// <para>Type substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/> (nullable only where the Java field
/// can be <see langword="null"/>: the <c>flatDiscount</c> local); <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>java.util.Properties</c> is not used by this class; <c>PreparedStatement</c>/<c>ResultSet</c>
/// → the provider-neutral <see cref="DB"/> prepared statement and <see cref="DbDataReader"/> with the positional
/// parameters passed to <c>DB.PrepareStatement</c> instead of the individual <c>setInt</c>/<c>setBigDecimal</c> calls;
/// <c>Env.ZERO</c>/<c>Env.ONE</c> → <c>0m</c>/<c>1m</c> (the port's <see cref="Env"/> declares neither constant);
/// <c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/> (house convention);
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>; <c>log.log(Level.SEVERE, sql, e)</c> →
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/> with <see cref="LogLevel.Severe"/>;
/// <c>Trace.printStack()</c> → <see cref="Trace.PrintStack()"/>; Java's instance <c>protected CLogger log</c> → the
/// static <c>Log</c> (the port's convention).</para>
/// <para>BigDecimal semantics: <c>scale()</c> is reproduced by <see cref="DecimalScale"/> (the same probe as
/// <c>MConversionRate</c>) and <c>setScale(n, HALF_UP)</c> by <see cref="Math.Round(decimal, int, MidpointRounding)"/>;
/// the JDBC <c>getBigDecimal(n)</c>/<c>wasNull()</c> pairs and <c>getInt(n)</c>/<c>"Y".equals(getString(n))</c> reads
/// go through the ported <see cref="JdbcRead"/> accessors (with <c>?? 0m</c> for Java's <c>wasNull</c> zero
/// substitution); <c>getDiscount()</c> computes in <see cref="decimal"/> instead of Java's <c>double</c> →
/// <c>new BigDecimal(double)</c> round-trip, so the value is rounded to two decimals without the binary-expansion
/// artefacts of the Java expression.</para>
/// <para>Deviations:</para>
/// <list type="bullet">
/// <item><c>priceList.intValue() != 0</c> is written as <c>decimal.Truncate(priceList) != 0m</c>: the two agree for
/// every price, and the C# cast would throw instead of wrapping outside the <see cref="int"/> range.</item>
/// <item>Java's <c>Boolean found</c> (null = not yet calculated, false = not found) is a <see cref="bool"/>? and is
/// tested with the <c>is false</c> pattern; <c>Boolean.valueOf(calculated)</c> becomes a plain assignment.</item>
/// <item>Java's <c>if (product != null)</c> in <c>setBaseInfo</c> is vacuous (a constructor result is never null) and is
/// written as the two assignments it guards.</item>
/// <item>Java's <c>priceDate.after/before</c> throws on a <see langword="null"/> timestamp; the port's lifted
/// <see cref="DateTime"/>? comparisons treat a null as "not after", and <c>priceDate</c> is initialized to
/// <see cref="DateTime.Now"/> before the loop that reads it, so the difference is unreachable.</item>
/// <item><c>MDiscountSchema.CalculatePrice</c> returns <see cref="decimal"/>?; Java assigns it to a non-null field.
/// The port keeps the previous <c>priceStd</c> when it comes back <see langword="null"/> (Java would store null and
/// fail later in <c>round</c>), which cannot happen for the non-null <c>priceStd</c> passed in.</item>
/// <item>Java's <c>calculatePriceBasedOnBasedPriceListAndProductBreak</c> name typo is preserved.</item>
/// <item>Java's <c>calculateDiscount</c> names its local <c>MDiscountSchema</c> object like the <c>discountSchema</c>
/// field; C# rejects the earlier reference to the field once a same-named local is declared later (CS0844), so the
/// object is <c>discountSchemaModel</c> and the field is written through <c>this</c> as in Java.</item>
/// </list>
/// </remarks>
public class MProductPricing
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProductPricing));

    private int productId;
    private int partnerId;
    private decimal quantity = 1m;
    private bool isSOTrx = true;
    //
    private int priceListId;
    private int priceListVersionId;
    private DateTime? priceDate;
    /// <summary>Precision -1 = no rounding.</summary>
    private int precision = -1;

    private bool calculated;
    private bool vendorBreak;
    private bool useVendorBreak;
    private bool? found;

    private decimal priceList;
    private decimal priceStd;
    private decimal priceLimit;
    private int currencyId;
    private bool isEnforcePriceLimit;
    private int uomId;
    private int productCategoryId;
    private bool discountSchema;
    private bool isTaxIncluded;
    private string? trxName;

    /// <summary>Constructor.</summary>
    /// <param name="productId">Product.</param>
    /// <param name="partnerId">Partner.</param>
    /// <param name="quantity">Quantity.</param>
    /// <param name="isSOTrx">SO or PO.</param>
    [Obsolete("Use the overload with a transaction name")]
    public MProductPricing(int productId, int partnerId,
        decimal? quantity, bool isSOTrx)
        : this(productId, partnerId, quantity, isSOTrx, null)
    {
    }

    /// <summary>Constructor.</summary>
    /// <param name="productId">Product.</param>
    /// <param name="partnerId">Partner.</param>
    /// <param name="quantity">Quantity.</param>
    /// <param name="isSOTrx">SO or PO.</param>
    /// <param name="trxName">Transaction.</param>
    public MProductPricing(int productId, int partnerId,
        decimal? quantity, bool isSOTrx, string? trxName)
    {
        this.productId = productId;
        this.partnerId = partnerId;
        this.trxName = trxName;

        if (quantity is { } qty && qty != 0m) //	Java: quantity != null && Env.ZERO.compareTo(quantity) != 0
        {
            this.quantity = qty;
        }
        this.isSOTrx = isSOTrx;
        var thereAreVendorBreakRecords = DB.GetSQLValue(this.trxName,
            "SELECT count(M_Product_ID) FROM M_ProductPriceVendorBreak WHERE M_Product_ID=? AND (BreakValue > 0 OR C_BPartner_ID=?)",
            this.productId, this.partnerId);
        useVendorBreak = thereAreVendorBreakRecords > 0;
    } //	MProductPricing

    /// <summary>Calculate Price.</summary>
    /// <returns><see langword="true"/> if calculated.</returns>
    public bool CalculatePrice()
    {
        if (productId == 0
            || found is false) //	previously not found
        {
            return false;
        }

        if (useVendorBreak)
        {
            //	Price List Version known - vendor break
            if (!calculated)
            {
                calculated = CalculatePriceBasedOnPriceListVersionAndProductBreak();
                if (calculated)
                {
                    vendorBreak = true;
                }
            }
            //	Price List known - vendor break
            if (!calculated)
            {
                calculated = CalculatePriceBasedOnPriceListAndProductBreak();
                if (calculated)
                {
                    vendorBreak = true;
                }
            }
            if (!calculated)
            {
                calculated = CalculatePriceBasedOnBasedPriceListAndProductBreak();
                if (calculated)
                {
                    vendorBreak = true;
                }
            }
        }

        //	Price List Version known
        if (!calculated)
        {
            calculated = CalculatePriceBasedOnPriceListVersion();
        }
        //	Price List known
        if (!calculated)
        {
            calculated = CalculatePriceBasedOnPriceList();
        }
        //	Base Price List used
        if (!calculated)
        {
            calculated = CalculatePriceBasedOnBasePriceList();
        }
        //	Set UOM, Prod.Category
        if (!calculated)
        {
            SetBaseInfo();
        }
        //	User based Discount
        if (calculated && !vendorBreak)
        {
            CalculateDiscount();
        }
        SetPrecision(); //	from Price List
        //
        found = calculated;
        return calculated;
    } //	calculatePrice

    /// <summary>Calculate Price based on Price List Version.</summary>
    /// <returns><see langword="true"/> if calculated.</returns>
    private bool CalculatePriceBasedOnPriceListVersion()
    {
        if (productId == 0 || priceListVersionId == 0)
        {
            return false;
        }
        //
        const string Sql = "SELECT bomPriceStd(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceStd," //	1
            + " bomPriceList(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceList," //	2
            + " bomPriceLimit(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceLimit," //	3
            + " p.C_UOM_ID,pv.ValidFrom,pl.C_Currency_ID,p.M_Product_Category_ID," //	4..7
            + " pl.EnforcePriceLimit, pl.IsTaxIncluded " // 8..9
            + "FROM M_Product p"
            + " INNER JOIN M_ProductPrice pp ON (p.M_Product_ID=pp.M_Product_ID)"
            + " INNER JOIN  M_PriceList_Version pv ON (pp.M_PriceList_Version_ID=pv.M_PriceList_Version_ID)"
            + " INNER JOIN M_Pricelist pl ON (pv.M_PriceList_ID=pl.M_PriceList_ID) "
            + "WHERE pv.IsActive='Y'"
            + " AND pp.IsActive='Y'"
            + " AND p.M_Product_ID=?" //	#1
            + " AND pv.M_PriceList_Version_ID=?"; //	#2
        calculated = false;
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { productId, priceListVersionId }, trxName);
            using var resultSet = statement.ExecuteReader();
            if (resultSet.Read())
            {
                //	Prices
                priceStd = JdbcRead.GetDecimal(resultSet, 0) ?? 0m; //	Java: getBigDecimal(1); wasNull -> Env.ZERO
                priceList = JdbcRead.GetDecimal(resultSet, 1) ?? 0m; //	Java: getBigDecimal(2); wasNull -> Env.ZERO
                priceLimit = JdbcRead.GetDecimal(resultSet, 2) ?? 0m; //	Java: getBigDecimal(3); wasNull -> Env.ZERO
                //
                uomId = JdbcRead.GetInt(resultSet, 3); //	Java: getInt(4)
                currencyId = JdbcRead.GetInt(resultSet, 5); //	Java: getInt(6)
                productCategoryId = JdbcRead.GetInt(resultSet, 6); //	Java: getInt(7)
                isEnforcePriceLimit = JdbcRead.GetYesNo(resultSet, 7); //	Java: "Y".equals(getString(8))
                isTaxIncluded = JdbcRead.GetYesNo(resultSet, 8); //	Java: "Y".equals(getString(9))
                //
                Log.Fine("M_PriceList_Version_ID=" + priceListVersionId + " - " + priceStd);
                calculated = true;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            calculated = false;
        }

        return calculated;
    } //	calculatePriceBasedOnPriceListVersion

    /// <summary>Calculate Price based on Price List.</summary>
    /// <returns><see langword="true"/> if calculated.</returns>
    private bool CalculatePriceBasedOnPriceList()
    {
        if (productId == 0)
        {
            return false;
        }
        /** **/
        if (priceListId == 0)
        {
            Log.Log(LogLevel.Severe, "No PriceList");
            Trace.PrintStack();
            return false;
        }

        //	Get Prices for Price List
        const string Sql = "SELECT bomPriceStd(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceStd," //	1
            + " bomPriceList(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceList," //	2
            + " bomPriceLimit(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceLimit," //	3
            + " p.C_UOM_ID,pv.ValidFrom,pl.C_Currency_ID,p.M_Product_Category_ID,pl.EnforcePriceLimit " // 4..8
            + "FROM M_Product p"
            + " INNER JOIN M_ProductPrice pp ON (p.M_Product_ID=pp.M_Product_ID)"
            + " INNER JOIN  M_PriceList_Version pv ON (pp.M_PriceList_Version_ID=pv.M_PriceList_Version_ID)"
            + " INNER JOIN M_Pricelist pl ON (pv.M_PriceList_ID=pl.M_PriceList_ID) "
            + "WHERE pv.IsActive='Y'"
            + " AND pp.IsActive='Y'"
            + " AND p.M_Product_ID=?" //	#1
            + " AND pv.M_PriceList_ID=?" //	#2
            + " ORDER BY pv.ValidFrom DESC";
        calculated = false;
        if (priceDate is null)
        {
            priceDate = DateTime.Now;
        }
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { productId, priceListId }, trxName);
            using var resultSet = statement.ExecuteReader();
            while (!calculated && resultSet.Read())
            {
                var priceListDate = JdbcRead.GetTimestamp(resultSet, 4); //	Java: getTimestamp(5)
                //	we have the price list
                //	if order date is after or equal PriceList validFrom
                if (priceListDate is null || priceDate >= priceListDate)
                {
                    //	Prices
                    priceStd = JdbcRead.GetDecimal(resultSet, 0) ?? 0m; //	Java: getBigDecimal(1); wasNull -> Env.ZERO
                    priceList = JdbcRead.GetDecimal(resultSet, 1) ?? 0m; //	Java: getBigDecimal(2); wasNull -> Env.ZERO
                    priceLimit = JdbcRead.GetDecimal(resultSet, 2) ?? 0m; //	Java: getBigDecimal(3); wasNull -> Env.ZERO

                    uomId = JdbcRead.GetInt(resultSet, 3); //	Java: getInt(4)
                    currencyId = JdbcRead.GetInt(resultSet, 5); //	Java: getInt(6)
                    productCategoryId = JdbcRead.GetInt(resultSet, 6); //	Java: getInt(7)
                    isEnforcePriceLimit = JdbcRead.GetYesNo(resultSet, 7); //	Java: "Y".equals(getString(8))

                    Log.Fine("M_PriceList_ID=" + priceListId
                        + "(" + priceListDate + ")" + " - " + priceStd);
                    calculated = true;
                    break;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            calculated = false;
        }

        if (!calculated)
        {
            Log.Finer("Not found (PL)");
        }
        return calculated;
    } //	calculatePriceBasedOnPriceList

    /// <summary>Calculate Price based on Base Price List.</summary>
    /// <returns><see langword="true"/> if calculated.</returns>
    private bool CalculatePriceBasedOnBasePriceList()
    {
        if (productId == 0 || priceListId == 0)
        {
            return false;
        }
        //
        const string Sql = "SELECT bomPriceStd(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceStd," //	1
            + " bomPriceList(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceList," //	2
            + " bomPriceLimit(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceLimit," //	3
            + " p.C_UOM_ID,pv.ValidFrom,pl.C_Currency_ID,p.M_Product_Category_ID," //	4..7
            + " pl.EnforcePriceLimit, pl.IsTaxIncluded " // 8..9
            + "FROM M_Product p"
            + " INNER JOIN M_ProductPrice pp ON (p.M_Product_ID=pp.M_Product_ID)"
            + " INNER JOIN M_PriceList_Version pv ON (pp.M_PriceList_Version_ID=pv.M_PriceList_Version_ID)"
            + " INNER JOIN M_PriceList pl ON (pv.M_PriceList_ID=pl.M_PriceList_ID)"
            + "WHERE pv.IsActive='Y'"
            + " AND pp.IsActive='Y'"
            + " AND p.M_Product_ID=?" //	#1
            + " AND EXISTS (SELECT 1 FROM M_PriceList_Version plv WHERE plv.IsActive='Y' "
            + " AND plv.M_PriceList_ID=? AND pp.M_PriceList_Version_ID=plv.M_PriceList_Version_Base_ID)"
            + " ORDER BY pv.ValidFrom DESC";
        calculated = false;
        if (priceDate is null)
        {
            priceDate = DateTime.Now;
        }
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { productId, priceListVersionId }, trxName);
            using var resultSet = statement.ExecuteReader();
            while (!calculated && resultSet.Read())
            {
                var plDate = JdbcRead.GetTimestamp(resultSet, 4); //	Java: getTimestamp(5)
                //	we have the price list
                //	if order date is after or equal PriceList validFrom
                if (plDate is null || priceDate >= plDate)
                {
                    //	Prices
                    priceStd = JdbcRead.GetDecimal(resultSet, 0) ?? 0m; //	Java: getBigDecimal(1); wasNull -> Env.ZERO
                    priceList = JdbcRead.GetDecimal(resultSet, 1) ?? 0m; //	Java: getBigDecimal(2); wasNull -> Env.ZERO
                    priceLimit = JdbcRead.GetDecimal(resultSet, 2) ?? 0m; //	Java: getBigDecimal(3); wasNull -> Env.ZERO
                    //
                    uomId = JdbcRead.GetInt(resultSet, 3); //	Java: getInt(4)
                    currencyId = JdbcRead.GetInt(resultSet, 5); //	Java: getInt(6)
                    productCategoryId = JdbcRead.GetInt(resultSet, 6); //	Java: getInt(7)
                    isEnforcePriceLimit = JdbcRead.GetYesNo(resultSet, 7); //	Java: "Y".equals(getString(8))
                    isTaxIncluded = JdbcRead.GetYesNo(resultSet, 8); //	Java: "Y".equals(getString(9))
                    //
                    Log.Fine("M_PriceList_ID=" + priceListId
                        + "(" + plDate + ")" + " - " + priceStd);
                    calculated = true;
                    break;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            calculated = false;
        }

        if (!calculated)
        {
            Log.Finer("Not found (BPL)");
        }
        return calculated;
    } //	calculatePriceBasedOnBasePriceList

    /// <summary>Calculate Price based on Price List Version and Vendor Break.</summary>
    /// <returns><see langword="true"/> if calculated.</returns>
    private bool CalculatePriceBasedOnPriceListVersionAndProductBreak()
    {
        if (productId == 0 || priceListVersionId == 0 || !useVendorBreak)
        {
            return false;
        }
        //
        var sql = new System.Text.StringBuilder("SELECT pp.PriceStd,"); //	1
        sql.Append(" pp.PriceList,") //	2
            .Append(" pp.PriceLimit,") //	3
            .Append(" p.C_UOM_ID,pv.ValidFrom,pl.C_Currency_ID,p.M_Product_Category_ID,") //	4..7
            .Append(" pl.EnforcePriceLimit, pl.IsTaxIncluded ") // 8..9
            .Append("FROM M_Product p")
            .Append(" INNER JOIN M_ProductPriceVendorBreak pp ON (p.M_Product_ID=pp.M_Product_ID)")
            .Append(" INNER JOIN  M_PriceList_Version pv ON (pp.M_PriceList_Version_ID=pv.M_PriceList_Version_ID)")
            .Append(" INNER JOIN M_PriceList pl ON (pv.M_PriceList_ID=pl.M_PriceList_ID) ")
            .Append("WHERE pv.IsActive='Y'")
            .Append(" AND pp.IsActive='Y'")
            .Append(" AND p.M_Product_ID=?") //	#1
            .Append(" AND pv.M_PriceList_Version_ID=? AND (pp.C_BPartner_ID=? OR pp.C_BPartner_ID IS NULL) ") //	#2
            .Append(" AND ?>=pp.BreakValue") //  #4
            .Append(" ORDER BY pp.BreakValue DESC, pp.C_BPartner_ID ASC");
        calculated = false;
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(),
                new object?[] { productId, priceListVersionId, partnerId, quantity }, trxName);
            using var resultSet = statement.ExecuteReader();
            if (resultSet.Read())
            {
                //	Prices
                priceStd = JdbcRead.GetDecimal(resultSet, 0) ?? 0m; //	Java: getBigDecimal(1); wasNull -> Env.ZERO
                priceList = JdbcRead.GetDecimal(resultSet, 1) ?? 0m; //	Java: getBigDecimal(2); wasNull -> Env.ZERO
                priceLimit = JdbcRead.GetDecimal(resultSet, 2) ?? 0m; //	Java: getBigDecimal(3); wasNull -> Env.ZERO
                //
                uomId = JdbcRead.GetInt(resultSet, 3); //	Java: getInt(4)
                currencyId = JdbcRead.GetInt(resultSet, 5); //	Java: getInt(6)
                productCategoryId = JdbcRead.GetInt(resultSet, 6); //	Java: getInt(7)
                isEnforcePriceLimit = JdbcRead.GetYesNo(resultSet, 7); //	Java: "Y".equals(getString(8))
                isTaxIncluded = JdbcRead.GetYesNo(resultSet, 8); //	Java: "Y".equals(getString(9))
                //
                Log.Fine("M_PriceList_Version_ID=" + priceListVersionId + " - " + priceStd);
                calculated = true;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), e);
            calculated = false;
        }

        return calculated;
    } //	calculatePriceBasedOnPriceListVersionAndVendorBreak

    /// <summary>Calculate Price based on Price List and Vendor break.</summary>
    /// <returns><see langword="true"/> if calculated.</returns>
    private bool CalculatePriceBasedOnPriceListAndProductBreak()
    {
        if (productId == 0 || !useVendorBreak)
        {
            return false;
        }

        /** **/
        if (priceListId == 0)
        {
            Log.Log(LogLevel.Severe, "No PriceList");
            Trace.PrintStack();
            return false;
        }

        //	Get Prices for Price List
        var sql = new System.Text.StringBuilder("SELECT pp.PriceStd,"); //	1
        sql.Append(" pp.PriceList,") //	2
            .Append(" pp.PriceLimit,") //	3
            .Append(" p.C_UOM_ID,pv.ValidFrom,pl.C_Currency_ID,p.M_Product_Category_ID,pl.EnforcePriceLimit ") // 4..8
            .Append(" FROM M_Product p")
            .Append(" INNER JOIN M_ProductPriceVendorBreak pp ON (p.M_Product_ID=pp.M_Product_ID)")
            .Append(" INNER JOIN  M_PriceList_Version pv ON (pp.M_PriceList_Version_ID=pv.M_PriceList_Version_ID)")
            .Append(" INNER JOIN M_PriceList pl ON (pv.M_PriceList_ID=pl.M_PriceList_ID) ")
            .Append(" WHERE pv.IsActive='Y'")
            .Append(" AND pp.IsActive='Y'")
            .Append(" AND p.M_Product_ID=?") //	#1
            .Append(" AND pv.M_PriceList_ID=? AND (pp.C_BPartner_ID=? OR pp.C_BPartner_ID IS NULL) ") //	#2
            .Append(" AND ?>=pp.BreakValue") //  #4
            .Append(" ORDER BY pv.ValidFrom DESC, pp.BreakValue DESC, pp.C_BPartner_ID ASC");
        calculated = false;
        if (priceDate is null)
        {
            priceDate = DateTime.Now;
        }
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(),
                new object?[] { productId, priceListId, partnerId, quantity }, trxName);
            using var resultSet = statement.ExecuteReader();
            while (!calculated && resultSet.Read())
            {
                var plDate = JdbcRead.GetTimestamp(resultSet, 4); //	Java: getTimestamp(5)
                //	we have the price list
                //	if order date is after or equal PriceList validFrom
                if (plDate is null || priceDate >= plDate)
                {
                    //	Prices
                    priceStd = JdbcRead.GetDecimal(resultSet, 0) ?? 0m; //	Java: getBigDecimal(1); wasNull -> Env.ZERO
                    priceList = JdbcRead.GetDecimal(resultSet, 1) ?? 0m; //	Java: getBigDecimal(2); wasNull -> Env.ZERO
                    priceLimit = JdbcRead.GetDecimal(resultSet, 2) ?? 0m; //	Java: getBigDecimal(3); wasNull -> Env.ZERO
                    //
                    uomId = JdbcRead.GetInt(resultSet, 3); //	Java: getInt(4)
                    currencyId = JdbcRead.GetInt(resultSet, 5); //	Java: getInt(6)
                    productCategoryId = JdbcRead.GetInt(resultSet, 6); //	Java: getInt(7)
                    isEnforcePriceLimit = JdbcRead.GetYesNo(resultSet, 7); //	Java: "Y".equals(getString(8))
                    //
                    Log.Fine("M_PriceList_ID=" + priceListId
                        + "(" + plDate + ")" + " - " + priceStd);
                    calculated = true;
                    break;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), e);
            calculated = false;
        }

        if (!calculated)
        {
            Log.Finer("Not found (PL)");
        }
        return calculated;
    } //	calculatePriceBasedOnPriceListAndVendorBreak

    /// <summary>Calculate Price based on Base Price List and Vendor Break.</summary>
    /// <returns><see langword="true"/> if calculated.</returns>
    private bool CalculatePriceBasedOnBasedPriceListAndProductBreak()
    {
        if (productId == 0 || priceListId == 0 || !useVendorBreak)
        {
            return false;
        }
        //
        var sql = new System.Text.StringBuilder("SELECT pp.PriceStd,"); //	1
        sql.Append(" pp.PriceList,") //	2
            .Append(" pp.PriceLimit,") //	3
            .Append(" p.C_UOM_ID,pv.ValidFrom,pl.C_Currency_ID,p.M_Product_Category_ID,") //	4..7
            .Append(" pl.EnforcePriceLimit, pl.IsTaxIncluded ") // 8..9
            .Append(" FROM M_Product p")
            .Append(" INNER JOIN M_ProductPriceVendorBreak pp ON (p.M_Product_ID=pp.M_Product_ID)")
            .Append(" INNER JOIN M_PriceList_Version pv ON (pp.M_PriceList_Version_ID=pv.M_PriceList_Version_ID)")
            .Append(" INNER JOIN M_PriceList pl ON (pv.M_PriceList_ID=pl.M_PriceList_ID)")
            .Append(" WHERE pv.IsActive='Y'")
            .Append(" AND pp.IsActive='Y'")
            .Append(" AND p.M_Product_ID=?") //	#1
            .Append(" AND EXISTS (SELECT 1 FROM M_PriceList_Version plv WHERE plv.IsActive='Y' ")
            .Append(" AND plv.M_PriceList_ID=? AND pp.M_PriceList_Version_ID=plv.M_PriceList_Version_Base_ID) AND (pp.C_BPartner_ID=? OR pp.C_BPartner_ID IS NULL)")
            .Append(" AND ?>=pp.BreakValue") //  #4
            .Append(" ORDER BY pv.ValidFrom DESC, BreakValue DESC");

        calculated = false;
        if (priceDate is null)
        {
            priceDate = DateTime.Now;
        }
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(),
                new object?[] { productId, priceListId, partnerId, quantity }, trxName);
            using var resultSet = statement.ExecuteReader();
            while (!calculated && resultSet.Read())
            {
                var plDate = JdbcRead.GetTimestamp(resultSet, 4); //	Java: getTimestamp(5)
                //	we have the price list
                //	if order date is after or equal PriceList validFrom
                if (plDate is null || priceDate >= plDate)
                {
                    //	Prices
                    priceStd = JdbcRead.GetDecimal(resultSet, 0) ?? 0m; //	Java: getBigDecimal(1); wasNull -> Env.ZERO
                    priceList = JdbcRead.GetDecimal(resultSet, 1) ?? 0m; //	Java: getBigDecimal(2); wasNull -> Env.ZERO
                    priceLimit = JdbcRead.GetDecimal(resultSet, 2) ?? 0m; //	Java: getBigDecimal(3); wasNull -> Env.ZERO
                    //
                    uomId = JdbcRead.GetInt(resultSet, 3); //	Java: getInt(4)
                    currencyId = JdbcRead.GetInt(resultSet, 5); //	Java: getInt(6)
                    productCategoryId = JdbcRead.GetInt(resultSet, 6); //	Java: getInt(7)
                    isEnforcePriceLimit = JdbcRead.GetYesNo(resultSet, 7); //	Java: "Y".equals(getString(8))
                    isTaxIncluded = JdbcRead.GetYesNo(resultSet, 8); //	Java: "Y".equals(getString(9))
                    //
                    Log.Fine("M_PriceList_ID=" + priceListId
                        + "(" + plDate + ")" + " - " + priceStd);
                    calculated = true;
                    break;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), e);
            calculated = false;
        }

        if (!calculated)
        {
            Log.Finer("Not found (BPL)");
        }
        return calculated;
    } //	calculatePriceBasedOnBasePriceListAndVendorBreak

    /// <summary>Set Base Info (UOM).</summary>
    private void SetBaseInfo()
    {
        if (productId == 0)
        {
            return;
        }

        // Java's "if (product != null)" is vacuous: the constructor result is never null.
        var product = new MProduct(Env.GetCtx(), productId, trxName);
        uomId = product.C_UOM_ID;
        productCategoryId = product.M_Product_Category_ID;
    } //	setBaseInfo

    /// <summary>Is Tax Included.</summary>
    /// <returns>Tax included.</returns>
    public bool IsTaxIncluded()
    {
        return isTaxIncluded;
    } //	isTaxIncluded

    /**************************************************************************
     * 	Calculate (Business Partner) Discount
     */
    private void CalculateDiscount()
    {
        discountSchema = false;
        if (partnerId == 0 || productId == 0)
        {
            return;
        }

        var discountSchemaId = 0;
        decimal? flatDiscount = null;
        const string Sql = "SELECT COALESCE(p.M_DiscountSchema_ID,g.M_DiscountSchema_ID),"
            + " COALESCE(p.PO_DiscountSchema_ID,g.PO_DiscountSchema_ID), p.FlatDiscount "
            + "FROM C_BPartner p"
            + " INNER JOIN C_BP_Group g ON (p.C_BP_Group_ID=g.C_BP_Group_ID) "
            + "WHERE p.C_BPartner_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { partnerId }, trxName);
            using var rs = statement.ExecuteReader();
            if (rs.Read())
            {
                discountSchemaId = JdbcRead.GetInt(rs, isSOTrx ? 0 : 1); //	Java: getInt(isSOTrx ? 1 : 2)
                flatDiscount = JdbcRead.GetDecimal(rs, 2); //	Java: getBigDecimal(3); a null becomes Env.ZERO below
                if (flatDiscount is null)
                {
                    flatDiscount = 0m;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        //	No Discount Schema
        if (discountSchemaId == 0)
        {
            return;
        }

        // Java names this local like the field; C# forbids referring to the field before a same-named local is
        // declared (CS0844), so the model object carries a distinct name.
        var discountSchemaModel = new MDiscountSchema(Env.GetCtx(), discountSchemaId, trxName); //	not correct
        if (discountSchemaModel.GetID() == 0)
        {
            return;
        }
        //
        this.discountSchema = true;
        priceStd = discountSchemaModel.CalculatePrice(quantity, priceStd, productId, productCategoryId, flatDiscount)
                   ?? priceStd;
    } //	calculateDiscount

    /**************************************************************************
     * 	Calculate Discount Percentage based on Standard/List Price
     * 	@return Discount
     */

    /// <summary>Calculate Discount Percentage based on Standard/List Price.</summary>
    /// <returns>Discount.</returns>
    public decimal GetDiscount()
    {
        var discount = 0m;
        if (decimal.Truncate(priceList) != 0m) //	Java: priceList.intValue() != 0
        {
            discount = (priceList - priceStd) / priceList * 100.0m;
        }
        if (DecimalScale(discount) > 2)
        {
            discount = Math.Round(discount, 2, MidpointRounding.AwayFromZero);
        }
        return discount;
    } //	getDiscount

    /**************************************************************************
     * 	Get Product ID
     *	@return id
     */

    /// <summary>Get Product ID.</summary>
    /// <returns>Id.</returns>
    public int GetM_Product_ID()
    {
        return productId;
    }

    /// <summary>Get PriceList ID.</summary>
    /// <returns>Price list id.</returns>
    public int GetM_PriceList_ID()
    {
        return priceListId;
    } //	getM_PriceList_ID

    /// <summary>Set PriceList.</summary>
    /// <param name="mPriceListId">Price list id.</param>
    public void SetM_PriceList_ID(int mPriceListId)
    {
        priceListId = mPriceListId;
        calculated = false;
    } //	setM_PriceList_ID

    /// <summary>Get PriceList Version.</summary>
    /// <returns>Price list version id.</returns>
    public int GetM_PriceList_Version_ID()
    {
        return priceListVersionId;
    } //	getM_PriceList_Version_ID

    /// <summary>Set PriceList Version.</summary>
    /// <param name="mPriceListVersionId">Price list version id.</param>
    public void SetM_PriceList_Version_ID(int mPriceListVersionId)
    {
        priceListVersionId = mPriceListVersionId;
        calculated = false;
    } //	setM_PriceList_Version_ID

    /// <summary>Get Price Date.</summary>
    /// <returns>Date.</returns>
    public DateTime? GetPriceDate()
    {
        return priceDate;
    } //	getPriceDate

    /// <summary>Set Price Date.</summary>
    /// <param name="priceDate">Date.</param>
    public void SetPriceDate(DateTime? priceDate)
    {
        this.priceDate = priceDate;
        calculated = false;
    } //	setPriceDate

    /// <summary>Set Precision.</summary>
    private void SetPrecision()
    {
        if (priceListId != 0)
        {
            precision = MPriceList.GetPricePrecision(Env.GetCtx(), GetM_PriceList_ID());
        }
    } //	setPrecision

    /// <summary>Get Precision.</summary>
    /// <returns>Precision - -1 = no rounding.</returns>
    public int GetPrecision()
    {
        return precision;
    } //	getPrecision

    /// <summary>Round.</summary>
    /// <param name="price">Number.</param>
    /// <returns>Rounded number.</returns>
    private decimal Round(decimal price)
    {
        if (precision >= 0 //	-1 = no rounding
            && DecimalScale(price) > precision)
        {
            return Math.Round(price, precision, MidpointRounding.AwayFromZero);
        }
        return price;
    } //	round

    /**************************************************************************
     * 	Get C_UOM_ID
     *	@return uom
     */

    /// <summary>Get C_UOM_ID.</summary>
    /// <returns>UOM.</returns>
    public int GetC_UOM_ID()
    {
        if (!calculated)
        {
            CalculatePrice();
        }
        return uomId;
    }

    /// <summary>Get Price List.</summary>
    /// <returns>List price.</returns>
    public decimal GetPriceList()
    {
        if (!calculated)
        {
            CalculatePrice();
        }
        return Round(priceList);
    }

    /// <summary>Get Price Std.</summary>
    /// <returns>Standard price.</returns>
    public decimal GetPriceStd()
    {
        if (!calculated)
        {
            CalculatePrice();
        }
        return Round(priceStd);
    }

    /// <summary>Get Price Limit.</summary>
    /// <returns>Limit price.</returns>
    public decimal GetPriceLimit()
    {
        if (!calculated)
        {
            CalculatePrice();
        }
        return Round(priceLimit);
    }

    /// <summary>Get Price List Currency.</summary>
    /// <returns>Currency.</returns>
    public int GetC_Currency_ID()
    {
        if (!calculated)
        {
            CalculatePrice();
        }
        return currencyId;
    }

    /// <summary>Is Price List enforced?</summary>
    /// <returns>Enforce limit.</returns>
    public bool IsEnforcePriceLimit()
    {
        if (!calculated)
        {
            CalculatePrice();
        }
        return isEnforcePriceLimit;
    } //	isEnforcePriceLimit

    /// <summary>Is a DiscountSchema active?</summary>
    /// <returns>Active Discount Schema.</returns>
    public bool IsDiscountSchema()
    {
        return discountSchema || useVendorBreak;
    } //	isDiscountSchema

    /// <summary>Is the Price Calculated (i.e. found)?</summary>
    /// <returns>Calculated.</returns>
    public bool IsCalculated()
    {
        return calculated;
    } //	isCalculated

    /// <summary>Returns the scale (digits after the decimal point) of a <see cref="decimal"/>, Java's <c>BigDecimal.scale()</c>.</summary>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
} //	MProductPrice
