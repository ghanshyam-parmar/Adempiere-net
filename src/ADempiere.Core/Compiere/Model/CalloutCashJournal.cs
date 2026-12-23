using System.Globalization;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Cash Book Journal Callouts.
/// Line-for-line port of <c>org.compiere.model.CalloutCashJournal</c> (161 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>), whose
/// <see cref="CalloutEngine.Start"/> dispatches the <c>AD_Column.Callout</c> names to <see cref="Invoice"/> and
/// <see cref="Amounts"/> (the Java methods are <c>invoice</c>/<c>amounts</c>; the port uses PascalCase and
/// <see cref="CalloutEngine.GetMethod"/> accepts both forms, as documented there).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?.</description></item>
/// <item><description><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/>
/// and <see cref="System.Data.Common.DbDataReader"/> (Java's positional <c>setInt</c>/<c>setTimestamp</c> calls become
/// the nullable-object parameter array of the ported helper); Java's 1-based reader ordinals become 0-based
/// <see cref="JdbcRead"/> calls; <c>DB.close(rs, pstmt)</c> → <c>using</c> declarations.</description></item>
/// <item><description><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContext(ctx, WindowNo, TabNo, context)</c>/<c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with
/// <see cref="Env.TAB_INFO"/>, exactly the Java calls. <see cref="GetContextAsDate"/> stays a local helper for Java's
/// <c>Env.getContextAsDate</c>.
/// They read/write the very same <c>"WindowNo|TabNo|key"</c> / <c>"WindowNo|key"</c> context entries as Java.
/// <c>Env.setContext(ctx, WindowNo, "InvTotalAmt", value)</c> → a direct dictionary write of that entry;
/// <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares no arithmetic constants);
/// <c>Env.getContextAsDate</c> parses with the ported <see cref="DisplayType.GetTimestampFormat_Default()"/>, exactly the
/// format Java uses.</description></item>
/// <item><description><b>Casts</b>: <c>(Integer)value</c> → <c>value as int?</c> with Java's null/zero guard kept.
/// Java's <c>(BigDecimal)mTab.getValue(...)</c> values are cast with <c>as decimal?</c> and Java's own
/// <c>null → Env.ZERO</c> handling is applied.</description></item>
/// <item><description><b>Result-set numbers</b>: Java's <c>rs.getBigDecimal(3)</c> can be JDBC <c>null</c>; the port
/// keeps the value nullable and applies Java's own <c>negate</c>/<c>subtract</c> arithmetic only on non-null values
/// (a JDBC null would have thrown in Java's <c>BigDecimal.negate()</c> as well), i.e. a null amount is read as zero
/// before the same subtraction.</description></item>
/// <item><description><c>SQLException</c> → <see cref="Exception"/> (C# has no checked exceptions);
/// <c>log.log(Level.SEVERE, …)</c> → the inherited <see cref="CalloutEngine.Log"/>; <c>e.getLocalizedMessage()</c> →
/// <see cref="Exception.Message"/>.</description></item>
/// </list>
/// <para><b>Location</b>: staging folder <c>Compiere/Model/Staging</c> (compile-isolated); eventual home
/// <c>Compiere/Model/CalloutCashJournal.cs</c> in namespace <see cref="Compiere.Model"/>.</para>
/// </remarks>
public class CalloutCashJournal : CalloutEngine
{
    /// <summary>
    /// Cash Journal Line Invoice: when an invoice is selected, sets <c>C_Currency_ID</c>, <c>Amount</c>,
    /// <c>DiscountAmt</c> and <c>WriteOffAmt</c> (Java <c>invoice</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Model tab.</param>
    /// <param name="gridField">Model field.</param>
    /// <param name="value">The new value (the selected <c>C_Invoice_ID</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Invoice(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        if (IsCalloutActive()) //	assuming it is resetting value
        {
            return "";
        }

        var cInvoiceId = value as int?;
        if (cInvoiceId is null or 0)
        {
            gridTab.SetValue("C_Currency_ID", null);
            return "";
        }

        var invoiceId = cInvoiceId.GetValueOrDefault();

        var cInvoicePayScheduleId = 0;
        if (Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_Invoice_ID") == invoiceId
            && Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID") != 0)
        {
            cInvoicePayScheduleId = Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "C_InvoicePaySchedule_ID");
        }

        //  Date
        var ts = GetContextAsDate(ctx, windowNo, "DateAcct"); //  from C_Cash
        if (ts is null)
        {
            ts = DateTime.Now;
        }

        //
        const string Sql = "SELECT C_BPartner_ID, C_Currency_ID,"		//	1..2
                           + "invoiceOpen(C_Invoice_ID, ?), IsSOTrx, "			//	3..4
                           + "invoiceDiscount(C_Invoice_ID,?,?) "              //  5
                           + "FROM C_Invoice WHERE C_Invoice_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql,
                [cInvoicePayScheduleId, ts, cInvoicePayScheduleId, invoiceId]);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                gridTab.SetValue("C_Currency_ID", JdbcRead.GetInt(rs, 1));
                var payAmt = JdbcRead.GetDecimal(rs, 2) ?? 0m;
                var discountAmt = JdbcRead.GetDecimal(rs, 4) ?? 0m;
                var isSOTrx = JdbcRead.GetString(rs, 3) == "Y";
                if (!isSOTrx)
                {
                    payAmt = -payAmt;
                    discountAmt = -discountAmt;
                }

                //
                gridTab.SetValue("Amount", payAmt - discountAmt);
                gridTab.SetValue("DiscountAmt", discountAmt);
                gridTab.SetValue("WriteOffAmt", 0m); //	Env.ZERO
                ctx[windowNo + "|" + "InvTotalAmt"] = payAmt.ToString(CultureInfo.InvariantCulture);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "invoice", e);
            return e.Message;
        }

        return "";
    } //	CashJournal_Invoice

    /// <summary>
    /// Cash Journal Line Invoice Amounts: when <c>DiscountAmt</c>, <c>Amount</c> or <c>WriteOffAmt</c> change, makes
    /// sure that they add up to <c>InvTotalAmt</c> (created by <see cref="Invoice"/>) (Java <c>amounts</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Model tab.</param>
    /// <param name="gridField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Amounts(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        //  Needs to be Invoice
        if (IsCalloutActive() || !"I".Equals(gridTab.GetValue("CashType")))
        {
            return "";
        }

        //  Check, if InvTotalAmt exists
        var total = Env.GetContext(ctx, windowNo, "InvTotalAmt");
        if (total.Length == 0)
        {
            return "";
        }

        var invTotalAmt = decimal.Parse(total, NumberStyles.Float, CultureInfo.InvariantCulture);

        var payAmt = gridTab.GetValue("Amount") as decimal? ?? 0m;
        var discountAmt = gridTab.GetValue("DiscountAmt") as decimal? ?? 0m;
        var writeOffAmt = gridTab.GetValue("WriteOffAmt") as decimal? ?? 0m;
        var colName = gridField.GetColumnName();
        Log.Fine(colName + " - Invoice=" + invTotalAmt
                + " - Amount=" + payAmt + ", Discount=" + discountAmt + ", WriteOff=" + writeOffAmt);

        //  Amount - calculate write off
        if (colName == "Amount")
        {
            writeOffAmt = invTotalAmt - payAmt - discountAmt;
            gridTab.SetValue("WriteOffAmt", writeOffAmt);
        }
        else //  calculate PayAmt
        {
            payAmt = invTotalAmt - discountAmt - writeOffAmt;
            gridTab.SetValue("Amount", payAmt);
        }

        return "";
    } //	amounts

    /// <summary>Returns a window context value converted to a date (Java
    /// <c>Env.getContextAsDate(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date, or <see langword="null"/> when the context value cannot be parsed.</returns>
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
} //	CalloutCashJournal
