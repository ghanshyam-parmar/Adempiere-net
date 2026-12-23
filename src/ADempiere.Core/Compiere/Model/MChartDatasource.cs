using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Chart Datasource model.
/// Port of <c>org.compiere.model.MChartDatasource</c> (415 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.util.Date</c>/<c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>/<see cref="DateTime"/>?;
/// <c>java.sql.PreparedStatement</c> -&gt; <see cref="SqlStatement"/> from
/// <see cref="DB.PrepareStatement(string, string?)"/>; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>java.text.SimpleDateFormat</c> -&gt;
/// <see cref="SimpleDateFormat"/>; <c>DB.TO_STRING</c> -&gt; <see cref="DB.To_String(string?)"/>; <c>DB.TO_DATE</c>
/// (day precision) -&gt; <see cref="DB.To_Date(DateTime)"/>. The generated <c>get*</c>/<c>set*</c> accessors of
/// <c>X_AD_ChartDatasource</c> are the properties of the ported generated model (<c>ValueColumn</c>,
/// <c>CategoryColumn</c>, <c>DateColumn</c>, <c>SeriesColumn</c>, <c>KeyColumn</c>, <c>FromClause</c>,
/// <c>WhereClause</c>, <c>TimeOffset</c>, <c>Name</c>, <c>AD_Table_ID</c>), and the Y/N column <c>IsTimeSeries</c> of
/// <c>X_AD_Chart</c> is a <see cref="string"/> (<c>"Y"</c>/<c>"N"</c>) in this port, so
/// <c>parent.isTimeSeries()</c> is written <c>parent.IsTimeSeries == "Y"</c>.</para>
/// <para><b>Reference-list constants.</b> The generator of this port does not emit <c>X_AD_Chart</c>'s reference-list
/// constants, so the <c>TIMEUNIT_*</c> values that Java inherits through <c>MChart</c> are declared here with the Java
/// values (the same substitution already used for <c>X_PA_Report</c>'s constants in <c>FinReport</c>): Day <c>"D"</c>,
/// Week <c>"W"</c>, Month <c>"M"</c>, Quarter <c>"Q"</c>, Year <c>"Y"</c>.</para>
/// <para><b>Unported helpers.</b> The ported <see cref="Env"/> has no <c>parseContext</c> and no
/// <c>getContextAsDate</c>; the private <see cref="ParseContext"/> / <see cref="GetContextAsDate"/> helpers below are
/// behaviour-verbatim substitutes for those two members (the same temporary substitutes already used by
/// <c>MLookupFactory</c>/<c>ReportEngine</c> and the document models). Delete them once <see cref="Env"/> gains the
/// members.</para>
/// <para><b>Absent JFreeChart/Java2D — omitted members (pure-render gaps, no chart library invented):</b></para>
/// <list type="bullet">
/// <item><b><c>AddData</c> (Java lines 155-158, 177-208, 230-241, 254-255).</b> Java loads
/// <c>Dataset dataset = parent.getDataset()</c> and the whole row loop branches on the runtime type of that
/// <c>org.jfree.data.general.Dataset</c>: <c>instanceof TimeSeriesCollection</c> (creating
/// <c>TimeSeries</c>/<c>RegularTimePeriod</c> objects <c>Day</c>, <c>Week</c>, <c>Month</c>, <c>Quarter</c>, <c>Year</c>
/// through the <c>Optional</c> wrapper and calling <c>tseries.add</c>/<c>TimeSeriesCollection.addSeries</c>), then
/// <c>instanceof DefaultPieDataset</c> (<c>setValue</c>), <c>instanceof DefaultCategoryDataset</c> (<c>addValue</c>) and
/// <c>instanceof TimeSeriesCollection</c> for the zoom-query map entries. None of those types exists without JFreeChart
/// (and <c>MChart.getDataset()</c>/<c>getCategoryDataset()</c>/<c>getPieDataset()</c>/<c>getXYDataset()</c> are themselves
/// omitted from the ported <see cref="MChart"/> because they return those types), so:
/// <list type="bullet">
/// <item>the dataset population calls are omitted;</item>
/// <item>the <c>TimeSeries</c> accumulation and the final <c>addSeries</c> are omitted;</item>
/// <item>the dataset-type-dependent <c>parent.getQueries().put(...)</c> calls are omitted too, because the key shape
/// (<c>key</c> for a pie dataset, <c>seriesName + "__" + key</c> for category/time-series datasets) is selected by the
/// dataset type and the port cannot know it.</item>
/// </list>
/// The consequence is exactly what Java does when <c>getDataset()</c> returns <see langword="null"/>: the complete SQL
/// (select/category/series/where/role-access/date-scope/group-by/order-by) is built and executed, and each row's
/// <see cref="MQuery"/> is built exactly as Java builds it, but nothing is stored in the parent's query map. The public
/// zoom-query path (<see cref="GetZoomQuery"/>) is fully ported and unaffected. When a chart renderer is ported, the
/// omitted lines only need to be filled in around the marked placeholders in <see cref="AddData"/>.</item>
/// <item><c>serialVersionUID</c> (Java serialization only; no counterpart).</item>
/// </list>
/// <para><b>Java bugs reproduced, not corrected.</b> <see cref="GetZoomQuery"/> accumulates the matching
/// <c>includedIds</c> but never adds them as an <see cref="MQuery"/> restriction, so a match returns the unrestricted
/// query exactly as Java does; its <c>category2</c> parameter is unused in the Java body and is kept for signature
/// parity. <see cref="FormatDate"/> keeps Java's <c>yyyy-w</c>/integer-division behaviour (see the member remarks).</para>
/// <para><b>Rebase note.</b> The ported <see cref="MChart.LoadData"/> still reports that this class does not exist; now
/// that <see cref="MChartDatasource"/> is ported it can construct one per <c>AD_ChartDatasource</c> row and call
/// <see cref="AddData"/>, closing the gap documented on <see cref="MChart"/>.</para>
/// </remarks>
public class MChartDatasource : X_AD_ChartDatasource
{
    /// <summary>Time unit Day (Java's <c>X_AD_Chart.TIMEUNIT_Day</c>).</summary>
    private const string TIMEUNIT_Day = "D";

    /// <summary>Time unit Week (Java's <c>X_AD_Chart.TIMEUNIT_Week</c>).</summary>
    private const string TIMEUNIT_Week = "W";

    /// <summary>Time unit Month (Java's <c>X_AD_Chart.TIMEUNIT_Month</c>).</summary>
    private const string TIMEUNIT_Month = "M";

    /// <summary>Time unit Quarter (Java's <c>X_AD_Chart.TIMEUNIT_Quarter</c>).</summary>
    private const string TIMEUNIT_Quarter = "Q";

    /// <summary>Time unit Year (Java's <c>X_AD_Chart.TIMEUNIT_Year</c>).</summary>
    private const string TIMEUNIT_Year = "Y";

    /// <summary>Logger (Java's inherited <c>log</c>; the ported <see cref="PO"/> exposes no instance logger).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MChartDatasource));

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="AD_ChartDatasource_ID">Chart datasource id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MChartDatasource(IDictionary<string, object?> ctx, int AD_ChartDatasource_ID, string? trxName)
        : base(ctx, AD_ChartDatasource_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction name.</param>
    public MChartDatasource(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Adds the data of this datasource to the chart.
    /// </summary>
    /// <param name="parent">Chart.</param>
    /// <remarks>
    /// <para>SQL construction and execution are ported verbatim (Java lines 72-153 and the query block of 160-252).
    /// The JFreeChart <c>Dataset</c> handling (Java lines 155-158, 177-208, 230-241, 254-255) is omitted because neither
    /// <c>org.jfree.data.*</c> nor <c>MChart.getDataset()</c> exists in the port — see the type remarks for the exact
    /// list and for the justification of the resulting behaviour. Each row still builds its <see cref="MQuery"/> (Java
    /// lines 213-226), the only part of the row loop that does not touch the dataset type.</para>
    /// <para>The <c>try</c>/<c>catch</c>/<c>finally</c> of Java maps to <c>try</c>/<c>catch</c> plus <c>using</c>
    /// declarations (dispose replaces <c>DB.close(rs, pstmt)</c>), and Java's checked <c>SQLException</c> has no C#
    /// counterpart, so the ported block catches <see cref="Exception"/> and wraps it in <see cref="DBException"/> with
    /// the failing SQL (the same substitution used by the other ported JDBC call sites).</para>
    /// </remarks>
    public void AddData(MChart parent)
    {
        var value = ValueColumn;
        string? category;
        var unit = "D";

        if (parent.IsTimeSeries != "Y")
        {
            category = CategoryColumn;
        }
        else
        {
            if (parent.TimeUnit == TIMEUNIT_Week)
            {
                unit = "W";
            }
            else if (parent.TimeUnit == TIMEUNIT_Month)
            {
                unit = "MM";
            }
            else if (parent.TimeUnit == TIMEUNIT_Quarter)
            {
                unit = "Q";
            }
            else if (parent.TimeUnit == TIMEUNIT_Year)
            {
                unit = "Y";
            }

            category = " TRUNC(" + DateColumn + ", '" + unit + "') ";
        }

        string? series = DB.To_String(Name);
        var hasSeries = false;
        if (SeriesColumn is not null)
        {
            series = SeriesColumn;
            hasSeries = true;
        }

        var where = WhereClause;
        if (!global::Compiere.Util.Util.IsEmpty(where))
        {
            where = ParseContext(GetCtx(), parent.GetWindowNo(), where, true);
        }

        var hasWhere = false;

        var sql = "SELECT " + value + ", " + category + ", " + series
                  + " FROM " + FromClause;
        if (!global::Compiere.Util.Util.IsEmpty(where))
        {
            sql += " WHERE " + where;
            hasWhere = true;
        }

        var currentDate = GetContextAsDate(GetCtx(), "#Date");
        DateTime? startDate = null;
        DateTime? endDate = null;

        var scope = parent.TimeScope;
        var offset = TimeOffset;

        if (parent.IsTimeSeries == "Y" && scope != 0)
        {
            offset += -scope;
            startDate = Increment(currentDate, parent.TimeUnit, offset);
            endDate = Increment(startDate, parent.TimeUnit, scope);
        }

        if (startDate is DateTime start && endDate is DateTime end)
        {
            sql += hasWhere ? " AND " : " WHERE ";
            sql += category + ">=TRUNC(" + DB.To_Date(start) + ", '" + unit + "') AND ";
            sql += category + "<=TRUNC(" + DB.To_Date(end) + ", '" + unit + "') ";
        }

        var role = MRole.GetDefault(GetCtx(), false);
        sql = role.AddAccessSQL(sql, null!, true, false);

        if (hasSeries)
        {
            sql += " GROUP BY " + series + ", " + category + " ORDER BY " + series + ", " + category;
        }
        else
        {
            sql += " GROUP BY " + category + " ORDER BY " + category;
        }

        Log.Fine(sql);

        var table = MTable.Get(GetCtx(), AD_Table_ID);
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var key = rs.IsDBNull(1) ? null : rs.GetString(1);
                var seriesName = rs.IsDBNull(2) ? null : rs.GetString(2);
                if (seriesName is null)
                {
                    seriesName = Name;
                }

                //	Java lines 171-175: the restriction applied to the zoom query.
                var queryWhere = "";
                if (hasWhere)
                {
                    queryWhere += where + " AND ";
                }

                queryWhere += series + " = " + DB.To_String(seriesName) + " AND " + category + " = ";
                //	Java lines 177-208 branch here on `dataset instanceof TimeSeriesCollection`; that dataset is not ported,
                //	so the port takes Java's `else` path (Java line 209-211), which uses the category key as-is.
                queryWhere += DB.To_String(key);

                //	Java lines 213-226: built unconditionally for every row. Its only consumer is the dataset-dependent
                //	query-map block below (Java lines 228-241), which is omitted because the map key is selected by the
                //	unported dataset type; the construction is kept so a renderer only needs to add the map writes.
                var query = new MQuery(AD_Table_ID);
                var keyColumns = table?.GetKeyColumns();
                if (keyColumns is not null && keyColumns.Length > 0)
                {
                    var keyCol = keyColumns[0];
                    var whereClause = keyCol + " IN (SELECT " + KeyColumn
                                      + " FROM " + FromClause
                                      + " WHERE " + queryWhere + " )";
                    query.AddRestriction(whereClause);
                    query.SetRecordCount(1);
                }
                else
                {
                    Log.Warning("Without identifiers " + table?.GetTableName());
                }

                //	Java lines 228-241: `parent.getQueries().put(key, query)` (pie dataset) or
                //	`parent.getQueries().put(seriesName + "__" + key, query)` (category/time-series dataset) cannot be
                //	reproduced here, because the key shape is chosen by the dataset type that is not ported.
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql);
        }

        //	Java lines 254-255: the accumulated TimeSeries is added to the TimeSeriesCollection — JFreeChart type, omitted.
    }

    /// <summary>
    /// Increments a date by a number of time units (Java's private <c>increment</c>).
    /// </summary>
    /// <param name="lastDate">Base date.</param>
    /// <param name="timeUnit">Time unit.</param>
    /// <param name="qty">Number of units.</param>
    /// <returns>The incremented date, or <see langword="null"/> when <paramref name="lastDate"/> is null.</returns>
    /// <remarks>
    /// Java uses <c>java.util.Calendar</c>. Substitution: <see cref="DateTime.AddDays"/>/<see cref="DateTime.AddMonths"/>/
    /// <see cref="DateTime.AddYears"/>; a week is Java's <c>WEEK_OF_YEAR</c> (seven days) and a quarter is three months,
    /// and both APIs clamp an out-of-range day of month the same way. Java's <c>timeUnit.equals(...)</c> would throw on a
    /// null unit; the port's comparisons simply do not match (no difference for a configured, non-null unit).
    /// </remarks>
    private static DateTime? Increment(DateTime? lastDate, string? timeUnit, int qty)
    {
        if (lastDate is not DateTime cal)
        {
            return null;
        }

        if (timeUnit == TIMEUNIT_Day)
        {
            cal = cal.AddDays(qty);
        }
        else if (timeUnit == TIMEUNIT_Week)
        {
            cal = cal.AddDays(7 * qty);
        }
        else if (timeUnit == TIMEUNIT_Month)
        {
            cal = cal.AddMonths(qty);
        }
        else if (timeUnit == TIMEUNIT_Quarter)
        {
            cal = cal.AddMonths(3 * qty);
        }
        else if (timeUnit == TIMEUNIT_Year)
        {
            cal = cal.AddYears(qty);
        }

        return cal;
    }

    /// <summary>
    /// Formats a date as the key of a time unit (Java's <c>formatDate</c>).
    /// </summary>
    /// <param name="date">Date.</param>
    /// <param name="timeUnit">Time unit.</param>
    /// <returns>The formatted key.</returns>
    /// <remarks>
    /// Java's <c>SimpleDateFormat</c> is the ported <see cref="SimpleDateFormat"/>; the Java patterns are kept unchanged.
    /// Known limitation of that pre-existing port: Java's week-of-year letter <c>w</c> has no .NET custom-format
    /// equivalent and is passed through as a literal, so the Week pattern <c>yyyy-w</c> formats without a week number.
    /// The other patterns used here (<c>yyyy-MM-dd</c>, <c>yyyy-MMM</c>, <c>yyyy-MM</c>, <c>yyyy</c>) are identical in
    /// both class libraries. A null <paramref name="date"/> is a <c>NullPointerException</c> in Java; the port's
    /// non-nullable parameter fails the same way at the format call.
    /// </remarks>
    public static string FormatDate(DateTime date, string? timeUnit)
    {
        var unitFormat = "yyyy-MM-dd";
        if (timeUnit == TIMEUNIT_Week)
        {
            unitFormat = "yyyy-w";
        }
        else if (timeUnit == TIMEUNIT_Month)
        {
            unitFormat = "yyyy-MMM";
        }
        else if (timeUnit == TIMEUNIT_Quarter)
        {
            unitFormat = "yyyy-MM";
        }
        else if (timeUnit == TIMEUNIT_Year)
        {
            unitFormat = "yyyy";
        }

        var format = new SimpleDateFormat(unitFormat);
        var key = format.Format(date);
        if (timeUnit == TIMEUNIT_Quarter)
        {
            key = ConvertToQuarter(format.Format(date));
        }

        return key;
    }

    /// <summary>
    /// Convert a date formatted as yyyy-MM to yyyy-QQ.
    /// </summary>
    /// <param name="month">Formatted month (yyyy-MM).</param>
    /// <returns>The quarter key.</returns>
    /// <remarks>
    /// Ported verbatim, including Java's integer division: month 12 yields <c>Q5</c> exactly as Java does (Java's own
    /// off-by-one for December), and any value whose length is not seven is returned unchanged.
    /// </remarks>
    public static string ConvertToQuarter(string month)
    {
        if (month.Length != 7)
        {
            return month;
        }

        var mm = month.Substring(5, 2);
        var mon = int.Parse(mm, CultureInfo.InvariantCulture);
        return month.Substring(0, 5) + "Q" + ((mon / 3) + 1);
    }

    /// <summary>
    /// Gets the zoom query of a chart value (Java's <c>getZoomQuery</c>).
    /// </summary>
    /// <param name="parent">Chart.</param>
    /// <param name="value">Value to match (the formatted category key).</param>
    /// <param name="category2">Category (unused by the Java body; kept for signature parity).</param>
    /// <returns>The zoom query, or the no-record query when no row matches.</returns>
    /// <remarks>
    /// <para>Ported verbatim, including the untouched query: Java accumulates the matching <c>includedIds</c> but never
    /// adds them to the query as a restriction, so on a match it returns the (still unrestricted) query and on no match
    /// it returns <c>MQuery.getNoRecordQuery(query.getTableName(), false)</c>. That behaviour is not corrected here.</para>
    /// <para>Java's <c>SQLException</c> has no C# counterpart, so the block catches <see cref="Exception"/> and wraps it
    /// in <see cref="DBException"/> with the failing SQL; <c>DB.close(rs, pstmt)</c> becomes the <c>using</c> scope. A SQL
    /// null in the date column fails at <c>format.format(date)</c> in Java and at <c>GetDateTime</c> here, i.e. the same
    /// failure point for the same malformed row.</para>
    /// </remarks>
    public MQuery GetZoomQuery(MChart parent, string value, string category2)
    {
        var query = new MQuery(AD_Table_ID);

        string? category;

        if (parent.IsTimeSeries != "Y")
        {
            category = CategoryColumn;
        }
        else
        {
            var unit = "D";
            if (parent.TimeUnit == TIMEUNIT_Week)
            {
                unit = "W";
            }
            else if (parent.TimeUnit == TIMEUNIT_Month)
            {
                unit = "MM";
            }
            else if (parent.TimeUnit == TIMEUNIT_Quarter)
            {
                unit = "Q";
            }
            else if (parent.TimeUnit == TIMEUNIT_Year)
            {
                unit = "Y";
            }

            category = " TRUNC(" + DateColumn + ", '" + unit + "') ";
        }

        var where = WhereClause;
        if (!global::Compiere.Util.Util.IsEmpty(where))
        {
            where = ParseContext(Env.GetCtx(), parent.GetWindowNo(), where, true);
        }

        string? series = DB.To_String(Name);
        if (SeriesColumn is not null)
        {
            series = SeriesColumn;
        }

        var sql = "SELECT " + KeyColumn + "," + category + "," + series
                  + " FROM " + FromClause;

        if (!global::Compiere.Util.Util.IsEmpty(where))
        {
            sql += " WHERE " + where;
        }

        sql += " GROUP BY " + series + ", " + category + "," + KeyColumn
               + " ORDER BY " + series + ", " + category + "," + KeyColumn;

        var includedIds = new StringBuilder();
        //	Execute
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var id = rs.GetInt32(0);
                var key = rs.IsDBNull(1) ? null : rs.GetString(1);
                if (parent.IsTimeSeries == "Y")
                {
                    var date = rs.GetDateTime(1);
                    var unit = "yyyy-MM-dd";
                    if (parent.TimeUnit == TIMEUNIT_Week)
                    {
                        unit = "yyyy-w";
                    }
                    else if (parent.TimeUnit == TIMEUNIT_Month)
                    {
                        unit = "yyyy-MMM";
                    }
                    else if (parent.TimeUnit == TIMEUNIT_Quarter)
                    {
                        unit = "yyyy-MM";
                    }
                    else if (parent.TimeUnit == TIMEUNIT_Year)
                    {
                        unit = "yyyy";
                    }

                    var format = new SimpleDateFormat(unit);
                    key = format.Format(date);
                    if (parent.TimeUnit == TIMEUNIT_Quarter)
                    {
                        key = ConvertToQuarter(format.Format(date));
                    }
                }

                if (value.Equals(key))
                {
                    if (includedIds.Length > 0)
                    {
                        includedIds.Append(",");
                    }

                    includedIds.Append(id);
                }
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql);
        }

        if (includedIds.Length == 0)
        {
            return MQuery.GetNoRecordQuery(query.GetTableName(), false);
        }

        return query;
    }

    /// <summary>
    /// Java's <c>Env.getContextAsDate(ctx, context)</c>: the context value parsed as a date.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>Today when the value is empty (as Java does), <see langword="null"/> when it cannot be parsed (as Java
    /// does), otherwise the parsed date.</returns>
    /// <remarks>
    /// Temporary substitute for the unported <c>Env.getContextAsDate</c>. Java parses with the locale's default timestamp
    /// format and returns <see langword="null"/> on a parse failure; the port parses with
    /// <see cref="CultureInfo.InvariantCulture"/> and returns <see langword="null"/> on failure too.
    /// </remarks>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        var value = Env.GetContext(ctx, context);
        if (global::Compiere.Util.Util.IsEmpty(value))
        {
            Log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c>: a
    /// behaviour-verbatim copy of the helper used by <c>MLookupFactory</c> (Java's overload with
    /// <c>ignoreUnparsable = false</c>, the only variant this class uses), built on the ported
    /// <c>Env.GetContext</c> overloads. Delete it once
    /// <c>Env.ParseContext</c> is ported.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Number of the window (0 for the global context).</param>
    /// <param name="value">String to be parsed.</param>
    /// <param name="onlyWindow">When <see langword="true"/>, no defaults are used.</param>
    /// <returns>The parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        //jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        { //odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                Log.Severe("No second tag: " + inStr);
                return ""; //	no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; //	token not found (Java's ignoreUnparsable = false)
            }

            outStr.Append(ctxInfo); // replace context with Context
            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }
}
