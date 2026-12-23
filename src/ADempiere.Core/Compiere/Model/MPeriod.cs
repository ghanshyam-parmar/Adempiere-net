using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Fiscal period.
/// Port of <c>org.compiere.model.MPeriod</c>.
/// </summary>
/// <remarks>
/// <c>isOpen(DocBaseType, dateAcct)</c> keeps the standard period-control path. Java's automatic period control branch
/// (via <c>MAcctSchema</c>) is a documented gap: <c>MAcctSchema</c> is not ported, so the port logs and falls back to
/// standard control instead of silently allowing/denying postings.
/// </remarks>
public class MPeriod : X_C_Period
{
    /// <summary>Period type: standard calendar period.</summary>
    public const string PERIODTYPE_StandardCalendarPeriod = "S";

    private static readonly CCache<int, MPeriod> s_cache = new("C_Period", 10);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPeriod));

    private int m_C_Calendar_ID;
    private MPeriodControl[]? m_controls;

    /// <summary>Returns the cached period, or <see langword="null"/>.</summary>
    public static MPeriod? Get(IDictionary<string, object?> ctx, int cPeriodId)
    {
        if (cPeriodId <= 0)
        {
            return null;
        }

        var cached = s_cache.Get(cPeriodId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MPeriod(ctx, cPeriodId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(cPeriodId, retValue);
        }

        return retValue;
    }

    /// <summary>The period of an accounting date.</summary>
    public static MPeriod? Get(IDictionary<string, object?> ctx, DateTime? dateAcct)
        => Get(ctx, dateAcct, 0, null);

    /// <summary>The period of an accounting date for an organization.</summary>
    public static MPeriod? Get(IDictionary<string, object?> ctx, DateTime? dateAcct, int adOrgId)
        => Get(ctx, dateAcct, adOrgId, null);

    /// <summary>The period of an accounting date for an organization.</summary>
    public static MPeriod? Get(IDictionary<string, object?> ctx, DateTime? dateAcct, int adOrgId, string? trxName)
    {
        if (dateAcct is null)
        {
            return null;
        }

        var calendarId = GetC_Calendar_ID(ctx, adOrgId);
        return FindByCalendar(ctx, dateAcct, calendarId, trxName);
    }

    /// <summary>The standard period of a date in a calendar.</summary>
    public static MPeriod? FindByCalendar(IDictionary<string, object?> ctx, DateTime? dateAcct, int cCalendarId)
        => FindByCalendar(ctx, dateAcct, cCalendarId, null);

    /// <summary>The standard period of a date in a calendar.</summary>
    public static MPeriod? FindByCalendar(IDictionary<string, object?> ctx, DateTime? dateAcct, int cCalendarId,
        string? trxName)
    {
        if (dateAcct is null)
        {
            return null;
        }

        var adClientId = Env.GetAD_Client_ID(ctx);

        // Search cache first.
        foreach (var cachedPeriod in s_cache.Values())
        {
            if (PeriodHasCalendar(cachedPeriod, cCalendarId) && cachedPeriod.IsStandardPeriod()
                && cachedPeriod.IsInPeriod(dateAcct)
                && cachedPeriod.Get_ValueAsInt(cachedPeriod.GetColumnIndex("AD_Client_ID")) == adClientId)
            {
                return cachedPeriod;
            }
        }

        // Get it from DB.
        MPeriod? retValue = null;
        const string Sql = "SELECT * "
                           + "FROM C_Period "
                           + "WHERE C_Year_ID IN "
                           + "(SELECT C_Year_ID FROM C_Year WHERE C_Calendar_ID= ?)"
                           + " AND ? BETWEEN TRUNC(StartDate, 'DD') AND TRUNC(EndDate, 'DD')"
                           + " AND IsActive=? AND PeriodType=?";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
            [
                cCalendarId,
                TimeUtil.GetDay(dateAcct),
                "Y",
                PERIODTYPE_StandardCalendarPeriod
            ], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var period = new MPeriod(ctx, reader, trxName);
                s_cache.Put(period.Get_ValueAsInt(period.GetColumnIndex("C_Period_ID")), period);
                if (period.IsStandardPeriod())
                {
                    retValue = period;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "DateAcct=" + dateAcct, ex);
        }

        if (retValue is null)
        {
            Log.Info("No Standard Period for " + dateAcct + " (AD_Client_ID=" + adClientId + ")");
        }

        return retValue;
    }

    private static bool PeriodHasCalendar(MPeriod period, int cCalendarId)
        => period.GetC_Calendar_ID() == cCalendarId;

    /// <summary>The period id of an accounting date, or 0.</summary>
    public static int GetC_Period_ID(IDictionary<string, object?> ctx, DateTime? dateAcct)
        => Get(ctx, dateAcct)?.Get_ValueAsInt(GetPeriodIdColumn()) ?? 0;

    /// <summary>The period id of an accounting date for an organization, or 0.</summary>
    public static int GetC_Period_ID(IDictionary<string, object?> ctx, DateTime? dateAcct, int adOrgId)
        => Get(ctx, dateAcct, adOrgId, null)?.Get_ValueAsInt(GetPeriodIdColumn()) ?? 0;

    private static int GetPeriodIdColumn() => GetColumnIndexStatic("C_Period_ID");

    private static int GetColumnIndexStatic(string columnName)
        => POInfo.GetPOInfo(Env.GetCtx(), X_C_Period.Table_ID)?.GetColumnIndex(columnName) ?? -1;

    /// <summary>Whether a period is open for a document base type.</summary>
    public static bool IsOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, string? docBaseType)
        => IsOpen(ctx, dateAcct, docBaseType, 0, null);

    /// <summary>Whether a period is open for a document base type and organization.</summary>
    public static bool IsOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, string? docBaseType, int adOrgId)
        => IsOpen(ctx, dateAcct, docBaseType, adOrgId, null);

    /// <summary>Whether a period is open for a document base type and organization.</summary>
    public static bool IsOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, string? docBaseType, int adOrgId,
        string? trxName)
    {
        if (dateAcct is null)
        {
            Log.Warning("No DateAcct");
            return false;
        }

        if (docBaseType is null)
        {
            Log.Warning("No DocBaseType");
            return false;
        }

        var period = Get(ctx, dateAcct, adOrgId, trxName);
        if (period is null)
        {
            Log.Warning("No Period for " + dateAcct + " (" + docBaseType + ")");
            return false;
        }

        var open = period.IsOpen(docBaseType, dateAcct);
        if (!open)
        {
            Log.Warning(period.Name + ": Not open for " + docBaseType + " (" + dateAcct + ")");
        }

        return open;
    }

    /// <summary>The first period of the accounting date's year.</summary>
    public static MPeriod? GetFirstInYear(IDictionary<string, object?> ctx, DateTime? dateAcct)
        => GetFirstInYear(ctx, dateAcct, 0);

    /// <summary>The first period of the accounting date's year for an organization.</summary>
    public static MPeriod? GetFirstInYear(IDictionary<string, object?> ctx, DateTime? dateAcct, int adOrgId)
    {
        var calendarId = GetC_Calendar_ID(ctx, adOrgId);

        const string Sql = "SELECT * "
                           + "FROM C_Period "
                           + "WHERE C_Year_ID IN "
                           + "(SELECT p.C_Year_ID "
                           + "FROM C_Year y"
                           + " INNER JOIN C_Period p ON (y.C_Year_ID=p.C_Year_ID) "
                           + "WHERE y.C_Calendar_ID=?"
                           + "     AND ? BETWEEN StartDate AND EndDate)"
                           + " AND IsActive=? AND PeriodType=? "
                           + "ORDER BY StartDate";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [calendarId, dateAcct, "Y", PERIODTYPE_StandardCalendarPeriod]);
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MPeriod(ctx, reader, null) : null;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
            return null;
        }
    }

    /// <summary>Loads a period by ID.</summary>
    public MPeriod(IDictionary<string, object?> ctx, int cPeriodId, string? trxName = null)
        : base(ctx, cPeriodId, trxName)
    {
        if (cPeriodId == 0)
        {
            Set_ValueNoCheck("PeriodType", PERIODTYPE_StandardCalendarPeriod);
        }
    }

    /// <summary>Creates a period from the current reader row.</summary>
    public MPeriod(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a period for a year.</summary>
    public MPeriod(MYear year, int periodNo, string? name, DateTime? startDate, DateTime? endDate)
        : this(year.GetCtx(), 0, year.Get_TrxName())
    {
        SetClientOrg(year);
        SetC_Year_ID(year.Get_ValueAsInt(year.GetColumnIndex("C_Year_ID")));
        PeriodNo = periodNo;
        Name = name;
        StartDate = startDate;
        EndDate = endDate;
    }

    /// <summary>The period controls, loaded on demand.</summary>
    public MPeriodControl[] GetPeriodControls(bool requery)
    {
        if (m_controls is not null && !requery)
        {
            return m_controls;
        }

        var list = new List<MPeriodControl>();
        const string Sql = "SELECT * FROM C_PeriodControl WHERE C_Period_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [Get_ValueAsInt(GetColumnIndex("C_Period_ID"))], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MPeriodControl(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        m_controls = [.. list];
        return m_controls;
    }

    /// <summary>The period control for a document base type, or <see langword="null"/>.</summary>
    public MPeriodControl? GetPeriodControl(string? docBaseType)
    {
        if (docBaseType is null)
        {
            return null;
        }

        GetPeriodControls(false);
        return m_controls!.FirstOrDefault(control => control.DocBaseType == docBaseType);
    }

    /// <summary>Whether a date falls inside the period.</summary>
    public bool IsInPeriod(DateTime? date)
    {
        if (date is null)
        {
            return false;
        }

        var dateOnly = TimeUtil.GetDay(date);
        var start = Get_ValueAsDateTime(GetColumnIndex("StartDate"));
        if (start is null)
        {
            return false;
        }

        var from = TimeUtil.GetDay(start);
        if (dateOnly < from)
        {
            return false;
        }

        var end = Get_ValueAsDateTime(GetColumnIndex("EndDate"));
        if (end is null)
        {
            return false;
        }

        var to = TimeUtil.GetDay(end);
        return dateOnly <= to;
    }

    /// <summary>Whether the period is open for a document base type.</summary>
    public bool IsOpen(string? docBaseType) => IsOpen(docBaseType, null);

    /// <summary>Whether the period is open for a document base type and date.</summary>
    public bool IsOpen(string? docBaseType, DateTime? dateAcct)
    {
        if (IsActive != "Y")
        {
            Log.Warning("Period not active: " + Name);
            return false;
        }

        // Automatic period control requires MAcctSchema (not ported); fall back to standard control.
        if (docBaseType is null)
        {
            Log.Warning(Name + " - No DocBaseType");
            return false;
        }

        var control = GetPeriodControl(docBaseType);
        if (control is null)
        {
            Log.Warning(Name + " - Period Control not found for " + docBaseType);
            return false;
        }

        Log.Fine(Name + ": " + docBaseType);
        return control.IsOpen();
    }

    /// <summary>Whether this is a standard calendar period.</summary>
    public bool IsStandardPeriod() => PeriodType == PERIODTYPE_StandardCalendarPeriod;

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Truncate dates.
        var date = Get_ValueAsDateTime(GetColumnIndex("StartDate"));
        if (date is null)
        {
            return false;
        }

        Set_ValueNoCheck("StartDate", TimeUtil.GetDay(date));

        date = Get_ValueAsDateTime(GetColumnIndex("EndDate"));
        if (date is not null)
        {
            Set_ValueNoCheck("EndDate", TimeUtil.GetDay(date));
        }
        else
        {
            Set_ValueNoCheck("EndDate",
                TimeUtil.GetMonthLastDay(Get_ValueAsDateTime(GetColumnIndex("StartDate"))));
        }

        var start = Get_ValueAsDateTime(GetColumnIndex("StartDate"))!.Value;
        var end = Get_ValueAsDateTime(GetColumnIndex("EndDate"))!.Value;
        if (end < start)
        {
            var df = DisplayType.GetDateFormat(DisplayType.Date);
            Log.SaveError("Error", df.Format(end) + " < " + df.Format(start));
            return false;
        }

        // Overlap check.
        var year = new MYear(GetCtx(), Get_ValueAsInt(GetColumnIndex("C_Year_ID")), Get_TrxName());
        var periods = new Query(GetCtx(), Table_Name,
                "C_Year_ID IN (SELECT y.C_Year_ID from C_Year y WHERE y.C_Calendar_ID =?)"
                + " AND (? BETWEEN StartDate AND EndDate OR ? BETWEEN StartDate AND EndDate)"
                + " AND PeriodType=?", Get_TrxName())
            .SetParameters(year.Get_ValueAsInt(year.GetColumnIndex("C_Calendar_ID")), start, end, PeriodType)
            .List<MPeriod>();

        foreach (var other in periods)
        {
            if (other.Get_ValueAsInt(other.GetColumnIndex("C_Period_ID"))
                != Get_ValueAsInt(GetColumnIndex("C_Period_ID")))
            {
                Log.SaveError("Error", "Period overlaps with: " + other.Name);
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord)
        {
            // One period control per document base type.
            var types = MDocType.GetOfClient(GetCtx());
            var count = 0;
            var baseTypes = new List<string?>();
            foreach (var type in types)
            {
                var docBaseType = type.DocBaseType;
                if (baseTypes.Contains(docBaseType))
                {
                    continue;
                }

                var control = new MPeriodControl(this, docBaseType!);
                if (control.Save())
                {
                    count++;
                }

                baseTypes.Add(docBaseType);
            }

            Log.Fine("PeriodControl #" + count);
        }

        return success;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MPeriod[" + GetID() + "-" + Name
           + ", " + Get_ValueAsDateTime(GetColumnIndex("StartDate"))
           + "-" + Get_ValueAsDateTime(GetColumnIndex("EndDate"))
           + "]";

    /// <summary>Throws when a period is not open for a base type.</summary>
    public static void TestPeriodOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, string? docBaseType)
    {
        if (!IsOpen(ctx, dateAcct, docBaseType))
        {
            throw new AdempiereException("@PeriodClosed@ " + dateAcct + " (" + docBaseType + ")");
        }
    }

    /// <summary>Throws when a period is not open for a base type and organization.</summary>
    public static void TestPeriodOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, string? docBaseType,
        int adOrgId)
        => TestPeriodOpen(ctx, dateAcct, docBaseType, adOrgId, null);

    /// <summary>Throws when a period is not open for a base type and organization.</summary>
    public static void TestPeriodOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, string? docBaseType,
        int adOrgId, string? trxName)
    {
        if (!IsOpen(ctx, dateAcct, docBaseType, adOrgId, trxName))
        {
            throw new AdempiereException("@PeriodClosed@ " + dateAcct + " (" + docBaseType + ")");
        }
    }

    /// <summary>Throws when the period of a document type is not open.</summary>
    public static void TestPeriodOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, int cDocTypeId)
    {
        var dt = MDocType.Get(ctx, cDocTypeId);
        TestPeriodOpen(ctx, dateAcct, dt.DocBaseType);
    }

    /// <summary>Throws when the period of a document type is not open for an organization.</summary>
    public static void TestPeriodOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, int cDocTypeId, int adOrgId)
        => TestPeriodOpen(ctx, dateAcct, cDocTypeId, adOrgId, null);

    /// <summary>Throws when the period of a document type is not open for an organization.</summary>
    public static void TestPeriodOpen(IDictionary<string, object?> ctx, DateTime? dateAcct, int cDocTypeId, int adOrgId,
        string? trxName)
    {
        var dt = MDocType.Get(ctx, cDocTypeId);
        TestPeriodOpen(ctx, dateAcct, dt.DocBaseType, adOrgId, trxName);
    }

    /// <summary>The calendar id of the period (from its year).</summary>
    public int GetC_Calendar_ID()
    {
        if (m_C_Calendar_ID == 0)
        {
            var yearId = Get_ValueAsInt(GetColumnIndex("C_Year_ID"));
            var year = new MYear(GetCtx(), yearId, Get_TrxName());
            m_C_Calendar_ID = year.Get_ValueAsInt(year.GetColumnIndex("C_Calendar_ID"));
        }

        return m_C_Calendar_ID;
    }

    /// <summary>The calendar id for an organization of the current client.</summary>
    public static int GetC_Calendar_ID(IDictionary<string, object?> ctx, int orgId)
        => GetC_Calendar_ID(ctx, Env.GetAD_Client_ID(ctx), orgId, null);

    /// <summary>The calendar id for a client/organization.</summary>
    public static int GetC_Calendar_ID(IDictionary<string, object?> ctx, int clientId, int orgId, string? trxName)
    {
        var calendarId = 0;
        if (orgId != 0)
        {
            var info = MOrgInfo.Get(ctx, orgId, trxName);
            calendarId = info is null ? 0 : info.Get_ValueAsInt(info.GetColumnIndex("C_Calendar_ID"));
        }

        if (calendarId == 0)
        {
            // MClientInfo is not ported; read the dictionary row directly.
            calendarId = DB.GetSQLValue(trxName,
                "SELECT C_Calendar_ID FROM AD_ClientInfo WHERE AD_Client_ID=?", clientId);
        }

        return calendarId;
    }

    /// <summary>The earliest period start date for a client/organization, or <see langword="null"/>.</summary>
    public static DateTime? GetMinPeriodStartDate(IDictionary<string, object?> ctx, int clientId, int orgId,
        string? trxName)
    {
        var calendarId = GetC_Calendar_ID(ctx, clientId, orgId, trxName);
        const string Where = "AD_Client_ID=? AND C_Year_ID IN "
                             + "(SELECT C_Year_ID FROM C_Year WHERE C_Calendar_ID= ?)";
        // Query.aggregate is not ported; run the MIN directly.
        return DB.GetSQLValueTS(trxName,
            "SELECT MIN(" + I_C_Period.COLUMNNAME_StartDate + ") FROM C_Period WHERE " + Where,
            new object?[] { clientId, calendarId });
    }

    /// <summary>The latest period end date for a client/organization, or <see langword="null"/>.</summary>
    public static DateTime? GetMaxPeriodEndDate(IDictionary<string, object?> ctx, int clientId, int orgId,
        string? trxName)
    {
        var calendarId = GetC_Calendar_ID(ctx, clientId, orgId, trxName);
        const string Where = "AD_Client_ID=? AND C_Year_ID IN "
                             + "(SELECT C_Year_ID FROM C_Year WHERE C_Calendar_ID= ?)";
        // Query.aggregate is not ported; run the MAX directly.
        return DB.GetSQLValueTS(trxName,
            "SELECT MAX(" + I_C_Period.COLUMNNAME_EndDate + ") FROM C_Period WHERE " + Where,
            new object?[] { clientId, calendarId });
    }


    /// <summary>Sets the year reference.</summary>
    public void SetC_Year_ID(int value) => Set_ValueNoCheck("C_Year_ID", value);
}
