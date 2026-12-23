using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Performance Measure Calculation.
/// Line-for-line port of <c>org.compiere.model.MMeasureCalc</c> (469 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.ArrayList&lt;Integer&gt;</c>
/// → <see cref="List{T}"/> of <see cref="int"/>; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string?)"/> with a <see cref="System.Data.Common.DbDataReader"/> in a
/// <c>using</c> block.</para>
/// <para><b>Constants:</b> Java reads <c>X_PA_Measure.MEASUREDATATYPE_QtyAmountInTime</c> (value <c>"T"</c>) and the
/// <c>X_PA_GoalRestriction.GOALRESTRICTIONTYPE_*</c> reference-list constants. The C# generator emits neither, so they
/// are declared here with the identical names and values (<c>MMeasure</c> already documents the same gap for its own
/// reference-list constants) and used exactly where Java qualifies them through
/// <c>MMeasure</c>/<c>MGoalRestriction</c>. Only the values this class actually uses are declared.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>getSelectClause()</c>, <c>getWhereClause()</c>, <c>getDateColumn()</c>, <c>getKeyColumn()</c>,
/// <c>getOrgColumn()</c>, <c>getBPartnerColumn()</c> and <c>getProductColumn()</c> are the generated Java getters of
/// <c>X_PA_MeasureCalc</c>; the generated C# base exposes the columns as properties, which are used unchanged.</item>
/// <item>Java's generated <c>getTableName()</c> is shadowed by this class's own <see cref="GetTableName"/> (Java
/// declares the same method); the generated base column accessor is <c>PO.Get_TableName()</c>.</item>
/// <item><c>DB.TO_DATE(date)</c> → <see cref="DB.To_Date(DateTime)"/>. Java delegates a <see langword="null"/>
/// timestamp to the database-specific adapter; the ported helper takes a value, so a null date renders the SQL keyword
/// <c>NULL</c> (the substitution already documented by <c>MCostDetail</c> and <c>DistributionRun</c>). The one-argument
/// Java overload is day-only, which is what the ported one-argument helper emits.</item>
/// <item>Java's unused local <c>String dateString = DB.TO_DATE(reportDate)</c> in <c>getSqlPI</c> is omitted (it is
/// assigned and never read; the value is computed again at its point of use, as Java also does).</item>
/// <item>The second <c>try/catch</c> of <c>getQuery</c>, which only closes the already-closed statement/result set
/// again, is covered by the <c>using</c> blocks so the statement is disposed on both paths.</item>
/// <item><c>DisplayType</c>/<c>MQuery</c> helpers used by the class are the ported members
/// (<see cref="MQuery.OPERATORS"/>, <see cref="MQuery.GetNoRecordQuery"/>).</item>
/// </list>
/// <para>No class used by this port is absent: <see cref="MGoalRestriction"/>, <see cref="MGoal"/>, <see cref="MMeasure"/>,
/// <see cref="MRole"/>, <see cref="MTable"/>, <see cref="MQuery"/> and <see cref="DB"/> are all ported.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MMeasureCalc : X_PA_MeasureCalc
{
    // ---------------------------------------------------------------- Java generated-constant mirror

    /// <summary>Java <c>X_PA_Measure.MEASUREDATATYPE_QtyAmountInTime</c>.</summary>
    private const string MEASUREDATATYPE_QtyAmountInTime = "T";

    /// <summary>Java <c>X_PA_GoalRestriction.GOALRESTRICTIONTYPE_Organization</c>.</summary>
    private const string GOALRESTRICTIONTYPE_Organization = "O";

    /// <summary>Java <c>X_PA_GoalRestriction.GOALRESTRICTIONTYPE_BusinessPartner</c>.</summary>
    private const string GOALRESTRICTIONTYPE_BusinessPartner = "B";

    /// <summary>Java <c>X_PA_GoalRestriction.GOALRESTRICTIONTYPE_Product</c>.</summary>
    private const string GOALRESTRICTIONTYPE_Product = "P";

    /// <summary>Java <c>X_PA_GoalRestriction.GOALRESTRICTIONTYPE_BusPartnerGroup</c>.</summary>
    private const string GOALRESTRICTIONTYPE_BusPartnerGroup = "G";

    /// <summary>Java <c>X_PA_GoalRestriction.GOALRESTRICTIONTYPE_ProductCategory</c>.</summary>
    private const string GOALRESTRICTIONTYPE_ProductCategory = "C";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMeasureCalc));

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MMeasureCalc> s_cache = new("PA_MeasureCalc", 10);

    /// <summary>
    /// Get MMeasureCalc from Cache.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_MeasureCalc_ID">id.</param>
    /// <returns>MMeasureCalc.</returns>
    public static MMeasureCalc Get(IDictionary<string, object?> ctx, int PA_MeasureCalc_ID)
    {
        var key = PA_MeasureCalc_ID;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }
        retValue = new MMeasureCalc(ctx, PA_MeasureCalc_ID, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }
        return retValue;
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_MeasureCalc_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MMeasureCalc(IDictionary<string, object?> ctx, int PA_MeasureCalc_ID, string? trxName)
        : base(ctx, PA_MeasureCalc_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MMeasureCalc(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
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
        var sb = new StringBuilder(SelectClause)
            .Append(' ')
            .Append(WhereClause);
        //	Date Restriction
        if (DateColumn is not null
            && MEASUREDATATYPE_QtyAmountInTime.Equals(MeasureDataType, StringComparison.Ordinal)
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureScope))
        {
            // Java: if (reportDate == null) reportDate = new Timestamp(System.currentTimeMillis());
            var date = reportDate ?? DateTime.Now;
            // http://download-west.oracle.com/docs/cd/B14117_01/server.101/b10759/functions207.htm#i1002084
            var trunc = "DD";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureScope))
            {
                trunc = "Y";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureScope))
            {
                trunc = "Q";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureScope))
            {
                trunc = "MM";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureScope))
            {
                trunc = "D";
            }
        //	else if (MGoal.MEASUREDISPLAY_Day.equals(MeasureDisplay))
        //		;
            sb.Append(" AND TRUNC(")
                .Append(DateColumn).Append(",'").Append(trunc).Append("')=TRUNC(")
                .Append(DB.To_Date(date)).Append(",'").Append(trunc).Append("')");
        }	//	date
        var sql = AddRestrictions(sb.ToString(), restrictions, role);

        Log.Fine(sql);
        return sql;
    }

    /// <summary>
    /// Get Sql to value for the bar chart.
    /// </summary>
    /// <param name="restrictions">array of goal restrictions.</param>
    /// <param name="MeasureDisplay">scope of this value.</param>
    /// <param name="startDate">optional report start date.</param>
    /// <param name="role">role.</param>
    /// <returns>sql for Bar Chart.</returns>
    public string GetSqlBarChart(MGoalRestriction[] restrictions,
        string? MeasureDisplay, DateTime? startDate, MRole? role)
    {
        var sb = new StringBuilder();
        string? dateCol;
        string? groupBy = null;
        if (DateColumn is not null
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureDisplay))
        {
            var trunc = "D";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureDisplay))
            {
                trunc = "Y";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureDisplay))
            {
                trunc = "Q";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureDisplay))
            {
                trunc = "MM";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureDisplay))
            {
                trunc = "W";
            }
        //	else if (MGoal.MEASUREDISPLAY_Day.equals(MeasureDisplay))
        //		;
            dateCol = "TRUNC(" + DateColumn + ",'" + trunc + "') ";
            groupBy = dateCol;
        }
        else
        {
            dateCol = "MAX(" + DateColumn + ") ";
        }
        //
        var selectFrom = SelectClause!;
        var index = selectFrom.IndexOf("FROM ", StringComparison.Ordinal);
        if (index == -1)
        {
            index = selectFrom.ToUpperInvariant().IndexOf("FROM ", StringComparison.Ordinal);
        }
        if (index == -1)
        {
            throw new ArgumentException("Cannot find FROM in sql - " + selectFrom);
        }
        sb.Append(selectFrom[..index])
            .Append(',').Append(dateCol)
            .Append(selectFrom[index..]);

        //	** WHERE
        sb.Append(' ')
            .Append(WhereClause);
        //	Date Restriction
        if (DateColumn is not null
            && startDate is { } startDateValue
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureDisplay))
        {
            var dateString = DB.To_Date(startDateValue);
            sb.Append(" AND ").Append(DateColumn)
                .Append(">=").Append(dateString);
        }	//	date
        var sql = AddRestrictions(sb.ToString(), restrictions, role);
        if (groupBy is not null)
        {
            sql += " GROUP BY " + groupBy
                   + " ORDER BY " + groupBy; // teo_sarca, [ 1665129 ] Bar Graph is not ordered
        }
        //
        Log.Fine(sql);
        return sql;
    }

    /// <summary>
    /// Get Zoom Query.
    /// </summary>
    /// <param name="restrictions">restrictions.</param>
    /// <param name="MeasureDisplay">display.</param>
    /// <param name="date">date.</param>
    /// <param name="role">role.</param>
    /// <returns>query.</returns>
    public MQuery GetQuery(MGoalRestriction[] restrictions,
        string? MeasureDisplay, DateTime? date, MRole? role)
    {
        var query = new MQuery(AD_Table_ID);
        //
        var sql = new StringBuilder("SELECT ").Append(KeyColumn).Append(' ');
        var from = SelectClause!;
        var index = from.IndexOf("FROM ", StringComparison.Ordinal);
        if (index == -1)
        {
            throw new ArgumentException("Cannot find FROM " + from);
        }
        sql.Append(from[index..]).Append(' ')
            .Append(WhereClause);
        //	Date Range
        if (DateColumn is not null
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureDisplay))
        {
            var trunc = "D";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureDisplay))
            {
                trunc = "Y";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureDisplay))
            {
                trunc = "Q";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureDisplay))
            {
                trunc = "MM";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureDisplay))
            {
                trunc = "W";
            }
        //	else if (MGoal.MEASUREDISPLAY_Day.equals(MeasureDisplay))
        //		trunc = "D";
            // Java: DB.TO_DATE(date); a null timestamp is delegated to the database-specific adapter there (see the
            // type remarks), so the port renders the SQL keyword NULL.
            var dateString = date is { } dateValue ? DB.To_Date(dateValue) : "NULL";
            sql.Append(" AND TRUNC(").Append(DateColumn).Append(",'").Append(trunc)
                .Append("')=TRUNC(").Append(dateString).Append(",'").Append(trunc).Append("')");
        }
        var finalSQL = AddRestrictions(sql.ToString(), restrictions, role);
        //	Execute
        var where = new StringBuilder();
        try
        {
            using var pstmt = DB.PrepareStatement(finalSQL);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var id = rs.GetInt32(0);
                if (where.Length > 0)
                {
                    where.Append(',');
                }
                where.Append(id);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, finalSQL, e);
        }
        if (where.Length == 0)
        {
            return MQuery.GetNoRecordQuery(query.GetTableName(), false);
        }
        //
        var whereClause = new StringBuilder(KeyColumn)
            .Append(" IN (").Append(where).Append(')');
        query.AddRestriction(whereClause.ToString());
        query.SetRecordCount(1);
        return query;
    }

    /// <summary>
    /// Add Restrictions.
    /// </summary>
    /// <param name="sql">existing sql.</param>
    /// <param name="restrictions">restrictions.</param>
    /// <param name="role">role.</param>
    /// <returns>updated sql.</returns>
    private string AddRestrictions(string sql,
        MGoalRestriction[] restrictions, MRole? role)
    {
        return AddRestrictions(sql, false, restrictions, role,
            GetTableName(), OrgColumn, BPartnerColumn, ProductColumn);
    }

    /// <summary>
    /// Add Restrictions to SQL.
    /// </summary>
    /// <param name="sql">orig sql.</param>
    /// <param name="queryOnly">incomplete sql for query restriction.</param>
    /// <param name="restrictions">restrictions.</param>
    /// <param name="role">role.</param>
    /// <param name="tableName">table name.</param>
    /// <param name="orgColumn">org column.</param>
    /// <param name="bpColumn">bpartner column.</param>
    /// <param name="pColumn">product column.</param>
    /// <returns>updated sql.</returns>
    public static string AddRestrictions(string sql, bool queryOnly,
        MGoalRestriction[] restrictions, MRole? role,
        string? tableName, string? orgColumn, string? bpColumn, string? pColumn)
    {
        var sb = new StringBuilder(sql);
        //	Org Restrictions
        if (orgColumn is not null)
        {
            var list = new List<int>();
            for (var i = 0; i < restrictions.Length; i++)
            {
                if (GOALRESTRICTIONTYPE_Organization.Equals(restrictions[i].GoalRestrictionType,
                        StringComparison.Ordinal))
                {
                    list.Add(restrictions[i].Org_ID);
                }
                //	Hierarchy comes here
            }
            if (list.Count == 1)
            {
                sb.Append(" AND ").Append(orgColumn)
                    .Append("=").Append(list[0]);
            }
            else if (list.Count > 1)
            {
                sb.Append(" AND ").Append(orgColumn).Append(" IN (");
                for (var i = 0; i < list.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(',');
                    }
                    sb.Append(list[i]);
                }
                sb.Append(')');
            }
        }	//	org

        //	BPartner Restrictions
        if (bpColumn is not null)
        {
            var listBP = new List<int>();
            var listBPG = new List<int>();
            for (var i = 0; i < restrictions.Length; i++)
            {
                if (GOALRESTRICTIONTYPE_BusinessPartner.Equals(restrictions[i].GoalRestrictionType,
                        StringComparison.Ordinal))
                {
                    listBP.Add(restrictions[i].C_BPartner_ID);
                }
                //	Hierarchy comes here
                if (GOALRESTRICTIONTYPE_BusPartnerGroup.Equals(restrictions[i].GoalRestrictionType,
                        StringComparison.Ordinal))
                {
                    listBPG.Add(restrictions[i].C_BP_Group_ID);
                }
            }
            //	BP
            if (listBP.Count == 1)
            {
                sb.Append(" AND ").Append(bpColumn)
                    .Append("=").Append(listBP[0]);
            }
            else if (listBP.Count > 1)
            {
                sb.Append(" AND ").Append(bpColumn).Append(" IN (");
                for (var i = 0; i < listBP.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(',');
                    }
                    sb.Append(listBP[i]);
                }
                sb.Append(')');
            }
            //	BPG
            if (bpColumn.IndexOf('.') == -1)
            {
                bpColumn = tableName + "." + bpColumn;
            }
            if (listBPG.Count == 1)
            {
                sb.Append(" AND EXISTS (SELECT * FROM C_BPartner bpx WHERE ")
                    .Append(bpColumn)
                    .Append("=bpx.C_BPartner_ID AND bpx.C_BP_GROUP_ID=")
                    .Append(listBPG[0]).Append(')');
            }
            else if (listBPG.Count > 1)
            {
                sb.Append(" AND EXISTS (SELECT * FROM C_BPartner bpx WHERE ")
                    .Append(bpColumn)
                    .Append("=bpx.C_BPartner_ID AND bpx.C_BP_GROUP_ID IN (");
                for (var i = 0; i < listBPG.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(',');
                    }
                    sb.Append(listBPG[i]);
                }
                sb.Append("))");
            }
        }	//	bp

        //	Product Restrictions
        if (pColumn is not null)
        {
            var listP = new List<int>();
            var listPC = new List<int>();
            for (var i = 0; i < restrictions.Length; i++)
            {
                if (GOALRESTRICTIONTYPE_Product.Equals(restrictions[i].GoalRestrictionType,
                        StringComparison.Ordinal))
                {
                    listP.Add(restrictions[i].M_Product_ID);
                }
                //	Hierarchy comes here
                if (GOALRESTRICTIONTYPE_ProductCategory.Equals(restrictions[i].GoalRestrictionType,
                        StringComparison.Ordinal))
                {
                    listPC.Add(restrictions[i].M_Product_Category_ID);
                }
            }
            //	Product
            if (listP.Count == 1)
            {
                sb.Append(" AND ").Append(pColumn)
                    .Append("=").Append(listP[0]);
            }
            else if (listP.Count > 1)
            {
                sb.Append(" AND ").Append(pColumn).Append(" IN (");
                for (var i = 0; i < listP.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(',');
                    }
                    sb.Append(listP[i]);
                }
                sb.Append(')');
            }
            //	Category
            if (pColumn.IndexOf('.') == -1)
            {
                pColumn = tableName + "." + pColumn;
            }
            if (listPC.Count == 1)
            {
                sb.Append(" AND EXISTS (SELECT * FROM M_Product px WHERE ")
                    .Append(pColumn)
                    .Append("=px.M_Product_ID AND px.M_Product_Category_ID=")
                    .Append(listPC[0]).Append(')');
            }
            else if (listPC.Count > 1)
            {
                sb.Append(" AND EXISTS (SELECT * FROM M_Product px WHERE ")
                    .Append(pColumn)
                    .Append("=px.M_Product_ID AND px.M_Product_Category_ID IN (");
                for (var i = 0; i < listPC.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(',');
                    }
                    sb.Append(listPC[i]);
                }
                sb.Append("))");
            }
        }	//	product
        var finalSQL = sb.ToString();
        if (queryOnly)
        {
            return finalSQL;
        }
        role ??= MRole.GetDefault();
        var retValue = role.AddAccessSQL(finalSQL, tableName!, true, false);
        return retValue;
    }

    /// <summary>
    /// Get Table Name.
    /// </summary>
    /// <returns>Table Name.</returns>
    public string? GetTableName()
    {
        return MTable.GetTableName(Env.GetCtx(), AD_Table_ID);
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MMeasureCalc[");
        sb.Append(GetID()).Append('-').Append(Name).Append(']');
        return sb.ToString();
    }
}
