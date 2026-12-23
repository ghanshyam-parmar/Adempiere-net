namespace Compiere.Util;

/// <summary>
/// Date/time arithmetic used throughout the port (day truncation, ranges, bucket arithmetic, durations).
/// Port of <c>org.compiere.util.TimeUtil</c>.
/// </summary>
/// <remarks>
/// Java's <c>GregorianCalendar</c>/<c>Timestamp</c> map to <see cref="DateTime"/> (local kind) and <c>Calendar</c>
/// constants to the matching <see cref="DateTime"/> operations. Two business-day helpers
/// (<c>getDaysBetweenWithCalendar</c>, <c>addDays(day, offset, onlyMatchWithCalendar, days)</c>) are documented gaps
/// until <c>MCalendar</c> is ported; everything else is complete.
/// </remarks>
public static class TimeUtil
{
    /// <summary>Truncate to day.</summary>
    public const string TRUNC_DAY = "D";

    /// <summary>Truncate to week.</summary>
    public const string TRUNC_WEEK = "W";

    /// <summary>Truncate to month.</summary>
    public const string TRUNC_MONTH = "MM";

    /// <summary>Truncate to quarter.</summary>
    public const string TRUNC_QUARTER = "Q";

    /// <summary>Truncate to year.</summary>
    public const string TRUNC_YEAR = "Y";

    /// <summary>Duration unit: year.</summary>
    public const string DURATIONUNIT_Year = "Y";

    /// <summary>Duration unit: month.</summary>
    public const string DURATIONUNIT_Month = "M";

    /// <summary>Duration unit: week.</summary>
    public const string DURATIONUNIT_Week = "W";

    /// <summary>Duration unit: day.</summary>
    public const string DURATIONUNIT_Day = "D";

    /// <summary>Duration unit: hour.</summary>
    public const string DURATIONUNIT_Hour = "h";

    /// <summary>Duration unit: minute.</summary>
    public const string DURATIONUNIT_Minute = "m";

    /// <summary>Duration unit: second.</summary>
    public const string DURATIONUNIT_Second = "s";

    /// <summary>The day (00:00) of a timestamp.</summary>
    public static DateTime GetDay(long time)
    {
        if (time == 0)
        {
            time = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        }

        return DateTimeOffset.FromUnixTimeMilliseconds(time).LocalDateTime.Date;
    }

    /// <summary>The day (00:00) of a timestamp.</summary>
    /// <remarks>
    /// Java: <c>getDay(Timestamp)</c> delegates to <c>getDay(long)</c> with <c>timestamp.getTime()</c>. In C# a
    /// <see cref="DateTime"/> argument would implicitly convert back to <see cref="Nullable{T}"/> and resolve to this very
    /// overload, so the epoch milliseconds are computed explicitly to reach the <see cref="GetDay(long)"/> overload.
    /// </remarks>
    public static DateTime GetDay(DateTime? dayTime)
        => dayTime is null
            ? GetDay(DateTimeOffset.Now.ToUnixTimeMilliseconds())
            : GetDay((long)(dayTime.Value.ToUniversalTime() - DateTime.UnixEpoch).TotalMilliseconds);

    /// <summary>The day for year/month/day (two-digit years are windowed as Java does).</summary>
    public static DateTime GetDay(int year, int month, int day)
    {
        if (year < 50)
        {
            year += 2000;
        }
        else if (year < 100)
        {
            year += 1900;
        }

        if (month < 1 || month > 12)
        {
            throw new ArgumentException("Invalid Month: " + month);
        }

        if (day < 1 || day > 31)
        {
            throw new ArgumentException("Invalid Day: " + month);
        }

        return new DateTime(year, month, day);
    }

    /// <summary>Today at 00:00.</summary>
    public static DateTime GetToday() => DateTime.Today;

    /// <summary>The next day at 00:00.</summary>
    public static DateTime GetNextDay(DateTime? day) => (day ?? DateTime.Now).Date.AddDays(1);

    /// <summary>The last day of the month at 00:00.</summary>
    public static DateTime GetMonthLastDay(DateTime? day)
    {
        var d = (day ?? DateTime.Now).Date;
        return d.AddMonths(1).AddDays(-1).Date;
    }

    /// <summary>Combines the date of one value with the time of another.</summary>
    public static DateTime GetDayTime(DateTime day, DateTime time)
        => day.Date + time.TimeOfDay;

    /// <summary>Whether two ranges overlap (end points exclusive).</summary>
    public static bool InRange(DateTime start1, DateTime end1, DateTime start2, DateTime end2)
    {
        // Validity check.
        if (end1 < start1)
        {
            throw new NotSupportedException("TimeUtil.inRange End_1=" + end1 + " before Start_1=" + start1);
        }

        if (end2 < start2)
        {
            throw new NotSupportedException("TimeUtil.inRange End_2=" + end2 + " before Start_2=" + start2);
        }

        // Case a.
        if (end2 <= start1)
        {
            return false;
        }

        // Case c.
        if (start2 >= end1)
        {
            return false;
        }

        return true;
    }

    /// <summary>Whether a range covers a restricted weekday set.</summary>
    public static bool InRange(DateTime start, DateTime end,
        bool onMonday, bool onTuesday, bool onWednesday,
        bool onThursday, bool onFriday, bool onSaturday, bool onSunday)
    {
        // Are there restrictions?
        if (onSaturday && onSunday && onMonday && onTuesday && onWednesday && onThursday && onFriday)
        {
            return false;
        }

        var dayStart = (int)start.DayOfWeek + 1; // Calendar.SUNDAY = 1
        var calEnd = end.AddDays(-1);
        var dayEnd = (int)calEnd.DayOfWeek + 1;

        // On same day.
        if (start.Date == calEnd.Date)
        {
            if ((!onSaturday && dayStart == 7)
                || (!onSunday && dayStart == 1)
                || (!onMonday && dayStart == 2)
                || (!onTuesday && dayStart == 3)
                || (!onWednesday && dayStart == 4)
                || (!onThursday && dayStart == 5)
                || (!onFriday && dayStart == 6))
            {
                return true;
            }

            return false;
        }

        // Set covered days.
        var days = new bool[8];
        if (dayEnd <= dayStart)
        {
            dayEnd += 7;
        }

        for (var i = dayStart; i < dayEnd; i++)
        {
            var index = i;
            if (index > 7)
            {
                index -= 7;
            }

            days[index] = true;
        }

        // Compare days to availability.
        if ((!onSaturday && days[7])
            || (!onSunday && days[1])
            || (!onMonday && days[2])
            || (!onTuesday && days[3])
            || (!onWednesday && days[4])
            || (!onThursday && days[5])
            || (!onFriday && days[6]))
        {
            return true;
        }

        return false;
    }

    private static bool IsMatchingDay(int day, int[]? matchingDays)
    {
        if (matchingDays is null || matchingDays.Length == 0)
        {
            return true;
        }

        return matchingDays.Contains(day);
    }

    /// <summary>Whether two values fall on the same day.</summary>
    public static bool IsSameDay(DateTime? one, DateTime? two)
        => (one?.Date ?? DateTime.Today) == (two?.Date ?? DateTime.Today);

    /// <summary>Whether two values fall in the same hour.</summary>
    public static bool IsSameHour(DateTime? one, DateTime? two)
    {
        var a = one ?? DateTime.Now;
        var b = two ?? DateTime.Now;
        return a.Date == b.Date && a.Hour == b.Hour;
    }

    /// <summary>Whether a range spans whole days at midnight and start precedes end.</summary>
    public static bool IsAllDay(DateTime start, DateTime end)
        => start.TimeOfDay == end.TimeOfDay
           && start.TimeOfDay == TimeSpan.Zero
           && start < end;

    /// <summary>The number of days between two dates (optionally restricted to weekdays).</summary>
    public static int GetDaysBetween(DateTime? startingDate, DateTime? endingDate, params int[] matchingDay)
        => GetDaysBetween(startingDate, endingDate, false, matchingDay);

    /// <summary>The number of days between two dates (optionally restricted to weekdays).</summary>
    public static int GetDaysBetween(DateTime? startingDate, DateTime? endingDate, bool includeCurrentDay,
        params int[] matchingDay)
    {
        if (startingDate is null || endingDate is null)
        {
            return 0;
        }

        var start = startingDate.Value;
        var end = endingDate.Value;
        var negative = false;
        if (end < start)
        {
            negative = true;
            (start, end) = (end, start);
        }

        var testingDate = start.Date;
        var endCalendarDate = end.Date;

        // In same year.
        if (testingDate.Year == endCalendarDate.Year && (matchingDay is null || matchingDay.Length == 0))
        {
            var diff = endCalendarDate.DayOfYear - testingDate.DayOfYear;
            return negative ? -diff : diff;
        }

        // Not very efficient, but correct.
        var counter = 0;
        if (includeCurrentDay && IsMatchingDay((int)testingDate.DayOfWeek + 1, matchingDay))
        {
            counter++;
        }

        while (endCalendarDate > testingDate)
        {
            testingDate = testingDate.AddDays(1);
            if (IsMatchingDay((int)testingDate.DayOfWeek + 1, matchingDay))
            {
                counter++;
            }
        }

        return negative ? -counter : counter;
    }

    /// <summary>Days between two dates counting only the client calendar's non-business days.</summary>
    public static int GetNonBusinessDaysBetween(DateTime? start, DateTime? end, params int[] includeDay)
        => GetDaysBetweenWithCalendar(start, end, true, includeDay);

    /// <summary>Days between two dates counting only business days.</summary>
    public static int GetBusinessDaysBetween(DateTime? start, DateTime? end, params int[] includeDay)
        => GetDaysBetweenWithCalendar(start, end, false, includeDay);

    /// <summary>Days between two dates, honouring the calendar's non-business days.</summary>
    public static int GetDaysBetweenWithCalendar(DateTime? start, DateTime? end, bool onlyMatchWithCalendar,
        params int[] includeDay)
    {
        if (start is null || end is null)
        {
            return 0;
        }

        var s = start.Value;
        var e = end.Value;
        var negative = false;
        if (e < s)
        {
            negative = true;
            (s, e) = (e, s);
        }

        var clientCalendar = MCalendar.GetDefault(Env.GetCtx());

        var cal = s.Date;
        var calEnd = e.Date;

        // Not very efficient, but correct.
        var counter = 0;
        while (calEnd > cal)
        {
            cal = cal.AddDays(1);
            var match = IsMatchingDay((int)cal.DayOfWeek + 1, includeDay);
            var isNonBusinessDay = clientCalendar.IsNonBusinessDay(cal);
            if (onlyMatchWithCalendar)
            {
                // Include days if it is for non-business days.
                if (includeDay is null || includeDay.Length == 0)
                {
                    match = false;
                }

                if (match || isNonBusinessDay)
                {
                    counter++;
                }
            }
            else if (match && !isNonBusinessDay)
            {
                counter++;
            }
        }

        return negative ? -counter : counter;
    }

    /// <summary>Adds business days to a date.</summary>
    public static DateTime? AddBusinessDays(DateTime? day, int offset, params int[] includeDay)
        => AddDays(day, offset, false, includeDay);

    /// <summary>Adds days to a date, honouring the calendar's non-business days.</summary>
    public static DateTime? AddDays(DateTime? day, int offset, bool onlyMatchWithCalendar, params int[] includeDay)
    {
        // Valid from .. to.
        if (day is null || offset == 0)
        {
            return day;
        }

        var cal = day.Value;
        var clientCalendar = MCalendar.GetDefault(Env.GetCtx());

        var days = 0;
        while (days < offset
               || (days == offset
                   && (!IsMatchingDay((int)cal.DayOfWeek + 1, includeDay)
                       || (clientCalendar.IsNonBusinessDay(cal) && onlyMatchWithCalendar))))
        {
            var match = IsMatchingDay((int)cal.DayOfWeek + 1, includeDay);
            var isNonBusinessDay = clientCalendar.IsNonBusinessDay(cal);
            if (match)
            {
                days++;
            }
            else
            {
                cal = cal.AddDays(1);
                continue;
            }

            if (isNonBusinessDay && !onlyMatchWithCalendar)
            {
                days--;
            }

            cal = cal.AddDays(1);
        }

        return cal;
    }
    /// <summary>Adds whole days to a date (day precision).</summary>
    public static DateTime? AddDays(DateTime? day, int offset)
    {
        if (offset == 0)
        {
            return day;
        }

        var d = (day ?? DateTime.Now).Date;
        return d.AddDays(offset);
    }

    /// <summary>Adds minutes to a timestamp.</summary>
    public static DateTime AddMinutess(DateTime? dateTime, int offset)
    {
        var value = dateTime ?? DateTime.Now;
        return value.AddMinutes(offset);
    }

    /// <summary>Formats the elapsed time between two timestamps.</summary>
    public static string FormatElapsed(DateTime? start, DateTime? end)
    {
        var startTime = start.HasValue
            ? new DateTimeOffset(start.Value).ToUnixTimeMilliseconds()
            : DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var endTime = end.HasValue
            ? new DateTimeOffset(end.Value).ToUnixTimeMilliseconds()
            : DateTimeOffset.Now.ToUnixTimeMilliseconds();
        return FormatElapsed(endTime - startTime);
    }

    /// <summary>Formats the elapsed time since a timestamp.</summary>
    public static string FormatElapsed(DateTime? start)
    {
        if (start is null)
        {
            return "NoStartTime";
        }

        var startTime = new DateTimeOffset(start.Value).ToUnixTimeMilliseconds();
        var endTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        return FormatElapsed(endTime - startTime);
    }

    /// <summary>Formats a duration as <c>d'hh:mm:ss.ms</c>.</summary>
    public static string FormatElapsed(long elapsedMs)
    {
        if (elapsedMs == 0)
        {
            return "0";
        }

        var sb = new System.Text.StringBuilder();
        if (elapsedMs < 0)
        {
            elapsedMs = -elapsedMs;
            sb.Append('-');
        }

        var milliSeconds = elapsedMs % 1000;
        elapsedMs /= 1000;
        var seconds = elapsedMs % 60;
        elapsedMs /= 60;
        var minutes = elapsedMs % 60;
        elapsedMs /= 60;
        var hours = elapsedMs % 24;
        var days = elapsedMs / 24;

        if (days != 0)
        {
            sb.Append(days).Append('\'');
        }

        // hh
        if (hours != 0)
        {
            sb.Append(Get2Digits(hours)).Append(':');
        }
        else if (days != 0)
        {
            sb.Append("00:");
        }

        // mm
        if (minutes != 0)
        {
            sb.Append(Get2Digits(minutes)).Append(':');
        }
        else if (hours != 0 || days != 0)
        {
            sb.Append("00:");
        }

        // ss
        sb.Append(Get2Digits(seconds)).Append('.').Append(milliSeconds);
        return sb.ToString();
    }

    private static string Get2Digits(long no)
    {
        var s = no.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return s.Length > 1 ? s : "0" + s;
    }

    /// <summary>Whether the current time falls inside a validity range.</summary>
    public static bool IsValid(DateTime? validFrom, DateTime? validTo) => IsValid(validFrom, validTo, DateTime.Now);

    /// <summary>Whether a test date falls inside a validity range.</summary>
    public static bool IsValid(DateTime? validFrom, DateTime? validTo, DateTime? testDate)
    {
        if (testDate is null)
        {
            return true;
        }

        if (validFrom is null && validTo is null)
        {
            return true;
        }

        if (validFrom is not null && validFrom > testDate)
        {
            return false;
        }

        if (validTo is not null && validTo < testDate)
        {
            return false;
        }

        return true;
    }

    /// <summary>The later of two timestamps (null-safe).</summary>
    public static DateTime? Max(DateTime? ts1, DateTime? ts2)
    {
        if (ts1 is null)
        {
            return ts2;
        }

        if (ts2 is null)
        {
            return ts1;
        }

        return ts2 > ts1 ? ts2 : ts1;
    }

    /// <summary>Truncates a timestamp to day/week/month/quarter/year.</summary>
    public static DateTime Trunc(DateTime? dayTime, string? trunc)
    {
        var cal = (dayTime ?? DateTime.Now).Date;

        // D
        if (trunc is null || trunc == TRUNC_DAY)
        {
            return cal;
        }

        // W
        if (trunc == TRUNC_WEEK)
        {
            var offset = ((int)cal.DayOfWeek + 6) % 7; // Monday-based first day of week
            return cal.AddDays(-offset);
        }

        // MM
        var firstOfMonth = new DateTime(cal.Year, cal.Month, 1);
        if (trunc == TRUNC_MONTH)
        {
            return firstOfMonth;
        }

        // Q
        if (trunc == TRUNC_QUARTER)
        {
            var mm = ((cal.Month - 1) / 3) * 3 + 1;
            return new DateTime(cal.Year, mm, 1);
        }

        return new DateTime(cal.Year, 1, 1);
    }

    /// <summary>The start or end border of a day, optionally using a time slot.</summary>
    public static DateTime GetDayBorder(DateTime dateTime, DateTime? timeSlot, bool end)
    {
        var day = dateTime.Date;
        if (timeSlot is not null)
        {
            return day + timeSlot.Value.TimeOfDay;
        }

        return end ? day.AddDays(1).AddMilliseconds(-1) : day;
    }

    /// <summary>The month's first day at 00:00.</summary>
    public static DateTime GetMonthFirstDay(DateTime? day)
    {
        var d = (day ?? DateTime.Now).Date;
        return new DateTime(d.Year, d.Month, 1);
    }

    /// <summary>Adds whole months (day precision).</summary>
    public static DateTime AddMonths(DateTime? day, int offset)
    {
        var d = (day ?? DateTime.Now).Date;
        return d.AddMonths(offset);
    }

    /// <summary>Adds whole years (day precision).</summary>
    public static DateTime? AddYears(DateTime? from, int offset)
    {
        if (from is null)
        {
            return null;
        }

        return from.Value.Date.AddYears(offset);
    }

    /// <summary>Adds a duration expressed in the given unit.</summary>
    public static DateTime AddDuration(DateTime date, string? durationUnit, decimal duration)
        => AddDuration(date, durationUnit, (int)duration);

    /// <summary>Adds a duration expressed in the given unit.</summary>
    public static DateTime AddDuration(DateTime date, string? durationUnit, int duration)
    {
        var cal = date.Date;
        if (durationUnit == DURATIONUNIT_Day)
        {
            return cal.AddDays(duration);
        }

        if (durationUnit == DURATIONUNIT_Second)
        {
            return cal.AddSeconds(duration);
        }

        if (durationUnit == DURATIONUNIT_Minute)
        {
            return cal.AddMinutes(duration);
        }

        if (durationUnit == DURATIONUNIT_Hour)
        {
            return cal.AddHours(duration);
        }

        if (durationUnit == DURATIONUNIT_Month)
        {
            return cal.AddMonths(duration);
        }

        if (durationUnit == DURATIONUNIT_Week)
        {
            return cal.AddDays(duration * 7);
        }

        if (durationUnit == DURATIONUNIT_Year)
        {
            return cal.AddYears(duration);
        }

        return cal;
    }

    /// <summary>The time between two timestamps expressed in a duration unit.</summary>
    public static double GetTimeBetween(DateTime? dateFrom, DateTime? dateTo, string? durationUnit)
    {
        if (Compiere.Util.Util.IsEmpty(durationUnit) || dateFrom is null || dateTo is null)
        {
            return 0;
        }

        return GetTimeFromDuration(GetMillisecondsBetween(dateFrom, dateTo), durationUnit);
    }

    /// <summary>Whole days in a duration.</summary>
    public static int GetDaysFromDuration(long durationInMillis)
        => (int)GetTimeFromDuration(durationInMillis, DURATIONUNIT_Day);

    /// <summary>Hours in a duration.</summary>
    public static double GetHoursFromDuration(long durationInMillis)
        => GetTimeFromDuration(durationInMillis, DURATIONUNIT_Hour);

    /// <summary>Whole minutes in a duration.</summary>
    public static int GetMinutesFromDuration(long durationInMillis)
        => (int)GetTimeFromDuration(durationInMillis, DURATIONUNIT_Minute);

    /// <summary>Whole seconds in a duration.</summary>
    public static int GetSecondsFromDuration(long durationInMillis)
        => (int)GetTimeFromDuration(durationInMillis, DURATIONUNIT_Second);

    /// <summary>A duration converted to the given unit.</summary>
    public static double GetTimeFromDuration(long durationInMillis, string? durationUnit)
    {
        if (Compiere.Util.Util.IsEmpty(durationUnit) || durationInMillis == 0)
        {
            return 0;
        }

        if (durationUnit == DURATIONUNIT_Day)
        {
            return durationInMillis / (double)(1000 * 60 * 60 * 24);
        }

        if (durationUnit == DURATIONUNIT_Hour)
        {
            return durationInMillis / (double)(1000 * 60 * 60);
        }

        if (durationUnit == DURATIONUNIT_Minute)
        {
            return durationInMillis / (double)(1000 * 60);
        }

        if (durationUnit == DURATIONUNIT_Second)
        {
            return durationInMillis / (double)1000;
        }

        return 0;
    }

    /// <summary>The hours between two timestamps.</summary>
    public static double GetHoursBetween(DateTime? dateFrom, DateTime? dateTo)
        => GetTimeBetween(dateFrom, dateTo, DURATIONUNIT_Hour);

    /// <summary>The whole minutes between two timestamps.</summary>
    public static int GetMinutesBetween(DateTime? dateFrom, DateTime? dateTo)
        => (int)GetTimeBetween(dateFrom, dateTo, DURATIONUNIT_Minute);

    /// <summary>The whole seconds between two timestamps.</summary>
    public static int GetSecondsBetween(DateTime? dateFrom, DateTime? dateTo)
        => (int)GetTimeBetween(dateFrom, dateTo, DURATIONUNIT_Second);

    /// <summary>The milliseconds between two timestamps.</summary>
    public static long GetMillisecondsBetween(DateTime? dateFrom, DateTime? dateTo)
    {
        if (dateFrom is null || dateTo is null)
        {
            return 0;
        }

        return (long)(dateTo.Value - dateFrom.Value).TotalMilliseconds;
    }

    /// <summary>The day of week (1 = Sunday Ã¢â‚¬Â¦ 7 = Saturday, as Java's Calendar).</summary>
    public static int GetDayOfWeek(DateTime? attendanceTime)
        => (int)GetDay(attendanceTime).DayOfWeek + 1;

    /// <summary>The whole months between two timestamps.</summary>
    public static int GetMonthsBetween(DateTime? start, DateTime? end)
    {
        if (start is null || end is null)
        {
            return 0;
        }

        var s = start.Value.Date;
        var e = end.Value.Date;
        var negative = false;
        if (e < s)
        {
            negative = true;
            (s, e) = (e, s);
        }

        if (s.Year == e.Year)
        {
            var months = e.Month - s.Month;
            if (e.Day - s.Day < 0)
            {
                months--;
            }

            return negative ? -months : months;
        }

        // Not very efficient, but correct.
        var counter = 0;
        while (e > s)
        {
            s = s.AddMonths(1);
            counter++;
            if (e.Month == s.Month && s.Year == e.Year)
            {
                break;
            }
        }

        if (negative)
        {
            counter = -counter;
            if ((e.Day - s.Day) * -1 < 0)
            {
                counter--;
            }
        }
        else if (e.Day - s.Day < 0)
        {
            counter--;
        }

        return counter;
    }

    /// <summary>The whole years between two timestamps.</summary>
    public static int GetYearsBetween(DateTime? from, DateTime? to)
    {
        if (from is null || to is null)
        {
            return 0;
        }

        var dateFrom = from.Value;
        var dateTo = to.Value;
        var yearDiff = dateTo.Year - dateFrom.Year;
        var monthDiff = dateTo.Month - dateFrom.Month;
        var dayDiff = dateTo.Day - dateFrom.Day;
        if (monthDiff < 0 || (monthDiff == 0 && dayDiff < 0))
        {
            yearDiff -= 1;
        }

        return yearDiff;
    }

    /// <summary>The weeks between two timestamps (rounded up).</summary>
    public static int GetWeeksBetween(DateTime? from, DateTime? to)
    {
        if (from is null || to is null)
        {
            return 0;
        }

        var diff = (long)(to.Value.Date - from.Value.Date).TotalMilliseconds;
        var longWeeks = diff / (double)(7 * 24 * 60 * 60 * 1000);
        var weeks = (int)longWeeks;
        if (longWeeks > weeks)
        {
            weeks += 1;
        }

        return weeks;
    }

    /// <summary>The year of a timestamp in GMT.</summary>
    public static int GetYearFromTimestamp(DateTime? date)
        => (date ?? throw new ArgumentNullException(nameof(date))).ToUniversalTime().Year;

    /// <summary>The current time minus two seconds, as a millisecond value.</summary>
    public static decimal GetTwoSecondsPriorToCurrentTimeInMillis()
    {
        var ts = DB.GetCurrentTimeFromDatabase() ?? DateTime.Now;
        var ms = new DateTimeOffset(ts).ToUnixTimeMilliseconds() - 2000;
        return ms;
    }
}
