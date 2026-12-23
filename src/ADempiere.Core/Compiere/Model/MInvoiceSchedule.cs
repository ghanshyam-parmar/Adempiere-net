using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Invoice Schedule Model.
/// Line-for-line port of <c>org.compiere.model.MInvoiceSchedule</c> (210 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>Cache</b>: <c>CCache&lt;Integer, MInvoiceSchedule&gt;</c> -&gt;
/// <see cref="CCache{K,V}"/> of <see cref="int"/>/<see cref="MInvoiceSchedule"/> with the same name and capacity;
/// <c>get_ID()</c> is <see cref="PO.GetID"/>.</description></item>
/// <item><description><b>Calendar substitution</b>: Java works on <c>java.util.Calendar</c>; the port uses
/// <see cref="DateTime"/> with two small private helpers that reproduce the lenient <c>Calendar.set</c> semantics:
/// <c>set(DAY_OF_WEEK, d)</c> -&gt; <see cref="SetDayOfWeek"/> (moves within the same Sunday-based week, exactly like
/// <c>Calendar</c>) and <c>set(DAY_OF_MONTH, d)</c> -&gt; <see cref="SetDayOfMonth"/> (adds the day delta, exactly like
/// the lenient <c>Calendar</c> roll-over). <c>Calendar.add(DAY_OF_YEAR, -7)</c>/<c>add(MONTH, -1)</c> are
/// <see cref="DateTime.AddDays(double)"/>/<see cref="TimeUtil.AddMonths(DateTime?, int)"/>; <c>Calendar.after</c> is the
/// lifted <c>&gt;</c> comparison on <see cref="DateTime"/> (Java would NPE on a null date, the port treats null as "not
/// after", which only skips the same period test). <c>TimeUtil.getDay</c>/<c>getToday</c> are the ported
/// <see cref="TimeUtil.GetDay(DateTime?)"/>/<see cref="TimeUtil.GetToday"/>.</description></item>
/// <item><description><b>Generated constants</b>: the reference-list constants (<c>INVOICEFREQUENCY_*</c>,
/// <c>INVOICEWEEKDAY_*</c>) are not emitted by the C# generator, so they are declared here with the identical Java
/// values (the same substitution the sibling ports use for their reference-list constants). The Java
/// <c>Calendar.DAY_OF_WEEK</c> values are written as their Java int values.</description></item>
/// <item><description><b>Flags</b>: <c>isAmount()</c> becomes <c>IsAmount == "Y"</c> (house rule: Y/N string flags);
/// <c>getAmt()</c>/<c>getInvoiceFrequency()</c>/<c>InvoiceDay*</c>/<c>InvoiceWeekDay*</c> are the generated properties.</description></item>
/// <item><description><b>Logger</b>: the instance <c>PO.log</c> use is replaced by the same per-type static
/// <see cref="CLogger"/> (the ported base types expose no instance logger). <c>serialVersionUID</c> does not exist in
/// C#.</description></item>
/// </list>
/// <para>No Java member was omitted (<c>get</c>, the two constructors, <c>canInvoice</c> and <c>getCalendarDay</c> are
/// ported).</para>
/// </remarks>
public class MInvoiceSchedule : X_C_InvoiceSchedule
{
    /// <summary>Invoice frequency: daily (Java <c>INVOICEFREQUENCY_Daily</c>).</summary>
    private const string INVOICEFREQUENCY_Daily = "D";

    /// <summary>Invoice frequency: weekly (Java <c>INVOICEFREQUENCY_Weekly</c>).</summary>
    private const string INVOICEFREQUENCY_Weekly = "W";

    /// <summary>Invoice frequency: monthly (Java <c>INVOICEFREQUENCY_Monthly</c>).</summary>
    private const string INVOICEFREQUENCY_Monthly = "M";

    /// <summary>Invoice frequency: twice monthly (Java <c>INVOICEFREQUENCY_TwiceMonthly</c>).</summary>
    private const string INVOICEFREQUENCY_TwiceMonthly = "T";

    /// <summary>Invoice week day: Sunday (Java <c>INVOICEWEEKDAY_Sunday</c>).</summary>
    private const string INVOICEWEEKDAY_Sunday = "7";

    /// <summary>Invoice week day: Monday (Java <c>INVOICEWEEKDAY_Monday</c>).</summary>
    private const string INVOICEWEEKDAY_Monday = "1";

    /// <summary>Invoice week day: Tuesday (Java <c>INVOICEWEEKDAY_Tuesday</c>).</summary>
    private const string INVOICEWEEKDAY_Tuesday = "2";

    /// <summary>Invoice week day: Wednesday (Java <c>INVOICEWEEKDAY_Wednesday</c>).</summary>
    private const string INVOICEWEEKDAY_Wednesday = "3";

    /// <summary>Invoice week day: Friday (Java <c>INVOICEWEEKDAY_Friday</c>).</summary>
    private const string INVOICEWEEKDAY_Friday = "5";

    /// <summary>Invoice week day: Saturday (Java <c>INVOICEWEEKDAY_Saturday</c>).</summary>
    private const string INVOICEWEEKDAY_Saturday = "6";

    /// <summary>Logger (Java <c>PO.log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInvoiceSchedule));

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MInvoiceSchedule> s_cache =
        new("C_InvoiceSchedule", 5);

    /// <summary>
    /// Get MInvoiceSchedule from Cache.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_InvoiceSchedule_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>invoice schedule.</returns>
    public static MInvoiceSchedule Get(IDictionary<string, object?> ctx, int C_InvoiceSchedule_ID, string? trxName)
    {
        var retValue = s_cache.Get(C_InvoiceSchedule_ID);
        if (retValue != null)
        {
            return retValue;
        }

        retValue = new MInvoiceSchedule(ctx, C_InvoiceSchedule_ID, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(C_InvoiceSchedule_ID, retValue);
        }

        return retValue;
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_InvoiceSchedule_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MInvoiceSchedule(IDictionary<string, object?> ctx, int C_InvoiceSchedule_ID, string? trxName)
        : base(ctx, C_InvoiceSchedule_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MInvoiceSchedule(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Can I send Invoice.
    /// </summary>
    /// <param name="xDate">date.</param>
    /// <param name="orderAmt">order amount.</param>
    /// <returns>true if I can send Invoice.</returns>
    public bool CanInvoice(DateTime? xDate, decimal? orderAmt)
    {
        //	Amount
        if (IsAmount == "Y" && Amt is { } amt && orderAmt is { } order && order.CompareTo(amt) >= 0)
        {
            return true;
        }

        //	Daily
        if (INVOICEFREQUENCY_Daily.Equals(InvoiceFrequency))
        {
            return true;
        }

        //	Remove time
        xDate = TimeUtil.GetDay(xDate);
        var today = TimeUtil.GetToday();

        //	Weekly
        if (INVOICEFREQUENCY_Weekly.Equals(InvoiceFrequency))
        {
            var cutoff = TimeUtil.GetToday();
            cutoff = SetDayOfWeek(cutoff, GetCalendarDay(InvoiceWeekDayCutoff));
            if (cutoff > today)
            {
                cutoff = cutoff.AddDays(-7);
            }

            var cutoffDate = cutoff;
            Log.Fine("canInvoice - Date=" + xDate + " > Cutoff=" + cutoffDate
                + " - " + (xDate > cutoffDate));
            if (xDate > cutoffDate)
            {
                return false;
            }

            //
            var invoice = TimeUtil.GetToday();
            invoice = SetDayOfWeek(invoice, GetCalendarDay(InvoiceWeekDay));
            if (invoice > today)
            {
                invoice = invoice.AddDays(-7);
            }

            var invoiceDate = invoice;
            Log.Fine("canInvoice - Date=" + xDate + " > Invoice=" + invoiceDate
                + " - " + (xDate > invoiceDate));
            if (xDate > invoiceDate)
            {
                return false;
            }

            return true;
        }

        //	Monthly
        if (INVOICEFREQUENCY_Monthly.Equals(InvoiceFrequency)
            || INVOICEFREQUENCY_TwiceMonthly.Equals(InvoiceFrequency))
        {
            if (InvoiceDayCutoff > 0)
            {
                var cutoff = TimeUtil.GetToday();
                cutoff = SetDayOfMonth(cutoff, InvoiceDayCutoff);
                if (cutoff > today)
                {
                    cutoff = TimeUtil.AddMonths(cutoff, -1);
                }

                var cutoffDate = cutoff;
                Log.Fine("canInvoice - Date=" + xDate + " > Cutoff=" + cutoffDate
                    + " - " + (xDate > cutoffDate));
                if (xDate > cutoffDate)
                {
                    return false;
                }
            }

            var invoice = TimeUtil.GetToday();
            invoice = SetDayOfMonth(invoice, InvoiceDay);
            if (invoice > today)
            {
                invoice = TimeUtil.AddMonths(invoice, -1);
            }

            var invoiceDate = invoice;
            Log.Fine("canInvoice - Date=" + xDate + " > Invoice=" + invoiceDate
                + " - " + (xDate > invoiceDate));
            if (xDate > invoiceDate)
            {
                return false;
            }

            return true;
        }

        //	Bi-Monthly (+15)
        if (INVOICEFREQUENCY_TwiceMonthly.Equals(InvoiceFrequency))
        {
            if (InvoiceDayCutoff > 0)
            {
                var cutoff = TimeUtil.GetToday();
                cutoff = SetDayOfMonth(cutoff, InvoiceDayCutoff + 15);
                if (cutoff > today)
                {
                    cutoff = TimeUtil.AddMonths(cutoff, -1);
                }

                var cutoffDate = cutoff;
                if (xDate > cutoffDate)
                {
                    return false;
                }
            }

            var invoice = TimeUtil.GetToday();
            invoice = SetDayOfMonth(invoice, InvoiceDay + 15);
            if (invoice > today)
            {
                invoice = TimeUtil.AddMonths(invoice, -1);
            }

            var invoiceDate = invoice;
            if (xDate > invoiceDate)
            {
                return false;
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Convert to Calendar day.
    /// </summary>
    /// <param name="day">Invoice Week Day.</param>
    /// <returns>day (Java <c>Calendar.DAY_OF_WEEK</c> value).</returns>
    private int GetCalendarDay(string? day)
    {
        if (INVOICEWEEKDAY_Friday.Equals(day))
        {
            return 6;    //	Calendar.FRIDAY
        }

        if (INVOICEWEEKDAY_Saturday.Equals(day))
        {
            return 7;    //	Calendar.SATURDAY
        }

        if (INVOICEWEEKDAY_Sunday.Equals(day))
        {
            return 1;    //	Calendar.SUNDAY
        }

        if (INVOICEWEEKDAY_Monday.Equals(day))
        {
            return 2;    //	Calendar.MONDAY
        }

        if (INVOICEWEEKDAY_Tuesday.Equals(day))
        {
            return 3;    //	Calendar.TUESDAY
        }

        if (INVOICEWEEKDAY_Wednesday.Equals(day))
        {
            return 4;    //	Calendar.WEDNESDAY
        }

        //	if (INVOICEWEEKDAY_Thursday.equals(day))
        return 5;        //	Calendar.THURSDAY
    }

    /// <summary>
    /// Java <c>Calendar.set(DAY_OF_WEEK, dayOfWeek)</c> for values 1 (Sunday) .. 7 (Saturday): moves within the same
    /// Sunday-based week.
    /// </summary>
    /// <param name="date">date.</param>
    /// <param name="dayOfWeek">Java <c>Calendar</c> day of week.</param>
    /// <returns>the adjusted date.</returns>
    private static DateTime SetDayOfWeek(DateTime date, int dayOfWeek)
        => date.AddDays(dayOfWeek - ((int)date.DayOfWeek + 1));

    /// <summary>
    /// Java <c>Calendar.set(DAY_OF_MONTH, dayOfMonth)</c> (lenient roll-over): adds the day delta.
    /// </summary>
    /// <param name="date">date.</param>
    /// <param name="dayOfMonth">day of month.</param>
    /// <returns>the adjusted date.</returns>
    private static DateTime SetDayOfMonth(DateTime date, int dayOfMonth)
        => date.AddDays(dayOfMonth - date.Day);
}
