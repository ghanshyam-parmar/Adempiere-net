using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Engine;
using Compiere.Model.Acct.Core;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Cost;

/// <summary>
/// Product Cost Model. Summarizes info in <c>M_Cost</c>.
/// Port of <c>org.compiere.model.ProductCost</c> (706 lines).
/// </summary>
/// <remarks>
/// <para><b>Placement.</b> The Java class lives in <c>org.compiere.model</c>; this file is staged in
/// <c>Compiere.Model.Cost</c> (next to <see cref="MCost"/>, <see cref="MCostDetail"/> and
/// <see cref="MConversionRate"/>) because <c>Compiere.Acct.Post.DocLine</c> references it through
/// <c>using ProductCost = Compiere.Model.Cost.ProductCost</c>. <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage2/**</c> from compilation, so the file is staged rather than built next to its consumers.</para>
/// <para><b>Public surface (the complete Java API of the file):</b></para>
/// <list type="bullet">
/// <item><description><c>ProductCost(Properties ctx, int productId, int attributeSetInstanceId, String trxName)</c> →
/// <see cref="ProductCost(IDictionary{string, object?}, int, int, string?)"/> — the constructor Java's
/// <c>DocLine.getProductCost()</c> uses.</description></item>
/// <item><description><c>MProduct getProduct()</c> → <see cref="GetProduct"/>.</description></item>
/// <item><description><c>boolean isService()</c> → <see cref="IsService"/>.</description></item>
/// <item><description><c>void setQty(BigDecimal)</c> / <c>void setQty(BigDecimal, int)</c> →
/// <see cref="SetQty(decimal?)"/> and <see cref="SetQty(decimal?, int)"/>.</description></item>
/// <item><description>The 23 <c>ACCTTYPE_P_*</c> constants (revenue through average cost variance).</description></item>
/// <item><description><c>MAccount getAccount(int, MAcctSchema)</c> / <c>getAccount(int, MAcctSchema, int)</c> →
/// <see cref="GetAccount(int, MAcctSchema)"/> and <see cref="GetAccount(int, MAcctSchema, int)"/>.</description></item>
/// <item><description><c>MAccount getAccountDefault(int, MAcctSchema)</c> / <c>getAccountDefault(int, MAcctSchema,
/// int)</c> → <see cref="GetAccountDefault(int, MAcctSchema)"/> and
/// <see cref="GetAccountDefault(int, MAcctSchema, int)"/>.</description></item>
/// <item><description><c>List&lt;CostComponent&gt; getProductCostsLayers(I_M_Cost, int, boolean)</c> →
/// <see cref="GetProductCostsLayers"/>.</description></item>
/// <item><description><c>String toString()</c> → <see cref="ToString"/>.</description></item>
/// <item><description>The private Java helpers <c>getProductItemCostOld</c>, <c>updateCostsOld</c>,
/// <c>getPriceList</c> and <c>getPOCost</c> are ported one-for-one as <see cref="GetProductItemCostOld"/>,
/// <see cref="UpdateCostsOld"/>, <see cref="GetPriceList"/> and <see cref="GetPOCost"/> (the last three are only
/// reached from the first, exactly as in Java).</description></item>
/// <item><description>Accounting-batch compatibility surface (not in the 706-line Java file, see the gap list below):
/// <see cref="ProductCost(PO, MAcctSchema, int, string?)"/>, <see cref="GetAccount(int)"/> and
/// <see cref="GetAccountDefault(int)"/> — the newer Adempiere <c>ProductCost(PO, MAcctSchema, int, String)</c>
/// contract that the accounting batch declares.</description></item>
/// </list>
/// <para><b>Type substitutions.</b> <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.PreparedStatement</c>/<c>java.sql.ResultSet</c> → <see cref="SqlStatement"/> /
/// <see cref="DbDataReader"/> obtained from <c>DB.PrepareStatement(sql, parameters, trxName)</c>;
/// <c>java.sql.SQLException</c> → <see cref="Exception"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>java.util.List</c> → <c>List&lt;T&gt;</c>; <c>Env.ZERO</c> → <c>0m</c> (the port's <c>Env</c> declares no
/// <c>ZERO</c>); <c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>; <c>DB.close(rs, pstmt)</c> in a
/// <c>finally</c> block → <see cref="SqlStatement"/> and reader <c>using</c> declarations (the port's
/// <c>SqlStatement</c> and <see cref="DbDataReader"/> are <see cref="IDisposable"/>).</para>
/// <para><b>Gaps, omissions and deviations.</b></para>
/// <list type="bullet">
/// <item><description>Java lines 386-421 are a <em>commented-out</em> <c>getProductCosts(MAcctSchema, int, int,
/// String, int, boolean)</c>; it is dead in Java (and its body calls the <c>MClient</c> beta-function branch plus
/// <c>MCost.getCurrentCost</c>, which is <see langword="private"/> in the ported <see cref="MCost"/>). It is therefore
/// not ported — there is no live <c>getProductCosts</c> member in this Java class; only
/// <see cref="GetProductCostsLayers"/> exists. The <c>getCost</c>/<c>getCostStd</c>/<c>getCostAverage</c> members
/// reported for other Adempiere forks do not exist in this 706-line file either, and Java's <c>ProductCost</c> is not a
/// <see cref="PO"/>, so it has no <c>beforeSave</c> and no generated column accessors.</description></item>
/// <item><description><c>DocLine.getProductCost()</c> instantiates the <em>four-argument context constructor</em> in this
/// repository's Java file; the accounting-batch contract additionally names
/// <c>ProductCost(PO po, MAcctSchema as, int AD_Org_ID, String trxName)</c>, which belongs to the newer Adempiere API.
/// Both constructors are supplied. The PO one delegates to the context constructor (reading
/// <c>M_Product_ID</c>/<c>M_AttributeSetInstance_ID</c> from the persistent object, as the newer Java implementation
/// does) and remembers the schema/organization so that <see cref="GetAccount(int)"/> and
/// <see cref="GetAccountDefault(int)"/> can resolve accounts exactly as <c>getAccount(acctType, as, AD_Org_ID)</c>
/// would. The context constructor leaves them unset; those two overloads then return <see langword="null"/> instead of
/// passing a <see langword="null"/> schema on.</description></item>
/// <item><description>Java's <c>getProductCostsLayers(I_M_Cost, int, boolean)</c> takes the generated interface and
/// casts to <c>MCost</c>. The port's generated <c>X_M_Cost</c> does not implement the generated <c>I_M_Cost</c>
/// interface (it derives from <see cref="PO"/> only), so the cast would not compile; the parameter is
/// <see cref="MCost"/> directly. Every Java caller passes an <c>MCost</c> record
/// (<c>(MCost) cost</c>), so the call contract is unchanged.</description></item>
/// <item><description><c>BigDecimal.equals(BigDecimal)</c> compared against <c>Env.ZERO</c> is replaced with
/// <c>== 0m</c> / <c>!= 0m</c>. Java's <c>equals</c> is scale-sensitive (<c>0.00</c> is not <c>0</c>); the port compares
/// numerically, as the rest of the port does. The comparisons are always guarded by a preceding
/// <see langword="null"/> check, so no nullable value is dereferenced.</description></item>
/// <item><description>Java locals <c>PriceList</c>/<c>PricePO</c>/<c>PriceLastPO</c> in <c>getPOCost</c> are renamed to
/// conventional camel case; behaviour is unchanged. Java's <c>BigDecimal</c> text inside the
/// <c>UPDATE M_Product_Costing</c> statement is rendered with
/// <see cref="CultureInfo.InvariantCulture"/> so the SQL literal always uses a period (Java's
/// <c>BigDecimal.toString</c>), never a culture-specific separator.</description></item>
/// <item><description><c>ResultSet.getInt(int)</c> is 1-based while <see cref="DbDataReader"/> is 0-based; the private
/// <see cref="GetInt"/> and <see cref="GetBigDecimal"/> helpers take the Java 1-based ordinal and also reproduce JDBC
/// coercion (NULL → 0 / <see langword="null"/>, any numeric column type converted), because ADO.NET's
/// <c>GetInt32</c>/<c>GetDecimal</c> throw for a <c>numeric</c> column. This is the same reasoning documented by
/// <see cref="MCost"/>'s reader helpers.</description></item>
/// <item><description><c>StringBuilder.Append(object)</c> of a <see langword="null"/> prints empty text in .NET but
/// <c>"null"</c> in Java, so <see cref="ToString"/> renders a <see langword="null"/> quantity as <c>"null"</c>
/// explicitly.</description></item>
/// <item><description>The untranslatable Java <c>serialVersionUID</c> is absent, and no member is left unused: the
/// deprecated-costing chain (<see cref="GetProductItemCostOld"/> → <see cref="UpdateCostsOld"/> /
/// <see cref="GetPriceList"/> / <see cref="GetPOCost"/>) is unreachable from the public API in Java too (only the
/// commented-out overload calls it) and is kept for line-for-line fidelity.</description></item>
/// </list>
/// </remarks>
public class ProductCost
{
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="productId">Product.</param>
    /// <param name="attributeSetInstanceId">Attribute set instance (ASI).</param>
    /// <param name="trxName">Transaction.</param>
    public ProductCost(IDictionary<string, object?> ctx, int productId, int attributeSetInstanceId,
        string? trxName)
    {
        m_productId = productId;
        if (m_productId != 0)
        {
            m_product = MProduct.Get(ctx, m_productId);
        }

        m_attributeSetInstanceId = attributeSetInstanceId;
        m_trxName = trxName;
    } //	ProductCost

    /// <summary>
    /// Constructor for a document line (newer Adempiere API, required by the accounting batch).
    /// </summary>
    /// <param name="po">Persistent object the product and attribute set instance are read from.</param>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="AD_Org_ID">Organization.</param>
    /// <param name="trxName">Transaction.</param>
    /// <remarks>
    /// Delegates to <see cref="ProductCost(IDictionary{string, object?}, int, int, string?)"/> with
    /// <c>po.get_ValueAsInt("M_Product_ID")</c> / <c>po.get_ValueAsInt("M_AttributeSetInstance_ID")</c> and keeps
    /// <paramref name="as_"/> / <paramref name="AD_Org_ID"/> for the no-schema-overload
    /// <see cref="GetAccount(int)"/> and <see cref="GetAccountDefault(int)"/>.
    /// </remarks>
    public ProductCost(PO po, MAcctSchema as_, int AD_Org_ID, string? trxName)
        : this(po.GetCtx(),
            po.Get_ValueAsInt(po.GetColumnIndex("M_Product_ID")),
            po.Get_ValueAsInt(po.GetColumnIndex("M_AttributeSetInstance_ID")),
            trxName)
    {
        m_acctSchema = as_;
        m_AD_Org_ID = AD_Org_ID;
    } //	ProductCost

    /// <summary>The ID.</summary>
    private int m_productId;

    /// <summary>ASI.</summary>
    private int m_attributeSetInstanceId;

    /// <summary>The Product.</summary>
    private MProduct? m_product;

    /// <summary>Transaction.</summary>
    private string? m_trxName;

    private int m_uomId;
    private decimal? m_quantity = 0m; //	Java: Env.ZERO

    /// <summary>Accounting schema of the PO constructor (newer API only).</summary>
    private readonly MAcctSchema? m_acctSchema;

    /// <summary>Organization of the PO constructor (newer API only).</summary>
    private readonly int m_AD_Org_ID;

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(ProductCost));

    /// <summary>
    /// Returns the decimal at the 1-based <paramref name="ordinal"/>, or <see langword="null"/> (JDBC
    /// <c>getBigDecimal</c>).
    /// </summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">1-based column ordinal, as in the Java source.</param>
    /// <returns>The value converted to <see cref="decimal"/>, or <see langword="null"/> for SQL NULL.</returns>
    /// <remarks>
    /// JDBC <c>getBigDecimal</c> converts any numeric column type; ADO.NET <c>GetDecimal</c> throws for an integer
    /// column, so the value is fetched with <see cref="DbDataReader.GetValue(int)"/> and converted the way JDBC would.
    /// </remarks>
    private static decimal? GetBigDecimal(DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal - 1)
            ? null
            : Convert.ToDecimal(reader.GetValue(ordinal - 1), CultureInfo.InvariantCulture);

    /// <summary>Returns the integer at the 1-based <paramref name="ordinal"/>, or 0 for NULL (JDBC <c>getInt</c>).</summary>
    /// <param name="reader">Reader positioned on a row.</param>
    /// <param name="ordinal">1-based column ordinal, as in the Java source.</param>
    /// <returns>The integer, or 0 for SQL NULL.</returns>
    private static int GetInt(DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal - 1)
            ? 0
            : Convert.ToInt32(reader.GetValue(ordinal - 1), CultureInfo.InvariantCulture);

    /// <summary>
    /// Get Product.
    /// </summary>
    /// <returns>Product might be <see langword="null"/>.</returns>
    public MProduct? GetProduct()
    {
        return m_product;
    } //  getProduct

    /// <summary>
    /// Is this a Service.
    /// </summary>
    /// <returns><see langword="true"/> if service.</returns>
    public bool IsService()
    {
        if (m_product is not null)
        {
            return m_product.IsService();
        }

        return false;
    } //	isService

    /// <summary>
    /// Set Quantity in Storage UOM.
    /// </summary>
    /// <param name="qty">Quantity.</param>
    public void SetQty(decimal? qty)
    {
        m_quantity = qty;
    } //  setQty

    /// <summary>
    /// Set Quantity in UOM.
    /// </summary>
    /// <param name="qty">Quantity.</param>
    /// <param name="uomId">UOM.</param>
    public void SetQty(decimal? qty, int uomId)
    {
        m_quantity = MUOMConversion.Convert(uomId, m_uomId, qty, true); //  StdPrecision
        if (qty is not null && m_quantity is null) //  conversion error
        {
            s_log.Severe("Conversion error - set to " + qty);
            m_quantity = qty;
        }
        else
        {
            m_uomId = uomId;
        }
    } //  setQty

    /// <summary>Product Revenue Acct.</summary>
    public const int ACCTTYPE_P_Revenue = 1;

    /// <summary>Product Expense Acct.</summary>
    public const int ACCTTYPE_P_Expense = 2;

    /// <summary>Product Asset Acct.</summary>
    public const int ACCTTYPE_P_Asset = 3;

    /// <summary>Product COGS Acct.</summary>
    public const int ACCTTYPE_P_Cogs = 4;

    /// <summary>Purchase Price Variance.</summary>
    public const int ACCTTYPE_P_PPV = 5;

    /// <summary>Invoice Price Variance.</summary>
    public const int ACCTTYPE_P_IPV = 6;

    /// <summary>Trade Discount Revenue.</summary>
    public const int ACCTTYPE_P_TDiscountRec = 7;

    /// <summary>Trade Discount Costs.</summary>
    public const int ACCTTYPE_P_TDiscountGrant = 8;

    /// <summary>Cost Adjustment.</summary>
    public const int ACCTTYPE_P_CostAdjustment = 9;

    /// <summary>Inventory Clearing.</summary>
    public const int ACCTTYPE_P_InventoryClearing = 10;

    /// <summary>Work in Process.</summary>
    public const int ACCTTYPE_P_WorkInProcess = 11;

    /// <summary>Method Change Variance.</summary>
    public const int ACCTTYPE_P_MethodChangeVariance = 12;

    /// <summary>Material Usage Variance.</summary>
    public const int ACCTTYPE_P_UsageVariance = 13;

    /// <summary>Material Rate Variance.</summary>
    public const int ACCTTYPE_P_RateVariance = 14;

    /// <summary>Mix Variance.</summary>
    public const int ACCTTYPE_P_MixVariance = 15;

    /// <summary>Floor Stock.</summary>
    public const int ACCTTYPE_P_FloorStock = 16;

    /// <summary>Cost Production.</summary>
    public const int ACCTTYPE_P_CostOfProduction = 17;

    /// <summary>Labor.</summary>
    public const int ACCTTYPE_P_Labor = 18;

    /// <summary>Burden.</summary>
    public const int ACCTTYPE_P_Burden = 19;

    /// <summary>Outside Processing.</summary>
    public const int ACCTTYPE_P_OutsideProcessing = 20;

    /// <summary>Outside Overhead.</summary>
    public const int ACCTTYPE_P_Overhead = 21;

    /// <summary>Scrap.</summary>
    public const int ACCTTYPE_P_Scrap = 22;

    /// <summary>Average Cost Variance.</summary>
    public const int ACCTTYPE_P_AverageCostVariance = 23;

    /// <summary>
    /// Line Account from Product.
    /// </summary>
    /// <param name="acctType">See <c>ACCTTYPE_*</c> (1..23).</param>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <returns>Requested Product Account.</returns>
    public MAccount? GetAccount(int acctType, MAcctSchema acctSchema)
    {
        if (acctType < 1 || acctType > 23)
        {
            return null;
        }

        //  No Product - get Default from Product Category
        if (m_productId == 0)
        {
            return GetAccountDefault(acctType, acctSchema);
        }

        const string sql = "SELECT P_Revenue_Acct, P_Expense_Acct, P_Asset_Acct, P_Cogs_Acct, " //	1..4
                           + "P_PurchasePriceVariance_Acct, P_InvoicePriceVariance_Acct, " //	5..6
                           + "P_TradeDiscountRec_Acct, P_TradeDiscountGrant_Acct," //	7..8
                           + "P_CostAdjustment_Acct, P_InventoryClearing_Acct," //	9..10
                           + "P_WIP_Acct,P_MethodChangeVariance_Acct,P_UsageVariance_Acct," //  11.12.13
                           + "P_RateVariance_Acct,P_MixVariance_Acct,P_FloorStock_Acct," //  14.15.16
                           + "P_CostOfProduction_Acct,P_Labor_Acct,P_Burden_Acct,P_OutsideProcessing_Acct," //  17.18,19,20
                           + "P_Overhead_Acct,P_Scrap_Acct,P_AverageCostVariance_Acct " //  21,23
                           + "FROM M_Product_Acct "
                           + "WHERE M_Product_ID=? AND C_AcctSchema_ID=?";
        //
        var validCombinationId = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_productId, acctSchema.C_AcctSchema_ID], m_trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                validCombinationId = GetInt(rs, acctType);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (validCombinationId == 0)
        {
            return null;
        }

        return MAccount.GetValidCombination(acctSchema.GetCtx(), validCombinationId, m_trxName);
    } //  getAccount

    /// <summary>
    /// Line Account from Product.
    /// </summary>
    /// <param name="acctType">See <c>ACCTTYPE_*</c> (1..22).</param>
    /// <param name="acctSchema">Accounting Schema.</param>
    /// <param name="orgId">Organization.</param>
    /// <returns>Requested Product Account.</returns>
    public MAccount? GetAccount(int acctType, MAcctSchema acctSchema, int orgId)
    {
        if (acctType < 1 || acctType > 22)
        {
            return null;
        }

        //  No Product - get Default from Product Category
        if (m_productId == 0)
        {
            return GetAccountDefault(acctType, acctSchema, orgId);
        }

        const string sql = "SELECT P_Revenue_Acct, P_Expense_Acct, P_Asset_Acct, P_Cogs_Acct, " //	1..4
                           + "P_PurchasePriceVariance_Acct, P_InvoicePriceVariance_Acct, " //	5..6
                           + "P_TradeDiscountRec_Acct, P_TradeDiscountGrant_Acct," //	7..8
                           + "P_CostAdjustment_Acct, P_InventoryClearing_Acct," //	9..10
                           + "P_WIP_Acct,P_MethodChangeVariance_Acct,P_UsageVariance_Acct," //  11.12.13
                           + "P_RateVariance_Acct,P_MixVariance_Acct,P_FloorStock_Acct," //  14.15.16
                           + "P_CostOfProduction_Acct,P_Labor_Acct,P_Burden_Acct,P_OutsideProcessing_Acct," //  17.18,19,20
                           + "P_Overhead_Acct,P_Scrap_Acct " //  21,22
                           + "FROM M_Product_Acct "
                           + "WHERE M_Product_ID=? AND C_AcctSchema_ID=? AND (AD_Org_ID=? OR AD_Org_ID=0) ORDER BY AD_Org_ID DESC";
        //
        var validCombinationId = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                [m_productId, acctSchema.C_AcctSchema_ID, orgId], m_trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                validCombinationId = GetInt(rs, acctType);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (validCombinationId == 0)
        {
            return null;
        }

        return MAccount.GetValidCombination(acctSchema.GetCtx(), validCombinationId, m_trxName);
    } //  getAccount

    /// <summary>
    /// Account from Default Product Category.
    /// </summary>
    /// <param name="acctType">See <c>ACCTTYPE_*</c> (1..23).</param>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <returns>Requested Product Account.</returns>
    public MAccount? GetAccountDefault(int acctType, MAcctSchema acctSchema)
    {
        if (acctType < 1 || acctType > 23)
        {
            return null;
        }

        const string sql = "SELECT P_Revenue_Acct, P_Expense_Acct, P_Asset_Acct, P_Cogs_Acct, "
                           + "P_PurchasePriceVariance_Acct, P_InvoicePriceVariance_Acct, "
                           + "P_TradeDiscountRec_Acct, P_TradeDiscountGrant_Acct, "
                           + "P_CostAdjustment_Acct, P_InventoryClearing_Acct, "
                           + "P_WIP_Acct,P_MethodChangeVariance_Acct,P_UsageVariance_Acct," //  11.12.13
                           + "P_RateVariance_Acct,P_MixVariance_Acct,P_FloorStock_Acct," //  14.15.16
                           + "P_CostOfProduction_Acct,P_Labor_Acct,P_Burden_Acct,P_OutsideProcessing_Acct," //  17.18,19,20
                           + "P_Overhead_Acct,P_Scrap_Acct,P_AverageCostVariance_Acct " //  21,23
                           + "FROM M_Product_Category pc, M_Product_Category_Acct pca "
                           + "WHERE pc.M_Product_Category_ID=pca.M_Product_Category_ID"
                           + " AND pca.C_AcctSchema_ID=? "
                           + "ORDER BY pc.IsDefault DESC, pc.Created";
        //
        var validCombinationId = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [acctSchema.C_AcctSchema_ID], m_trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                validCombinationId = GetInt(rs, acctType);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (validCombinationId == 0)
        {
            return null;
        }

        return MAccount.GetValidCombination(acctSchema.GetCtx(), validCombinationId, m_trxName);
    } //  getAccountDefault

    /// <summary>
    /// Account from Default Product Category.
    /// </summary>
    /// <param name="acctType">See <c>ACCTTYPE_*</c> (1..22).</param>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <param name="orgId">Organization.</param>
    /// <returns>Requested Product Account.</returns>
    public MAccount? GetAccountDefault(int acctType, MAcctSchema acctSchema, int orgId)
    {
        if (acctType < 1 || acctType > 22)
        {
            return null;
        }

        const string sql = "SELECT P_Revenue_Acct, P_Expense_Acct, P_Asset_Acct, P_Cogs_Acct, "
                           + "P_PurchasePriceVariance_Acct, P_InvoicePriceVariance_Acct, "
                           + "P_TradeDiscountRec_Acct, P_TradeDiscountGrant_Acct, "
                           + "P_CostAdjustment_Acct, P_InventoryClearing_Acct, "
                           + "P_WIP_Acct,P_MethodChangeVariance_Acct,P_UsageVariance_Acct," //  11.12.13
                           + "P_RateVariance_Acct,P_MixVariance_Acct,P_FloorStock_Acct," //  14.15.16
                           + "P_CostOfProduction_Acct,P_Labor_Acct,P_Burden_Acct,P_OutsideProcessing_Acct," //  17.18,19,20
                           + "P_Overhead_Acct,P_Scrap_Acct " //  21,22
                           + "FROM M_Product_Category pc, M_Product_Category_Acct pca "
                           + "WHERE pc.M_Product_Category_ID=pca.M_Product_Category_ID"
                           + " AND pca.C_AcctSchema_ID=? AND (pca.AD_Org_ID=? OR pca.AD_Org_ID=0)"
                           + " ORDER BY pca.AD_Org_ID DESC , pc.IsDefault DESC, pc.Created ";
        //
        var validCombinationId = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [acctSchema.C_AcctSchema_ID, orgId], m_trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                validCombinationId = GetInt(rs, acctType);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (validCombinationId == 0)
        {
            return null;
        }

        return MAccount.GetValidCombination(acctSchema.GetCtx(), validCombinationId, m_trxName);
    } //  getAccountDefault

    /// <summary>
    /// Get the product account for the schema and organization remembered by
    /// <see cref="ProductCost(PO, MAcctSchema, int, string?)"/>.
    /// </summary>
    /// <param name="acctType">See <c>ACCTTYPE_*</c> (1..22).</param>
    /// <returns>Requested Product Account, or <see langword="null"/> when this instance was not built from a
    /// <see cref="PO"/>.</returns>
    /// <remarks>Newer Adempiere API (equivalent to <c>getAccount(acctType, as, AD_Org_ID)</c>).</remarks>
    public MAccount? GetAccount(int acctType)
    {
        if (m_acctSchema is null)
        {
            return null;
        }

        return GetAccount(acctType, m_acctSchema, m_AD_Org_ID);
    } //	getAccount

    /// <summary>
    /// Get the default product-category account for the schema and organization remembered by
    /// <see cref="ProductCost(PO, MAcctSchema, int, string?)"/>.
    /// </summary>
    /// <param name="acctType">See <c>ACCTTYPE_*</c> (1..22).</param>
    /// <returns>Requested Product Account, or <see langword="null"/> when this instance was not built from a
    /// <see cref="PO"/>.</returns>
    /// <remarks>Newer Adempiere API (equivalent to <c>getAccountDefault(acctType, as, AD_Org_ID)</c>).</remarks>
    public MAccount? GetAccountDefault(int acctType)
    {
        if (m_acctSchema is null)
        {
            return null;
        }

        return GetAccountDefault(acctType, m_acctSchema, m_AD_Org_ID);
    } //	getAccountDefault

    //	Java lines 386-421: getProductCosts (MAcctSchema, int, int, String, int, boolean) is commented out in the Java
    //	source and is not ported; see the class remarks.

    /// <summary>
    /// Get Product Costs per UOM for Accounting Schema in Accounting Schema Currency.
    /// - if costType defined - cost
    /// - else CurrentCosts
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="costType">If <see langword="null"/> uses Accounting Schema Costs - see <c>AcctSchema.COSTING_*</c>.</param>
    /// <returns>Product costs.</returns>
    private decimal? GetProductItemCostOld(MAcctSchema as_, string? costType)
    {
        decimal? current = null;
        decimal? cost = null;
        var cm = as_.CostingMethod;
        var sql = new StringBuilder("SELECT CurrentCostPrice,"); //	1
        //
        if ((costType is null && MAcctSchema.COSTINGMETHOD_AveragePO.Equals(cm))
            || MAcctSchema.COSTINGMETHOD_AveragePO.Equals(costType))
        {
            sql.Append("COSTAVERAGE"); //	2
        }
        //	else if (AcctSchema.COSTING_FIFO.equals(cm))
        //		sql.append("COSTFIFO");
        //	else if (AcctSchema.COSTING_LIFO.equals(cm))
        //		sql.append("COSTLIFO");
        else if ((costType is null && MAcctSchema.COSTINGMETHOD_LastPOPrice.Equals(cm))
                 || MAcctSchema.COSTINGMETHOD_LastPOPrice.Equals(costType))
        {
            sql.Append("PRICELASTPO");
        }
        else //  AcctSchema.COSTING_STANDARD
        {
            sql.Append("COSTSTANDARD");
        }

        sql.Append(" FROM M_Product_Costing WHERE M_Product_ID=? AND C_AcctSchema_ID=?");

        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), [m_productId, as_.C_AcctSchema_ID], m_trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                current = GetBigDecimal(rs, 1);
                cost = GetBigDecimal(rs, 2);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        //  Return Costs
        if (costType is not null && cost is not null && cost != 0m)
        {
            s_log.Fine("Costs=" + cost);
            return cost;
        }
        else if (current is not null && current != 0m)
        {
            s_log.Fine("Current=" + current);
            return current;
        }

        //  Create/Update Cost Record
        var create = cost is null && current is null;
        return UpdateCostsOld(as_, create);
    } //  getProductCostOld

    /// <summary>
    /// Update/Create initial Cost Record.
    /// Check first for Purchase Price List, then Product Purchase Costs and then Price List.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="create">Create record.</param>
    /// <returns>Costs.</returns>
    private decimal? UpdateCostsOld(MAcctSchema as_, bool create)
    {
        //  Create Zero Record
        if (create)
        {
            var insertSql = new StringBuilder("INSERT INTO M_Product_Costing "
                                              + "(M_Product_ID,C_AcctSchema_ID,"
                                              + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,"
                                              + " CurrentCostPrice,CostStandard,FutureCostPrice,"
                                              + " CostStandardPOQty,CostStandardPOAmt,CostStandardCumQty,CostStandardCumAmt,"
                                              + " CostAverage,CostAverageCumQty,CostAverageCumAmt,"
                                              + " PriceLastPO,PriceLastInv, TotalInvQty,TotalInvAmt) "
                                              + "VALUES (");
            insertSql.Append(m_productId).Append(",").Append(as_.C_AcctSchema_ID).Append(",")
                .Append(as_.GetAD_Client_ID()).Append(",").Append(as_.GetAD_Org_ID()).Append(",")
                .Append("'Y',SysDate,0,SysDate,0, 0,0,0,  0,0,0,0,  0,0,0,  0,0,  0,0)");
            var no = DB.ExecuteUpdate(insertSql.ToString(), parameters: null, trxName: m_trxName);
            if (no == 1)
            {
                s_log.Fine("CostingCreated");
            }
        }

        //  Try to find non ZERO Price
        var costSource = "PriceList-PO";
        var costs = GetPriceList(as_, true);
        if (costs is null || costs == 0m)
        {
            costSource = "PO Cost";
            costs = GetPOCost(as_);
        }

        if (costs is null || costs == 0m)
        {
            costSource = "PriceList";
            costs = GetPriceList(as_, false);
        }

        //  if not found use $1 (to be able to do material transactions)
        if (costs is null || costs == 0m)
        {
            costSource = "Not Found";
            costs = 1m;
        }

        //  update current costs
        var updateSql = new StringBuilder("UPDATE M_Product_Costing ");
        updateSql.Append("SET CurrentCostPrice=")
            .Append((costs ?? 0m).ToString(CultureInfo.InvariantCulture))
            .Append(" WHERE M_Product_ID=").Append(m_productId)
            .Append(" AND C_AcctSchema_ID=").Append(as_.C_AcctSchema_ID);
        var noUpdate = DB.ExecuteUpdate(updateSql.ToString(), parameters: null, trxName: m_trxName);
        if (noUpdate == 1)
        {
            s_log.Fine(costSource + " - " + costs);
        }

        return costs;
    } //  createCosts

    /// <summary>
    /// Get PO Price from PriceList - and convert it to AcctSchema Currency.
    /// </summary>
    /// <param name="as_">Accounting schema.</param>
    /// <param name="onlyPOPriceList">Use only PO price list.</param>
    /// <returns>PO price.</returns>
    private decimal? GetPriceList(MAcctSchema as_, bool onlyPOPriceList)
    {
        var sql = new StringBuilder(
            "SELECT pl.C_Currency_ID, pp.PriceList, pp.PriceStd, pp.PriceLimit "
            + "FROM M_PriceList pl, M_PriceList_Version plv, M_ProductPrice pp "
            + "WHERE pl.M_PriceList_ID = plv.M_PriceList_ID"
            + " AND plv.M_PriceList_Version_ID = pp.M_PriceList_Version_ID"
            + " AND pp.M_Product_ID=?");
        if (onlyPOPriceList)
        {
            sql.Append(" AND pl.IsSOPriceList='N'");
        }

        sql.Append(" ORDER BY pl.IsSOPriceList ASC, plv.ValidFrom DESC");
        var currencyId = 0;
        decimal? priceList = null;
        decimal? priceStd = null;
        decimal? priceLimit = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), [m_productId], m_trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                currencyId = GetInt(rs, 1);
                priceList = GetBigDecimal(rs, 2);
                priceStd = GetBigDecimal(rs, 3);
                priceLimit = GetBigDecimal(rs, 4);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        //  nothing found
        if (currencyId == 0)
        {
            return null;
        }

        var price = priceLimit; //  best bet
        if (price is null || price == 0m)
        {
            price = priceStd;
        }

        if (price is null || price == 0m)
        {
            price = priceList;
        }

        //  Convert
        if (price is not null && price != 0m)
        {
            price = MConversionRate.Convert(as_.GetCtx(),
                price, currencyId, as_.C_Currency_ID,
                as_.GetAD_Client_ID(), 0);
        }

        return price;
    } //  getPOPrice

    /// <summary>
    /// Get PO Cost from Purchase Info - and convert it to AcctSchema Currency.
    /// </summary>
    /// <param name="acctSchema">Accounting schema.</param>
    /// <returns>PO cost.</returns>
    private decimal? GetPOCost(MAcctSchema acctSchema)
    {
        const string sql = "SELECT C_Currency_ID, PriceList,PricePO,PriceLastPO "
                           + "FROM M_Product_PO WHERE M_Product_ID=? "
                           + "ORDER BY IsCurrentVendor DESC";

        var currencyId = 0;
        decimal? priceList = null;
        decimal? pricePO = null;
        decimal? priceLastPO = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_productId], trxName: null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                currencyId = GetInt(rs, 1);
                priceList = GetBigDecimal(rs, 2);
                pricePO = GetBigDecimal(rs, 3);
                priceLastPO = GetBigDecimal(rs, 4);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        //  nothing found
        if (currencyId == 0)
        {
            return null;
        }

        var cost = priceLastPO; //  best bet
        if (cost is null || cost == 0m)
        {
            cost = pricePO;
        }

        if (cost is null || cost == 0m)
        {
            cost = priceList;
        }

        //  Convert - standard precision!! - should be costing precision
        if (cost is not null && cost != 0m)
        {
            cost = MConversionRate.Convert(acctSchema.GetCtx(),
                cost, currencyId, acctSchema.C_Currency_ID, acctSchema.GetAD_Client_ID(), acctSchema.GetAD_Org_ID());
        }

        return cost;
    } //  getPOCost

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("ProductCost[");
        sb.Append("M_Product_ID=").Append(m_productId)
            .Append(",M_AttributeSetInstance_ID").Append(m_attributeSetInstanceId)
            .Append(",Qty=").Append(m_quantity?.ToString() ?? "null")
            .Append("]");
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Get the current cost layers of a cost record for the quantity held by this instance.
    /// </summary>
    /// <param name="cost">Cost record (Java's <c>I_M_Cost</c>, cast to <c>MCost</c>).</param>
    /// <param name="orderLineId">Optional order line.</param>
    /// <param name="zeroCostsOK">Zero/no costs are OK.</param>
    /// <returns>The cost components, or <see langword="null"/> when no quantity, no product or no costs.</returns>
    public List<CostComponent>? GetProductCostsLayers(MCost cost, int orderLineId, bool zeroCostsOK)
    {
        if (m_quantity is null)
        {
            s_log.Fine("No Qty");
            return null;
        }

        //	No Product
        if (m_product is null)
        {
            s_log.Fine("No Product");
            return null;
        }

        var list = MCost.GetCurrentCostLayers(cost, m_quantity, orderLineId, zeroCostsOK, m_trxName);
        if (list is null)
        {
            s_log.Fine("No Costs");
            return null;
        }

        return list;
    } //  getProductCosts
} //	ProductCost
