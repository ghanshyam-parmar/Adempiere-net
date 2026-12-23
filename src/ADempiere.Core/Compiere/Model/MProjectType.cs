using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Project Type Model.
/// Line-for-line port of <c>org.compiere.model.MProjectType</c> (287 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Type substitutions (house rules): <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.util.List</c> → <see cref="List{T}"/>; <c>System.currentTimeMillis()</c> →
/// <see cref="DateTime.Now"/>.
/// </para>
/// <para><b>Generated-base substitutions:</b> <c>get_ID()</c> → <see cref="PO.GetID"/>,
/// <c>getName()</c>/<c>getC_ProjectType_ID()</c> → the generated <see cref="X_C_ProjectType.Name"/> /
/// <see cref="X_C_ProjectType.C_ProjectType_ID"/> properties, <c>getCtx()</c>/<c>get_TrxName()</c> →
/// <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>. Java's inherited <c>log</c> (from <c>PO</c>) has no counterpart
/// in the ported <see cref="PO"/> (it keeps its logger private), so the class declares its own
/// <see cref="CLogger"/> exactly like <c>MMeasureCalc</c>/<c>MMeasure</c> do.</para>
/// <para><b>Constants:</b> Java reads <c>X_PA_Measure.MEASUREDATATYPE_QtyAmountInTime</c> (value <c>"T"</c>), which the
/// C# generator does not emit; it is declared here with the Java name and value — the same substitution
/// <see cref="MMeasureCalc"/> documents.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><description><c>DB.TO_DATE(timestamp)</c> → <see cref="DB.To_Date(DateTime)"/>; Java's helper returns the SQL
/// keyword <c>NULL</c> for a null timestamp while the ported helper takes a value, so <c>getQuery</c> renders
/// <c>NULL</c> explicitly for its nullable <c>date</c> parameter (same semantics, no nullable <c>Value</c> access).</description></item>
/// <item><description>Java's unused local <c>String dateString = DB.TO_DATE(reportDate)</c> in <c>getSqlPI</c> is omitted (it
/// is assigned and never read; the date literal is computed again at its point of use, exactly as Java does).</description></item>
/// <item><description><c>MMeasureCalc.addRestrictions(...)</c> → <c>MMeasureCalc.AddRestrictions(...)</c>;
/// <c>MQuery.addRangeRestriction/addRestriction/setRecordCount</c> →
/// <see cref="MQuery.AddRangeRestriction(string, object?, object?)"/>/<see cref="MQuery.AddRestriction(string?)"/>/
/// <see cref="MQuery.SetRecordCount(int)"/>; <c>Query.list()</c> → <see cref="Query.List{T}"/>.</description></item>
/// <item><description><c>query.addRangeRestriction("C_ProjectType_ID", "=", getC_ProjectType_ID())</c> is kept verbatim:
/// Java's three-argument overload is the <c>(ColumnName, Code, Code_to)</c> range form, so the <c>"="</c> binds to
/// <c>Code</c> (a Java quirk of this class). The port calls the identically shaped
/// <see cref="MQuery.AddRangeRestriction(string, object?, object?)"/> so the behaviour is unchanged.</description></item>
/// <item><description>The stray closing parenthesis in the <c>getSqlPI</c> SQL literal (<c>… Processed&lt;&gt;'Y')</c>) is
/// kept; it is part of the Java statement text.</description></item>
/// </list>
/// <para><b>Absent classes:</b> none — <see cref="MProjectTypePhase"/>, <see cref="MMeasure"/>, <see cref="MGoal"/>,
/// <see cref="MMeasureCalc"/>, <see cref="MGoalRestriction"/>, <see cref="MRole"/>, <see cref="MQuery"/>,
/// <see cref="CCache{K,V}"/>, <see cref="DB"/> and <see cref="Query"/> are all ported.</para>
/// <para><b>Callers that can now be rebased:</b> <c>MProject</c> documents that <c>setProjectType(MProjectType)</c>,
/// <c>copyPhasesFrom(MProjectType)</c> and <c>createRequest(MProjectType)</c> were omitted because this class was not on
/// disk; <c>GraphColumn</c> types its project-type reference as the generated <see cref="X_C_ProjectType"/> row and
/// documents its <c>GetMQuery</c> project-type branch (Java lines 331-337, which calls this class's <c>getQuery</c>) as a
/// gap; <c>MMeasure</c> documents the same for its <c>updateProjects()</c> (which calls <c>getSqlPI</c>). Those gaps can
/// now be filled against this port.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in the port).</para>
/// </remarks>
public class MProjectType : X_C_ProjectType
{
    /// <summary>Java <c>X_PA_Measure.MEASUREDATATYPE_QtyAmountInTime</c>.</summary>
    private const string MEASUREDATATYPE_QtyAmountInTime = "T";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProjectType));

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MProjectType> s_cache = new("C_ProjectType", 20);

    /// <summary>
    /// Get MProjectType from Cache.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectType_ID">id.</param>
    /// <returns>The project type (a new, empty one when the id does not exist).</returns>
    public static MProjectType Get(IDictionary<string, object?> ctx, int C_ProjectType_ID)
    {
        var key = C_ProjectType_ID;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }
        retValue = new MProjectType(ctx, C_ProjectType_ID, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }
        return retValue;
    } //	get

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectType_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MProjectType(IDictionary<string, object?> ctx, int C_ProjectType_ID, string? trxName)
        : base(ctx, C_ProjectType_ID, trxName)
    {
        // Java's constructor body is entirely commented out in the original:
        //	if (C_ProjectType_ID == 0)
        //	{
        //		setC_ProjectType_ID (0);
        //		setName (null);
        //	}
    } //	MProjectType

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MProjectType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MProjectType

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MProjectType[")
            .Append(GetID())
            .Append("-").Append(Name)
            .Append("]");
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Get Project Type Phases.
    /// </summary>
    /// <returns>list of phases.</returns>
    public List<MProjectTypePhase> GetPhases()
    {
        return new Query(GetCtx(), MProjectTypePhase.Table_Name,
                MProjectTypePhase.COLUMNNAME_C_ProjectType_ID + "=?", Get_TrxName())
            .SetClient_ID()
            .SetParameters(C_ProjectType_ID)
            .SetOrderBy(MProjectTypePhase.COLUMNNAME_SeqNo)
            .List<MProjectTypePhase>();
    }

    /// <summary>
    /// Get Sql to return single value for the Performance Indicator.
    /// </summary>
    /// <param name="restrictions">array of goal restrictions.</param>
    /// <param name="MeasureScope">scope of this value.</param>
    /// <param name="MeasureDataType">data type.</param>
    /// <param name="reportDate">optional report date.</param>
    /// <param name="role">role.</param>
    /// <returns>sql for performance indicator.</returns>
    public string GetSqlPI(MGoalRestriction[] restrictions,
        string? MeasureScope, string? MeasureDataType, DateTime? reportDate, MRole? role)
    {
        var dateColumn = "Created";
        var orgColumn = "AD_Org_ID";
        var bpColumn = "C_BPartner_ID";
        string? pColumn = null;
        //	PlannedAmt -> PlannedQty -> Count
        var sb = new StringBuilder("SELECT COALESCE(SUM(PlannedAmt),COALESCE(SUM(PlannedQty),COUNT(*))) "
            + "FROM C_Project WHERE C_ProjectType_ID=" + C_ProjectType_ID
            + " AND Processed<>'Y')");
        //	Date Restriction

        if (MEASUREDATATYPE_QtyAmountInTime.Equals(MeasureDataType, StringComparison.Ordinal)
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureScope, StringComparison.Ordinal))
        {
            // Java: if (reportDate == null) reportDate = new Timestamp(System.currentTimeMillis());
            var date = reportDate ?? DateTime.Now;
            var trunc = "D";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureScope, StringComparison.Ordinal))
            {
                trunc = "Y";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureScope, StringComparison.Ordinal))
            {
                trunc = "Q";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureScope, StringComparison.Ordinal))
            {
                trunc = "MM";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureScope, StringComparison.Ordinal))
            {
                trunc = "W";
            }
            //	else if (MGoal.MEASUREDISPLAY_Day.equals(MeasureDisplay))
            //		;
            sb.Append(" AND TRUNC(")
                .Append(dateColumn).Append(",'").Append(trunc).Append("')=TRUNC(")
                .Append(DB.To_Date(date)).Append(",'").Append(trunc).Append("')");
        } //	date
        //
        var sql = MMeasureCalc.AddRestrictions(sb.ToString(), false, restrictions, role,
            "C_Project", orgColumn, bpColumn, pColumn);

        Log.Fine(sql);
        return sql;
    } //	getSql

    /// <summary>
    /// Get Sql to value for the bar chart.
    /// </summary>
    /// <param name="restrictions">array of goal restrictions.</param>
    /// <param name="MeasureDisplay">scope of this value.</param>
    /// <param name="MeasureDataType">data type.</param>
    /// <param name="startDate">optional report start date.</param>
    /// <param name="role">role.</param>
    /// <returns>sql for Bar Chart.</returns>
    public string GetSqlBarChart(MGoalRestriction[] restrictions,
        string? MeasureDisplay, string? MeasureDataType,
        DateTime? startDate, MRole? role)
    {
        var dateColumn = "Created";
        var orgColumn = "AD_Org_ID";
        var bpColumn = "C_BPartner_ID";
        string? pColumn = null;
        //
        var sb = new StringBuilder("SELECT COALESCE(SUM(PlannedAmt),COALESCE(SUM(PlannedQty),COUNT(*))), ");
        string? orderBy = null;
        string? groupBy = null;
        //
        if (MEASUREDATATYPE_QtyAmountInTime.Equals(MeasureDataType, StringComparison.Ordinal)
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureDisplay, StringComparison.Ordinal))
        {
            var trunc = "D";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureDisplay, StringComparison.Ordinal))
            {
                trunc = "Y";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureDisplay, StringComparison.Ordinal))
            {
                trunc = "Q";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureDisplay, StringComparison.Ordinal))
            {
                trunc = "MM";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureDisplay, StringComparison.Ordinal))
            {
                trunc = "W";
            }
            //	else if (MGoal.MEASUREDISPLAY_Day.equals(MeasureDisplay))
            //		;
            orderBy = "TRUNC(" + dateColumn + ",'" + trunc + "')";
            groupBy = orderBy + ", 0 ";
            sb.Append(groupBy)
                .Append("FROM C_Project ");
        }
        else
        {
            orderBy = "p.SeqNo";
            groupBy = "COALESCE(p.Name,TO_NCHAR('-')), p.C_Phase_ID, p.SeqNo ";
            sb.Append(groupBy)
                .Append("FROM C_Project LEFT OUTER JOIN C_Phase p ON (C_Project.C_Phase_ID=p.C_Phase_ID) ");
        }
        //	Where
        sb.Append("WHERE C_Project.C_ProjectType_ID=").Append(C_ProjectType_ID)
            .Append(" AND C_Project.Processed<>'Y'");
        //	Date Restriction
        if (startDate is not null
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureDisplay, StringComparison.Ordinal))
        {
            var dateString = DB.To_Date(startDate.GetValueOrDefault());
            sb.Append(" AND ").Append(dateColumn)
                .Append(">=").Append(dateString);
        } //	date
        //
        var sql = MMeasureCalc.AddRestrictions(sb.ToString(), false, restrictions, role,
            "C_Project", orgColumn, bpColumn, pColumn);
        if (groupBy is not null)
        {
            sql += " GROUP BY " + groupBy + " ORDER BY " + orderBy;
        }
        //
        Log.Fine(sql);
        return sql;
    } //	getSqlBarChart

    /// <summary>
    /// Get Zoom Query.
    /// </summary>
    /// <param name="restrictions">restrictions.</param>
    /// <param name="MeasureDisplay">display.</param>
    /// <param name="date">date.</param>
    /// <param name="C_Phase_ID">phase.</param>
    /// <param name="role">role.</param>
    /// <returns>query.</returns>
    public MQuery GetQuery(MGoalRestriction[] restrictions,
        string? MeasureDisplay, DateTime? date, int C_Phase_ID, MRole? role)
    {
        var dateColumn = "Created";
        var orgColumn = "AD_Org_ID";
        var bpColumn = "C_BPartner_ID";
        string? pColumn = null;
        //
        var query = new MQuery("C_Project");
        query.AddRangeRestriction("C_ProjectType_ID", "=", C_ProjectType_ID);
        //
        string? where = null;
        if (C_Phase_ID != 0)
        {
            where = "C_Phase_ID=" + C_Phase_ID;
        }
        else
        {
            var trunc = "D";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureDisplay, StringComparison.Ordinal))
            {
                trunc = "Y";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureDisplay, StringComparison.Ordinal))
            {
                trunc = "Q";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureDisplay, StringComparison.Ordinal))
            {
                trunc = "MM";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureDisplay, StringComparison.Ordinal))
            {
                trunc = "W";
            }
            //	else if (MGoal.MEASUREDISPLAY_Day.equals(MeasureDisplay))
            //		trunc = "D";
            // Java's DB.TO_DATE(null) renders the SQL keyword NULL; the ported helper takes a value.
            var dateString = date is null ? "NULL" : DB.To_Date(date.GetValueOrDefault());
            where = "TRUNC(" + dateColumn + ",'" + trunc
                + "')=TRUNC(" + dateString + ",'" + trunc + "')";
        }
        var sql = MMeasureCalc.AddRestrictions(where + " AND Processed<>'Y' ",
            true, restrictions, role,
            "C_Project", orgColumn, bpColumn, pColumn);
        query.AddRestriction(sql);
        query.SetRecordCount(1);
        return query;
    } //	getQuery
} //	MProjectType
