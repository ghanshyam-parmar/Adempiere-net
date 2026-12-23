using System.Globalization;
using System.Reflection;
using System.Text;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Invoice Callouts.
/// Port of <c>org.compiere.model.CalloutInvoice</c> (831 lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b> (the same ones <see cref="CalloutOrder"/> documents):</para>
/// <list type="bullet">
/// <item><description><b>Base class</b>: Java extends <c>CalloutEngine implements Callout</c>. Neither
/// <c>org.compiere.model.Callout</c> nor <c>org.compiere.model.CalloutEngine</c> is ported, so this class has no base
/// class. Its public <see cref="Start"/> reproduces <c>CalloutEngine.start</c> (reflective lookup, 5/6-argument
/// contract, exception-to-message conversion) with exactly the signature the ported <c>GridTab.ProcessCallout</c>
/// locates by reflection.</description></item>
/// <item><description><b>Method names</b>: port members are PascalCase; <see cref="Start"/> maps the Java
/// lowerCamelCase callout names (<c>docType</c>, <c>paymentTerm</c>, …) to them.</description></item>
/// <item><description><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContext(ctx, WindowNo, TabNo, context)</c>/<c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with
/// <see cref="Env.TAB_INFO"/>, exactly the Java calls; the window-context helpers below carry the remaining Java bodies
/// (same approach as the ported <c>GridTab</c>/<c>GridField</c>).</description></item>
/// <item><description><b>MProduct</b>: <c>getEnvAttributeSetInstance</c> is not part of the ported <c>MProduct</c>;
/// <see cref="GetEnvAttributeSetInstance"/> reproduces it verbatim.</description></item>
/// <item><description><b>MSequence</b>: <c>MSequence.getPreliminaryNoByYear</c> is not part of the ported (static)
/// <c>MSequence</c>; <see cref="GetPreliminaryNoByYear"/> reproduces its Java body.</description></item>
/// <item><description><b>MPaymentTerm is omitted</b>: <c>paymentTerm</c> needs <c>MPaymentTerm</c>
/// (<c>get_ID()</c>/<c>apply(int)</c>), which is not ported. The method keeps its guards and Java's contract
/// ("error message or <c>""</c>") but cannot apply the payment term; it logs the gap and returns <c>""</c> instead of
/// inventing a schedule. <see cref="PaymentTerm"/> documents this at the member.</description></item>
/// <item><description><b>Numeric/date types</b>: <c>BigDecimal</c> → <see cref="decimal"/>?,
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/> via
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/>, <c>Timestamp</c> → <see cref="DateTime"/>?,
/// <c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c>
/// with <c>DbDataReader</c> and the JDBC-semantics accessors of <see cref="JdbcRead"/>; <c>Env.ZERO</c> →
/// <c>0m</c>.</description></item>
/// <item><description><b>Dead Java code</b>: Java's commented-out Discount calculation in <c>amt</c> is not carried
/// over (it would introduce a local that is assigned and never read), and the unused Java local
/// <c>Integer M_AttributeSetInstance_ID = 0;</c> of <c>product</c> is dropped; Java also never reads the
/// <c>discount</c> it recomputes inside the price-limit branch of <c>amt</c> (its <c>setValue</c> is commented out), so
/// no <c>discount</c> local exists here.</description></item>
/// <item><description><b>Null handling</b>: where Java's <c>BigDecimal</c>/<c>Integer</c> casts and <c>.equals(...)</c>
/// would raise an NPE on a null tab/JDBC value, the port falls back to <c>0m</c> and to null-safe string
/// comparisons.</description></item>
/// </list>
/// </remarks>
public class CalloutInvoice
{
    /// <summary>Logger (Java <c>CalloutEngine.log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CalloutInvoice));

    /// <summary>The tab being processed (Java <c>CalloutEngine.m_mTab</c>; only <see cref="IsCalloutActive"/> needs it).</summary>
    private GridTab? m_mTab;

    /// <summary>
    /// Start Callout (Java <c>CalloutEngine.start</c>, which implements <c>Callout.start</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="methodName">Method name, as listed in the callout definition.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    /// <exception cref="ArgumentException">No method name, or the method does not exist / has a wrong argument count.</exception>
    public string? Start(IDictionary<string, object?> ctx, string methodName, int windowNo,
        GridTab mTab, GridField mField, object? value, object? oldValue)
    {
        if (string.IsNullOrEmpty(methodName))
        {
            throw new ArgumentException("No Method Name");
        }

        m_mTab = mTab;

        //
        string? retValue = "";
        var msg = new StringBuilder(methodName).Append(" - ")
            .Append(mField.GetColumnName())
            .Append('=').Append(value)
            .Append(" (old=").Append(oldValue)
            .Append(") {active=").Append(IsCalloutActive()).Append('}');
        if (!IsCalloutActive())
        {
            Log.Info(msg.ToString());
        }

        // Find Method
        var method = GetMethod(methodName);
        if (method is null)
        {
            throw new ArgumentException("Method not found: " + methodName);
        }

        var argLength = method.GetParameters().Length;
        if (argLength is not (5 or 6))
        {
            throw new ArgumentException("Method " + methodName + " has invalid no of arguments: " + argLength);
        }

        // Call Method
        try
        {
            object?[] args = argLength == 6
                ? [ctx, windowNo, mTab, mField, value, oldValue]
                : [ctx, windowNo, mTab, mField, value];
            retValue = (string?)method.Invoke(this, args);
        }
        catch (Exception e)
        {
            var ex = e.InnerException ?? e; // Java: InvocationTargetException.getCause()
            Log.Log(LogLevel.Severe, "start: " + methodName, ex);
            // Java: retValue = ex.getLocalizedMessage(); if (retValue == null) retValue = ex.toString();
            retValue = ex.Message;
        }
        finally
        {
            m_mTab = null;
        }

        return retValue;
    }

    /// <summary>
    /// Invoice Header - DocType.
    /// <para>- PaymentRule; - temporary Document. Context: DocSubTypeSO, HasCharges.
    /// (re-sets Business Partner info if required)</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string DocType(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cDocTypeId = value as int?;
        if (cDocTypeId is not { } docTypeId || docTypeId == 0)
        {
            return "";
        }

        const string Sql = "SELECT d.HasCharges,'N',d.IsDocNoControlled," // 1..3
                           + "s.CurrentNext, d.DocBaseType, " // 4..5
                           + "s.StartNewYear, s.DateColumn, s.AD_Sequence_ID " //6..8
                           + "FROM C_DocType d, AD_Sequence s "
                           + "WHERE C_DocType_ID=?" //	1
                           + " AND d.DocNoSequence_ID=s.AD_Sequence_ID(+)";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [docTypeId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	Charges - Set Context
                SetContext(ctx, windowNo, "HasCharges", JdbcRead.GetString(rs, 0));
                //	DocumentNo
                if (JdbcRead.GetString(rs, 2) == "Y")
                {
                    if (JdbcRead.GetString(rs, 5) == "Y")
                    {
                        var dateColumn = JdbcRead.GetString(rs, 6);
                        mTab.SetValue("DocumentNo",
                            "<" + GetPreliminaryNoByYear(mTab, JdbcRead.GetInt(rs, 7), dateColumn, null) + ">");
                    }
                    else
                    {
                        mTab.SetValue("DocumentNo", "<" + JdbcRead.GetString(rs, 3) + ">");
                    }
                }

                //  DocBaseType - Set Context
                var s = JdbcRead.GetString(rs, 4);
                SetContext(ctx, windowNo, "DocBaseType", s);
                //  AP Check & AR Credit Memo
                if (s is not null && s.StartsWith("AP", StringComparison.Ordinal))
                {
                    mTab.SetValue("PaymentRule", "S"); //  Check
                }
                else if (s is not null && s.EndsWith("C", StringComparison.Ordinal))
                {
                    mTab.SetValue("PaymentRule", "P"); //  OnCredit
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        return "";
    }

    /// <summary>
    /// Invoice Header - BPartner.
    /// <para>- M_PriceList_ID (+ Context); - C_BPartner_Location_ID; - AD_User_ID; - POReference; - SO_Description;
    /// - IsDiscountPrinted; - PaymentRule; - C_PaymentTerm_ID.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string BPartner(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cBPartnerId = value as int?;
        if (cBPartnerId is not { } bPartnerId || bPartnerId == 0)
        {
            return "";
        }

        const string Sql = "SELECT p.AD_Language,p.C_PaymentTerm_ID,"
                           + " COALESCE(p.M_PriceList_ID,g.M_PriceList_ID) AS M_PriceList_ID, p.PaymentRule,p.POReference,"
                           + " p.SO_Description,p.IsDiscountPrinted,"
                           + " p.SO_CreditLimit, p.SO_CreditLimit-p.SO_CreditUsed AS CreditAvailable,"
                           + " l.C_BPartner_Location_ID,c.AD_User_ID,"
                           + " COALESCE(p.PO_PriceList_ID,g.PO_PriceList_ID) AS PO_PriceList_ID, p.PaymentRulePO,p.PO_PaymentTerm_ID "
                           + "FROM C_BPartner p"
                           + " INNER JOIN C_BP_Group g ON (p.C_BP_Group_ID=g.C_BP_Group_ID)"
                           + " LEFT OUTER JOIN C_BPartner_Location l ON (p.C_BPartner_ID=l.C_BPartner_ID AND l.IsBillTo='Y' AND l.IsActive='Y')"
                           + " LEFT OUTER JOIN AD_User c ON (p.C_BPartner_ID=c.C_BPartner_ID) "
                           + "WHERE p.C_BPartner_ID=? AND p.IsActive='Y'"; //	#1

        var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [bPartnerId], null);
            //
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	PriceList & IsTaxIncluded & Currency
                var priceListColumn = isSOTrx ? "M_PriceList_ID" : "PO_PriceList_ID";
                var priceListOrdinal = rs.GetOrdinal(priceListColumn);
                if (!rs.IsDBNull(priceListOrdinal))
                {
                    mTab.SetValue("M_PriceList_ID", JdbcRead.GetInt(rs, priceListOrdinal));
                }
                else
                {
                    //	get default PriceList
                    var i = Env.GetContextAsInt(ctx, "#M_PriceList_ID");
                    if (i != 0)
                    {
                        mTab.SetValue("M_PriceList_ID", i);
                    }
                }

                //	PaymentRule
                var s = JdbcRead.GetString(rs, isSOTrx ? "PaymentRule" : "PaymentRulePO");
                if (!string.IsNullOrEmpty(s))
                {
                    if (Env.GetContext(ctx, windowNo, "DocBaseType").EndsWith("C", StringComparison.Ordinal)) //	Credits are Payment Term
                    {
                        s = "P";
                    }
                    else if (isSOTrx && (s == "S" || s == "U")) //	No Check/Transfer for SO_Trx
                    {
                        s = "P"; //  Payment Term
                    }

                    mTab.SetValue("PaymentRule", s);
                }

                //  Payment Term
                var paymentTermColumn = isSOTrx ? "C_PaymentTerm_ID" : "PO_PaymentTerm_ID";
                var paymentTermOrdinal = rs.GetOrdinal(paymentTermColumn);
                if (!rs.IsDBNull(paymentTermOrdinal))
                {
                    mTab.SetValue("C_PaymentTerm_ID", JdbcRead.GetInt(rs, paymentTermOrdinal));
                }

                //	Location
                var locId = JdbcRead.GetInt(rs, "C_BPartner_Location_ID");
                //	overwritten by InfoBP selection - works only if InfoWindow
                //	was used otherwise creates error (uses last value, may belong to differnt BP)
                if (bPartnerId.ToString(CultureInfo.InvariantCulture)
                    == Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_ID"))
                {
                    var loc = Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_Location_ID");
                    if (loc.Length > 0)
                    {
                        locId = int.Parse(loc, CultureInfo.InvariantCulture);
                    }
                }

                if (locId == 0)
                {
                    mTab.SetValue("C_BPartner_Location_ID", null);
                }
                else
                {
                    mTab.SetValue("C_BPartner_Location_ID", locId);
                }

                //	Contact - overwritten by InfoBP selection
                var contId = JdbcRead.GetInt(rs, "AD_User_ID");
                if (bPartnerId.ToString(CultureInfo.InvariantCulture)
                    == Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_ID"))
                {
                    var cont = Env.GetContext(ctx, windowNo, Env.TAB_INFO, "AD_User_ID");
                    if (cont.Length > 0)
                    {
                        contId = int.Parse(cont, CultureInfo.InvariantCulture);
                    }
                }

                if (contId == 0)
                {
                    mTab.SetValue("AD_User_ID", null);
                }
                else
                {
                    mTab.SetValue("AD_User_ID", contId);
                }

                //	CreditAvailable
                if (isSOTrx)
                {
                    var creditLimit = JdbcRead.GetDecimal(rs, rs.GetOrdinal("SO_CreditLimit")) ?? 0m;
                    if (creditLimit != 0)
                    {
                        var creditAvailable = JdbcRead.GetDecimal(rs, rs.GetOrdinal("CreditAvailable"));
                        if (creditAvailable is { } available && available < 0m)
                        {
                            mTab.FireDataStatusEEvent("CreditLimitOver",
                                DisplayType.GetNumberFormat(DisplayType.Amount).Format(available), false);
                        }
                    }
                }

                //	PO Reference
                s = JdbcRead.GetString(rs, "POReference");
                if (!string.IsNullOrEmpty(s))
                {
                    mTab.SetValue("POReference", s);
                }
                else
                {
                    mTab.SetValue("POReference", null);
                }

                //	SO Description
                s = JdbcRead.GetString(rs, "SO_Description");
                if (s is not null && s.Trim().Length != 0)
                {
                    mTab.SetValue("Description", s);
                }

                //	IsDiscountPrinted
                s = JdbcRead.GetString(rs, "IsDiscountPrinted");
                if (!string.IsNullOrEmpty(s))
                {
                    mTab.SetValue("IsDiscountPrinted", s);
                }
                else
                {
                    mTab.SetValue("IsDiscountPrinted", "N");
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "bPartner", e);
            return e.Message;
        }

        return "";
    }

    /// <summary>
    /// Set Payment Term (Java <c>paymentTerm</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    /// <remarks>
    /// <b>Documented gap</b>: Java loads <c>MPaymentTerm</c> for the changed term, returns
    /// <c>"PaymentTerm not found"</c> when its ID is 0 and calls <c>apply(C_Invoice_ID)</c> to rebuild the invoice
    /// payment schedule, setting <c>IsPayScheduleValid</c>. <c>MPaymentTerm</c> is not ported, so the schedule cannot be
    /// rebuilt and nothing is written to the tab; the gap is logged. The Java guards (null/0 term, unsaved invoice) are
    /// kept.
    /// </remarks>
    public string PaymentTerm(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cPaymentTermId = value as int?;
        var cInvoiceId = GetContextAsInt(ctx, windowNo, "C_Invoice_ID");
        if (cPaymentTermId is not { } paymentTermId || paymentTermId == 0
                                                  || cInvoiceId == 0) //	not saved yet
        {
            return "";
        }

        //
        // Java: MPaymentTerm pt = new MPaymentTerm(ctx, C_PaymentTerm_ID, null);
        //       if (pt.get_ID() == 0) return "PaymentTerm not found";
        //       boolean valid = pt.apply(C_Invoice_ID);
        //       mTab.setValue("IsPayScheduleValid", valid ? "Y" : "N");
        Log.Warning("MPaymentTerm is not ported: C_PaymentTerm_ID=" + paymentTermId
                    + " not applied to C_Invoice_ID=" + cInvoiceId);

        return "";
    }

    /// <summary>
    /// Invoice Line - Product.
    /// <para>- reset C_Charge_ID / M_AttributeSetInstance_ID; - PriceList, PriceStd, PriceLimit, C_Currency_ID,
    /// EnforcePriceLimit; - UOM. Calls Tax.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Product(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var mProductId = value as int?;

        if (mProductId is not { } productId || productId == 0)
        {
            return "";
        }

        mTab.SetValue("C_Charge_ID", null);

        //	Get Model and check the Attribute Set Instance from the context
        var m_product = MProduct.Get(Env.GetCtx(), productId)!;
        mTab.SetValue("M_AttributeSetInstance_ID", GetEnvAttributeSetInstance(m_product, ctx, windowNo));

        /*****	Price Calculation see also qty	****/
        var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
        var cBPartnerId = Env.GetContextAsInt(ctx, windowNo, windowNo, "C_BPartner_ID");
        var qty = mTab.GetValue("QtyInvoiced") as decimal?;
        var pp = new MProductPricing(productId, cBPartnerId, qty, isSOTrx, null);
        //
        var mPriceListId = GetContextAsInt(ctx, windowNo, "M_PriceList_ID");
        pp.SetM_PriceList_ID(mPriceListId);

        var invoiceDate = GetContextAsDate(ctx, windowNo, "DateInvoiced");
        /** PLV is only accurate if PL selected in header */
        var mPriceListVersionId = GetContextAsInt(ctx, windowNo, "M_PriceList_Version_ID");
        if (mPriceListVersionId == 0 && mPriceListId > 0)
        {
            const string Sql = "SELECT plv.M_PriceList_Version_ID "
                               + "FROM M_PriceList_Version plv "
                               + "WHERE plv.M_PriceList_ID=? " //	1
                               + " AND plv.ValidFrom <= ? "
                               + "ORDER BY plv.ValidFrom DESC";
            //	Use newest price list - may not be future

            mPriceListVersionId = DB.GetSQLValueEx(null, Sql, mPriceListId, invoiceDate);
            if (mPriceListVersionId > 0)
            {
                SetContext(ctx, windowNo, "M_PriceList_Version_ID", mPriceListVersionId);
            }
        }

        pp.SetM_PriceList_Version_ID(mPriceListVersionId);
        var date = GetContextAsDate(ctx, windowNo, "DateInvoiced");
        pp.SetPriceDate(date);
        //
        mTab.SetValue("PriceList", pp.GetPriceList());
        mTab.SetValue("PriceLimit", pp.GetPriceLimit());
        mTab.SetValue("PriceActual", pp.GetPriceStd());
        mTab.SetValue("PriceEntered", pp.GetPriceStd());
        mTab.SetValue("C_Currency_ID", pp.GetC_Currency_ID());
        //	mTab.setValue("Discount", pp.getDiscount());
        mTab.SetValue("C_UOM_ID", pp.GetC_UOM_ID());
        SetContext(ctx, windowNo, "DiscountSchema", pp.IsDiscountSchema() ? "Y" : "N");
        //
        return Tax(ctx, windowNo, mTab, mField, value);
    }

    /// <summary>
    /// Invoice Line - Charge.
    /// <para>- updates PriceActual from Charge; - sets PriceLimit, PriceList to zero. Calls Tax.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Charge(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cChargeId = value as int?;
        if (cChargeId is not { } chargeId || chargeId == 0)
        {
            return "";
        }

        //	No Product defined
        if (mTab.GetValue("M_Product_ID") is not null)
        {
            mTab.SetValue("C_Charge_ID", null);
            return "ChargeExclusively";
        }

        mTab.SetValue("M_AttributeSetInstance_ID", null);
        mTab.SetValue("S_ResourceAssignment_ID", null);
        mTab.SetValue("C_UOM_ID", 100); //	EA

        SetContext(ctx, windowNo, "DiscountSchema", "N");
        const string Sql = "SELECT ChargeAmt FROM C_Charge WHERE C_Charge_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [chargeId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                mTab.SetValue("PriceEntered", JdbcRead.GetDecimal(rs, 0));
                mTab.SetValue("PriceActual", JdbcRead.GetDecimal(rs, 0));
                mTab.SetValue("PriceLimit", 0m);
                mTab.SetValue("PriceList", 0m);
                mTab.SetValue("Discount", 0m);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql + e);
            return e.Message;
        }

        //
        return Tax(ctx, windowNo, mTab, mField, value);
    }

    /// <summary>
    /// Invoice Line - Tax.
    /// <para>- basis: Product, Charge, BPartner Location; - sets C_Tax_ID. Calls Amount.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Tax(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var column = mField.GetColumnName();
        if (value is null)
        {
            return "";
        }

        //	Check Product
        var mProductId = column == "M_Product_ID"
            ? value as int? ?? 0
            : GetContextAsInt(ctx, windowNo, "M_Product_ID");
        var cChargeId = column == "C_Charge_ID"
            ? value as int? ?? 0
            : GetContextAsInt(ctx, windowNo, "C_Charge_ID");
        Log.Fine("Product=" + mProductId + ", C_Charge_ID=" + cChargeId);
        if (mProductId == 0 && cChargeId == 0)
        {
            return Amt(ctx, windowNo, mTab, mField, value); //
        }

        //	Check Partner Location
        var shipCBPartnerLocationId = GetContextAsInt(ctx, windowNo, "C_BPartner_Location_ID");
        if (shipCBPartnerLocationId == 0)
        {
            return Amt(ctx, windowNo, mTab, mField, value); //
        }

        Log.Fine("Ship BP_Location=" + shipCBPartnerLocationId);
        var billCBPartnerLocationId = shipCBPartnerLocationId;
        Log.Fine("Bill BP_Location=" + billCBPartnerLocationId);

        //	Dates
        var billDate = GetContextAsDate(ctx, windowNo, "DateInvoiced");
        Log.Fine("Bill Date=" + billDate);
        var shipDate = billDate;
        Log.Fine("Ship Date=" + shipDate);

        var adOrgId = GetContextAsInt(ctx, windowNo, "AD_Org_ID");
        Log.Fine("Org=" + adOrgId);

        var mWarehouseId = Env.GetContextAsInt(ctx, "#M_Warehouse_ID");
        Log.Fine("Warehouse=" + mWarehouseId);

        //
        // Fully qualified: this class' Tax method shadows the Tax type name.
        var cTaxId = Compiere.Model.Documents.Tax.Get(ctx, mProductId, cChargeId, billDate, shipDate,
            adOrgId, mWarehouseId, billCBPartnerLocationId, shipCBPartnerLocationId,
            Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y", null);
        Log.Info("Tax ID=" + cTaxId);
        //
        if (cTaxId == 0)
        {
            mTab.FireDataStatusEEvent(CLogger.RetrieveError());
        }
        else
        {
            mTab.SetValue("C_Tax_ID", cTaxId);
        }

        //
        return Amt(ctx, windowNo, mTab, mField, value);
    }

    /// <summary>
    /// Invoice - Amount.
    /// <para>- called from QtyInvoiced, PriceActual; - calculates LineNetAmt.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Amt(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var uOMToId = GetContextAsInt(ctx, windowNo, "C_UOM_ID");
        var productId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        var priceListId = GetContextAsInt(ctx, windowNo, "M_PriceList_ID");
        var standardPrecision = MPriceList.GetStandardPrecision(ctx, priceListId);
        decimal? quantityEntered, quantityInvoiced, priceEntered, priceActual, priceLimit, priceList;
        //	get values
        quantityEntered = mTab.GetValue("QtyEntered") as decimal?;
        quantityInvoiced = mTab.GetValue("QtyInvoiced") as decimal?;
        Log.Fine("QtyEntered=" + quantityEntered + ", Invoiced=" + quantityInvoiced + ", UOM=" + uOMToId);
        //
        priceEntered = mTab.GetValue("PriceEntered") as decimal?;
        priceActual = mTab.GetValue("PriceActual") as decimal?;
        priceLimit = mTab.GetValue("PriceLimit") as decimal?;
        priceList = mTab.GetValue("PriceList") as decimal?;
        Log.Fine("PriceList=" + priceList + ", Limit=" + priceLimit + ", Precision=" + standardPrecision);
        Log.Fine("PriceEntered=" + priceEntered + ", Actual=" + priceActual);

        //		No Product
        if (productId == 0)
        {
            // if price change sync price actual and entered, else ignore
            if (mField.GetColumnName() == "PriceActual")
            {
                priceEntered = value as decimal?;
                mTab.SetValue("PriceEntered", value);
            }
            else if (mField.GetColumnName() == "PriceEntered")
            {
                priceActual = value as decimal?;
                mTab.SetValue("PriceActual", value);
            }
        }
        //	Product Qty changed - recalc price
        else if (mField.GetColumnName() is "QtyInvoiced" or "QtyEntered" or "C_UOM_ID" or "M_Product_ID"
                 && Env.GetContext(ctx, windowNo, "DiscountSchema") != "N")
        {
            var cBPartnerId = GetContextAsInt(ctx, windowNo, "C_BPartner_ID");
            if (mField.GetColumnName() == "QtyEntered")
            {
                quantityInvoiced = MUOMConversion.ConvertProductFrom(ctx, productId,
                    uOMToId, quantityEntered);
            }

            quantityInvoiced ??= quantityEntered;
            var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
            var pp = new MProductPricing(productId, cBPartnerId, quantityInvoiced, isSOTrx, null);
            pp.SetM_PriceList_ID(priceListId);
            var mPriceListVersionId = GetContextAsInt(ctx, windowNo, "M_PriceList_Version_ID");
            pp.SetM_PriceList_Version_ID(mPriceListVersionId);
            var date = mTab.GetValue("DateInvoiced") as DateTime?;
            pp.SetPriceDate(date);
            //
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, productId,
                uOMToId, pp.GetPriceStd());
            priceEntered ??= pp.GetPriceStd();
            //
            Log.Fine("amt - QtyChanged -> PriceActual=" + pp.GetPriceStd()
                     + ", PriceEntered=" + priceEntered + ", Discount=" + pp.GetDiscount());

            priceActual = pp.GetPriceStd();
            mTab.SetValue("PriceActual", pp.GetPriceStd());
            //	mTab.setValue("Discount", pp.getDiscount());
            mTab.SetValue("PriceEntered", priceEntered);
            SetContext(ctx, windowNo, "DiscountSchema", pp.IsDiscountSchema() ? "Y" : "N");
        }
        else if (mField.GetColumnName() == "PriceActual")
        {
            priceActual = value as decimal?;
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, productId,
                uOMToId, priceActual);
            priceEntered ??= priceActual;
            //
            Log.Fine("amt - PriceActual=" + priceActual
                     + " -> PriceEntered=" + priceEntered);
            mTab.SetValue("PriceEntered", priceEntered);
        }
        else if (mField.GetColumnName() == "PriceEntered")
        {
            priceEntered = value as decimal?;
            priceActual = MUOMConversion.ConvertProductTo(ctx, productId,
                uOMToId, priceEntered);
            priceActual ??= priceEntered;
            //
            Log.Fine("amt - PriceEntered=" + priceEntered
                     + " -> PriceActual=" + priceActual);
            mTab.SetValue("PriceActual", priceActual);
        }

        //	Product Qty changed - recalc price (Java comments its Discount calculation out here)

        if (MPriceList.IsCheckPriceLimit(priceListId) && priceLimit is { } limitValue && limitValue != 0m
            && (priceActual ?? 0m) < limitValue)
        {
            priceActual = limitValue;
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, productId,
                uOMToId, limitValue);
            priceEntered ??= limitValue;
            Log.Fine("amt =(under) PriceEntered=" + priceEntered + ", Actual" + limitValue);
            mTab.SetValue("PriceActual", limitValue);
            mTab.SetValue("PriceEntered", priceEntered);
            mTab.FireDataStatusEEvent("UnderLimitPrice", "", false);
            //	Repeat Discount calc - Java recomputes it but its setValue is commented out.
        }

        //	Line Net Amt
        decimal? lineNetAmount = null;
        if (productId != 0)
        {
            var product = MProduct.Get(ctx, productId)!;
            if (product.C_UOM_ID != uOMToId
                && priceEntered is { } enteredPrice && enteredPrice != 0m
                && quantityEntered is { } enteredQty && enteredQty != 0m)
            {
                lineNetAmount = enteredQty * enteredPrice;
            }
        }

        //	Set default
        var netAmount = lineNetAmount ?? (quantityInvoiced ?? 0m) * (priceActual ?? 0m);
        netAmount = SetScale(netAmount, standardPrecision);
        Log.Info("amt = LineNetAmt=" + netAmount);
        mTab.SetValue("LineNetAmt", netAmount);

        //	Calculate Tax Amount for order
        // teo_sarca: [ 1656829 ] Problem when there is not tax selected in vendor invoice
        var taxAmt = 0m;
        if (mField.GetColumnName() == "TaxAmt")
        {
            taxAmt = mTab.GetValue("TaxAmt") as decimal? ?? 0m;
        }
        else
        {
            var taxId = mTab.GetValue("C_Tax_ID") as int?;
            if (taxId is { } cTaxId)
            {
                var tax = new MTax(ctx, cTaxId, null);
                taxAmt = tax.CalculateTax(netAmount, IsTaxIncluded(windowNo), standardPrecision);
                mTab.SetValue("TaxAmt", taxAmt);
            }
        }

        //	Add it up
        mTab.SetValue("LineTotalAmt", netAmount + taxAmt);

        return "";
    }

    /// <summary>
    /// Is Tax Included (Java private <c>isTaxIncluded</c>).
    /// </summary>
    /// <param name="windowNo">Window number.</param>
    /// <returns>Tax included (default: <see langword="false"/>).</returns>
    private static bool IsTaxIncluded(int windowNo)
    {
        var ss = Env.GetContext(Env.GetCtx(), windowNo, "IsTaxIncluded");
        //	Not Set Yet
        if (ss.Length == 0)
        {
            var mPriceListId = GetContextAsInt(Env.GetCtx(), windowNo, "M_PriceList_ID");
            if (mPriceListId == 0)
            {
                return false;
            }

            var dbValue = DB.GetSQLValueStringEx(null,
                "SELECT IsTaxIncluded FROM M_PriceList WHERE M_PriceList_ID=?",
                mPriceListId);
            ss = dbValue ?? "N";
            SetContext(Env.GetCtx(), windowNo, "IsTaxIncluded", ss);
        }

        return ss == "Y";
    }

    /// <summary>
    /// Invoice Line - Quantity.
    /// <para>- called from C_UOM_ID, QtyEntered, QtyInvoiced; - enforces qty UOM relationship.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Qty(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var mProductId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        decimal? qtyInvoiced, qtyEntered, priceActual, priceEntered;

        //	No Product
        if (mProductId == 0)
        {
            qtyEntered = mTab.GetValue("QtyEntered") as decimal?;
            mTab.SetValue("QtyInvoiced", qtyEntered);
        }
        //	UOM Changed - convert from Entered -> Product
        else if (mField.GetColumnName() == "C_UOM_ID")
        {
            var cUOMToId = value as int? ?? 0;
            qtyEntered = mTab.GetValue("QtyEntered") as decimal?;
            var qtyEntered1 = SetScale(qtyEntered ?? 0m, MUOM.GetPrecision(ctx, cUOMToId));
            if (qtyEntered != qtyEntered1)
            {
                Log.Fine("Corrected QtyEntered Scale UOM=" + cUOMToId
                         + "; QtyEntered=" + qtyEntered + "->" + qtyEntered1);
                qtyEntered = qtyEntered1;
                mTab.SetValue("QtyEntered", qtyEntered);
            }

            qtyInvoiced = MUOMConversion.ConvertProductFrom(ctx, mProductId,
                cUOMToId, qtyEntered) ?? qtyEntered;
            var conversion = qtyEntered != qtyInvoiced;
            priceActual = mTab.GetValue("PriceActual") as decimal?;
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, mProductId,
                cUOMToId, priceActual);
            priceEntered ??= priceActual;
            Log.Fine("qty - UOM=" + cUOMToId
                     + ", QtyEntered/PriceActual=" + qtyEntered + "/" + priceActual
                     + " -> " + conversion
                     + " QtyInvoiced/PriceEntered=" + qtyInvoiced + "/" + priceEntered);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("QtyInvoiced", qtyInvoiced);
            mTab.SetValue("PriceEntered", priceEntered);
        }
        //	QtyEntered changed - calculate QtyInvoiced
        else if (mField.GetColumnName() == "QtyEntered")
        {
            var cUOMToId = GetContextAsInt(ctx, windowNo, "C_UOM_ID");
            qtyEntered = value as decimal?;
            var qtyEntered1 = SetScale(qtyEntered ?? 0m, MUOM.GetPrecision(ctx, cUOMToId));
            if (qtyEntered != qtyEntered1)
            {
                Log.Fine("Corrected QtyEntered Scale UOM=" + cUOMToId
                         + "; QtyEntered=" + qtyEntered + "->" + qtyEntered1);
                qtyEntered = qtyEntered1;
                mTab.SetValue("QtyEntered", qtyEntered);
            }

            qtyInvoiced = MUOMConversion.ConvertProductFrom(ctx, mProductId,
                cUOMToId, qtyEntered) ?? qtyEntered;
            var conversion = qtyEntered != qtyInvoiced;
            Log.Fine("qty - UOM=" + cUOMToId
                     + ", QtyEntered=" + qtyEntered
                     + " -> " + conversion
                     + " QtyInvoiced=" + qtyInvoiced);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("QtyInvoiced", qtyInvoiced);
        }
        //	QtyInvoiced changed - calculate QtyEntered (should not happen)
        else if (mField.GetColumnName() == "QtyInvoiced")
        {
            var cUOMToId = GetContextAsInt(ctx, windowNo, "C_UOM_ID");
            qtyInvoiced = value as decimal?;
            var precision = MProduct.Get(ctx, mProductId)!.GetUOMPrecision();
            var qtyInvoiced1 = SetScale(qtyInvoiced ?? 0m, precision);
            if (qtyInvoiced != qtyInvoiced1)
            {
                Log.Fine("Corrected QtyInvoiced Scale "
                         + qtyInvoiced + "->" + qtyInvoiced1);
                qtyInvoiced = qtyInvoiced1;
                mTab.SetValue("QtyInvoiced", qtyInvoiced);
            }

            qtyEntered = MUOMConversion.ConvertProductTo(ctx, mProductId,
                cUOMToId, qtyInvoiced);
            qtyEntered ??= qtyInvoiced;
            var conversion = qtyInvoiced != qtyEntered;
            Log.Fine("qty - UOM=" + cUOMToId
                     + ", QtyInvoiced=" + qtyInvoiced
                     + " -> " + conversion
                     + " QtyEntered=" + qtyEntered);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("QtyEntered", qtyEntered);
        }

        //
        return "";
    }

    /// <summary>
    /// Is the current callout being called in the middle of another callout doing her works
    /// (Java <c>CalloutEngine.isCalloutActive</c>).
    /// </summary>
    /// <returns><see langword="true"/> if active.</returns>
    private bool IsCalloutActive()
        // greater than 1 instead of 0 to discount this callout instance
        => m_mTab is not null && m_mTab.GetActiveCallouts().Length > 1;

    /// <summary>Gets the callout method by name (Java <c>CalloutEngine.getMethod</c>).</summary>
    /// <param name="methodName">Java (lowerCamelCase) method name.</param>
    /// <returns>The method, or <see langword="null"/>.</returns>
    private MethodInfo? GetMethod(string methodName)
    {
        foreach (var candidate in new[] { methodName, Capitalize(methodName) })
        {
            foreach (var method in GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.Name == candidate)
                {
                    return method;
                }
            }
        }

        return null;
    }

    /// <summary>Capitalizes the first character (Java lowerCamelCase → port PascalCase).</summary>
    /// <param name="name">Name.</param>
    /// <returns>The PascalCase name.</returns>
    private static string Capitalize(string name)
        => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    /**************************************************************************
     *  Helpers reproducing the unported Env / MProduct / MSequence members
     *************************************************************************/

    /// <summary>Java <c>BigDecimal.setScale(scale, RoundingMode.HALF_UP)</c>.</summary>
    /// <param name="value">Value.</param>
    /// <param name="scale">New scale.</param>
    /// <returns>The rounded value.</returns>
    private static decimal SetScale(decimal value, int scale)
        => Math.Round(value, scale, MidpointRounding.AwayFromZero);

    /// <summary>Sets a window context value (Java <c>Env.setContext(Properties, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; null/empty removes the key.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(windowNo + "|" + context);
        }
        else
        {
            ctx[windowNo + "|" + context] = value;
        }
    }

    /// <summary>Sets a window context value from an <see cref="int"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, int value)
        => SetContext(ctx, windowNo, context, value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            Log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
        }

        return 0;
    }

    /// <summary>Returns a window context value converted to a date (Java
    /// <c>Env.getContextAsDate(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date; today when the value is empty; <see langword="null"/> when it cannot be parsed.</returns>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        //	JDBC Format YYYY-MM-DD	example 2000-09-11 00:00:00.0
        if (s.Length == 0)
        {
            Log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        try
        {
            return DisplayType.GetTimestampFormat_Default().Parse(s);
        }
        catch (FormatException e)
        {
            Log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
            return null;
        }
    }

    /// <summary>
    /// Gets the Attribute Set Instance to use, from the context or from the product
    /// (Java <c>MProduct.getEnvAttributeSetInstance</c>, not part of the ported <c>MProduct</c>).
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <returns>The <c>M_AttributeSetInstance_ID</c>, or <see langword="null"/> for 0 (as Java returns null).</returns>
    private static int? GetEnvAttributeSetInstance(MProduct product, IDictionary<string, object?> ctx, int windowNo)
    {
        var mAttributeSetInstanceId = Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID");

        //	Get Model and check if it has a product attribute instance
        if (product.M_AttributeSetInstance_ID > 0)
        {
            //  If the product has a product instance associated with it. Use it regardless of the context.
            //  Product Attributes and Instance Attributes are exclusive
            mAttributeSetInstanceId = product.M_AttributeSetInstance_ID;
        }
        else if (product.M_AttributeSet_ID > 0 && mAttributeSetInstanceId > 0)
        {
            // Check compatibility of the instance with the product - they have to use the same set.
            var masi = MAttributeSetInstance.Get(Env.GetCtx(), mAttributeSetInstanceId, product.M_Product_ID);
            if (masi is null || masi.M_AttributeSet_ID != product.M_AttributeSet_ID)
            {
                mAttributeSetInstanceId = 0;
            }
        }

        if (mAttributeSetInstanceId != 0)
        {
            return mAttributeSetInstanceId;
        }

        return null;
    }

    /// <summary>
    /// Gets the preliminary document no by year (Java <c>MSequence.getPreliminaryNoByYear</c>, which the ported
    /// <see cref="MSequence"/> does not expose).
    /// </summary>
    /// <param name="tab">Tab.</param>
    /// <param name="adSequenceId">AD_Sequence.</param>
    /// <param name="dateColumn">Date column of the tab.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The preliminary document no.</returns>
    private static string? GetPreliminaryNoByYear(GridTab tab, int adSequenceId, string? dateColumn, string? trxName)
    {
        var value = dateColumn is null ? null : tab.GetValue(dateColumn);
        var d = value as DateTime? ?? DateTime.Now;
        var calendarYear = d.ToString("yyyy", CultureInfo.InvariantCulture);
        const string Sql = "SELECT CurrentNext FROM AD_Sequence_No WHERE AD_Sequence_ID = ? AND CalendarYear = ?";
        return DB.GetSQLValueStringEx(trxName, Sql, adSequenceId, calendarYear);
    }
}
