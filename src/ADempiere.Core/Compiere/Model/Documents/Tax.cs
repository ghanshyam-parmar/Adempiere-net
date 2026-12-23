using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Tax Handling.
/// Port of <c>org.compiere.model.Tax</c> (700 lines).
/// </summary>
/// <remarks>
/// <para>Placement: the Java class lives in <c>org.compiere.model</c>; it is staged in <c>Compiere.Model.Documents</c>,
/// and <c>ADempiere.Core.csproj</c> currently excludes <c>Compiere/Model/Documents/**</c> from compilation, so this
/// file is staged rather than built.</para>
/// <para>Type substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type); <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> → the provider-neutral
/// <see cref="DB"/> prepared statement and <see cref="DbDataReader"/>; <c>java.util.concurrent.atomic.AtomicBoolean</c>
/// → a plain <see cref="bool"/> (the Java atomics exist only because the lambdas capture the state); the Java
/// <c>DB.runResultSetFunction</c> + <c>ResultSetIterable</c> pipelines are reproduced with the ported
/// <see cref="ResultSetIterable{T}"/> inside the same <c>using</c> scope; <c>io.vavr.Tuple3</c> →
/// a value tuple.</para>
/// <para>Substitutions and deviations:</para>
/// <list type="bullet">
/// <item>The class is <see langword="static"/> because the Java class has no instance members. Java's two
/// <c>protected static get(...)</c> detail overloads cannot be <c>protected</c> in a C# static class (CS1057), so they
/// are <see langword="internal"/> instead: same-assembly callers keep access and the public surface is unchanged.</item>
/// <item><c>MTax.SOPOTYPE_PurchaseTax</c>/<c>MTax.SOPOTYPE_SalesTax</c> are inherited from Java's <c>X_C_Tax</c>; the
/// port declares them on <see cref="MTax"/> as <see cref="MTax.SOPOTYPE_PurchaseTaxOnly"/>/
/// <see cref="MTax.SOPOTYPE_SalesTaxOnly"/>. The values (<c>"P"</c>/<c>"S"</c>) are unchanged.</item>
/// <item>Java's <c>tax.isActive()</c>/<c>tax.isDefault()</c> are the generated <see cref="X_C_Tax.IsActive"/>/
/// <see cref="X_C_Tax.IsDefault"/> flag strings in the port, so they are compared with <c>"Y"</c>.</item>
/// <item>Java's <c>!tax.getValidFrom().after(billDate)</c> throws when either timestamp is <see langword="null"/>;
/// the port treats that case as "date not valid" instead, so the scan continues to the default-tax search.</item>
/// <item>Java dereferences <c>MTax.getPostals(false)</c> and the postal strings; the port keeps those dereferences
/// (with <c>!</c>) so a missing value throws as it does in Java, and only guards the array itself (Java's
/// <c>isPostal()</c> guarantees it is non-<see langword="null"/>).</item>
/// <item>Result-set columns are read positionally through the ported <see cref="JdbcRead"/> accessors (JDBC NULL
/// coercion); the ordinals are Java's 1-based <c>getInt/getString(n)</c> minus one, and the column list is noted at
/// each query.</item>
/// <item>Java's <c>DB.runResultSetFunction</c> returns a vavr <c>Try&lt;Void&gt;</c> that <c>Tax.java</c> discards, so
/// an exception raised inside one of its callbacks — including the <c>TaxForChangeNotFoundException</c> of
/// <c>getCharge</c> — is captured and ignored at runtime. The port has no such helper: it executes the same query in a
/// <c>using</c> scope, keeps the <c>throw</c> at the Java line so the source-level contract (and the documented
/// <c>@throws</c>) is preserved, and therefore lets the exception propagate. That is a deliberate runtime deviation,
/// the same kind already recorded for <c>POInfo</c>/<c>MTree</c> where the discarded pipeline was reproduced with a
/// <c>catch</c>.</item>
/// <item>The <see cref="TaxDefinition"/> holder exposes Java's private fields as public fields: C# does not give an
/// enclosing type access to a nested type's private members (Java does), while the nested type itself is private, so
/// the members stay inaccessible outside this class.</item>
/// <item>Java's later <c>found.set(...)</c> calls in <c>getProduct</c>'s "detail for error isolation" section are dead
/// stores (only the stores of the first query are ever read); they are kept for line-for-line fidelity.</item>
/// <item>Java's <c>CLogMgt.isLevelFine()</c> is <c>CLogMgt.IsEnabled(LogLevel.Fine)</c>; Java's
/// <c>log.log(Level.SEVERE, sql, e)</c> does not appear in this class.</item>
/// <item>Deprecated Java overloads are marked <see cref="ObsoleteAttribute"/> with the delegating overload named, as
/// the rest of the port does.</item>
/// </list>
/// </remarks>
public static class Tax
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Tax));

    /**************************************************************************
     *	Get Tax ID - converts parameters to call Get Tax.
     *  <pre>
     *		M_Product_ID/C_Charge_ID	->	C_TaxCategory_ID
     *		billDate, shipDate			->	billDate, shipDate
     *		AD_Org_ID					->	billFromC_Location_ID
     *		M_Warehouse_ID				->	shipFromC_Location_ID
     *		billC_BPartner_Location_ID  ->	billToC_Location_ID
     *		shipC_BPartner_Location_ID 	->	shipToC_Location_ID
     *
     *  if IsSOTrx is false, bill and ship are reversed
     *  </pre>
     *    @param ctx context
     *    @param M_Product_ID product
     *    @param C_Charge_ID product
     *    @param billDate invoice date
     *    @param shipDate ship date (ignored)
     *    @param AD_Org_ID org
     *    @param M_Warehouse_ID warehouse (ignored)
     *    @param billC_BPartner_Location_ID invoice location
     *    @param shipC_BPartner_Location_ID ship location (ignored)
     *    @param IsSOTrx is a sales trx
     *    @return C_Tax_ID
     *  @throws TaxCriteriaNotFoundException if a criteria was not found
     */

    /// <summary>Get Tax ID - converts parameters to call <see cref="Get(IDictionary{string, object?}, int, int, DateTime?, DateTime?, int, int, int, int, bool, string?)"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="cChargeId">Charge.</param>
    /// <param name="billDate">Invoice date.</param>
    /// <param name="shipDate">Ship date (ignored).</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mWarehouseId">Warehouse (ignored).</param>
    /// <param name="billCBPartnerLocationId">Invoice location.</param>
    /// <param name="shipCBPartnerLocationId">Ship location (ignored).</param>
    /// <param name="isSOTrx">Is a sales transaction.</param>
    /// <returns>The <c>C_Tax_ID</c>.</returns>
    [Obsolete("Use the overload with a transaction name")]
    public static int Get(IDictionary<string, object?> ctx, int mProductId, int cChargeId,
        DateTime? billDate, DateTime? shipDate,
        int adOrgId, int mWarehouseId,
        int billCBPartnerLocationId, int shipCBPartnerLocationId,
        bool isSOTrx)
    {
        return Get(ctx, mProductId, cChargeId,
            billDate, shipDate,
            adOrgId, mWarehouseId,
            billCBPartnerLocationId, shipCBPartnerLocationId,
            isSOTrx, null);
    } //	get

    /// <summary>Get Tax ID - converts parameters to call <see cref="GetCharge"/> or <see cref="GetProduct"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="cChargeId">Charge.</param>
    /// <param name="billDate">Invoice date.</param>
    /// <param name="shipDate">Ship date (ignored).</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mWarehouseId">Warehouse (ignored).</param>
    /// <param name="billCBPartnerLocationId">Invoice location.</param>
    /// <param name="shipCBPartnerLocationId">Ship location (ignored).</param>
    /// <param name="isSOTrx">Is a sales transaction.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The <c>C_Tax_ID</c>.</returns>
    public static int Get(IDictionary<string, object?> ctx, int mProductId, int cChargeId,
        DateTime? billDate, DateTime? shipDate,
        int adOrgId, int mWarehouseId,
        int billCBPartnerLocationId, int shipCBPartnerLocationId,
        bool isSOTrx, string? trxName)
    {
        if (mProductId != 0)
        {
            return GetProduct(ctx, mProductId, billDate, shipDate, adOrgId, mWarehouseId,
                billCBPartnerLocationId, shipCBPartnerLocationId, isSOTrx
                , trxName);
        }
        else if (cChargeId != 0)
        {
            return GetCharge(ctx, cChargeId, billDate, shipDate, adOrgId, mWarehouseId,
                billCBPartnerLocationId, shipCBPartnerLocationId, isSOTrx, trxName);
        }
        else
        {
            return GetExemptTax(ctx, adOrgId);
        }
    } //	get

    /// <summary>
    /// Get Tax ID - converts parameters to call Get Tax.
    /// <para>C_Charge_ID → C_TaxCategory_ID; billDate → billDate; shipDate → shipDate (ignored);
    /// AD_Org_ID → billFromC_Location_ID; M_Warehouse_ID → shipFromC_Location_ID (ignored);
    /// billC_BPartner_Location_ID → billToC_Location_ID; shipC_BPartner_Location_ID → shipToC_Location_ID (ignored).
    /// If IsSOTrx is false, bill and ship are reversed.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="chargeId">Charge.</param>
    /// <param name="billDate">Invoice date.</param>
    /// <param name="shipDate">Ship date (ignored).</param>
    /// <param name="orgId">Organization.</param>
    /// <param name="warehouseId">Warehouse (ignored).</param>
    /// <param name="billPartnerLocationId">Invoice location.</param>
    /// <param name="shipPartnerLocationId">Ship location (ignored).</param>
    /// <param name="isSOTrx">Is a sales transaction.</param>
    /// <returns>The <c>C_Tax_ID</c>.</returns>
    /// <exception cref="TaxForChangeNotFoundException">Criteria were not found for the given charge.</exception>
    [Obsolete("Use the overload with a transaction name")]
    public static int GetCharge(IDictionary<string, object?> ctx, int chargeId,
        DateTime? billDate, DateTime? shipDate,
        int orgId, int warehouseId,
        int billPartnerLocationId, int shipPartnerLocationId,
        bool isSOTrx)
    {
        return GetCharge(ctx, chargeId, billDate, shipDate, orgId, warehouseId, billPartnerLocationId,
            shipPartnerLocationId, isSOTrx, null);
    }

    /// <summary>
    /// Get Tax ID for a charge - converts parameters to call Get Tax.
    /// <para>C_Charge_ID → C_TaxCategory_ID; billDate → billDate; shipDate → shipDate (ignored);
    /// AD_Org_ID → billFromC_Location_ID; M_Warehouse_ID → shipFromC_Location_ID (ignored);
    /// billC_BPartner_Location_ID → billToC_Location_ID; shipC_BPartner_Location_ID → shipToC_Location_ID (ignored).
    /// If IsSOTrx is false, bill and ship are reversed.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="chargeId">Charge.</param>
    /// <param name="billDate">Invoice date.</param>
    /// <param name="shipDate">Ship date (ignored).</param>
    /// <param name="orgId">Organization.</param>
    /// <param name="warehouseId">Warehouse (ignored).</param>
    /// <param name="billPartnerLocationId">Invoice location.</param>
    /// <param name="shipPartnerLocationId">Ship location (ignored).</param>
    /// <param name="isSOTrx">Is a sales transaction.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The <c>C_Tax_ID</c>.</returns>
    /// <exception cref="TaxForChangeNotFoundException">Criteria were not found for the given change.</exception>
    public static int GetCharge(IDictionary<string, object?> ctx, int chargeId,
        DateTime? billDate, DateTime? shipDate,
        int orgId, int warehouseId,
        int billPartnerLocationId, int shipPartnerLocationId,
        bool isSOTrx, string? trxName)
    {
        //	Get all at once
        const string Sql = "SELECT c.C_TaxCategory_ID, o.C_Location_ID AS BillFromLocation_ID, il.C_Location_ID AS BillToLocation_ID, b.IsTaxExempt, "
                + "b.IsPOTaxExempt, w.C_Location_ID AS ShipFromLocation_ID, sl.C_Location_ID AS ShipToLocation_ID, linkBP.C_BPartner_ID, "
                + "CASE WHEN linkBP.C_BPartner_ID IS NOT NULL THEN linkBP.IsTaxExempt ELSE NULL END AS linkBP_TaxExempt, "
                + "CASE WHEN linkBP.C_BPartner_ID IS NOT NULL THEN linkBP.IsPOTaxExempt ELSE NULL END AS linkBP_POTaxEXempt "
                + "FROM C_Charge c, AD_OrgInfo o, "
                + "C_BPartner_Location il INNER JOIN C_BPartner b ON (il.C_BPartner_ID=b.C_BPartner_ID) "
                + "LEFT OUTER JOIN M_Warehouse w ON (w.M_Warehouse_ID=?), C_BPartner_Location sl "
                + "LEFT JOIN C_BPartner linkBP ON (linkBP.AD_OrgBP_ID=?) "
                + "WHERE c.C_Charge_ID=? "
                + "AND o.AD_Org_ID=? "
                + "AND il.C_BPartner_Location_ID=? "
                + "AND sl.C_BPartner_Location_ID=?";

        var found = false;
        var taxDefinition = new TaxDefinition();
        using (var statement = DB.PrepareStatement(Sql,
                   new object?[] { warehouseId, orgId, chargeId, orgId, billPartnerLocationId, shipPartnerLocationId },
                   trxName))
        using (var resultSet = statement.ExecuteReader())
        {
            // Java: new ResultSetIterable<>(resultSet, row -> {...}).toList(); the list is then copied into the holder,
            // so the last row wins.
            var taxes = new ResultSetIterable<TaxDefinition>(resultSet, row =>
            {
                var td = new TaxDefinition
                {
                    taxCategoryId = JdbcRead.GetInt(row, 0),                 //	C_TaxCategory_ID
                    billFromLocationId = JdbcRead.GetInt(row, 1),            //	BillFromLocation_ID
                    billToLocationId = JdbcRead.GetInt(row, 2),              //	BillToLocation_ID
                    isSOTaxExempt = JdbcRead.GetString(row, 3),              //	IsTaxExempt
                    isPOTaxExempt = JdbcRead.GetString(row, 4),              //	IsPOTaxExempt
                    shipFromLocationId = JdbcRead.GetInt(row, 5),            //	ShipFromLocation_ID
                    shipToLocationId = JdbcRead.GetInt(row, 6),              //	ShipToLocation_ID
                    linkBPartnerId = JdbcRead.GetInt(row, 7),                //	C_BPartner_ID
                    linkBPartnerTaxExempt = JdbcRead.GetString(row, 8),      //	linkBP_TaxExempt
                    linkBPartnerPOTaxExempt = JdbcRead.GetString(row, 9),    //	linkBP_POTaxExempt
                };
                td.isTaxExempt = isSOTrx ? td.isSOTaxExempt : td.isPOTaxExempt;
                return td;
            }).ToList();

            foreach (var row in taxes)
            {
                taxDefinition.taxCategoryId = row.taxCategoryId;
                taxDefinition.billFromLocationId = row.billFromLocationId;
                taxDefinition.billToLocationId = row.billToLocationId;
                taxDefinition.isSOTaxExempt = row.isSOTaxExempt;
                taxDefinition.isPOTaxExempt = row.isPOTaxExempt;
                taxDefinition.isTaxExempt = isSOTrx ? taxDefinition.isSOTaxExempt : taxDefinition.isPOTaxExempt;
                taxDefinition.shipFromLocationId = row.shipFromLocationId;
                taxDefinition.shipToLocationId = row.shipToLocationId;
                taxDefinition.linkBPartnerId = row.linkBPartnerId;
                taxDefinition.linkBPartnerTaxExempt = row.linkBPartnerTaxExempt;
                taxDefinition.linkBPartnerPOTaxExempt = row.linkBPartnerPOTaxExempt;
                found = true;
            }

            if (!found)
            {
                throw new TaxForChangeNotFoundException(chargeId, orgId, warehouseId,
                    billPartnerLocationId, shipPartnerLocationId,
                    null);
            }
        }

        if ("Y".Equals(taxDefinition.isTaxExempt))
        {
            return GetExemptTax(ctx, orgId);
        }
        else if ("N".Equals(taxDefinition.isTaxExempt))
        {
            var useTaxExemptOrg = MSysConfig.GetBooleanValue("VALIDATE_EXEMPT_TAXES_BASED_ON_ORGANIZATION",
                false, Env.GetAD_Client_ID(ctx));

            if (useTaxExemptOrg)
            {
                if (taxDefinition.linkBPartnerId > 0)
                {
                    // Java tests the sales flag twice; preserved as written.
                    if (isSOTrx && taxDefinition.linkBPartnerTaxExempt!.Equals("Y", StringComparison.OrdinalIgnoreCase)
                        || !isSOTrx && taxDefinition.linkBPartnerTaxExempt!.Equals("Y", StringComparison.OrdinalIgnoreCase))
                    {
                        Log.Fine("getProduct - Business Partner is Tax exempt");
                        return GetExemptTax(ctx, orgId);
                    }
                }
            }
        }

        //	Reverese for PO
        if (!isSOTrx)
        {
            var temp = taxDefinition.billFromLocationId;
            taxDefinition.billFromLocationId = taxDefinition.billToLocationId;
            taxDefinition.billToLocationId = temp;
            temp = taxDefinition.shipFromLocationId;
            taxDefinition.shipFromLocationId = taxDefinition.shipToLocationId;
            taxDefinition.shipToLocationId = temp;
        }
        //
        Log.Fine("getCharge - C_TaxCategory_ID=" + taxDefinition.taxCategoryId
            + ", billFromC_Location_ID=" + taxDefinition.billFromLocationId
            + ", billToC_Location_ID=" + taxDefinition.billToLocationId
            + ", shipFromC_Location_ID=" + taxDefinition.shipFromLocationId
            + ", shipToC_Location_ID=" + taxDefinition.shipToLocationId);
        return Get(ctx, taxDefinition.taxCategoryId, isSOTrx,
            shipDate, taxDefinition.shipFromLocationId, taxDefinition.shipToLocationId,
            billDate, taxDefinition.billFromLocationId, taxDefinition.billToLocationId, trxName);
    } //	getCharge

    /// <summary>
    /// Get Tax ID for a product - converts parameters to call Get Tax.
    /// <para>M_Product_ID → C_TaxCategory_ID; billDate → billDate; shipDate → shipDate (ignored);
    /// AD_Org_ID → billFromC_Location_ID; M_Warehouse_ID → shipFromC_Location_ID (ignored);
    /// billC_BPartner_Location_ID → billToC_Location_ID; shipC_BPartner_Location_ID → shipToC_Location_ID (ignored).
    /// If IsSOTrx is false, bill and ship are reversed.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mProductId">Product.</param>
    /// <param name="billDate">Invoice date.</param>
    /// <param name="shipDate">Ship date (ignored).</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="mWarehouseId">Warehouse (ignored).</param>
    /// <param name="billCBPartnerLocationId">Invoice location.</param>
    /// <param name="shipCBPartnerLocationId">Ship location (ignored).</param>
    /// <param name="isSOTrx">Is a sales transaction.</param>
    /// <returns>The <c>C_Tax_ID</c>. If error it returns 0 and sets error log (TaxCriteriaNotFound).</returns>
    [Obsolete("Use the overload with a transaction name")]
    public static int GetProduct(IDictionary<string, object?> ctx, int mProductId,
        DateTime? billDate, DateTime? shipDate,
        int adOrgId, int mWarehouseId,
        int billCBPartnerLocationId, int shipCBPartnerLocationId,
        bool isSOTrx)
    {
        return GetProduct(ctx, mProductId,
            billDate, shipDate,
            adOrgId, mWarehouseId,
            billCBPartnerLocationId, shipCBPartnerLocationId,
            isSOTrx, null);
    }

    /// <summary>
    /// Get Tax ID for a product - converts parameters to call Get Tax.
    /// <para>M_Product_ID → C_TaxCategory_ID; billDate → billDate; shipDate → shipDate (ignored);
    /// AD_Org_ID → billFromC_Location_ID; M_Warehouse_ID → shipFromC_Location_ID (ignored);
    /// billC_BPartner_Location_ID → billToC_Location_ID; shipC_BPartner_Location_ID → shipToC_Location_ID (ignored).
    /// If IsSOTrx is false, bill and ship are reversed.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="productId">Product.</param>
    /// <param name="billDate">Invoice date.</param>
    /// <param name="shipDate">Ship date (ignored).</param>
    /// <param name="organizationId">Organization.</param>
    /// <param name="warehouseId">Warehouse (ignored).</param>
    /// <param name="billBPartnerLocationId">Invoice location.</param>
    /// <param name="shipBPartnerLocationId">Ship location (ignored).</param>
    /// <param name="isSOTrx">Is a sales transaction.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The <c>C_Tax_ID</c>. If error it returns 0 and sets error log (TaxCriteriaNotFound).</returns>
    public static int GetProduct(IDictionary<string, object?> ctx, int productId,
        DateTime? billDate, DateTime? shipDate,
        int organizationId, int warehouseId,
        int billBPartnerLocationId, int shipBPartnerLocationId,
        bool isSOTrx, string? trxName)
    {
        var variable = "";
        string sql;
        //	Get all at once
        sql = "SELECT p.C_TaxCategory_ID, o.C_Location_ID AS BillFromLocation_ID, il.C_Location_ID AS BillToLocation_ID, b.IsTaxExempt, b.IsPOTaxExempt, "
            + "w.C_Location_ID AS ShipFromLocation_ID, sl.C_Location_ID AS ShipToLocation_ID, linkBP.C_BPartner_ID, "
            + "CASE WHEN linkBP.C_BPartner_ID IS NOT NULL THEN linkBP.IsTaxExempt ELSE NULL END AS linkBP_TaxExempt, "
            + "CASE WHEN linkBP.C_BPartner_ID IS NOT NULL THEN linkBP.IsPOTaxExempt ELSE NULL END AS linkBP_POTaxEXempt "
            + "FROM M_Product p, AD_OrgInfo o, "
            + "C_BPartner_Location il INNER JOIN C_BPartner b ON (il.C_BPartner_ID=b.C_BPartner_ID) "
            + "LEFT OUTER JOIN M_Warehouse w ON (w.M_Warehouse_ID=?), C_BPartner_Location sl "
            + "LEFT JOIN C_BPartner linkBP ON (linkBP.AD_OrgBP_ID=?) "
            + "WHERE p.M_Product_ID=? "
            + "AND o.AD_Org_ID=? "
            + "AND il.C_BPartner_Location_ID=? "
            + "AND sl.C_BPartner_Location_ID=?";

        var found = false;
        var taxDefinition = new TaxDefinition();
        using (var statement = DB.PrepareStatement(sql,
                   new object?[] { warehouseId, organizationId, productId, organizationId,
                       billBPartnerLocationId, shipBPartnerLocationId },
                   trxName))
        using (var resultSet = statement.ExecuteReader())
        {
            var taxes = new ResultSetIterable<TaxDefinition>(resultSet, row =>
            {
                var td = new TaxDefinition
                {
                    taxCategoryId = JdbcRead.GetInt(row, 0),                 //	C_TaxCategory_ID
                    billFromLocationId = JdbcRead.GetInt(row, 1),            //	BillFromLocation_ID
                    billToLocationId = JdbcRead.GetInt(row, 2),              //	BillToLocation_ID
                    isSOTaxExempt = JdbcRead.GetString(row, 3),              //	IsTaxExempt
                    isPOTaxExempt = JdbcRead.GetString(row, 4),              //	IsPOTaxExempt
                    shipFromLocationId = JdbcRead.GetInt(row, 5),            //	ShipFromLocation_ID
                    shipToLocationId = JdbcRead.GetInt(row, 6),              //	ShipToLocation_ID
                    linkBPartnerId = JdbcRead.GetInt(row, 7),                //	C_BPartner_ID
                    linkBPartnerTaxExempt = JdbcRead.GetString(row, 8),      //	linkBP_TaxExempt
                    linkBPartnerPOTaxExempt = JdbcRead.GetString(row, 9),    //	linkBP_POTaxExempt
                };
                td.isTaxExempt = isSOTrx ? td.isSOTaxExempt : td.isPOTaxExempt;
                return td;
            }).ToList();

            foreach (var row in taxes)
            {
                taxDefinition.taxCategoryId = row.taxCategoryId;
                taxDefinition.billFromLocationId = row.billFromLocationId;
                taxDefinition.billToLocationId = row.billToLocationId;
                taxDefinition.isSOTaxExempt = row.isSOTaxExempt;
                taxDefinition.isPOTaxExempt = row.isPOTaxExempt;
                taxDefinition.isTaxExempt = isSOTrx ? taxDefinition.isSOTaxExempt : taxDefinition.isPOTaxExempt;
                taxDefinition.shipFromLocationId = row.shipFromLocationId;
                taxDefinition.shipToLocationId = row.shipToLocationId;
                taxDefinition.linkBPartnerId = row.linkBPartnerId;
                taxDefinition.linkBPartnerTaxExempt = row.linkBPartnerTaxExempt;
                taxDefinition.linkBPartnerPOTaxExempt = row.linkBPartnerPOTaxExempt;
                found = true;
            }
        }

        //
        if (found && "Y".Equals(taxDefinition.isTaxExempt))
        {
            Log.Fine("getProduct - Business Partner is Tax exempt");
            return GetExemptTax(ctx, organizationId);
        }
        else if (found && "N".Equals(taxDefinition.isTaxExempt))
        {
            var useTaxExemptOrg = MSysConfig.GetBooleanValue("VALIDATE_EXEMPT_TAXES_BASED_ON_ORGANIZATION",
                false, Env.GetAD_Client_ID(ctx));

            if (useTaxExemptOrg)
            {
                if (taxDefinition.linkBPartnerId > 0)
                {
                    if (isSOTrx && taxDefinition.linkBPartnerTaxExempt!.Equals("Y", StringComparison.OrdinalIgnoreCase)
                        || !isSOTrx && taxDefinition.linkBPartnerPOTaxExempt!.Equals("Y", StringComparison.OrdinalIgnoreCase))
                    {
                        Log.Fine("getProduct - Business Partner is Tax exempt");
                        return GetExemptTax(ctx, organizationId);
                    }
                }
            }

            if (!isSOTrx)
            {
                var temp = taxDefinition.billFromLocationId;
                taxDefinition.billFromLocationId = taxDefinition.billToLocationId;
                taxDefinition.billToLocationId = temp;
                temp = taxDefinition.shipFromLocationId;
                taxDefinition.shipFromLocationId = taxDefinition.shipToLocationId;
                taxDefinition.shipToLocationId = temp;
            }
            Log.Fine("getProduct - C_TaxCategory_ID=" + taxDefinition.taxCategoryId
                + ", billFromC_Location_ID=" + taxDefinition.billFromLocationId
                + ", billToC_Location_ID=" + taxDefinition.billToLocationId
                + ", shipFromC_Location_ID=" + taxDefinition.shipFromLocationId
                + ", shipToC_Location_ID=" + taxDefinition.shipToLocationId);
            return Get(ctx, taxDefinition.taxCategoryId, isSOTrx,
                shipDate, taxDefinition.shipFromLocationId, taxDefinition.shipToLocationId,
                billDate, taxDefinition.billFromLocationId, taxDefinition.billToLocationId, trxName);
        }

        // ----------------------------------------------------------------

        //	Detail for error isolation

        //	M_Product_ID				->	C_TaxCategory_ID
        variable = "M_Product_ID";
        sql = "SELECT C_TaxCategory_ID FROM M_Product WHERE M_Product_ID=?";
        taxDefinition.taxCategoryId = DB.GetSQLValueEx(null, sql, productId);
        found = taxDefinition.taxCategoryId != -1; //	Java dead store: never read
        if (taxDefinition.taxCategoryId <= 0)
        {
            throw new TaxCriteriaNotFoundException(variable, productId);
        }
        Log.Fine("getProduct - C_TaxCategory_ID=" + taxDefinition.taxCategoryId);

        //	AD_Org_ID					->	billFromC_Location_ID
        variable = "AD_Org_ID";
        sql = "SELECT C_Location_ID FROM AD_OrgInfo WHERE AD_Org_ID=?";
        taxDefinition.billFromLocationId = DB.GetSQLValueEx(null, sql, organizationId);
        found = taxDefinition.billFromLocationId != -1; //	Java dead store: never read
        if (taxDefinition.billFromLocationId <= 0)
        {
            throw new TaxCriteriaNotFoundException(variable, organizationId);
        }

        //	billC_BPartner_Location_ID  ->	billToC_Location_ID
        variable = "BillTo_ID";
        sql = "SELECT l.C_Location_ID, b.IsTaxExempt, b.IsPOTaxExempt "
            + " FROM C_BPartner_Location l"
            + " INNER JOIN C_BPartner b ON (l.C_BPartner_ID=b.C_BPartner_ID) "
            + " WHERE C_BPartner_Location_ID=?";
        found = false; //	Java dead store: never read
        using (var statement = DB.PrepareStatement(sql, new object?[] { billBPartnerLocationId }, trxName))
        using (var resultSet = statement.ExecuteReader())
        {
            // Java: new ResultSetIterable<>(resultSet, ...).toList(); rows.forEach(...) — the last row wins.
            var rows = new ResultSetIterable<(int LocationId, string? SoTaxExempt, string? POTaxExempt)>(resultSet,
                row => (JdbcRead.GetInt(row, 0), JdbcRead.GetString(row, 1), JdbcRead.GetString(row, 2))).ToList();

            foreach (var row in rows)
            {
                taxDefinition.billToLocationId = row.LocationId;
                taxDefinition.isSOTaxExempt = row.SoTaxExempt;
                taxDefinition.isPOTaxExempt = row.POTaxExempt;
                taxDefinition.isTaxExempt = isSOTrx ? taxDefinition.isSOTaxExempt : taxDefinition.isPOTaxExempt;
            }
        }

        if (taxDefinition.billToLocationId <= 0)
        {
            throw new TaxCriteriaNotFoundException(variable, billBPartnerLocationId);
        }
        if ("Y".Equals(taxDefinition.isTaxExempt))
        {
            return GetExemptTax(ctx, organizationId);
        }

        //  Reverse for PO
        if (!isSOTrx)
        {
            var temp = taxDefinition.billFromLocationId;
            taxDefinition.billFromLocationId = taxDefinition.billToLocationId;
            taxDefinition.billToLocationId = temp;
        }
        Log.Fine("getProduct - billFromC_Location_ID = " + taxDefinition.billFromLocationId);
        Log.Fine("getProduct - billToC_Location_ID = " + taxDefinition.billToLocationId);

        //-----------------------------------------------------------------

        //	M_Warehouse_ID				->	shipFromC_Location_ID
        variable = "M_Warehouse_ID";
        sql = "SELECT C_Location_ID FROM M_Warehouse WHERE M_Warehouse_ID=?";
        taxDefinition.shipFromLocationId = DB.GetSQLValueEx(null, sql, warehouseId);
        found = taxDefinition.shipFromLocationId != -1; //	Java dead store: never read
        if (taxDefinition.shipFromLocationId <= 0)
        {
            throw new TaxCriteriaNotFoundException(variable, warehouseId);
        }

        //	shipC_BPartner_Location_ID 	->	shipToC_Location_ID
        variable = "C_BPartner_Location_ID";
        sql = "SELECT C_Location_ID FROM C_BPartner_Location WHERE C_BPartner_Location_ID=?";
        taxDefinition.shipToLocationId = DB.GetSQLValueEx(trxName, sql, shipBPartnerLocationId);
        found = taxDefinition.shipToLocationId != -1; //	Java dead store: never read
        if (taxDefinition.shipToLocationId <= 0)
        {
            throw new TaxCriteriaNotFoundException(variable, shipBPartnerLocationId);
        }

        //  Reverse for PO
        if (!isSOTrx)
        {
            var temp = taxDefinition.shipFromLocationId;
            taxDefinition.shipFromLocationId = taxDefinition.shipToLocationId;
            taxDefinition.shipToLocationId = temp;
        }
        Log.Fine("getProduct - shipFromC_Location_ID = " + taxDefinition.shipFromLocationId);
        Log.Fine("getProduct - shipToC_Location_ID = " + taxDefinition.shipToLocationId);

        return Get(ctx, taxDefinition.taxCategoryId, isSOTrx,
            shipDate, taxDefinition.shipFromLocationId, taxDefinition.shipToLocationId,
            billDate, taxDefinition.billFromLocationId, taxDefinition.billToLocationId, trxName);
    } //	getProduct

    /// <summary>Get Exempt Tax Code.</summary>
    /// <param name="ctx">Context (the Java method receives it but does not use it).</param>
    /// <param name="adOrgId">Organization to find the client.</param>
    /// <returns>The <c>C_Tax_ID</c>.</returns>
    /// <exception cref="TaxNoExemptFoundException">No tax exempt was found.</exception>
    private static int GetExemptTax(IDictionary<string, object?> ctx, int adOrgId)
    {
        const string Sql = "SELECT t.C_Tax_ID "
            + "FROM C_Tax t"
            + " INNER JOIN AD_Org o ON (t.AD_Client_ID=o.AD_Client_ID) "
            + "WHERE t.IsTaxExempt='Y' AND o.AD_Org_ID=? "
            + "ORDER BY t.Rate DESC";
        var cTaxId = DB.GetSQLValueEx(null, Sql, adOrgId);
        Log.Fine("getExemptTax - TaxExempt=Y - C_Tax_ID=" + cTaxId);
        if (cTaxId <= 0)
        {
            throw new TaxNoExemptFoundException(adOrgId);
        }
        else
        {
            return cTaxId;
        }
    } //	getExemptTax

    /**************************************************************************
     *	Get Tax ID (Detail).
     *  @param ctx context
     *	@param C_TaxCategory_ID tax category
     * 	@param IsSOTrx Sales Order Trx
     *	@param shipDate ship date (ignored)
     *	@param shipFromC_Location_ID ship from (ignored)
     *	@param shipToC_Location_ID ship to (ignored)
     *	@param billDate invoice date
     *	@param billFromC_Location_ID invoice from
     *	@param billToC_Location_ID invoice to
     *	@return C_Tax_ID
     *  @throws TaxNotFoundException if no tax found for given criteria
     */

    /// <summary>
    /// Get Tax ID (Detail) - the nine-argument Java overload; see
    /// <see cref="Get(IDictionary{string, object?}, int, bool, DateTime?, int, int, DateTime?, int, int, string?)"/>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cTaxCategoryId">Tax category.</param>
    /// <param name="isSOTrx">Sales order transaction.</param>
    /// <param name="shipDate">Ship date (ignored).</param>
    /// <param name="shipFromCLocationId">Ship from (ignored).</param>
    /// <param name="shipToCLocationId">Ship to (ignored).</param>
    /// <param name="billDate">Invoice date.</param>
    /// <param name="billFromCLocationId">Invoice from.</param>
    /// <param name="billToCLocationId">Invoice to.</param>
    /// <returns>The <c>C_Tax_ID</c>.</returns>
    /// <exception cref="TaxNotFoundException">No tax was found for the given criteria.</exception>
    [Obsolete("Use the overload with a transaction name")]
    internal static int Get(IDictionary<string, object?> ctx,
        int cTaxCategoryId, bool isSOTrx,
        DateTime? shipDate, int shipFromCLocationId, int shipToCLocationId,
        DateTime? billDate, int billFromCLocationId, int billToCLocationId)
    {
        return Get(ctx,
            cTaxCategoryId, isSOTrx,
            shipDate, shipFromCLocationId, shipToCLocationId,
            billDate, billFromCLocationId, billToCLocationId
            , null);
    }

    /// <summary>
    /// Get Tax ID (Detail).
    /// <para>Java declares this <c>protected</c>; a static C# class cannot have protected members, so it is
    /// <see langword="internal"/>.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cTaxCategoryId">Tax category (contains the CommodityCode; the tax-vendor API would hook in here).</param>
    /// <param name="isSOTrx">Sales order transaction.</param>
    /// <param name="shipDate">Ship date (ignored).</param>
    /// <param name="shipFromCLocationId">Ship from (ignored).</param>
    /// <param name="shipToCLocationId">Ship to (ignored).</param>
    /// <param name="billDate">Invoice date.</param>
    /// <param name="billFromCLocationId">Invoice from.</param>
    /// <param name="billToCLocationId">Invoice to.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The <c>C_Tax_ID</c>.</returns>
    /// <exception cref="TaxNotFoundException">No tax was found for the given criteria.</exception>
    internal static int Get(IDictionary<string, object?> ctx,
        int cTaxCategoryId, bool isSOTrx,
        DateTime? shipDate, int shipFromCLocationId, int shipToCLocationId,
        DateTime? billDate, int billFromCLocationId, int billToCLocationId,
        string? trxName)
    {
        //	C_TaxCategory contains CommodityCode
        //	API to Tax Vendor comes here
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            Log.Info("get(Detail) - Category=" + cTaxCategoryId
                + ", SOTrx=" + isSOTrx);
            Log.Config("get(Detail) - BillFrom=" + billFromCLocationId
                + ", BillTo=" + billToCLocationId + ", BillDate=" + billDate);
        }

        var taxes = MTax.GetAll(ctx);
        var lFrom = new MLocation(ctx, billFromCLocationId, trxName);
        var lTo = new MLocation(ctx, billToCLocationId, trxName);
        Log.Finer("From=" + lFrom);
        Log.Finer("To=" + lTo);

        for (var i = 0; i < taxes.Length; i++)
        {
            var tax = taxes[i];
            Log.Finest(tax.ToString());
            //
            if (tax.C_TaxCategory_ID != cTaxCategoryId
                || tax.IsActive != "Y"
                || tax.Parent_Tax_ID != 0) //	user parent tax
            {
                continue;
            }
            if (isSOTrx && MTax.SOPOTYPE_PurchaseTaxOnly.Equals(tax.SOPOType))
            {
                continue;
            }
            if (!isSOTrx && MTax.SOPOTYPE_SalesTaxOnly.Equals(tax.SOPOType))
            {
                continue;
            }

            // Java: !tax.getValidFrom().after(billDate); a null timestamp would throw in Java and is "not valid" here.
            var dateValid = tax.ValidFrom is { } validFrom && billDate is { } bill && validFrom <= bill;

            Log.Finest("From Country - " + (tax.C_Country_ID == lFrom.C_Country_ID
                || tax.C_Country_ID == 0));
            Log.Finest("From Region - " + (tax.C_Region_ID == lFrom.C_Region_ID
                || tax.C_Region_ID == 0));
            Log.Finest("To Country - " + (tax.To_Country_ID == lTo.C_Country_ID
                || tax.To_Country_ID == 0));
            Log.Finest("To Region - " + (tax.To_Region_ID == lTo.C_Region_ID
                || tax.To_Region_ID == 0));
            Log.Finest("Date valid - " + dateValid);

            //	From Country
            if ((tax.C_Country_ID == lFrom.C_Country_ID
                    || tax.C_Country_ID == 0)
                //	From Region
                && (tax.C_Region_ID == lFrom.C_Region_ID
                    || tax.C_Region_ID == 0)
                //	To Country
                && (tax.To_Country_ID == lTo.C_Country_ID
                    || tax.To_Country_ID == 0)
                //	To Region
                && (tax.To_Region_ID == lTo.C_Region_ID
                    || tax.To_Region_ID == 0)
                //	Date
                && dateValid)
            {
                if (!tax.IsPostal())
                {
                    return tax.C_Tax_ID;
                }
                //
                var postals = tax.GetPostals(false);
                // Java dereferences the array; IsPostal() is true only when it is non-null.
                if (postals is null)
                {
                    continue;
                }
                for (var j = 0; j < postals.Length; j++)
                {
                    var postal = postals[j];
                    if (postal.IsActive == "Y"
                        //	Postal From is mandatory
                        && postal.Postal!.StartsWith(lFrom.Postal!, StringComparison.Ordinal)
                        //	Postal To is optional
                        && (postal.Postal_To is null
                            || postal.Postal_To.StartsWith(lTo.Postal!, StringComparison.Ordinal)))
                    {
                        return tax.C_Tax_ID;
                    }
                } //	for all postals
            }
        } //	for all taxes

        //	Default Tax
        for (var i = 0; i < taxes.Length; i++)
        {
            var tax = taxes[i];
            if (tax.IsDefault != "Y" || tax.IsActive != "Y"
                || tax.Parent_Tax_ID != 0) //	user parent tax
            {
                continue;
            }
            if (isSOTrx && MTax.SOPOTYPE_PurchaseTaxOnly.Equals(tax.SOPOType))
            {
                continue;
            }
            if (!isSOTrx && MTax.SOPOTYPE_SalesTaxOnly.Equals(tax.SOPOType))
            {
                continue;
            }
            Log.Fine("get (default) - " + tax);
            return tax.C_Tax_ID;
        } //	for all taxes

        throw new TaxNotFoundException(cTaxCategoryId, isSOTrx,
            shipDate, shipFromCLocationId, shipToCLocationId,
            billDate, billFromCLocationId, billToCLocationId);
    } //	get

    /// <summary>
    /// Mutable holder for the tax criteria read by <see cref="GetCharge"/> and <see cref="GetProduct"/>.
    /// Java's <c>private static class TaxDefinition</c>; its fields are public here because C# does not give an
    /// enclosing type access to a nested type's private members.
    /// </summary>
    private sealed class TaxDefinition
    {
        public int taxCategoryId;
        public int billFromLocationId;
        public int billToLocationId;
        public string? isSOTaxExempt;
        public string? isPOTaxExempt;
        public string? isTaxExempt;
        public int shipFromLocationId;
        public int shipToLocationId;
        public int linkBPartnerId;
        public string? linkBPartnerTaxExempt;
        public string? linkBPartnerPOTaxExempt;
    }
} //	Tax
