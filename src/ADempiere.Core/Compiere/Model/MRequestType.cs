using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request type.
/// Port of <c>org.compiere.model.MRequestType</c> (513 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> -&gt;
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>; <c>java.util.ArrayList</c> -&gt;
/// <see cref="List{T}"/>; <c>System.currentTimeMillis()</c> -&gt;
/// <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/>; <c>save</c> -&gt; <see cref="PO.Save"/>.</para>
/// <para>The <c>CONFIDENTIALTYPE_*</c> reference-list constants are inherited from Java's generated
/// <c>X_R_RequestType</c>, which the C# generator does not emit; only the one this class uses
/// (<see cref="CONFIDENTIALTYPE_PublicInformation"/>) is declared here with the Java value. The remaining values are
/// already declared by <see cref="MRequest"/>.</para>
/// <para>Java's <c>log</c> is the <see cref="PO"/> logger; the port uses its own static <see cref="CLogger"/>.
/// Java's <c>private synchronized void updateStatistics()</c> is not synchronized in the port (model instances are
/// used single-threaded here), and the second <c>try/finally</c> that only closed the statement is covered by
/// <see langword="using"/>.</para>
/// <para>All three Java SQL/query builders are ported: <c>getSqlPI</c>, <c>getSqlBarChart</c> and <c>getQuery</c> (below).
/// Oracle's <c>TRUNC(date,'D|W|MM|Q|Y')</c> is rendered as PostgreSQL <c>DATE_TRUNC('day|week|month|quarter|year', date)</c>;
/// that substitution is the documented dialect mapping of this port.</para>
/// </remarks>
public class MRequestType : X_R_RequestType
{
    /// <summary>Confidential type: public information.</summary>
    private const string CONFIDENTIALTYPE_PublicInformation = "A";

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MRequestType> s_cache = new("R_RequestType", 10);

    /// <summary>Static logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRequestType));

    /// <summary>Get a request type (cached).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rRequestTypeId">Request type id.</param>
    /// <returns>Request type.</returns>
    public static MRequestType Get(IDictionary<string, object?> ctx, int rRequestTypeId)
    {
        var retValue = s_cache.Get(rRequestTypeId);
        if (retValue is null)
        {
            retValue = new MRequestType(ctx, rRequestTypeId, null);
            s_cache.Put(rRequestTypeId, retValue);
        }

        return retValue;
    }	//	get

    /// <summary>Get the default request type.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Request type, or <see langword="null"/>.</returns>
    public static MRequestType? GetDefault(IDictionary<string, object?> ctx)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);

        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        var whereClause = "AD_Client_ID IN (0," + adClientId + ")";
        var retValue = new Query(ctx, X_R_RequestType.Table_Name, whereClause, null)
            .SetOrderBy("IsDefault DESC, AD_Client_ID DESC")
            .First<MRequestType>();

        if (retValue is not null && retValue.IsDefault != "Y")
        {
            retValue = null;
        }

        return retValue;
    }	//	get

    /*--------------------------------------------------------------------------
     * Standard Constructor
     * @param ctx context
     * @param R_RequestType_ID id
     * @param trxName transaction
     --------------------------------------------------------------------------*/

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rRequestTypeId">Request type or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequestType(IDictionary<string, object?> ctx, int rRequestTypeId, string? trxName = null)
        : base(ctx, rRequestTypeId, trxName)
    {
        if (rRequestTypeId == 0)
        {
            //	setR_RequestType_ID (0);
            //	setName (null);
            DueDateTolerance = 7;
            IsDefault = "N";
            IsEMailWhenDue = "N";
            IsEMailWhenOverdue = "N";
            IsSelfService = "Y"; //	Y
            AutoDueDateDays = 0;
            ConfidentialType = CONFIDENTIALTYPE_PublicInformation;
            IsAutoChangeRequest = "N";
            IsConfidentialInfo = "N";
            IsIndexed = "Y";
            IsInvoiced = "N";
        }
    }	//	MRequestType

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequestType(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }	//	MRequestType

    /// <summary>Next time stats to be created.</summary>
    private long m_nextStats;

    /// <summary>Open number.</summary>
    private int m_openNo;

    /// <summary>Total number.</summary>
    private int m_totalNo;

    /// <summary>New in the last 30 days.</summary>
    private int m_new30No;

    /// <summary>Closed in the last 30 days.</summary>
    private int m_closed30No;

    /// <summary>Update the statistics.</summary>
    private void UpdateStatistics()
    {
        if (DateTimeOffset.Now.ToUnixTimeMilliseconds() < m_nextStats)
        {
            return;
        }

        var sql = "SELECT "
                  + "(SELECT COUNT(*) FROM R_Request r"
                  + " INNER JOIN R_Status s ON (r.R_Status_ID=s.R_Status_ID AND s.IsOpen='Y') "
                  + "WHERE r.R_RequestType_ID=x.R_RequestType_ID) AS OpenNo, "
                  + "(SELECT COUNT(*) FROM R_Request r "
                  + "WHERE r.R_RequestType_ID=x.R_RequestType_ID) AS TotalNo, "
                  + "(SELECT COUNT(*) FROM R_Request r "
                  + "WHERE r.R_RequestType_ID=x.R_RequestType_ID AND Created>addDays(SysDate,-30)) AS New30No, "
                  + "(SELECT COUNT(*) FROM R_Request r"
                  + " INNER JOIN R_Status s ON (r.R_Status_ID=s.R_Status_ID AND s.IsClosed='Y') "
                  + "WHERE r.R_RequestType_ID=x.R_RequestType_ID AND r.Updated>addDays(SysDate,-30)) AS Closed30No "
                  //
                  + "FROM R_RequestType x WHERE R_RequestType_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { R_RequestType_ID }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                m_openNo = reader.GetInt32(0);
                m_totalNo = reader.GetInt32(1);
                m_new30No = reader.GetInt32(2);
                m_closed30No = reader.GetInt32(3);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        m_nextStats = DateTimeOffset.Now.ToUnixTimeMilliseconds() + 3600000; //	every hour
    }	//	updateStatistics

    /// <summary>Get the total number of requests of the type.</summary>
    /// <returns>Number.</returns>
    public int GetTotalNo()
    {
        UpdateStatistics();
        return m_totalNo;
    }

    /// <summary>Get the open number of requests of the type.</summary>
    /// <returns>Number.</returns>
    public int GetOpenNo()
    {
        UpdateStatistics();
        return m_openNo;
    }

    /// <summary>Get the number of requests of the type closed in the last 30 days.</summary>
    /// <returns>Number.</returns>
    public int GetClosed30No()
    {
        UpdateStatistics();
        return m_closed30No;
    }

    /// <summary>Get the number of requests of the type created in the last 30 days.</summary>
    /// <returns>Number.</returns>
    public int GetNew30No()
    {
        UpdateStatistics();
        return m_new30No;
    }

    /// <summary>Get the requests of the type.</summary>
    /// <param name="selfService">Self service.</param>
    /// <param name="cBPartnerId">Business partner id or 0 for public.</param>
    /// <returns>Array of requests.</returns>
    public MRequest[] GetRequests(bool selfService, int cBPartnerId)
    {
        var sql = "SELECT * FROM R_Request WHERE R_RequestType_ID=?";
        if (selfService)
        {
            sql += " AND IsSelfService='Y'";
        }

        if (cBPartnerId == 0)
        {
            sql += " AND ConfidentialType='A'";
        }
        else
        {
            sql += " AND (ConfidentialType='A' OR C_BPartner_ID=" + cBPartnerId + ")";
        }

        sql += " ORDER BY DocumentNo DESC";
        //
        var list = new List<MRequest>();
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { R_RequestType_ID }, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRequest(GetCtx(), reader, null));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    }	//	getRequests

    /// <summary>Get the public requests of the type.</summary>
    /// <returns>Array of requests.</returns>
    public MRequest[] GetRequests() => GetRequests(true, 0);	//	getRequests

    /// <summary>Get the default <c>R_Status_ID</c> for the type.</summary>
    /// <returns>Status id or 0.</returns>
    public int GetDefaultR_Status_ID()
    {
        if (R_StatusCategory_ID == 0)
        {
            var defaultCategory = MStatusCategory.GetDefault(GetCtx());
            if (defaultCategory is null)
            {
                defaultCategory = MStatusCategory.CreateDefault(GetCtx());
            }

            if (defaultCategory is not null && defaultCategory.R_StatusCategory_ID != 0)
            {
                R_StatusCategory_ID = defaultCategory.R_StatusCategory_ID;
            }
        }

        if (R_StatusCategory_ID != 0)
        {
            var statusCategory = MStatusCategory.Get(GetCtx(), R_StatusCategory_ID);
            return statusCategory.GetDefaultR_Status_ID();
        }

        return 0;
    }	//	getDefaultR_Status_ID

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (R_StatusCategory_ID == 0)
        {
            var defaultCategory = MStatusCategory.GetDefault(GetCtx());
            if (defaultCategory is not null && defaultCategory.R_StatusCategory_ID != 0)
            {
                R_StatusCategory_ID = defaultCategory.R_StatusCategory_ID;
            }

        }

        return true;
    }	//	beforeSave


    /// <summary>
    /// Builds the bar-chart SQL of this request type (Java <c>getSqlBarChart(MGoalRestriction[], ...)</c>).
    /// </summary>
    /// <remarks>
    /// <para><b>Dialect substitution:</b> Java groups by Oracle <c>TRUNC(Created,'D|W|MM|Q|Y')</c>; this database has no
    /// <c>TRUNC</c>, so the port uses <c>DATE_TRUNC('day|week|month|quarter|year', Created)</c> — the same mapping
    /// <see cref="Compiere.Util.DB.NormalizeSql"/> applies to statements.</para>
    /// <para>The status grouping branch is Java-verbatim (<c>LEFT OUTER JOIN R_Status</c>, ordered by <c>s.SeqNo</c>), and the
    /// restrictions are applied through <see cref="MMeasureCalc.AddRestrictions"/>, exactly as Java does.</para>
    /// </remarks>
    /// <param name="restrictions">the goal restrictions.</param>
    /// <param name="MeasureDisplay">the goal display unit (year/quarter/month/week/total).</param>
    /// <param name="MeasureDataType">the measure data type.</param>
    /// <param name="startDate">the start date, or <see langword="null"/>.</param>
    /// <param name="role">the logged-in role.</param>
    /// <returns>the SQL.</returns>
    public string GetSqlBarChart(MGoalRestriction[] restrictions, string? MeasureDisplay, string? MeasureDataType,
        DateTime? startDate, MRole? role)
    {
        const string dateColumn = "Created";
        const string orgColumn = "AD_Org_ID";
        const string bpColumn = "C_BPartner_ID";
        const string productColumn = "M_Product_ID";

        var sb = new StringBuilder("SELECT COUNT(*), ");
        string? groupBy;
        string orderBy;

        if (MMeasure.MEASUREDATATYPE_QtyAmountInTime.Equals(MeasureDataType)
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureDisplay))
        {
            var trunc = "day";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureDisplay))
            {
                trunc = "year";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureDisplay))
            {
                trunc = "quarter";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureDisplay))
            {
                trunc = "month";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureDisplay))
            {
                trunc = "week";
            }

            orderBy = "DATE_TRUNC('" + trunc + "', " + dateColumn + ")";
            groupBy = orderBy + ", 3 ";
            _ = sb.Append(orderBy)
                .Append(", 0 as StatusID ")
                .Append("FROM R_Request ");
        }
        else
        {
            orderBy = "s.SeqNo";
            groupBy = "COALESCE(s.Name, CAST('-' AS TEXT)), s.R_Status_ID, s.SeqNo ";
            _ = sb.Append(groupBy)
                .Append("FROM R_Request LEFT OUTER JOIN R_Status s ON (R_Request.R_Status_ID=s.R_Status_ID) ");
        }

        //	Where
        _ = sb.Append("WHERE R_Request.R_RequestType_ID=").Append(R_RequestType_ID)
            .Append(" AND R_Request.Processed<>'Y'");

        //	Date restriction
        if (startDate is not null && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureDisplay))
        {
            _ = sb.Append(" AND ").Append(dateColumn).Append(">=").Append(DB.To_Date(startDate.Value));
        }

        var sql = MMeasureCalc.AddRestrictions(sb.ToString(), false, restrictions, role,
            "R_Request", orgColumn, bpColumn, productColumn);
        if (groupBy is not null)
        {
            sql += " GROUP BY " + groupBy + " ORDER BY " + orderBy;
        }

        Log.Fine(sql);
        return sql;
    }

    /// <summary>
    /// Builds the performance-indicator SQL of this request type (Java <c>getSqlPI(...)</c>).
    /// </summary>
    /// <remarks>Java compares <c>TRUNC(dateColumn,'unit')=TRUNC(reportDate,'unit')</c>; the port uses
    /// <c>DATE_TRUNC('unit', …)</c> on both sides (documented dialect substitution — the database has no <c>TRUNC</c>).</remarks>
    /// <param name="restrictions">the goal restrictions.</param>
    /// <param name="MeasureScope">the measure scope / display unit.</param>
    /// <param name="MeasureDataType">the measure data type.</param>
    /// <param name="reportDate">the report date, or <see langword="null"/> for now.</param>
    /// <param name="role">the logged-in role.</param>
    /// <returns>the SQL.</returns>
    public string GetSqlPI(MGoalRestriction[] restrictions, string? MeasureScope, string? MeasureDataType,
        DateTime? reportDate, MRole? role)
    {
        const string dateColumn = "Created";
        const string orgColumn = "AD_Org_ID";
        const string bpColumn = "C_BPartner_ID";
        const string productColumn = "M_Product_ID";

        var sb = new StringBuilder("SELECT COUNT(*) ")
            .Append("FROM R_Request WHERE R_RequestType_ID=").Append(R_RequestType_ID)
            .Append(" AND Processed<>'Y'");

        //	Date restriction
        if (MMeasure.MEASUREDATATYPE_QtyAmountInTime.Equals(MeasureDataType)
            && !MGoal.MEASUREDISPLAY_Total.Equals(MeasureScope))
        {
            var when = reportDate ?? DateTime.Now;
            var trunc = "day";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureScope))
            {
                trunc = "year";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureScope))
            {
                trunc = "quarter";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureScope))
            {
                trunc = "month";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureScope))
            {
                trunc = "week";
            }

            //	The literal needs an explicit timestamp cast: DATE_TRUNC has several overloads, so an untyped literal is ambiguous.
            _ = sb.Append(" AND DATE_TRUNC('").Append(trunc).Append("', ").Append(dateColumn)
                .Append(")=DATE_TRUNC('").Append(trunc).Append("', CAST(").Append(DB.To_Date(when))
                .Append(" AS timestamp))");
        }

        var sql = MMeasureCalc.AddRestrictions(sb.ToString(), false, restrictions, role,
            "R_Request", orgColumn, bpColumn, productColumn);

        Log.Fine(sql);
        return sql;
    }

    /// <summary>
    /// Builds the drill-down query of a chart column (Java <c>getQuery(...)</c>).
    /// </summary>
    /// <param name="restrictions">the goal restrictions.</param>
    /// <param name="MeasureDisplay">the measure display unit.</param>
    /// <param name="date">the column's date.</param>
    /// <param name="R_Status_ID">the status of the column, or 0 for a time column.</param>
    /// <param name="role">the logged-in role.</param>
    /// <returns>the query with its record count set to 1, like Java.</returns>
    public MQuery GetQuery(MGoalRestriction[] restrictions, string? MeasureDisplay, DateTime? date, int R_Status_ID,
        MRole? role)
    {
        const string dateColumn = "Created";
        const string orgColumn = "AD_Org_ID";
        const string bpColumn = "C_BPartner_ID";
        const string productColumn = "M_Product_ID";

        var query = new MQuery("R_Request");
        query.AddRestriction("R_RequestType_ID", "=", R_RequestType_ID);

        string where;
        if (R_Status_ID != 0)
        {
            where = "R_Status_ID=" + R_Status_ID;
        }
        else
        {
            var trunc = "day";
            if (MGoal.MEASUREDISPLAY_Year.Equals(MeasureDisplay))
            {
                trunc = "year";
            }
            else if (MGoal.MEASUREDISPLAY_Quarter.Equals(MeasureDisplay))
            {
                trunc = "quarter";
            }
            else if (MGoal.MEASUREDISPLAY_Month.Equals(MeasureDisplay))
            {
                trunc = "month";
            }
            else if (MGoal.MEASUREDISPLAY_Week.Equals(MeasureDisplay))
            {
                trunc = "week";
            }

            var when = date ?? DateTime.Now;
            //	Explicit timestamp cast — DATE_TRUNC(unknown, unknown) is ambiguous in PostgreSQL.
            where = "DATE_TRUNC('" + trunc + "', " + dateColumn + ")=DATE_TRUNC('" + trunc + "', CAST("
                + DB.To_Date(when) + " AS timestamp))";
        }

        var whereRestriction = MMeasureCalc.AddRestrictions(where + " AND Processed<>'Y' ",
            true, restrictions, role, "R_Request", orgColumn, bpColumn, productColumn);
        query.AddRestriction(whereRestriction);
        query.SetRecordCount(1);
        return query;
    }

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString() => "MRequestType[" + GetID() + "-" + Name + "]";	//	toString
}	//	MRequestType
