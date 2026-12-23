using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Performance goal.
/// Port of <c>org.compiere.model.MGoal</c> (600 Java lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Type substitutions (house rules): <c>Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>ResultSet</c> → <see cref="DbDataReader"/>; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>; <c>StringBuffer</c> →
/// <see cref="System.Text.StringBuilder"/>; <c>Env.ZERO</c>/<c>Env.ONE</c>/<c>Env.ONEHUNDRED</c> →
/// <c>0m</c>/<c>1m</c>/<c>100m</c>; <c>System.currentTimeMillis()</c> → <see cref="DateTime.Now"/>;
/// <c>BigDecimal.divide(..., 6, RoundingMode.HALF_UP)</c> → <see cref="Math.Round(decimal, int, MidpointRounding)"/>
/// with <see cref="MidpointRounding.AwayFromZero"/>.</para>
/// <para>The <c>MEASURESCOPE_*</c>/<c>MEASUREDISPLAY_*</c> reference-list constants (including
/// <c>MEASUREDISPLAY_AD_Reference_ID</c>) are declared by Java's generated <c>X_PA_Goal</c>, which the C# generator
/// does not emit; they are declared here with the Java values.</para>
/// <para>The generated <c>X_PA_Goal</c> exposes <c>MeasureActual</c>, <c>DateLastRun</c> and <c>GoalPerformance</c> as
/// getter-only properties, so the Java generated setters are written through the public <c>PO.Set_ValueOfColumn</c>
/// (house rule: no <c>Set_ValueNoCheck</c> on another instance). Flag columns are "Y"/"N" strings.</para>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><c>getColor()</c> is omitted: it returns <c>java.awt.Color</c> (excluded by the no-java.awt rule) and needs
/// <c>MColorSchema.getColor(ctx, PA_ColorSchema_ID, percent)</c>, neither of which exists in this port.</item>
/// <item><c>getColorSchema()</c> is kept, but the absent <c>MColorSchema</c> is replaced by the generated
/// <see cref="X_PA_ColorSchema"/> record (a plain load; Java's <c>MColorSchema.setDefault()</c> initialisation when
/// <c>PA_ColorSchema_ID == 0</c> is not available).</item>
/// <item><c>getGoals()</c> drops Java's <c>Query.setApplyAccessFilter(false, true)</c>: the ported
/// <see cref="Query"/> does not implement the role/access filter (documented there), so no filter is applied — the
/// same rows Java returns for a role with access to all of them.</item>
/// <item><c>getXAxisText()</c> normalises the reference-list lookup: the ported
/// <see cref="MRefList.GetListName(IDictionary{string,object?}, int, string?)"/> returns <c>""</c> (not
/// <see langword="null"/>) for a value that is not in the list, so the fallback tests for null or empty.</item>
/// </list>
/// </remarks>
public class MGoal : X_PA_Goal
{
    /// <summary>AD_Reference_ID of the measure display list.</summary>
    public const int MEASUREDISPLAY_AD_Reference_ID = 367;

    /// <summary>Measure display: year ("1").</summary>
    public const string MEASUREDISPLAY_Year = "1";

    /// <summary>Measure display: quarter ("3").</summary>
    public const string MEASUREDISPLAY_Quarter = "3";

    /// <summary>Measure display: month ("5").</summary>
    public const string MEASUREDISPLAY_Month = "5";

    /// <summary>Measure display: total ("0").</summary>
    public const string MEASUREDISPLAY_Total = "0";

    /// <summary>Measure display: week ("7").</summary>
    public const string MEASUREDISPLAY_Week = "7";

    /// <summary>Measure display: day ("8").</summary>
    public const string MEASUREDISPLAY_Day = "8";

    /// <summary>Measure scope: year ("1").</summary>
    public const string MEASURESCOPE_Year = "1";

    /// <summary>Measure scope: quarter ("3").</summary>
    public const string MEASURESCOPE_Quarter = "3";

    /// <summary>Measure scope: month ("5").</summary>
    public const string MEASURESCOPE_Month = "5";

    /// <summary>Measure scope: total ("0").</summary>
    public const string MEASURESCOPE_Total = "0";

    /// <summary>Measure scope: week ("7").</summary>
    public const string MEASURESCOPE_Week = "7";

    /// <summary>Measure scope: day ("8").</summary>
    public const string MEASURESCOPE_Day = "8";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MGoal));

    /// <summary>Restrictions (lazy).</summary>
    private MGoalRestriction[]? m_restrictions;

    /// <summary>Get the goals of a user.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adUserId">User id.</param>
    /// <returns>Array of goals.</returns>
    public static MGoal[] GetUserGoals(IDictionary<string, object?> ctx, int adUserId)
    {
        if (adUserId < 0)
        {
            return GetTestGoals(ctx);
        }

        var list = new List<MGoal>();
        var sql = "SELECT * FROM PA_Goal g "
                  + "WHERE IsActive='Y'"
                  + " AND AD_Client_ID=?" //	#1
                  + " AND ((AD_User_ID IS NULL AND AD_Role_ID IS NULL)"
                  + " OR AD_User_ID=?" //	#2
                  + " OR EXISTS (SELECT * FROM AD_User_Roles ur "
                  + "WHERE ur.AD_User_ID=? AND g.AD_Role_ID=ur.AD_Role_ID AND ur.IsActive='Y')) "
                  + "ORDER BY SeqNo";
        try
        {
            var parameters = new object?[] { Env.GetAD_Client_ID(ctx), adUserId, adUserId };
            using var statement = DB.PrepareStatement(sql, parameters, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var goal = new MGoal(ctx, reader, null);
                goal.UpdateGoal(false);
                list.Add(goal);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    } //	getUserGoals

    /// <summary>Get the accessible goals.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Array of goals.</returns>
    public static MGoal[] GetGoals(IDictionary<string, object?> ctx)
    {
        //	Java: .setApplyAccessFilter(false, true) - the ported Query has no role/access filter (see type remarks).
        var list = new Query(ctx, X_PA_Goal.Table_Name, null, null)
            .SetOrderBy("SeqNo")
            .SetOnlyActiveRecords(true)
            .List<MGoal>();
        foreach (var goal in list)
        {
            goal.UpdateGoal(false);
        }

        return [.. list];
    } //	getGoals

    /// <summary>Create test goals.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Array of goals.</returns>
    public static MGoal[] GetTestGoals(IDictionary<string, object?> ctx)
    {
        var retValue = new MGoal[4];
        retValue[0] = new MGoal(ctx, "Test 1", "Description 1", 1000m, null);
        retValue[0].SetMeasureActual(200m);
        retValue[1] = new MGoal(ctx, "Test 2", "Description 2", 1000m, null);
        retValue[1].SetMeasureActual(900m);
        retValue[2] = new MGoal(ctx, "Test 3", "Description 3", 1000m, null);
        retValue[2].SetMeasureActual(1200m);
        retValue[3] = new MGoal(ctx, "Test 4", "Description 4", 1000m, null);
        retValue[3].SetMeasureActual(3200m);
        return retValue;
    } //	getTestGoals

    /// <summary>Get the goals of a measure.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paMeasureId">Measure id.</param>
    /// <returns>Array of goals.</returns>
    public static MGoal[] GetMeasureGoals(IDictionary<string, object?> ctx, int paMeasureId)
    {
        var list = new List<MGoal>();
        var sql = "SELECT * FROM PA_Goal WHERE IsActive='Y' AND PA_Measure_ID=? "
                  + "ORDER BY SeqNo";
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { paMeasureId }, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MGoal(ctx, reader, null));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    } //	getMeasureGoals

    /// <summary>Get the multiplier from scope to display.</summary>
    /// <param name="goal">Goal.</param>
    /// <returns><see langword="null"/> on error, otherwise the multiplier.</returns>
    public static decimal? GetMultiplier(MGoal goal)
    {
        var measureScope = goal.MeasureScope;
        var measureDisplay = goal.GetMeasureDisplay();
        if (measureDisplay is null
            || measureScope == measureDisplay)
        {
            return 1m; //	1:1
        }

        if (measureScope == MEASURESCOPE_Total
            || measureDisplay == MEASUREDISPLAY_Total)
        {
            return null; //	Error
        }

        decimal? multiplier = null;
        if (measureScope == MEASURESCOPE_Year)
        {
            if (measureDisplay == MEASUREDISPLAY_Quarter)
            {
                multiplier = (decimal)(1.0 / 4.0);
            }
            else if (measureDisplay == MEASUREDISPLAY_Month)
            {
                multiplier = (decimal)(1.0 / 12.0);
            }
            else if (measureDisplay == MEASUREDISPLAY_Week)
            {
                multiplier = (decimal)(1.0 / 52.0);
            }
            else if (measureDisplay == MEASUREDISPLAY_Day)
            {
                multiplier = (decimal)(1.0 / 364.0);
            }
        }
        else if (measureScope == MEASURESCOPE_Quarter)
        {
            if (measureDisplay == MEASUREDISPLAY_Year)
            {
                multiplier = 4m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Month)
            {
                multiplier = (decimal)(1.0 / 3.0);
            }
            else if (measureDisplay == MEASUREDISPLAY_Week)
            {
                multiplier = (decimal)(1.0 / 13.0);
            }
            else if (measureDisplay == MEASUREDISPLAY_Day)
            {
                multiplier = (decimal)(1.0 / 91.0);
            }
        }
        else if (measureScope == MEASURESCOPE_Month)
        {
            if (measureDisplay == MEASUREDISPLAY_Year)
            {
                multiplier = 12m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Quarter)
            {
                multiplier = 3m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Week)
            {
                multiplier = (decimal)(1.0 / 4.0);
            }
            else if (measureDisplay == MEASUREDISPLAY_Day)
            {
                multiplier = (decimal)(1.0 / 30.0);
            }
        }
        else if (measureScope == MEASURESCOPE_Week)
        {
            if (measureDisplay == MEASUREDISPLAY_Year)
            {
                multiplier = 52m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Quarter)
            {
                multiplier = 13m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Month)
            {
                multiplier = 4m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Day)
            {
                multiplier = (decimal)(1.0 / 7.0);
            }
        }
        else if (measureScope == MEASURESCOPE_Day)
        {
            if (measureDisplay == MEASUREDISPLAY_Year)
            {
                multiplier = 364m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Quarter)
            {
                multiplier = 91m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Month)
            {
                multiplier = 30m;
            }
            else if (measureDisplay == MEASUREDISPLAY_Week)
            {
                multiplier = 7m;
            }
        }

        return multiplier;
    } //	getMultiplier

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paGoalId">Goal id or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MGoal(IDictionary<string, object?> ctx, int paGoalId, string? trxName = null)
        : base(ctx, paGoalId, trxName)
    {
        if (paGoalId == 0)
        {
            //	setName (null);
            //	setAD_User_ID (0);
            //	setPA_ColorSchema_ID (0);
            SeqNo = 0;
            IsSummary = "N";
            MeasureScope = MEASUREDISPLAY_Year;
            Set_ValueOfColumn(COLUMNNAME_GoalPerformance, 0m);
            RelativeWeight = 1m;
            MeasureTarget = 0m;
            SetMeasureActual(0m);
        }
    } //	MGoal

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MGoal(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } //	MGoal

    /// <summary>Base constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="name">Name.</param>
    /// <param name="description">Description.</param>
    /// <param name="measureTarget">Target.</param>
    /// <param name="trxName">Transaction.</param>
    public MGoal(IDictionary<string, object?> ctx, string? name, string? description,
        decimal? measureTarget, string? trxName)
        : base(ctx, 0, trxName)
    {
        Name = name;
        Description = description;
        MeasureTarget = measureTarget;
    } //	MGoal

    /// <summary>Get the restriction lines.</summary>
    /// <param name="reload">Reload the data.</param>
    /// <returns>Array of lines.</returns>
    public MGoalRestriction[] GetRestrictions(bool reload)
    {
        if (m_restrictions is not null && !reload)
        {
            return m_restrictions;
        }

        var list = new List<MGoalRestriction>();
        //
        var sql = "SELECT * FROM PA_GoalRestriction "
                  + "WHERE PA_Goal_ID=? AND IsActive='Y' "
                  + "ORDER BY Org_ID, C_BPartner_ID, M_Product_ID";
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { PA_Goal_ID }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MGoalRestriction(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        //
        m_restrictions = [.. list];
        return m_restrictions;
    } //	getRestrictions

    /// <summary>Get the measure.</summary>
    /// <returns>Measure, or <see langword="null"/>.</returns>
    public MMeasure? GetMeasure()
    {
        if (PA_Measure_ID != 0)
        {
            return MMeasure.Get(GetCtx(), PA_Measure_ID);
        }

        return null;
    } //	getMeasure

    /// <summary>Update/save the goals of the same measure.</summary>
    /// <param name="force">Force the update (default once per day).</param>
    /// <returns><see langword="true"/> when updated.</returns>
    public bool UpdateGoal(bool force)
    {
        Log.Config("Force=" + force);
        var measure = MMeasure.Get(GetCtx(), PA_Measure_ID);
        if (force
            || DateLastRun is null
            || !TimeUtil.IsSameHour(DateLastRun, null))
        {
            measure.Set_TrxName(Get_TrxName());
            if (measure.UpdateGoals()) //	saves
            {
                Load(GetID(), Get_TrxName());
                return true;
            }
        }

        return false;
    } //	updateGoal

    /// <summary>Set the measure actual.</summary>
    /// <param name="measureActual">Actual value.</param>
    /// <remarks>
    /// Java overrides the generated <c>setMeasureActual</c>; the generated property is getter-only here, so the column
    /// is written through <c>PO.Set_ValueOfColumn</c>.
    /// </remarks>
    public void SetMeasureActual(decimal? measureActual)
    {
        if (measureActual is null)
        {
            return;
        }

        Set_ValueOfColumn(COLUMNNAME_MeasureActual, measureActual);
        Set_ValueOfColumn(COLUMNNAME_DateLastRun, DateTime.Now);
        SetGoalPerformance();
    } //	setMeasureActual

    /// <summary>Calculate the performance goal as a multiplier.</summary>
    public void SetGoalPerformance()
    {
        var measureTarget = MeasureTarget ?? 0m;
        var measureActual = MeasureActual ?? 0m;
        var goalPerformance = 0m;
        if (measureTarget != 0m)
        {
            goalPerformance = Math.Round(measureActual / measureTarget, 6, MidpointRounding.AwayFromZero);
        }

        Set_ValueOfColumn(COLUMNNAME_GoalPerformance, goalPerformance);
    } //	setGoalPerformance

    /// <summary>Get the goal performance as a double.</summary>
    /// <returns>Performance as a multiplier.</returns>
    public double GetGoalPerformanceDouble()
    {
        var bd = GoalPerformance ?? 0m;
        return (double)bd;
    } //	getGoalPerformanceDouble

    /// <summary>Get the goal performance in percent.</summary>
    /// <returns>Performance in percent.</returns>
    public int GetPercent()
    {
        var bd = (GoalPerformance ?? 0m) * 100m;
        return (int)bd;
    } //	getPercent

    /// <summary>Get the color schema for this goal.</summary>
    /// <returns>The color schema.</returns>
    /// <remarks>Java's <c>MColorSchema.get</c>; the absent model is replaced by the generated record.</remarks>
    public X_PA_ColorSchema GetColorSchema() => new(GetCtx(), PA_ColorSchema_ID, Get_TrxName());

    /// <summary>Get the measure display.</summary>
    /// <returns>Measure display.</returns>
    public string? GetMeasureDisplay()
    {
        var s = MeasureDisplay;
        if (s is null)
        {
            if (MEASURESCOPE_Week == MeasureScope)
            {
                s = MEASUREDISPLAY_Week;
            }
            else if (MEASURESCOPE_Day == MeasureScope)
            {
                s = MEASUREDISPLAY_Day;
            }
            else
            {
                s = MEASUREDISPLAY_Month;
            }
        }

        return s;
    } //	getMeasureDisplay

    /// <summary>Get the measure display text.</summary>
    /// <returns>Measure display text.</returns>
    public string? GetXAxisText()
    {
        var measure = GetMeasure();
        if (measure is not null
            && MMeasure.MEASUREDATATYPE_StatusQtyAmount == measure.MeasureDataType)
        {
            if (MMeasure.MEASURETYPE_Request == measure.MeasureType)
            {
                return Msg.GetElement(GetCtx(), "R_Status_ID");
            }

            if (MMeasure.MEASURETYPE_Project == measure.MeasureType)
            {
                return Msg.GetElement(GetCtx(), "C_Phase_ID");
            }
        }

        var value = GetMeasureDisplay();
        var display = MRefList.GetListName(GetCtx(), MEASUREDISPLAY_AD_Reference_ID, value);
        return string.IsNullOrEmpty(display) ? value : display;
    } //	getMeasureDisplayText

    /// <summary>Whether the goal has a target.</summary>
    /// <returns><see langword="true"/> when a target is set.</returns>
    public bool IsTarget() => (MeasureTarget ?? 0m) != 0m; //	isTarget

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "MGoal[" + GetID()
                 + "-" + Name
                 + "," + (GoalPerformance ?? 0m)
                 + "]"; //	toString

    /// <summary>Before save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <returns><see langword="true"/> when the record may be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	if (getMultiplier(this) == null)	//	error
        //		setMeasureDisplay(getMeasureScope());

        //	Measure required if not Summary
        if (IsSummary != "Y" && PA_Measure_ID == 0 && AD_Chart_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "PA_Measure_ID"));
            return false;
        }

        if (IsSummary == "Y" && PA_Measure_ID != 0)
        {
            PA_Measure_ID = 0;
        }

        //	User/Role Check
        if ((newRecord || Is_ValueChanged("AD_User_ID") || Is_ValueChanged("AD_Role_ID"))
            && AD_User_ID != 0)
        {
            var user = MUser.Get(GetCtx(), AD_User_ID);
            var roles = user.GetRoles(AD_Org_ID);
            if (roles.Length == 0) //	No Role
            {
                AD_Role_ID = 0;
            }
            else if (roles.Length == 1) //	One
            {
                AD_Role_ID = roles[0].AD_Role_ID;
            }
            else
            {
                var adRoleId = AD_Role_ID;
                if (adRoleId != 0) //	validate
                {
                    var found = false;
                    for (var i = 0; i < roles.Length; i++)
                    {
                        if (adRoleId == roles[i].AD_Role_ID)
                        {
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        adRoleId = 0;
                    }
                }

                if (adRoleId == 0) //	set to first one
                {
                    AD_Role_ID = roles[0].AD_Role_ID;
                }
            } //	multiple roles
        } //	user check

        return true;
    } //	beforeSave

    /// <summary>After save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        //	Update Goal if Target / Scope Changed
        if (newRecord
            || Is_ValueChanged("MeasureTarget")
            || Is_ValueChanged("MeasureScope"))
        {
            UpdateGoal(true);
        }

        return success;
    }
} //	MGoal
