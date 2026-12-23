using System.Globalization;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Callout for Allocate Payments.
/// Line-for-line port of <c>org.compiere.model.CalloutPaymentAllocate</c> (192 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> files of the same batch; the namespace (not the folder) follows the Java
/// package.</para>
/// <para><b>Ported members</b> (Java line ranges): <c>invoice</c> (53-127) and <c>amounts</c> (144-189).</para>
/// <para><b>Base class</b>: Java extends <c>CalloutEngine</c>, which is ported
/// (<c>Compiere/Model/CalloutEngine.cs</c>): <see cref="CalloutEngine.Start"/>, its reflective dispatch (the Java method
/// names are lowerCamelCase, the <c>Start</c> lookup falls back to the PascalCase member name) and the
/// <see cref="CalloutEngine"/> logger are inherited unchanged. The callout methods are therefore written as
/// <see cref="Invoice"/> and <see cref="Amounts"/> (the port's member casing; Java <c>invoice</c>/<c>amounts</c>) with
/// the same 5/6-argument signatures the Java source has.</para>
/// <para><b>Logger</b>: Java's inherited <c>protected CLogger log</c> is the inherited <see cref="CalloutEngine"/> logger
/// (exposed there as the instance field <c>Log</c>), so <c>log.fine(...)</c>/<c>log.log(Level.SEVERE, sql, e)</c> become
/// <c>Log.Fine(...)</c>/<c>Log.Log(LogLevel.Severe, sql, e)</c>.</para>
/// <para><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with <see cref="Env.TAB_INFO"/>, exactly the Java calls; the
/// window-context helpers below carry the remaining Java bodies (the same approach as the ported <c>CalloutPayment</c>,
/// which is the closest sibling of this class). <c>Env.ZERO</c> → <c>0m</c>.
/// <c>Env.getContext(ctx, WindowNo, key)</c> is the ported
/// <see cref="Env.GetContext(IDictionary{string,object?},int,string?)"/>.</para>
/// <para><b>Other documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>BigDecimal</c> →
/// <see cref="decimal"/>? with <c>BigDecimal.subtract</c> → the lifted <see cref="decimal"/> subtraction (identical
/// arithmetic; Java throws a <c>NullPointerException</c> on a null tab amount, the lifted operator yields
/// <see langword="null"/> exactly as Java's null <c>BigDecimal</c> would have been produced).</item>
/// <item><c>(Integer) value</c> → <c>value as int?</c> (a null/absent value is the Java
/// <c>null</c>/<c>ClassCastException</c> boundary the ported callouts document); <c>Integer.intValue()</c> → the
/// unboxed <see cref="int"/>; <c>Integer.toString()</c> → <see cref="int.ToString(IFormatProvider)"/> with
/// <see cref="CultureInfo.InvariantCulture"/>.</item>
/// <item>JDBC: <c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c> with a
/// parameter array + <c>DbDataReader</c>, with JdbcRead's JDBC-semantics accessors (0-based ordinal, as in the ported
/// <c>CalloutPayment</c>); <c>SQLException</c> → <see cref="Exception"/> (the ported DB layer throws provider
/// exceptions); <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>. The <c>finally</c> block that closes
/// <c>rs</c>/<c>pstmt</c> is not emitted because both are <c>using</c> declarations in the port (same resource lifetime,
/// no early close).</item>
/// <item><c>MPayment.get_C_Charge_ID()</c>/<c>get_C_Invoice_ID()</c>/<c>get_C_Order_ID()</c> → the generated
/// <see cref="MPayment"/> column properties <c>C_Charge_ID</c>/<c>C_Invoice_ID</c>/<c>C_Order_ID</c>;
/// <c>Msg.getMsg(ctx, "PaymentIsAllocated")</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/>.</item>
/// </list>
/// <para><b>Omitted Java members</b>: none (the Java class has no other member).</para>
/// </remarks>
public class CalloutPaymentAllocate : CalloutEngine
{
    /// <summary>
    /// Payment_Invoice (Java <c>invoice</c>). When Invoice selected - set InvoiceAmt = invoiceOpen - DiscountAmt =
    /// C_Invoice_Discount (ID, DateTrx) - Amount = invoiceOpen (ID) - Discount - WriteOffAmt, OverUnderAmt = 0.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">current Window No.</param>
    /// <param name="mTab">Grid Tab.</param>
    /// <param name="mField">Grid Field.</param>
    /// <param name="value">New Value.</param>
    /// <returns>null or error message.</returns>
    public string Invoice(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField, object? value)
    {
        var cInvoiceId = value as int?;
        if (IsCalloutActive() //	assuming it is resetting value
            || cInvoiceId is not { } invoiceId || invoiceId == 0)
        {
            return "";
        }

        //	Check Payment
        var cPaymentId = GetContextAsInt(ctx, windowNo, "C_Payment_ID");
        var payment = new MPayment(ctx, cPaymentId, null);
        if (payment.C_Charge_ID != 0 || payment.C_Invoice_ID != 0
            || payment.C_Order_ID != 0)
        {
            return Msg.GetMsg(ctx, "PaymentIsAllocated");
        }

        //
        mTab.SetValue("DiscountAmt", 0m);
        mTab.SetValue("WriteOffAmt", 0m);
        mTab.SetValue("OverUnderAmt", 0m);

        var cInvoicePayScheduleId = 0;
        if (Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_Invoice_ID") == invoiceId
            && Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID") != 0)
        {
            cInvoicePayScheduleId = Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID");
        }

        //  Payment Date
        var ts = GetContextAsDate(ctx, windowNo, "DateTrx");
        //
        const string Sql = "SELECT C_BPartner_ID,C_Currency_ID," //	1..2
                           + " invoiceOpen(C_Invoice_ID, ?)," //	3		#1
                           + " invoiceDiscount(C_Invoice_ID,?,?), IsSOTrx " //	4..5	#2/3
                           + "FROM C_Invoice WHERE C_Invoice_ID=?"; //			#4
        try
        {
            using var pstmt = DB.PrepareStatement(Sql,
                [cInvoicePayScheduleId, ts, cInvoicePayScheduleId, invoiceId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	mTab.setValue("C_BPartner_ID", new Integer(rs.getInt(1)));
                //	int C_Currency_ID = rs.getInt(2);					//	Set Invoice Currency
                //	mTab.setValue("C_Currency_ID", new Integer(C_Currency_ID));
                //
                var invoiceOpen = JdbcRead.GetDecimal(rs, 2); //	Set Invoice OPen Amount
                if (invoiceOpen is null)
                {
                    invoiceOpen = 0m;
                }

                var discountAmt = JdbcRead.GetDecimal(rs, 3); //	Set Discount Amt
                if (discountAmt is null)
                {
                    discountAmt = 0m;
                }

                mTab.SetValue("InvoiceAmt", invoiceOpen);
                mTab.SetValue("Amount", invoiceOpen - discountAmt);
                mTab.SetValue("DiscountAmt", discountAmt);
                //  reset as dependent fields get reset
                SetContext(ctx, windowNo, "C_Invoice_ID", invoiceId.ToString(CultureInfo.InvariantCulture));
                mTab.SetValue("C_Invoice_ID", invoiceId);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        return "";
    } //	invoice

    /// <summary>
    /// Payment_Amounts (Java <c>amounts</c>). Change of: IsOverUnderPayment -&gt; set OverUnderAmt to 0;
    /// C_Currency_ID, C_ConvesionRate_ID -&gt; convert all; PayAmt, DiscountAmt, WriteOffAmt, OverUnderAmt -&gt;
    /// PayAmt make sure that add up to InvoiceOpenAmt.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">current Window No.</param>
    /// <param name="mTab">Grid Tab.</param>
    /// <param name="mField">Grid Field.</param>
    /// <param name="value">New Value.</param>
    /// <param name="oldValue">Old Value.</param>
    /// <returns>null or error message.</returns>
    public string Amounts(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value, object? oldValue)
    {
        if (IsCalloutActive()) //	assuming it is resetting value
        {
            return "";
        }

        //	No Invoice
        var cInvoiceId = GetContextAsInt(ctx, windowNo, "C_Invoice_ID");
        if (cInvoiceId == 0)
        {
            return "";
        }

        //	Get Info from Tab
        var amount = mTab.GetValue("Amount") as decimal?;
        var discountAmt = mTab.GetValue("DiscountAmt") as decimal?;
        var writeOffAmt = mTab.GetValue("WriteOffAmt") as decimal?;
        var overUnderAmt = mTab.GetValue("OverUnderAmt") as decimal?;
        var invoiceAmt = mTab.GetValue("InvoiceAmt") as decimal?;
        Log.Fine("Amt=" + amount + ", Discount=" + discountAmt
                 + ", WriteOff=" + writeOffAmt + ", OverUnder=" + overUnderAmt
                 + ", Invoice=" + invoiceAmt);

        //	Changed Column
        var colName = mField.GetColumnName();
        //  PayAmt - calculate write off
        if (colName == "Amount")
        {
            var overUnderPayment = "Y".Equals(Env.GetContext(ctx, windowNo, "IsOverUnderPayment"));
            if (overUnderPayment)
            {
                overUnderAmt = invoiceAmt - amount - discountAmt - writeOffAmt;
                mTab.SetValue("OverUnderAmt", overUnderAmt);
            }
            else
            {
                writeOffAmt = invoiceAmt - amount - discountAmt - overUnderAmt;
                mTab.SetValue("WriteOffAmt", writeOffAmt);
            }
        }
        else //  calculate Amount
        {
            amount = invoiceAmt - discountAmt - writeOffAmt - overUnderAmt;
            mTab.SetValue("Amount", amount);
        }

        return "";
    } //	amounts

    /// <summary>Sets a window context value (Java <c>Env.setContext(Properties, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; null/empty removes the key.</param>
    private static void SetContext(IDictionary<string, object?> ctx, int windowNo, string context, string? value)
    {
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
    private int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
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
    private DateTime? GetContextAsDate(IDictionary<string, object?> ctx, int windowNo, string context)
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
} //	CalloutPaymentAllocate
