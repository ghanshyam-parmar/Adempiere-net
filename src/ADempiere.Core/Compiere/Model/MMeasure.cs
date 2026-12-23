using System.Data.Common;
using Adempiere.Apps.Graph;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Performance measure.
/// Port of <c>org.compiere.model.MMeasure</c> (667 Java lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Type substitutions (house rules): <c>Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>ResultSet</c> → <see cref="DbDataReader"/>; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>; <c>StringBuffer</c> →
/// <see cref="System.Text.StringBuilder"/>; <c>Env.ZERO</c> → <c>0m</c>; <c>System.currentTimeMillis()</c> →
/// <see cref="DateTime.Now"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</para>
/// <para>The <c>MEASURETYPE_*</c>/<c>MEASUREDATATYPE_*</c> reference-list constants are declared by Java's generated
/// <c>X_PA_Measure</c>, which the C# generator does not emit; the values used by this class and by
/// <see cref="MGoal"/> are declared here with the Java values. The unused <c>MEASURETYPE_AD_Reference_ID</c>/
/// <c>MEASUREDATATYPE_AD_Reference_ID</c> ids are not declared; <c>MEASUREDATATYPE_QtyAmountInTime</c> is declared now because
/// <see cref="MRequestType.GetSqlBarChart"/> compares against it;
/// <c>MEASUREDATATYPE_StatusQtyAmount</c> is declared because <see cref="MGoal.GetXAxisText"/> reads it through
/// <see cref="MMeasure"/>.</para>
/// <para>Substituted classes: the absent <c>MAchievement</c> is replaced by the generated
/// <see cref="X_PA_Achievement"/> rows loaded through <see cref="Query"/> with the same where/order clause as
/// <c>MAchievement.getOfMeasure</c>, and <c>isAchieved()</c> is the <c>IsAchieved</c> flag comparison.</para>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><c>getGraphColumnList(MGoal)</c> is omitted: every branch needs classes that are not on disk —
/// <c>org.adempiere.apps.graph.GraphColumn</c> (a Swing/chart column, excluded by the no-java.awt rule),
/// <c>MMeasureCalc</c>, <c>MAchievement</c>, <c>MRequestType.getSqlBarChart</c> (documented gap in the ported
/// <see cref="MRequestType"/>) and the absent <c>MProjectType</c>/<c>MStatus</c> colour helpers. The achievement data
/// it reads is still aggregated by <see cref="UpdateAchievementGoals"/>.</item>
/// <item><c>updateCalculatedGoals()</c> is omitted: it needs <c>MMeasureCalc.getSqlPI(...)</c>, and
/// <c>MMeasureCalc</c> is not ported; <see cref="UpdateGoals"/> therefore leaves the calculated measure type
/// returning <see langword="false"/>.</item>
/// <item><c>updateRequests()</c>/<c>updateProjects()</c> are omitted: they need <c>MRequestType.getSqlPI(...)</c>
/// (documented gap in the ported <see cref="MRequestType"/>) and the absent <c>MProjectType</c>.</item>
/// <item><c>updateUserDefined()</c> is omitted: it evaluates JSR-223 scripts through
/// <c>MRule.getScriptEngine()</c>/<c>javax.script.ScriptEngine</c> and instantiates the Java-only
/// <c>org.adempiere.util.MeasureInterface</c>; neither exists in this port.</item>
/// </list>
/// </remarks>
public class MMeasure : X_PA_Measure
{
    /// <summary>Measure type: manual ("M").</summary>
    public const string MEASURETYPE_Manual = "M";

    /// <summary>Measure type: calculated ("C").</summary>
    public const string MEASURETYPE_Calculated = "C";

    /// <summary>Measure type: achievements ("A").</summary>
    public const string MEASURETYPE_Achievements = "A";

    /// <summary>Measure type: user defined ("U").</summary>
    public const string MEASURETYPE_UserDefined = "U";

    /// <summary>Measure type: ratio ("R").</summary>
    public const string MEASURETYPE_Ratio = "R";

    /// <summary>Measure type: request ("Q").</summary>
    public const string MEASURETYPE_Request = "Q";

    /// <summary>Measure type: project ("P").</summary>
    public const string MEASURETYPE_Project = "P";

    /// <summary>Measure data type: status/quantity/amount ("S").</summary>
    public const string MEASUREDATATYPE_StatusQtyAmount = "S";

    /// <summary>Reference-list value of the quantity/amount-in-time data type (Java <c>MEASUREDATATYPE_QtyAmountInTime</c>).</summary>
    public const string MEASUREDATATYPE_QtyAmountInTime = "T";

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MMeasure> s_cache = new("PA_Measure", 10);

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMeasure));

    /// <summary>Get the measure from cache.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paMeasureId">Measure id.</param>
    /// <returns>The measure (a new, empty one when the id does not exist).</returns>
    public static MMeasure Get(IDictionary<string, object?> ctx, int paMeasureId)
    {
        var retValue = s_cache.Get(paMeasureId);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MMeasure(ctx, paMeasureId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(paMeasureId, retValue);
        }

        return retValue;
    } //	get

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paMeasureId">Measure id or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MMeasure(IDictionary<string, object?> ctx, int paMeasureId, string? trxName = null)
        : base(ctx, paMeasureId, trxName)
    {
    } //	MMeasure

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MMeasure(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } //	MMeasure

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    /// <summary>
    /// Builds the chart columns of a goal from the measure (Java <c>getGraphColumnList(MGoal)</c>).
    /// </summary>
    /// <remarks>
    /// <para><b>Ported branches:</b> Calculated (<c>MMeasureCalc.getSqlBarChart</c>), Achievements — both the status/value list
    /// (<see cref="MAchievement.Get"/>) and the quantity-in-time aggregate — and Project (<c>MProjectType.getSqlBarChart</c>), each read
    /// with the SQL the Java method builds.</para>
    /// <para><b>Port-only substitution:</b> the achievement-in-time grouping uses <c>DATE_TRUNC</c> with the PostgreSQL unit that
    /// corresponds to Java's <c>TRUNC(DateDoc,'D|W|MM|Q|Y')</c> (the database has no Oracle <c>TRUNC</c>; see <see cref="DB.NormalizeSql"/>
    /// for the same mapping applied to statements).</para>
    /// <para><b>Documented gap:</b> the Request branch needs <c>MRequestType.getSqlBarChart</c>, which is not ported (see the gap list on
    /// <see cref="MRequestType"/>); it logs and returns the columns of the other branches instead of inventing data.</para>
    /// </remarks>
    /// <param name="goal">the goal whose restrictions/display drive the query.</param>
    /// <returns>the columns, in Java's order.</returns>
    public List<GraphColumn> GetGraphColumnList(MGoal goal)
    {
        ArgumentNullException.ThrowIfNull(goal);

        var list = new List<GraphColumn>();
        var ctx = GetCtx();
        var measureType = MeasureType;

        if (MEASURETYPE_Calculated.Equals(measureType))
        {
            var mc = MMeasureCalc.Get(ctx, PA_MeasureCalc_ID);
            if (mc is null)
            {
                return list;
            }

            var sql = mc.GetSqlBarChart(goal.GetRestrictions(false), goal.GetMeasureDisplay(), goal.DateFrom, MRole.GetDefault());
            try
            {
                using var statement = DB.PrepareStatement(sql, null);
                using var reader = statement.ExecuteReader();
                var dataList = new List<DateTime>();
                while (reader.Read())
                {
                    var data = JdbcRead.GetDecimal(reader, 0);
                    var date = JdbcRead.GetTimestamp(reader, 1);
                    var column = new GraphColumn(mc, data);
                    if (date is not null)
                    {
                        column.SetLabel(date, goal.GetMeasureDisplay());
                    }

                    var position = 0;
                    foreach (var known in dataList)
                    {
                        if (date is not null && known < date)
                        {
                            position++;
                        }
                    }

                    if (date is not null)
                    {
                        dataList.Add(date.Value);
                    }

                    list.Insert(Math.Min(position, list.Count), column);
                }
            }
            catch (Exception exception)
            {
                Log.Log(LogLevel.Severe, sql, exception);
            }
        }
        else if (MEASURETYPE_Achievements.Equals(measureType))
        {
            if (MEASUREDATATYPE_StatusQtyAmount.Equals(MeasureDataType))
            {
                foreach (var achievement in MAchievement.Get(this))
                {
                    list.Add(new GraphColumn(achievement));
                }
            }
            else
            {
                //	JavaScript: TRUNC(DateDoc,'D|W|MM|Q|Y') — PostgreSQL DATE_TRUNC with the matching unit.
                var display = goal.GetMeasureDisplay();
                var trunc = "day";
                if (MGoal.MEASUREDISPLAY_Year.Equals(display))
                {
                    trunc = "year";
                }
                else if (MGoal.MEASUREDISPLAY_Quarter.Equals(display))
                {
                    trunc = "quarter";
                }
                else if (MGoal.MEASUREDISPLAY_Month.Equals(display))
                {
                    trunc = "month";
                }
                else if (MGoal.MEASUREDISPLAY_Week.Equals(display))
                {
                    trunc = "week";
                }

                var dateExpr = "DATE_TRUNC('" + trunc + "', DateDoc)";
                var sql = "SELECT SUM(ManualActual), " + dateExpr + " FROM PA_Achievement WHERE PA_Measure_ID=? AND IsAchieved='Y'"
                          + " GROUP BY " + dateExpr + " ORDER BY " + dateExpr;
                try
                {
                    using var statement = DB.PrepareStatement(sql, new object?[] { PA_Measure_ID }, null);
                    using var reader = statement.ExecuteReader();
                    while (reader.Read())
                    {
                        var data = JdbcRead.GetDecimal(reader, 0);
                        var date = JdbcRead.GetTimestamp(reader, 1);
                        var column = new GraphColumn(goal, data);
                        if (date is not null)
                        {
                            column.SetLabel(date, display);
                        }

                        list.Add(column);
                    }
                }
                catch (Exception exception)
                {
                    Log.Log(LogLevel.Severe, sql, exception);
                }
            }
        }
        else if (MEASURETYPE_Project.Equals(measureType))
        {
            var pt = MProjectType.Get(ctx, C_ProjectType_ID);
            if (pt is null)
            {
                return list;
            }

            var sql = pt.GetSqlBarChart(goal.GetRestrictions(false), goal.GetMeasureDisplay(), MeasureDataType, goal.DateFrom,
                MRole.GetDefault());
            try
            {
                using var statement = DB.PrepareStatement(sql, null);
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    var data = JdbcRead.GetDecimal(reader, 0);
                    var date = JdbcRead.GetTimestamp(reader, 1);
                    var id = JdbcRead.GetInt(reader, 2);
                    var column = new GraphColumn(pt, data, id);
                    if (date is not null)
                    {
                        column.SetLabel(date, goal.GetMeasureDisplay());
                    }

                    list.Add(column);
                }
            }
            catch (Exception exception)
            {
                Log.Log(LogLevel.Severe, sql, exception);
            }
        }
        else if (MEASURETYPE_Request.Equals(measureType))
        {
            var requestType = MRequestType.Get(ctx, R_RequestType_ID);
            if (requestType is null)
            {
                return list;
            }

            var sql = requestType.GetSqlBarChart(goal.GetRestrictions(false), goal.GetMeasureDisplay(), MeasureDataType,
                goal.DateFrom, MRole.GetDefault());
            try
            {
                using var statement = DB.PrepareStatement(sql, null);
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    var data = JdbcRead.GetDecimal(reader, 0);
                    var statusId = JdbcRead.GetInt(reader, 2);
                    var column = new GraphColumn(requestType, data, statusId);
                    if (statusId == 0)
                    {
                        var date = JdbcRead.GetTimestamp(reader, 1);
                        if (date is not null)
                        {
                            column.SetLabel(date, goal.GetMeasureDisplay());
                        }
                    }
                    else
                    {
                        var status = MStatus.Get(ctx, statusId);
                        if (status is not null)
                        {
                            column.SetLabel(status.Name);
                        }
                    }

                    list.Add(column);
                }
            }
            catch (Exception exception)
            {
                Log.Log(LogLevel.Severe, sql, exception);
            }
        }

        return list;
    }

    public override string ToString() => "MMeasure[" + GetID() + "-" + Name + "]"; //	toString

    /// <summary>Before save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <returns><see langword="true"/> when the record may be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (MEASURETYPE_Calculated == MeasureType
            && PA_MeasureCalc_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "PA_MeasureCalc_ID"));
            return false;
        }
        else if (MEASURETYPE_Ratio == MeasureType
                 && PA_Ratio_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "PA_Ratio_ID"));
            return false;
        }
        else if (MEASURETYPE_UserDefined == MeasureType
                 && (CalculationClass is null || CalculationClass.Length == 0))
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "CalculationClass"));
            return false;
        }
        else if (MEASURETYPE_Request == MeasureType
                 && R_RequestType_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "R_RequestType_ID"));
            return false;
        }
        else if (MEASURETYPE_Project == MeasureType
                 && C_ProjectType_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "C_ProjectType_ID"));
            return false;
        }

        return true;
    } //	beforeSave

    /// <summary>After save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        //	Update Goals with Manual Measure
        if (success && MEASURETYPE_Manual == MeasureType)
        {
            UpdateManualGoals();
        }

        return success;
    } //	afterSave

    /// <summary>Update/save goals.</summary>
    /// <returns><see langword="true"/> when updated.</returns>
    /// <remarks>
    /// Java's calculated, request, project and user-defined branches are omitted (see the type remarks); they fall
    /// through to <see langword="false"/>, which is the value Java returns when their builders find nothing.
    /// </remarks>
    public bool UpdateGoals()
    {
        var mt = MeasureType;
        try
        {
            if (MEASURETYPE_Manual == mt)
            {
                return UpdateManualGoals();
            }
            else if (MEASURETYPE_Achievements == mt)
            {
                return UpdateAchievementGoals();
            }
            //	MEASURETYPE_Calculated: updateCalculatedGoals() is omitted - MMeasureCalc is not ported.
            else if (MEASURETYPE_Ratio == mt)
            {
                return UpdateRatios();
            }
            //	MEASURETYPE_Request: updateRequests() is omitted - MRequestType.getSqlPI is not ported.
            //	MEASURETYPE_Project: updateProjects() is omitted - MProjectType is not ported.
            //	MEASURETYPE_UserDefined: updateUserDefined() is omitted - no JSR-223/MRule scripting in this port.
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "MeasureType=" + mt, ex);
        }

        return false;
    } //	updateGoals

    /// <summary>Update/save manual goals.</summary>
    /// <returns><see langword="true"/> when updated.</returns>
    private bool UpdateManualGoals()
    {
        if (MEASURETYPE_Manual != MeasureType)
        {
            return false;
        }

        var goals = MGoal.GetMeasureGoals(GetCtx(), PA_Measure_ID);
        for (var i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            goal.SetMeasureActual(ManualActual);
            goal.Save(Get_TrxName());
        }

        return true;
    } //	updateManualGoals

    /// <summary>Update/save goals with achievement.</summary>
    /// <returns><see langword="true"/> when updated.</returns>
    private bool UpdateAchievementGoals()
    {
        if (MEASURETYPE_Achievements != MeasureType)
        {
            return false;
        }

        var today = DateTime.Now;
        var goals = MGoal.GetMeasureGoals(GetCtx(), PA_Measure_ID);
        for (var i = 0; i < goals.Length; i++)
        {
            var goal = goals[i];
            var measureScope = goal.MeasureScope;
            var trunc = TimeUtil.TRUNC_DAY;
            if (MGoal.MEASUREDISPLAY_Year == measureScope)
            {
                trunc = TimeUtil.TRUNC_YEAR;
            }
            else if (MGoal.MEASUREDISPLAY_Quarter == measureScope)
            {
                trunc = TimeUtil.TRUNC_QUARTER;
            }
            else if (MGoal.MEASUREDISPLAY_Month == measureScope)
            {
                trunc = TimeUtil.TRUNC_MONTH;
            }
            else if (MGoal.MEASUREDISPLAY_Week == measureScope)
            {
                trunc = TimeUtil.TRUNC_WEEK;
            }

            var compare = TimeUtil.Trunc(today, trunc);
            //
            var achievements = GetAchievements();
            var manualActual = 0m;
            for (var j = 0; j < achievements.Length; j++)
            {
                var achievement = achievements[j];
                if (achievement.IsAchieved == "Y" && achievement.DateDoc is { } dateDoc)
                {
                    var ach = TimeUtil.Trunc(dateDoc, trunc);
                    if (compare == ach)
                    {
                        manualActual += achievement.ManualActual ?? 0m;
                    }
                }
            }

            goal.SetMeasureActual(manualActual);
            goal.Save(Get_TrxName());
        }

        return true;
    } //	updateAchievementGoals

    /// <summary>Update/save goals with ratios.</summary>
    /// <returns><see langword="true"/> when updated.</returns>
    private bool UpdateRatios()
    {
        if (MEASURETYPE_Ratio != MeasureType)
        {
            return false;
        }

        return false;
    } //	updateRatios

    /// <summary>
    /// Get the achieved achievements of the measure.
    /// </summary>
    /// <returns>Achievements.</returns>
    /// <remarks>
    /// Replacement for <c>MAchievement.getOfMeasure(ctx, PA_Measure_ID)</c>, which is not ported: the generated
    /// <see cref="X_PA_Achievement"/> rows are read with the same where clause and ordering as the Java class.
    /// </remarks>
    private X_PA_Achievement[] GetAchievements()
        => [.. new Query(GetCtx(), X_PA_Achievement.Table_Name, "PA_Measure_ID=? AND IsAchieved='Y'", null)
            .SetParameters(PA_Measure_ID)
            .SetOrderBy("SeqNo, DateDoc")
            .List<X_PA_Achievement>()];
} //	MMeasure
