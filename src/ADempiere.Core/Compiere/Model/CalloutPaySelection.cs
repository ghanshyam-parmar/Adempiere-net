using System.Globalization;
using System.Reflection;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment Selection Callouts.
/// Port of <c>org.compiere.model.CalloutPaySelection</c> (532 lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Covered Java members</b>: <c>payAmt</c> (53-81), <c>discountAmt</c> (83-113), <c>conversion</c>
/// (115-234), <c>invoice</c> (236-354), <c>payableAccount</c> (356-379), <c>order</c> (382-467),
/// <c>payrollMovement</c> (469-502), <c>bankAccount</c> (504-531).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Base class</b>: Java extends <c>CalloutEngine</c>, which (like the <c>Callout</c> interface)
/// is not ported. The public <see cref="Start"/> reproduces <c>CalloutEngine.start</c> — reflective method lookup, the
/// 5/6-argument contract and the exception-to-message conversion — with exactly the 7-argument signature the ported
/// <c>GridTab.ProcessCallout</c> locates by reflection, mirroring <c>Compiere/Model/Stage5/CalloutOrder.cs</c>.</description></item>
/// <item><description><b>Method names</b>: ported members are PascalCase; <see cref="Start"/> accepts the Java
/// (lowerCamelCase) name from the <c>AD_Column.Callout</c> definition and falls back to its PascalCase form.</description></item>
/// <item><description><b>Properties → <see cref="IDictionary{TKey,TValue}"/></b>: <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?.</description></item>
/// <item><description><b>Numeric/date types</b>: <c>BigDecimal</c> → <see cref="decimal"/>?,
/// <c>Timestamp</c> → <see cref="DateTime"/>? and <c>Env.ZERO</c>/<c>Env.ONE</c> → <c>0m</c>/<c>1m</c> (the ported
/// <see cref="Env"/> declares neither constant). <c>BigDecimal.setScale(n, RoundingMode.HALF_UP)</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>;
/// <c>MathContext.DECIMAL128</c> division → .NET <see cref="decimal"/> division (34 vs 28-29 significant digits).</description></item>
/// <item><description><b>JDBC</b>: <c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters,
/// trxName)</c>/<c>DbDataReader</c> with <see cref="JdbcRead"/>'s JDBC-semantics accessors; <c>rs.getBigDecimal</c> →
/// <see cref="JdbcRead.GetDecimal"/> and <c>SQLException</c> → <see cref="Exception"/> (the ported DB layer throws
/// provider exceptions; the ported <c>CalloutOrder</c> catches <see cref="Exception"/> for the same JDBC blocks).</description></item>
/// <item><description><b>Env helpers</b>: the ported <see cref="Env"/> is a slice and declares no
/// <c>getContextAsInt(ctx, WindowNo, …)</c>, no <c>getContextAsDate</c> and no <c>setContext</c>; they are reproduced
/// as private helpers with the Java bodies (the same approach as the ported <c>CalloutOrder</c>).
/// <c>Env.getContextAsInt(ctx, "$C_Currency_ID")</c> is the two-argument ported overload.</description></item>
/// <item><description><b>MBankAccount</b>: not ported. <c>MBankAccount.get(ctx, id)</c> wraps the generated
/// <c>X_C_BankAccount</c> row and adds no column logic used here (and never returns <see langword="null"/> either), so
/// <see cref="BankAccount"/> instantiates the generated row directly; the Java cache is not reproduced.</description></item>
/// <item><description><b>X_HR_Concept constants</b>: the generated C# class omits the reference-list constants, so
/// <c>COLUMNTYPE_Amount</c> is redeclared privately with the identical value (<c>"A"</c>). <c>X_HR_Movement</c>,
/// <c>X_HR_Concept</c> and <c>X_HR_Payroll</c> are the generated rows (Java uses the <c>X_*</c> classes directly).</description></item>
/// <item><description><b>Null handling</b>: values read from the grid are cast with <c>as decimal?</c>/<c>as int?</c>
/// and fall back to <c>0m</c>/<c>0</c>, and the amount cast of <c>conversion</c>/<c>invoice</c> no longer NPEs on a
/// null tab value. <c>concept.getColumnType().equals(...)</c> is written constant-first so a null column type yields
/// the Java error message instead of an NPE. <c>MPaySelection</c> is built with the selection id or <c>0</c>
/// (Java would NPE on a null id).</description></item>
/// <item><description><b>Optional</b>: <c>java.util.Optional</c> in <c>invoice</c> is written as a plain null test
/// with the same branches (empty → keep, contains → keep, otherwise append).
/// <c>Boolean.valueOf("Y".equals(...))</c> → the equivalent <c>== "Y"</c>.</description></item>
/// </list>
/// </remarks>
public class CalloutPaySelection
{
    /// <summary>Column type - Amount (Java <c>X_HR_Concept.COLUMNTYPE_Amount</c>, omitted by the generator).</summary>
    private const string COLUMNTYPE_Amount = "A";

    /// <summary>Logger (Java <c>CalloutEngine.log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CalloutPaySelection));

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
    /// Payment Selection Line - Payment Amount (Java <c>payAmt</c>).
    /// <para>- called from C_PaySelectionLine.PayAmt; - update DifferenceAmt.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string PayAmt(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        //	get invoice info
        //	FR [ 297 ]
        var openAmt = mTab.GetValue("OpenAmt") as decimal? ?? 0m;
        var discountAmt = mTab.GetValue("DiscountAmt") as decimal? ?? 0m;
        var payAmt = mTab.GetValue("PayAmt") as decimal? ?? 0m;
        var differenceAmt = openAmt - payAmt - discountAmt;
        //
        Log.Fine(" - OpenAmt=" + openAmt + " - PayAmt=" + payAmt
                 + ", Discount=" + discountAmt + ", Difference=" + differenceAmt);
        //	Set Difference
        mTab.SetValue("DifferenceAmt", differenceAmt);
        //
        return "";
    }	//	PaySel_PayAmt

    /// <summary>
    /// Payment Selection Line - Discount Amount (Java <c>discountAmt</c>).
    /// <para>- called from C_PaySelectionLine.DiscountAmt; - update PayAmt.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string DiscountAmt(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        //	get invoice info
        //	FR [ 297 ]
        var openAmt = mTab.GetValue("OpenAmt") as decimal? ?? 0m;
        var discountAmt = mTab.GetValue("DiscountAmt") as decimal? ?? 0m;
        var payAmt = openAmt - discountAmt;
        var differenceAmt = 0m;
        //
        Log.Fine(" - OpenAmt=" + openAmt + " - PayAmt=" + payAmt
                 + ", Discount=" + discountAmt + ", Difference=" + differenceAmt);
        //	Set Difference


        mTab.SetValue("PayAmt", payAmt);
        mTab.SetValue("DifferenceAmt", differenceAmt);
        //
        return "";
    }	//	PaySel_PayAmt

    /// <summary>
    /// Change amount based in currency, conversion type and conversion rate (Java <c>conversion</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Conversion(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        //	Valid Column Name
        var colName = mField.GetColumnName();
        if (!colName.Equals("C_ConversionType_ID")
            && !colName.Equals("C_Conversion_Rate_ID"))
        {
            return "";
        }

        //	Add support to order
        var cInvoiceId = mTab.GetValue("C_Invoice_ID") as int?;
        var cOrderId = mTab.GetValue("C_Order_ID") as int?;
        var cPaySelectionId = mTab.GetValue("C_PaySelection_ID") as int?;
        //	Valid Invoice
        if ((cInvoiceId is null
             || cInvoiceId == 0)
            &&
            (cOrderId is null
             || cOrderId == 0))
        {
            return "";
        }

        //	Valid Order
        //	Get values
        var amtSource = mTab.GetValue("AmtSource") as decimal? ?? 0m;
        var openAmt = mTab.GetValue("OpenAmt") as decimal? ?? 0m;
        var discountAmt = mTab.GetValue("DiscountAmt") as decimal? ?? 0m;
        var payAmt = mTab.GetValue("PayAmt") as decimal? ?? 0m;
        var differenceAmt = openAmt - payAmt - discountAmt;
        //
        Log.Fine(" - OpenAmt=" + openAmt + " - PayAmt=" + payAmt
                 + ", Discount=" + discountAmt + ", Difference=" + differenceAmt);
        //
        //
        var adClientId = 0;
        var adOrgId = 0;
        var cConversionTypeId = 0;
        var cConversionRateId = 0;
        var ii = mTab.GetValue("C_ConversionType_ID") as int?;
        //	For Conversion Type
        if (ii is { } conversionTypeValue)
        {
            cConversionTypeId = conversionTypeValue;
        }

        ii = mTab.GetValue("C_Conversion_Rate_ID") as int?;
        //	For Conversion Rate
        if (ii is { } conversionRateValue)
        {
            cConversionRateId = conversionRateValue;
        }

        //	Get Client info
        ii = mTab.GetValue("AD_Client_ID") as int?;
        if (ii is { } clientValue)
        {
            adClientId = clientValue;
        }

        //	Get Org
        ii = mTab.GetValue("AD_Org_ID") as int?;
        if (ii is { } orgValue)
        {
            adOrgId = orgValue;
        }

        //	Get Currency Document
        var cCurrencyDocumentId = 0;
        //	For invoice
        if (cInvoiceId is { } invoiceId && invoiceId != 0)
        {
            var invoice = new MInvoice(ctx, invoiceId, null);
            cCurrencyDocumentId = invoice.C_Currency_ID;
        }
        else if (cOrderId is { } orderId && orderId != 0)
        {
            var order = new MOrder(ctx, orderId, null);
            cCurrencyDocumentId = order.C_Currency_ID;
        }

        //	Get Currency Info
        var selection = new MPaySelection(ctx, cPaySelectionId ?? 0, null);
        var cCurrencyId = selection.C_Currency_ID;
        //
        var currency = MCurrency.Get(ctx, cCurrencyId);
        var convDate = selection.DateDoc;
        // Get Currency Rate
        var currentCurrencyRate = 1m;
        //	Get previous conversion
        if (openAmt != 0m)
        {
            currentCurrencyRate = amtSource / openAmt;
            //
            discountAmt = SetScale(discountAmt * currentCurrencyRate, currency.StdPrecision);
            payAmt = SetScale(payAmt * currentCurrencyRate, currency.StdPrecision);
        }

        //	For Conversion Rate
        decimal? currencyRate = 1m;
        if (cConversionRateId != 0)
        {
            currencyRate = MConversionRate.GetRate(ctx, cConversionRateId);
        }
        else if (cCurrencyId > 0
                 && cCurrencyDocumentId > 0
                 && cCurrencyId != cCurrencyDocumentId)
        {
            Log.Fine("InvCurrency=" + cCurrencyDocumentId + ", PayCurrency="
                     + cCurrencyId + ", Date=" + convDate + ", Type="
                     + cConversionTypeId);
            //	Rate
            currencyRate = MConversionRate.GetRate(cCurrencyDocumentId,
                cCurrencyId, convDate, cConversionTypeId, adClientId,
                adOrgId);
        }

        //
        if (currencyRate is not { } exchangeRate || exchangeRate == 0m)
        {
            return "NoCurrencyConversion";
        }

        //
        Log.Fine("Rate=" + exchangeRate + ", InvoiceOpenAmt="
                 + amtSource);
        //	Set Open Amount
        openAmt = SetScale(amtSource * exchangeRate, currency.StdPrecision);
        // Currency Changed - convert all
        payAmt = SetScale(payAmt * exchangeRate, currency.StdPrecision);
        discountAmt = SetScale(discountAmt * exchangeRate, currency.StdPrecision);
        //	Set difference
        differenceAmt = openAmt - payAmt - discountAmt;
        //	Set values
        mTab.SetValue("OpenAmt", openAmt);
        mTab.SetValue("PayAmt", payAmt);
        mTab.SetValue("DiscountAmt", discountAmt);
        mTab.SetValue("DifferenceAmt", differenceAmt);
        //	Default
        return "";
    }

    /// <summary>
    /// Payment Selection Line - Invoice (Java <c>invoice</c>).
    /// <para>- called from C_PaySelectionLine.C_Invoice_ID; - update PayAmt &amp; DifferenceAmt.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Invoice(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        //	get value
        if (value is not int invoiceValue)
        {
            return "";
        }

        var cInvoiceId = invoiceValue;
        if (cInvoiceId == 0)
        {
            return "";
        }

        //	FR [ 297 ]
        //	Get currency instead bank account
        var cCurrencyId = GetContextAsInt(ctx, windowNo, "C_Currency_ID");
        var payDate = GetContextAsDate(ctx, windowNo, "PayDate");
        var cConversionTypeId = 0;
        var cBPartnerId = 0;
        /* ARHIPAC: TEO: BEGIN: END ------------------------------------------------------------------------------------------ */
        if (payDate is null)
        {
            payDate = DateTime.Now;
        }

        //	FR [ 297 ]
        var amtSource = 0m;
        var openAmt = 0m;
        var discountAmt = 0m;
        var isSOTrx = false;
        const string Sql = "SELECT invoiceOpen(i.C_Invoice_ID, 0) AmtSource, "
                           + "currencyConvert(invoiceOpen(i.C_Invoice_ID, 0), i.C_Currency_ID,"
                           + "?, i.DateInvoiced, i.C_ConversionType_ID, i.AD_Client_ID, i.AD_Org_ID),"
                           + " paymentTermDiscount(i.GrandTotal,i.C_Currency_ID,i.C_PaymentTerm_ID,i.DateInvoiced, ?), i.IsSOTrx, "
                           //	Currency Type
                           + "i.C_ConversionType_ID, "
                           + "i.C_BPartner_ID "
                           + "FROM C_Invoice_v i "
                           + "WHERE i.C_Invoice_ID=?";	//	#1..2
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [cCurrencyId, payDate, cInvoiceId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                amtSource = JdbcRead.GetDecimal(rs, 0) ?? 0m;
                openAmt = JdbcRead.GetDecimal(rs, 1) ?? 0m;
                discountAmt = JdbcRead.GetDecimal(rs, 2) ?? 0m;
                isSOTrx = "Y".Equals(JdbcRead.GetString(rs, 3));
                cConversionTypeId = JdbcRead.GetInt(rs, 4);
                cBPartnerId = JdbcRead.GetInt(rs, 5);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        Log.Fine(" - OpenAmt=" + openAmt + " (Invoice=" + cInvoiceId + ",Currency=" + cCurrencyId + ")");
        mTab.SetValue("AmtSource", amtSource);
        mTab.SetValue("OpenAmt", openAmt);
        mTab.SetValue("PayAmt", openAmt - discountAmt);
        mTab.SetValue("DiscountAmt", discountAmt);
        mTab.SetValue("DifferenceAmt", 0m);
        mTab.SetValue("IsSOTrx", isSOTrx);
        //	Set Currency Type from invoice
        mTab.SetValue("C_ConversionType_ID", cConversionTypeId);
        //	Set BP from Document
        mTab.SetValue("C_BPartner_ID", cBPartnerId);
        var invoice = new MInvoice(ctx, cInvoiceId, null);
        //	The invoice is reloaded with a null transaction name, so a header still
        //	held by an open transaction reads back empty and its payment rule is
        //	null. GridTable.dataSavePO copies this value into the persistent object
        //	with set_ValueNoCheck, which skips the mandatory check and never runs
        //	MPaySelectionLine.setPaymentRule, so its direct deposit fallback never
        //	applies. The null has to be resolved here.
        var paymentRule = invoice.PaymentRule;
        if (paymentRule is null)
        {
            paymentRule = MPaySelectionLine.PAYMENTRULE_DirectDeposit;
        }

        mTab.SetValue("PaymentRule", paymentRule);
        var invoiceDescription = invoice.Description;
        var maybeDescription = mTab.GetValue("Description") as string;
        if (invoiceDescription is not null)
        {
            var currentDescription = maybeDescription ?? "";
            string descriptionLine;
            if (currentDescription.Length == 0)
            {
                descriptionLine = invoiceDescription;
            }
            else if (currentDescription.Contains(invoiceDescription, StringComparison.Ordinal))
            {
                //	The same invoice was selected again; keep the description once
                descriptionLine = currentDescription;
            }
            else
            {
                descriptionLine = currentDescription + " " + invoiceDescription;
            }

            mTab.SetValue("Description", descriptionLine);
        }

        //Setting Bank Account
        //	Resolved on every call, and only when the payment rule pays through a bank
        //	account. An account carried by a previously selected document belongs to another
        //	partner, and one whose IsACH flag or BPBankAcctUse purpose does not serve this
        //	tender cannot pay it, yet MPaySelectionCheck trusted any non zero account on the
        //	line and copied it to the generated payment.
        var payableAccountId = PayableAccount(ctx, mTab, paymentRule, cBPartnerId);
        mTab.SetValue("C_BP_BankAccount_ID",
            payableAccountId == 0 ? null : (object)payableAccountId);
        return "";
    }	//	PaySel_Invoice

    /// <summary>
    /// Bank account this grid row may pay through, resolved by the payment rule (Java <c>payableAccount</c>).
    /// <para>The row is read rather than the document: it carries the rule just resolved from the
    /// document, and the payroll movement that makes a payroll account admissible. An account
    /// already on the row is kept only when it serves this partner and this rule, so a stale
    /// or manually typed account is re-resolved instead of trusted.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mTab">Grid tab.</param>
    /// <param name="paymentRule">Payment rule resolved for the row.</param>
    /// <param name="partnerId">Partner to pay.</param>
    /// <returns>Account id, 0 when this rule pays through no account.</returns>
    private static int PayableAccount(IDictionary<string, object?> ctx, GridTab mTab, string? paymentRule, int partnerId)
    {
        var payrollMovement = mTab.GetValue("HR_Movement_ID");
        var isPayrollLine = payrollMovement is int movementId
                            && movementId > 0;
        var account = mTab.GetValue("C_BP_BankAccount_ID");
        var candidateId = account is int accountId ? accountId : 0;
        //	These grid callouts read documents outside any transaction, so they resolve outside it.
        return MPaySelectionLine.PayableBankAccountId(ctx, partnerId, paymentRule,
            isPayrollLine, candidateId, null);
    }	//	payableAccount


    /// <summary>
    /// Payment Selection Line - Order (Java <c>order</c>).
    /// <para>- called from C_PaySelectionLine.C_Order_ID; - update PayAmt &amp; DifferenceAmt.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Order(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        //	get value
        if (value is not int orderValue)
        {
            return "";
        }

        var cOrderId = orderValue;
        if (cOrderId == 0)
        {
            return "";
        }

        //	FR [ 297 ]
        //	Get currency instead bank account
        var cCurrencyId = GetContextAsInt(ctx, windowNo, "C_Currency_ID");
        var payDate = GetContextAsDate(ctx, windowNo, "PayDate");
        var cConversionTypeId = 0;
        var cBPartnerId = 0;
        /* ARHIPAC: TEO: BEGIN: END ------------------------------------------------------------------------------------------ */
        if (payDate is null)
        {
            payDate = DateTime.Now;
        }

        //	FR [ 297 ]
        var amtSource = 0m;
        var openAmt = 0m;
        var isSOTrx = false;
        string? orderRule = null;
        const string Sql = "SELECT o.GrandTotal, currencyConvert(o.GrandTotal, o.C_Currency_ID,"
                           + "?, o.DateOrdered, o.C_ConversionType_ID, o.AD_Client_ID, o.AD_Org_ID), o.IsSOTrx, "
                           //	Currency Type
                           + "o.C_ConversionType_ID, "
                           + "o.C_BPartner_ID, "
                           //	Payment Rule, to resolve the account this tender may pay through
                           + "o.PaymentRule "
                           + "FROM C_Order o "
                           + "WHERE o.C_Order_ID = ?";	//	#1..2
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [cCurrencyId, cOrderId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                amtSource = JdbcRead.GetDecimal(rs, 0) ?? 0m;
                openAmt = JdbcRead.GetDecimal(rs, 1) ?? 0m;
                isSOTrx = "Y".Equals(JdbcRead.GetString(rs, 2));
                cConversionTypeId = JdbcRead.GetInt(rs, 3);
                cBPartnerId = JdbcRead.GetInt(rs, 4);
                orderRule = JdbcRead.GetString(rs, 5);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        Log.Fine(" - OpenAmt=" + openAmt + " (Order=" + cOrderId + ",Currency=" + cCurrencyId + ")");
        mTab.SetValue("AmtSource", amtSource);
        mTab.SetValue("OpenAmt", openAmt);
        mTab.SetValue("PayAmt", openAmt);
        mTab.SetValue("DiscountAmt", 0m);
        mTab.SetValue("DifferenceAmt", 0m);
        mTab.SetValue("IsSOTrx", isSOTrx);
        //	Set Currency Type from invoice
        mTab.SetValue("C_ConversionType_ID", cConversionTypeId);
        //	Set BP from Document
        mTab.SetValue("C_BPartner_ID", cBPartnerId);
        //	The partner just changed, so any bank account carried by this row comes from the
        //	previously selected document. It is kept only when it serves this order partner and
        //	this payment rule, and an account is picked automatically only when the tender pays
        //	through one, with the same rule MPaySelectionCheck applies. The row keeps its own
        //	rule when it already has one, as MPaySelectionLine.setOrder does.
        var rowRule = mTab.GetValue("PaymentRule") as string;
        var payableOrderId = PayableAccount(ctx, mTab,
            rowRule ?? orderRule, cBPartnerId);
        mTab.SetValue("C_BP_BankAccount_ID",
            payableOrderId == 0 ? null : (object)payableOrderId);
        return "";
    }	//	PaySel_Order

    /// <summary>
    /// Get Amount from payroll movement (Java <c>payrollMovement</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string PayrollMovement(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        //	get value
        if (value is not int movementValue)
        {
            return "";
        }

        var hrMovementId = movementValue;
        if (hrMovementId == 0)
        {
            return "";
        }

        //	Get amount from movement
        var movement = new X_HR_Movement(ctx, hrMovementId, null);
        var concept = new X_HR_Concept(ctx, movement.HR_Concept_ID, null);
        if (!COLUMNTYPE_Amount.Equals(concept.ColumnType))
        {
            return "@HR_Concept_ID@ <> @Amount@";
        }

        //	Valid payroll
        var payroll = new X_HR_Payroll(ctx, movement.HR_Payroll_ID, null);
        if (payroll.C_Charge_ID == 0)
        {
            return "@C_Charge_ID@ @NotFound@";
        }

        //	Get Amount
        mTab.SetValue("PayAmt", movement.Amount);
        mTab.SetValue("C_Charge_ID", payroll.C_Charge_ID);
        //	Set BP from Document
        mTab.SetValue("C_BPartner_ID", movement.C_BPartner_ID);
        return "";
    }

    /// <summary>
    /// Payment Selection Line - Bank Account (Java <c>bankAccount</c>, FR [ 297 ]).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string BankAccount(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        //	Valid callout
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        //	get value
        if (value is not int bankAccountValue)
        {
            return "";
        }

        var cBankAccountId = bankAccountValue;
        if (cBankAccountId == 0)
        {
            return "";
        }

        //
        //	Java: MBankAccount.get(ctx, id), which is not ported; the generated row is its only base and
        //	MBankAccount.get never returns null either, so the null check below is the Java one.
        var account = new X_C_BankAccount(ctx, cBankAccountId, null);
        //	Valid Account
        if (account is null)
        {
            return "";
        }

        //	Set currency
        mTab.SetValue("C_Currency_ID", account.C_Currency_ID);
        //	Ok
        return "";
    }

    /**************************************************************************
     *  Helpers reproducing the unported Env members
     *************************************************************************/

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

    /// <summary>Java <c>BigDecimal.setScale(scale, RoundingMode.HALF_UP)</c>.</summary>
    /// <param name="value">Value.</param>
    /// <param name="scale">New scale.</param>
    /// <returns>The rounded value.</returns>
    private static decimal SetScale(decimal value, int scale)
        => Math.Round(value, scale, MidpointRounding.AwayFromZero);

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
}
