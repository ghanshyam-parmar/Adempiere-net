using System.Globalization;
using System.Reflection;
using System.Text;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment Callouts. <c>org.compiere.model.CalloutPayment.*</c>
/// Port of <c>org.compiere.model.CalloutPayment</c> (482 lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Covered Java members</b>: <c>invoice</c> (45-128), <c>order</c> (130-195), <c>charge</c>
/// (200-228), <c>docType</c> (230-281), <c>amounts</c> (283-481). Java's "Deleted project method"
/// comment (197-198) has no member to port.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Base class</b>: Java extends <c>CalloutEngine</c>, which (like the <c>Callout</c> interface)
/// is not ported. The public <see cref="Start"/> reproduces <c>CalloutEngine.start</c> — reflective lookup, the
/// 5/6-argument contract (the 6-argument form carries <c>oldValue</c>, which <see cref="Amounts"/> needs) and the
/// exception-to-message conversion — with exactly the 7-argument signature the ported
/// <c>GridTab.ProcessCallout</c> locates by reflection, mirroring <c>Compiere/Model/Stage5/CalloutOrder.cs</c>.</description></item>
/// <item><description><b>Method names</b>: ported members are PascalCase; <see cref="Start"/> accepts the Java
/// (lowerCamelCase) name from the <c>AD_Column.Callout</c> definition and falls back to its PascalCase form.</description></item>
/// <item><description><b>Properties → <see cref="IDictionary{TKey,TValue}"/></b>: <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?.</description></item>
/// <item><description><b>Numeric/date types</b>: <c>BigDecimal</c> → <see cref="decimal"/>? and <c>Env.ZERO</c> →
/// <c>0m</c> (the ported <see cref="Env"/> declares no <c>ZERO</c>); <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>BigDecimal.setScale(n, RoundingMode.HALF_UP)</c> →
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>.</description></item>
/// <item><description><b>JDBC</b>: <c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters,
/// trxName)</c>/<c>DbDataReader</c> with <see cref="JdbcRead"/>'s JDBC-semantics accessors; <c>SQLException</c> →
/// <see cref="Exception"/> (the ported DB layer throws provider exceptions, and the ported <c>CalloutOrder</c> catches
/// <see cref="Exception"/> for the same JDBC blocks). <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>,
/// which is what Java returns for a plain exception.</description></item>
/// <item><description><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with <see cref="Env.TAB_INFO"/>, exactly the Java calls; the
/// window-context helpers below carry the remaining Java bodies (the same approach as the ported <c>CalloutOrder</c>).
/// <c>Env.getContextAsInt(ctx, "$C_Currency_ID")</c> is the ported two-argument overload.
/// <c>Env.getContext(ctx, WindowNo, key)</c>/<c>Env.setContext</c> map to <see cref="Env.GetContext(IDictionary{string,object?},int,string?)"/>
/// and the private <c>SetContext</c> helper.</description></item>
/// <item><description><b>MDocType</b>: Java's generated <c>isSOTrx()</c> boolean accessor is the C# generated
/// <c>IsSOTrx</c> text column, so the comparison is written <c>dt.IsSOTrx == "Y"</c>; the Java
/// <c>setContext(..., dt.isSOTrx() ? "Y" : "N")</c> keeps the same Y/N result.</description></item>
/// <item><description><b>Grid values</b>: Java's <c>(BigDecimal) mTab.getValue(...)</c> casts become
/// <c>as decimal?</c> with a <c>0m</c> fallback (Java NPEs on a null tab amount; the arithmetic would then be the
/// same as on <c>Env.ZERO</c>), <c>(Integer) value</c> becomes an <c>is int</c> pattern test, and
/// <c>mTab.getValueAsBoolean(MPayment.COLUMNNAME_Processed)</c> is the ported
/// <c>GridTab.GetValueAsBoolean</c>.</description></item>
/// <item><description><b>Null handling</b>: <c>InvoiceOpen</c>/<c>DiscountAmt</c>/<c>GrandTotal</c> default to
/// <c>0m</c> as in Java; <c>currency.getStdPrecision()</c> uses the generated <c>StdPrecision</c> property of
/// <see cref="MCurrency"/>.</description></item>
/// </list>
/// </remarks>
public class CalloutPayment
{
    /// <summary>Logger (Java <c>CalloutEngine.log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CalloutPayment));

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
    /// Payment_Invoice (Java <c>invoice</c>). When Invoice selected - set C_Currency_ID - C_BPartner_ID -
    /// DiscountAmt = C_Invoice_Discount (ID, DateTrx) - PayAmt = invoiceOpen (ID) - Discount - WriteOffAmt = 0.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Invoice(IDictionary<string, object?> ctx, int windowNo, GridTab mTab,
        GridField mField, object? value)
    {
        var cInvoiceId = value as int?;
        if (IsCalloutActive() //	assuming it is resetting value
            || cInvoiceId is not { } invoiceId || invoiceId == 0)
        {
            return "";
        }

        mTab.SetValue("C_Order_ID", null);
        mTab.SetValue("C_Charge_ID", null);
        mTab.SetValue("IsPrepayment", false);
        //
        mTab.SetValue("DiscountAmt", 0m);
        mTab.SetValue("WriteOffAmt", 0m);
        // mTab.SetValue ("IsOverUnderPayment", Boolean.FALSE);
        mTab.SetValue("OverUnderAmt", 0m);
        var cInvoicePayScheduleId = 0;
        if (Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_Invoice_ID") == invoiceId
            && Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID") != 0)
        {
            cInvoicePayScheduleId = Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID");
        }

        // Payment Date
        var ts = mTab.GetValue("DateTrx") as DateTime?;
        if (ts is null)
        {
            ts = DateTime.Now;
        }

        //
        const string Sql = "SELECT C_BPartner_ID,C_Currency_ID," // 1..2
                           + " invoiceOpen(C_Invoice_ID, ?)," // 3 #1
                           + " invoiceDiscount(C_Invoice_ID,?,?), IsSOTrx " // 4..5 #2/3
                           + "FROM C_Invoice WHERE C_Invoice_ID=?"; // #4
        try
        {
            using var pstmt = DB.PrepareStatement(Sql,
                [cInvoicePayScheduleId, ts, cInvoicePayScheduleId, invoiceId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                mTab.SetValue("C_BPartner_ID", JdbcRead.GetInt(rs, 0));
                var cCurrencyId = JdbcRead.GetInt(rs, 1); // Set Invoice Currency
                mTab.SetValue("C_Currency_ID", cCurrencyId);
                //
                var invoiceOpen = JdbcRead.GetDecimal(rs, 2); // Set Invoice
                // OPen Amount
                if (invoiceOpen is null)
                {
                    invoiceOpen = 0m;
                }

                var discountAmt = JdbcRead.GetDecimal(rs, 3); // Set Discount
                // Amt
                if (discountAmt is null)
                {
                    discountAmt = 0m;
                }

                mTab.SetValue("PayAmt", invoiceOpen - discountAmt);
                mTab.SetValue("DiscountAmt", discountAmt);
                // reset as dependent fields get reset
                SetContext(ctx, windowNo, "C_Invoice_ID", invoiceId
                    .ToString(CultureInfo.InvariantCulture));
                mTab.SetValue("C_Invoice_ID", invoiceId);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        return DocType(ctx, windowNo, mTab, mField, value);
    } // invoice

    /// <summary>
    /// Payment_Order (Java <c>order</c>). When Waiting Payment Order selected - set C_Currency_ID -
    /// C_BPartner_ID - DiscountAmt = C_Invoice_Discount (ID, DateTrx) - PayAmt = invoiceOpen (ID) - Discount -
    /// WriteOffAmt = 0.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Order(IDictionary<string, object?> ctx, int windowNo, GridTab mTab,
        GridField mField, object? value)
    {
        var cOrderId = value as int?;
        if (IsCalloutActive() //	assuming it is resetting value
            || cOrderId is not { } orderId || orderId == 0)
        {
            return "";
        }

        mTab.SetValue("C_Invoice_ID", null);
        mTab.SetValue("C_Charge_ID", null);
        mTab.SetValue("IsPrepayment", true);
        //
        mTab.SetValue("DiscountAmt", 0m);
        mTab.SetValue("WriteOffAmt", 0m);
        mTab.SetValue("IsOverUnderPayment", false);
        mTab.SetValue("OverUnderAmt", 0m);
        // Payment Date
        var ts = mTab.GetValue("DateTrx") as DateTime?;
        if (ts is null)
        {
            ts = DateTime.Now;
        }

        //
        const string Sql = "SELECT COALESCE(Bill_BPartner_ID, C_BPartner_ID) as C_BPartner_ID "
                           + ", C_Currency_ID "
                           + ", GrandTotal "
                           + "FROM C_Order WHERE C_Order_ID=?"; // #1
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [orderId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                mTab.SetValue("C_BPartner_ID", JdbcRead.GetInt(rs, 0));
                var cCurrencyId = JdbcRead.GetInt(rs, 1); // Set Order Currency
                mTab.SetValue("C_Currency_ID", cCurrencyId);
                //
                var grandTotal = JdbcRead.GetDecimal(rs, 2); // Set Pay
                // Amount
                if (grandTotal is null)
                {
                    grandTotal = 0m;
                }

                mTab.SetValue("PayAmt", grandTotal);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        return DocType(ctx, windowNo, mTab, mField, value);
    } // order

    // 2008/07/18 Globalqss [ 2021745 ]
    // Deleted project method

    /// <summary>
    /// Payment_Charge (Java <c>charge</c>). - reset - C_BPartner_ID, Invoice, Order, Project, Discount, WriteOff.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Charge(IDictionary<string, object?> ctx, int windowNo, GridTab mTab,
        GridField mField, object? value)
    {
        var cChargeId = value as int?;
        if (IsCalloutActive() //	assuming it is resetting value
            || cChargeId is not { } chargeId || chargeId == 0)
        {
            return "";
        }

        mTab.SetValue("C_Invoice_ID", null);
        mTab.SetValue("C_Order_ID", null);
        // 2008/07/18 Globalqss [ 2021745 ]
        // mTab.SetValue ("C_Project_ID", null);
        mTab.SetValue("IsPrepayment", false);
        //
        mTab.SetValue("DiscountAmt", 0m);
        mTab.SetValue("WriteOffAmt", 0m);
        mTab.SetValue("IsOverUnderPayment", false);
        mTab.SetValue("OverUnderAmt", 0m);
        return "";
    } // charge

    /// <summary>
    /// Payment_Document Type (Java <c>docType</c>). Verify that Document Type (AP/AR) and Invoice (SO/PO) are in
    /// sync.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string DocType(IDictionary<string, object?> ctx, int windowNo, GridTab mTab,
        GridField mField, object? value)
    {
        var cInvoiceId = GetContextAsInt(ctx, windowNo, "C_Invoice_ID");
        var cOrderId = GetContextAsInt(ctx, windowNo, "C_Order_ID");
        var cDocTypeId = GetContextAsInt(ctx, windowNo, "C_DocType_ID");
        Log.Fine("Payment_DocType - C_Invoice_ID=" + cInvoiceId
                 + ", C_DocType_ID=" + cDocTypeId);
        MDocType? dt = null;
        if (cDocTypeId != 0)
        {
            dt = MDocType.Get(ctx, cDocTypeId);
            SetContext(ctx, windowNo, "IsSOTrx", dt.IsSOTrx == "Y" ? "Y" : "N");
        }

        // Invoice
        if (cInvoiceId != 0)
        {
            var inv = new MInvoice(ctx, cInvoiceId, null);
            if (dt is not null)
            {
                if (inv.isSOTrx() != (dt.IsSOTrx == "Y"))
                {
                    return "PaymentDocTypeInvoiceInconsistent";
                }
            }
        }

        // globalqss - Allow prepayment to Purchase Orders
        // Order Waiting Payment (can only be SO)
        // if (C_Order_ID != 0 && dt != null && !dt.isSOTrx())
        // return "PaymentDocTypeInvoiceInconsistent";
        // Order
        if (cOrderId != 0)
        {
            var ord = new MOrder(ctx, cOrderId, null);
            if (dt is not null)
            {
                if (ord.isSOTrx() != (dt.IsSOTrx == "Y"))
                {
                    return "PaymentDocTypeInvoiceInconsistent";
                }
            }
        }

        return "";
    } // docType

    /// <summary>
    /// Payment_Amounts (Java <c>amounts</c>). Change of: - IsOverUnderPayment -&gt; set OverUnderAmt to 0 -
    /// C_Currency_ID, C_ConvesionRate_ID -&gt; convert all - PayAmt, DiscountAmt, WriteOffAmt, OverUnderAmt -&gt;
    /// PayAmt make sure that add up to InvoiceOpenAmt.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Amounts(IDictionary<string, object?> ctx, int windowNo, GridTab mTab,
        GridField mField, object? value, object? oldValue)
    {
        if (IsCalloutActive()) //	assuming it is resetting value
        {
            return "";
        }

        var cInvoiceId = GetContextAsInt(ctx, windowNo, "C_Invoice_ID");
        // New Payment
        if (GetContextAsInt(ctx, windowNo, "C_Payment_ID") == 0
            && GetContextAsInt(ctx, windowNo, "C_BPartner_ID") == 0
            && cInvoiceId == 0)
        {
            return "";
        }

        // Changed Column
        var colName = mField.GetColumnName();
        if (colName.Equals("IsOverUnderPayment") // Set Over/Under Amt to
            // Zero
            || !"Y".Equals(Env.GetContext(ctx, windowNo, "IsOverUnderPayment")))
        {
            mTab.SetValue("OverUnderAmt", 0m);
        }

        var cInvoicePayScheduleId = 0;
        if (Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_Invoice_ID") == cInvoiceId
            && Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID") != 0)
        {
            cInvoicePayScheduleId = Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID");
        }

        // Get Open Amount & Invoice Currency
        var invoiceOpenAmt = 0m;
        var cCurrencyInvoiceId = 0;
        if (cInvoiceId != 0)
        {
            var ts = mTab.GetValue("DateTrx") as DateTime?;
            if (ts is null)
            {
                ts = DateTime.Now;
            }

            const string Sql = "SELECT C_BPartner_ID,C_Currency_ID," // 1..2
                               + " invoiceOpen(C_Invoice_ID,?)," // 3 #1
                               + " invoiceDiscount(C_Invoice_ID,?,?), IsSOTrx " // 4..5 #2/3
                               + "FROM C_Invoice WHERE C_Invoice_ID=?"; // #4
            try
            {
                using var pstmt = DB.PrepareStatement(Sql,
                    [cInvoicePayScheduleId, ts, cInvoicePayScheduleId, cInvoiceId], null);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    cCurrencyInvoiceId = JdbcRead.GetInt(rs, 1);
                    invoiceOpenAmt = JdbcRead.GetDecimal(rs, 2) ?? 0m; // Set Invoice Open
                    // Amount
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, Sql, e);
                return e.Message;
            }
        } // get Invoice Info

        Log.Fine("Open=" + invoiceOpenAmt + ", C_Invoice_ID=" + cInvoiceId
                 + ", C_Currency_ID=" + cCurrencyInvoiceId);
        // Get Info from Tab
        var payAmt = mTab.GetValue("PayAmt") as decimal? ?? 0m;
        var discountAmt = mTab.GetValue("DiscountAmt") as decimal? ?? 0m;
        var writeOffAmt = mTab.GetValue("WriteOffAmt") as decimal? ?? 0m;
        var overUnderAmt = mTab.GetValue("OverUnderAmt") as decimal? ?? 0m;
        Log.Fine("Pay=" + payAmt + ", Discount=" + discountAmt + ", WriteOff="
                 + writeOffAmt + ", OverUnderAmt=" + overUnderAmt);

        // Get Currency Info
        var cCurrencyId = mTab.GetValue("C_Currency_ID") as int?
                          ?? Env.GetContextAsInt(ctx, "$C_Currency_ID");
        var currency = MCurrency.Get(ctx, cCurrencyId);
        var convDate = mTab.GetValue("DateTrx") as DateTime?;
        var cConversionTypeId = 0;
        var ii = mTab.GetValue("C_ConversionType_ID") as int?;
        if (ii is { } conversionTypeValue)
        {
            cConversionTypeId = conversionTypeValue;
        }

        var adClientId = GetContextAsInt(ctx, windowNo, "AD_Client_ID");
        var adOrgId = GetContextAsInt(ctx, windowNo, "AD_Org_ID");
        // Get Currency Rate
        var currencyRate = 1m;
        if ((cCurrencyId > 0 && cCurrencyInvoiceId > 0 && cCurrencyId != cCurrencyInvoiceId)
            || colName.Equals("C_Currency_ID")
            || colName.Equals("C_ConversionType_ID"))
        {
            Log.Fine("InvCurrency=" + cCurrencyInvoiceId + ", PayCurrency="
                     + cCurrencyId + ", Date=" + convDate + ", Type="
                     + cConversionTypeId);
            var rate = MConversionRate.GetRate(cCurrencyInvoiceId,
                cCurrencyId, convDate, cConversionTypeId, adClientId,
                adOrgId);
            if (rate is not { } conversionRate || conversionRate == 0m)
            {
                // mTab.SetValue("C_Currency_ID", new
                // Integer(C_Currency_Invoice_ID)); // does not work
                if (cCurrencyInvoiceId == 0)
                {
                    return ""; // no error message when no invoice is selected
                }

                return "NoCurrencyConversion";
            }

            //
            currencyRate = conversionRate;
            invoiceOpenAmt = SetScale(invoiceOpenAmt * currencyRate, currency.StdPrecision);
            Log.Fine("Rate=" + currencyRate + ", InvoiceOpenAmt="
                     + invoiceOpenAmt);
        }

        // Currency Changed - convert all
        if (colName.Equals("C_Currency_ID")
            || colName.Equals("C_ConversionType_ID"))
        {
            payAmt = SetScale(payAmt * currencyRate, currency.StdPrecision);
            mTab.SetValue("PayAmt", payAmt);
            discountAmt = SetScale(discountAmt * currencyRate, currency.StdPrecision);
            mTab.SetValue("DiscountAmt", discountAmt);
            writeOffAmt = SetScale(writeOffAmt * currencyRate, currency.StdPrecision);
            mTab.SetValue("WriteOffAmt", writeOffAmt);
            overUnderAmt = SetScale(overUnderAmt * currencyRate, currency.StdPrecision);
            mTab.SetValue("OverUnderAmt", overUnderAmt);
        }
        // No Invoice - Set Discount, Witeoff, Under/Over to 0
        else if (cInvoiceId == 0)
        {
            if (discountAmt != 0m)
            {
                mTab.SetValue("DiscountAmt", 0m);
            }

            if (writeOffAmt != 0m)
            {
                mTab.SetValue("WriteOffAmt", 0m);
            }

            if (overUnderAmt != 0m)
            {
                mTab.SetValue("OverUnderAmt", 0m);
            }
        }
        else
        {
            var processed = mTab.GetValueAsBoolean(MPayment.COLUMNNAME_Processed);
            if (colName.Equals("PayAmt")
                && (!processed)
                && "Y".Equals(Env.GetContext(ctx, windowNo, "IsOverUnderPayment")))
            {
                overUnderAmt = invoiceOpenAmt - payAmt - discountAmt - writeOffAmt;
                mTab.SetValue("OverUnderAmt", overUnderAmt);
            }
            else if (colName.Equals("PayAmt")
                     && (!processed))
            {
                writeOffAmt = invoiceOpenAmt - payAmt - discountAmt - overUnderAmt;
                mTab.SetValue("WriteOffAmt", writeOffAmt);
            }
            else if (colName.Equals("IsOverUnderPayment")
                     && (!processed))
            {
                var overUnderPaymentActive = "Y".Equals(Env.GetContext(ctx,
                    windowNo, "IsOverUnderPayment"));
                if (overUnderPaymentActive)
                {
                    overUnderAmt = invoiceOpenAmt - payAmt - discountAmt;
                    mTab.SetValue("WriteOffAmt", 0m);
                    mTab.SetValue("OverUnderAmt", overUnderAmt);
                }
                else
                {
                    writeOffAmt = invoiceOpenAmt - payAmt - discountAmt;
                    mTab.SetValue("WriteOffAmt", writeOffAmt);
                    mTab.SetValue("OverUnderAmt", 0m);
                }
            }
            // Added Lines By Goodwill (02-03-2006)
            // Reason: we must make the callout is called just when docstatus is
            // draft
            // Old Code : else // calculate PayAmt
            // New Code :
            else if (!processed) // calculate
                // PayAmt
                // End By Goodwill
            {
                payAmt = invoiceOpenAmt - discountAmt - writeOffAmt - overUnderAmt;
                mTab.SetValue("PayAmt", payAmt);
            }
        }

        return "";
    } // amounts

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

}
