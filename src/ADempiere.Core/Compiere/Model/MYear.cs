using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Fiscal year.
/// Port of <c>org.compiere.model.MYear</c>.
/// </summary>
/// <remarks>
/// Java takes <c>java.util.Locale</c> for period naming; the port uses <see cref="System.Globalization.CultureInfo"/>
/// (optional â€” invariant formatting is used when it is <see langword="null"/>).
/// </remarks>
public class MYear : X_C_Year
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MYear));

    /// <summary>The year of an accounting date, or <see langword="null"/>.</summary>
    public static MYear? GetByFiscalYear(IDictionary<string, object?> ctx, DateTime? dateAccount, string? trxName)
    {
        if (dateAccount is null)
        {
            return null;
        }

        var year = dateAccount.Value.Year;
        if (year <= 0)
        {
            return null;
        }

        return new Query(ctx, Table_Name, COLUMNNAME_FiscalYear + "=?", trxName)
            .SetClient_ID()
            .SetParameters(year.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .First<MYear>();
    }

    /// <summary>The year with the given fiscal-year code, or <see langword="null"/>.</summary>
    public static MYear? GetByFiscalYear(IDictionary<string, object?> ctx, string? fiscalYear, string? trxName)
        => new Query(ctx, Table_Name, COLUMNNAME_FiscalYear + "=?", trxName)
            .SetClient_ID()
            .SetParameters(fiscalYear)
            .First<MYear>();

    /// <summary>Loads a year by ID.</summary>
    public MYear(IDictionary<string, object?> ctx, int cYearId, string? trxName = null)
        : base(ctx, cYearId, trxName)
    {
        if (cYearId == 0)
        {
            Processing = "N";
        }
    }

    /// <summary>Creates a year from the current reader row.</summary>
    public MYear(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a year for a calendar (with the current fiscal year).</summary>
    public MYear(MCalendar calendar)
        : this(calendar.GetCtx(), 0, calendar.Get_TrxName())
    {
        SetClientOrg(calendar);
        Set_ValueNoCheck("C_Calendar_ID", calendar.Get_ValueAsInt(calendar.GetColumnIndex("C_Calendar_ID")));
        SetYear();
    }

    private void SetYear()
        => Set_ValueNoCheck("FiscalYear", DateTime.Now.Year.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>The fiscal year as an integer (0 when unparseable).</summary>
    public int GetYearAsInt()
    {
        var year = FiscalYear;
        if (year is null)
        {
            return 0;
        }

        if (int.TryParse(year, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        var tokens = year.Split(['/', '-', ',', ' ', '\t', '\n', '\r', '\f'],
            StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length > 0)
        {
            var year2 = tokens[0];
            if (int.TryParse(year2, System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsed2))
            {
                return parsed2;
            }

            Log.Log(LogLevel.Warning, year + "->" + year2 + " - not a number");
        }
        else
        {
            Log.Log(LogLevel.Warning, year + " - not a number");
        }

        return 0;
    }

    /// <summary>The two-digit year, or the fiscal-year code when not four digits.</summary>
    public string? GetYY()
    {
        var yy = GetYearAsInt();
        var year = yy.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return year.Length == 4 ? year.Substring(2, 2) : FiscalYear;
    }

    /// <inheritdoc />
    public override string ToString() => "MYear[" + GetID() + "-" + FiscalYear + "]";

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (GetYearAsInt() == 0)
        {
            throw new FillMandatoryException(COLUMNNAME_FiscalYear);
        }

        return true;
    }

    /// <summary>Creates the twelve standard periods of the year.</summary>
    public void CreateStdPeriods(System.Globalization.CultureInfo? locale)
        => CreateStdPeriods(locale, null, null);

    /// <summary>Creates the twelve standard periods of the year.</summary>
    public bool CreateStdPeriods(System.Globalization.CultureInfo? locale, DateTime? startDate, string? dateFormat)
    {
        if (string.IsNullOrEmpty(dateFormat))
        {
            dateFormat = "MMM-yy";
        }

        var formatter = new SimpleDateFormat(dateFormat);

        var year = GetYearAsInt();
        var calendarId = Get_ValueAsInt(GetColumnIndex("C_Calendar_ID"));
        DateTime cal;
        if (startDate is not null)
        {
            cal = startDate.Value;
            if (cal.Year != year) // Specified start date takes precedence
            {
                year = cal.Year;
            }
        }
        else
        {
            cal = new DateTime(year, 1, 1);
        }

        cal = cal.Date;

        for (var month = 0; month < 12; month++)
        {
            var start = cal.Date;
            var name = formatter.Format(start);

            // Get the last day of the same month.
            var end = new DateTime(start.Year, start.Month, 1).AddMonths(1).AddDays(-1);

            var period = MPeriod.FindByCalendar(GetCtx(), start, calendarId, Get_TrxName());
            if (period is null)
            {
                period = new MPeriod(this, month + 1, name, start, end);
            }
            else
            {
                period.SetC_Year_ID(Get_ValueAsInt(GetColumnIndex("C_Year_ID")));
                period.PeriodNo = month + 1;
                period.Name = name;
                period.StartDate = start;
                period.EndDate = end;
            }

            period.SaveEx(Get_TrxName()); // Creates period control

            // Get the first day of the next month.
            cal = new DateTime(start.Year, start.Month, 1).AddMonths(1);
        }

        return true;
    }

    /// <summary>The period with the given number, or <see langword="null"/>.</summary>
    public MPeriod? GetPeriod(int periodNo)
    {
        var whereClause = MPeriod.COLUMNNAME_C_Year_ID + "=? AND " + MPeriod.COLUMNNAME_PeriodNo + "=?";
        return new Query(GetCtx(), MPeriod.Table_Name, whereClause, Get_TrxName())
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("C_Year_ID")), periodNo)
            .First<MPeriod>();
    }
}
