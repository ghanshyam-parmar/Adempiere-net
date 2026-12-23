using System.Globalization;

namespace Compiere.Util.Cron;

/// <summary>
/// Cron scheduling pattern: parses a five-field cron expression and answers whether a moment matches and when the next match is due.
/// Port of <c>it.sauronsoftware.cron4j.SchedulingPattern</c> (the cron4j 2.2.1 library the Java server compiles against) - the matching
/// half that <c>MScheduler</c>'s validation-only port was missing.
/// </summary>
/// <remarks>
/// <para><b>Grammar</b> (the same one the previous <c>MScheduler.ValidateCronPattern</c> helper documents): five whitespace-separated fields
/// <c>minute hour day-of-month month day-of-week</c>, optionally several alternatives separated by <c>|</c>. Each field is
/// <c>*</c>, a comma list of values, ranges (<c>a-b</c>, <c>-b</c>, <c>a-</c>, where cron4j normalizes a reversed range) and a
/// <c>/divisor</c> suffix; month and day-of-week accept three-letter names; the day-of-month accepts <c>L</c> (last day of month).
/// Ranges are minute 0-59, hour 0-59 (the cron4j 2.2.1 quirk, not 0-23), day of month 1-31, month 1-12, day of week 0-7 (Sunday is 0 and 7).
/// </para>
/// <para><b>Port-only additions</b>: none to the grammar; <see cref="NextMatchingTime(DateTime)"/> and <see cref="Match(DateTime)"/> are the port
/// of cron4j's matching engine (<c>IntArrayValueMatcher</c>, <c>DayOfMonthValueMatcher</c>, <c>AlwaysTrueValueMatcher</c> plus the
/// <c>Predictor</c> search the cron4j <c>Scheduler</c> uses).</para>
/// </remarks>
public sealed class SchedulingPattern
{
    private static readonly string[] MonthNames = ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];

    private static readonly string[] DayNames = ["sun", "mon", "tue", "wed", "thu", "fri", "sat"];

    private readonly List<Alternative> m_alternatives;

    private SchedulingPattern(List<Alternative> alternatives)
    {
        m_alternatives = alternatives;
    }

    /// <summary>Whether the given local time matches the pattern.</summary>
    /// <param name="time">the local time.</param>
    /// <returns><see langword="true"/> when it matches.</returns>
    public bool Match(DateTime time)
    {
        foreach (var alternative in m_alternatives)
        {
            if (alternative.Matches(time))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The first local time strictly after <paramref name="from"/> that matches the pattern (cron4j's <c>Predictor.nextMatchingTime</c>).
    /// </summary>
    /// <param name="from">the start time.</param>
    /// <returns>the next matching time, or <see langword="null"/> when none is found within four years.</returns>
    public DateTime? NextMatchingTime(DateTime from)
    {
        var start = new DateTime(from.Year, from.Month, from.Day, from.Hour, from.Minute, 0, DateTimeKind.Unspecified)
            .AddMinutes(1);
        var limit = start.AddYears(4);
        for (var candidate = start; candidate < limit; candidate = candidate.AddMinutes(1))
        {
            if (Match(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Parses a pattern (cron4j <c>SchedulingPattern(String)</c>), throwing for an invalid expression.</summary>
    /// <param name="pattern">the cron expression.</param>
    /// <returns>the pattern.</returns>
    /// <exception cref="ArgumentException">the expression is not a valid cron pattern.</exception>
    public static SchedulingPattern Parse(string pattern)
        => TryParse(pattern, out var schedulingPattern)
            ? schedulingPattern!
            : throw new ArgumentException("Invalid cron pattern: " + pattern, nameof(pattern));

    /// <summary>Validates a pattern (cron4j <c>SchedulingPattern.validate(String)</c>).</summary>
    /// <param name="pattern">the cron expression.</param>
    /// <returns><see langword="true"/> when it is valid.</returns>
    public static bool Validate(string? pattern) => TryParse(pattern, out _);

    /// <summary>Tries to parse a pattern.</summary>
    /// <param name="pattern">the cron expression.</param>
    /// <param name="result">the parsed pattern.</param>
    /// <returns><see langword="true"/> when it is valid.</returns>
    public static bool TryParse(string? pattern, out SchedulingPattern? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return false;
        }

        var alternatives = new List<Alternative>();
        foreach (var alternativeText in SplitTokens(pattern, '|'))
        {
            var fields = SplitTokens(alternativeText, ' ', '\t');
            if (fields.Count != 5)
            {
                return false;
            }

            if (!TryParseField(fields[0], 0, 59, null, false, out var minutes)
                || !TryParseField(fields[1], 0, 59, null, false, out var hours)
                || !TryParseField(fields[2], 1, 31, null, true, out var daysOfMonth)
                || !TryParseField(fields[3], 1, 12, MonthNames, false, out var months)
                || !TryParseField(fields[4], 0, 7, DayNames, false, out var daysOfWeek))
            {
                return false;
            }

            alternatives.Add(new Alternative(minutes, hours, daysOfMonth, months, daysOfWeek));
        }

        if (alternatives.Count == 0)
        {
            return false;
        }

        result = new SchedulingPattern(alternatives);
        return true;
    }

    /// <summary>Parses one field into its value set (cron4j's value parsers).</summary>
    private static bool TryParseField(string field, int min, int max, string[]? names, bool allowLastDay,
        out HashSet<int> values)
    {
        values = [];
        if (field.Length == 1 && field[0] == '*')
        {
            for (var value = min; value <= max; value++)
            {
                _ = values.Add(value);
            }

            if (allowLastDay)
            {
                _ = values.Add(Alternative.LastDay);
            }

            return true;
        }

        var elements = SplitTokens(field, ',');
        if (elements.Count == 0)
        {
            return false;
        }

        foreach (var element in elements)
        {
            var parts = SplitTokens(element, '/');
            if (parts.Count is < 1 or > 2)
            {
                return false;
            }

            var step = 1;
            if (parts.Count == 2 && (!int.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out step) || step < 1))
            {
                return false;
            }

            var range = parts[0];
            int from;
            int to;
            if (range.Length == 1 && range[0] == '*')
            {
                from = min;
                to = max;
            }
            else
            {
                var bounds = SplitTokens(range, '-');
                if (bounds.Count is < 1 or > 2)
                {
                    return false;
                }

                if (!TryParseValue(bounds[0], min, max, names, allowLastDay, out from))
                {
                    return false;
                }

                if (bounds.Count == 1)
                {
                    to = from;
                }
                else if (!TryParseValue(bounds[1], min, max, names, allowLastDay, out to))
                {
                    return false;
                }
            }

            //	cron4j normalizes a reversed range (30-10 means 10..30).
            if (from > to)
            {
                (from, to) = (to, from);
            }

            for (var value = from; value <= to; value += step)
            {
                _ = values.Add(value);
            }
        }

        return true;
    }

    /// <summary>Parses one value: a number, a three-letter name or the day-of-month <c>L</c> marker.</summary>
    private static bool TryParseValue(string text, int min, int max, string[]? names, bool allowLastDay, out int value)
    {
        value = 0;
        if (allowLastDay && string.Equals(text, "L", StringComparison.OrdinalIgnoreCase))
        {
            value = Alternative.LastDay;
            return true;
        }

        if (int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number))
        {
            if (number < min || number > max)
            {
                return false;
            }

            value = number;
            return true;
        }

        if (names is null)
        {
            return false;
        }

        for (var i = 0; i < names.Length; i++)
        {
            if (string.Equals(names[i], text, StringComparison.OrdinalIgnoreCase))
            {
                //	Month names are 1-based, day names 0-based.
                value = names == MonthNames ? i + 1 : i;
                return true;
            }
        }

        return false;
    }

    /// <summary>Splits a token list like <c>java.util.StringTokenizer</c> (empty tokens dropped).</summary>
    private static List<string> SplitTokens(string value, params char[] delimiters)
        => new(value.Split(delimiters, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>One <c>|</c>-separated alternative of the pattern.</summary>
    private sealed record Alternative(HashSet<int> Minutes, HashSet<int> Hours, HashSet<int> DaysOfMonth,
        HashSet<int> Months, HashSet<int> DaysOfWeek)
    {
        /// <summary>The cron4j "last day of month" marker (32).</summary>
        public const int LastDay = 32;

        /// <summary>Whether the alternative matches a local time.</summary>
        /// <param name="time">the local time.</param>
        /// <returns><see langword="true"/> when it matches.</returns>
        public bool Matches(DateTime time)
        {
            if (!Minutes.Contains(time.Minute) || !Hours.Contains(time.Hour) || !Months.Contains(time.Month))
            {
                return false;
            }

            //	Day of week: cron4j treats 7 as Sunday.
            var dayOfWeek = (int)time.DayOfWeek;
            if (!DaysOfWeek.Contains(dayOfWeek) && !DaysOfWeek.Contains(7))
            {
                return false;
            }

            var lastDay = DateTime.DaysInMonth(time.Year, time.Month);
            return DaysOfMonth.Contains(time.Day) || (DaysOfMonth.Contains(LastDay) && time.Day == lastDay);
        }
    }
}
