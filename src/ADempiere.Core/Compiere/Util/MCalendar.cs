using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Fiscal calendar with its non-business days.
/// Port of <c>org.compiere.model.MCalendar</c>.
/// </summary>
public class MCalendar : X_C_Calendar
{
    private static readonly CCache<int, MCalendar> s_cache = new("C_Calendar", 20);

    private Dictionary<string, MNonBusinessDay>? nonBusinessDays;

    /// <summary>Returns the cached calendar, loading it when needed.</summary>
    public static MCalendar Get(IDictionary<string, object?> ctx, int cCalendarId)
    {
        var cached = s_cache.Get(cCalendarId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MCalendar(ctx, cCalendarId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(cCalendarId, retValue);
        }

        return retValue;
    }

    /// <summary>The client's default calendar.</summary>
    public static MCalendar GetDefault(IDictionary<string, object?> ctx, int adClientId)
    {
        var info = MClientInfo.Get(ctx, adClientId);
        return Get(ctx, info.C_Calendar_ID);
    }

    /// <summary>The default calendar of the current client.</summary>
    public static MCalendar GetDefault(IDictionary<string, object?> ctx)
        => GetDefault(ctx, Env.GetAD_Client_ID(ctx));

    /// <summary>Loads a calendar by ID.</summary>
    public MCalendar(IDictionary<string, object?> ctx, int cCalendarId, string? trxName = null)
        : base(ctx, cCalendarId, trxName)
    {
    }

    /// <summary>Creates a calendar from the current reader row.</summary>
    public MCalendar(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a calendar for a client.</summary>
    public MCalendar(MClient client)
        : base(client.GetCtx(), 0, client.Get_TrxName())
    {
        SetClientOrg(client);
        Name = client.Name + " " + Msg.Translate(client.GetCtx(), "C_Calendar_ID");
    }

    /// <summary>Creates a year (and its standard periods) for this calendar, or <see langword="null"/>.</summary>
    public MYear? CreateYear(System.Globalization.CultureInfo? locale)
    {
        if (GetID() == 0)
        {
            return null;
        }

        var year = new MYear(this);
        if (year.Save())
        {
            year.CreateStdPeriods(locale);
        }

        return year;
    }

    private void LoadNonBusinessDay()
    {
        if (nonBusinessDays is not null)
        {
            return;
        }

        var nonBusinessDaysList = new Query(GetCtx(), I_C_NonBusinessDay.Table_Name,
                I_C_NonBusinessDay.COLUMNNAME_C_Calendar_ID + " = ?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("C_Calendar_ID")))
            .SetOnlyActiveRecords(true)
            .SetOrderBy(I_C_NonBusinessDay.COLUMNNAME_Date1)
            .List<MNonBusinessDay>();

        // To map.
        nonBusinessDays = [];
        foreach (var nonBusinessDay in nonBusinessDaysList)
        {
            var date = nonBusinessDay.Get_ValueAsDateTime(nonBusinessDay.GetColumnIndex("Date1"));
            var key = KeyFor(date) + "|" + nonBusinessDay.Get_ValueAsInt(
                nonBusinessDay.GetColumnIndex("AD_Org_ID"));
            nonBusinessDays[key] = nonBusinessDay;
        }
    }

    private static string KeyFor(DateTime? date)
        => (date ?? DateTime.Today).ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Whether the day is a non-business day (for org 0).</summary>
    public bool IsNonBusinessDay(DateTime? day) => IsNonBusinessDay(day, 0);

    /// <summary>Whether the day is a non-business day for an organization (falling back to org 0).</summary>
    public bool IsNonBusinessDay(DateTime? day, int orgId)
    {
        // Validate null before.
        if (day is null)
        {
            return false;
        }

        LoadNonBusinessDay();

        var keyOrg = KeyFor(day) + "|" + orgId;
        var keyGlobal = KeyFor(day) + "|" + 0;

        nonBusinessDays!.TryGetValue(keyOrg, out var nonBusinessDay);

        // Validate.
        if (nonBusinessDay is null && orgId != 0)
        {
            nonBusinessDays.TryGetValue(keyGlobal, out nonBusinessDay);
        }

        return nonBusinessDay is not null;
    }
}
