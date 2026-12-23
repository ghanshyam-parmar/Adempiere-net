using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Assignment slot: display information about an assignment slot.
/// Port of <c>org.compiere.model.MAssignmentSlot</c>.
/// </summary>
/// <remarks>
/// <para>
/// This class is the prerequisite of <see cref="ScheduleUtil"/>: the Java <c>ScheduleUtil</c> public API is expressed
/// entirely in <c>MAssignmentSlot[]</c>, and the Java <c>MSchedule</c> window uses the same slots. It did not exist in
/// the C# port, so it is ported here verbatim so that <see cref="ScheduleUtil"/> can compile and be consumed later.
/// </para>
/// <para><b>Public surface preserved from Java</b>:</para>
/// <list type="bullet">
/// <item>constructors: <c>()</c>, <c>(Timestamp,Timestamp)</c>, <c>(long,long)</c>,
/// <c>(Timestamp,Timestamp,String,String,int)</c> and <c>(MResourceAssignment)</c>;</item>
/// <item>status constants <c>STATUS_NotAvailable</c> (0), <c>STATUS_UnAvailable</c> (11),
/// <c>STATUS_NonBusinessDay</c> (12), <c>STATUS_NotInSlotDay</c> (21), <c>STATUS_NotInSlotTime</c> (22),
/// <c>STATUS_NotConfirmed</c> (101), <c>STATUS_Confirmed</c> (102) and <c>STATUS_TimeSlot</c> (100000);</item>
/// <item>display-mode constants <c>DISPLAY_*</c> (kept at their Java values — Java assigns 1 to all of them except
/// <c>DISPLAY_ALL</c>, so the <c>toString</c> mode dispatch below reproduces the Java result exactly);</item>
/// <item>status, start/end time, name, description, assignment, X/Y layout, language and display accessors;</item>
/// <item><c>toString</c> plus the <c>getInfo*</c> formatters, <c>inSlot</c>, the Java <c>Comparator.compare</c> contract
/// (exposed as <see cref="IComparer{T}"/> so <c>Array.Sort</c> accepts an instance exactly like Java's
/// <c>Arrays.sort(array, new MAssignmentSlot())</c>) and the Java <c>equals</c>/<c>hashCode</c> value semantics.</item>
/// </list>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>. Java's <c>Time</c> (a millisecond value on 1970-01-01) is
/// represented by the <see cref="DateTimeKind.Unspecified"/> value <c>1970-01-01 hh:mm:ss.fff</c>; ordering is
/// identical because both sides normalize the date part before comparing.</item>
/// <item><c>java.awt.Color</c> in <c>getColor(boolean)</c> is <b>omitted</b> (rule: no <c>java.awt</c>); the UI layer
/// maps <c>STATUS_*</c> to its own brushes.</item>
/// <item><c>GregorianCalendar</c> normalization is written with <see cref="DateTime"/> construction; the resulting
/// 1970-01-01 time-of-day values are identical.</item>
/// </list>
/// </remarks>
public class MAssignmentSlot : IComparer<MAssignmentSlot>
{
    // ---------------------------------------------------------------- status codes

    /// <summary>Not available code.</summary>
    public const int STATUS_NotAvailable = 0;

    /// <summary>Not available code.</summary>
    public const int STATUS_UnAvailable = 11;

    /// <summary>Not available code.</summary>
    public const int STATUS_NonBusinessDay = 12;

    /// <summary>Not available code.</summary>
    public const int STATUS_NotInSlotDay = 21;

    /// <summary>Not available code.</summary>
    public const int STATUS_NotInSlotTime = 22;

    /// <summary>Assignment code.</summary>
    public const int STATUS_NotConfirmed = 101;

    /// <summary>Assignment code.</summary>
    public const int STATUS_Confirmed = 102;

    /// <summary>Assignment code (time slot).</summary>
    public const int STATUS_TimeSlot = 100000;

    // ---------------------------------------------------------------- display modes

    /// <summary><c>toString</c> displays everything.</summary>
    public const int DISPLAY_ALL = 0;

    /// <summary><c>toString</c> displays formatted time from.</summary>
    public const int DISPLAY_TIME_FROM = 1;

    /// <summary><c>toString</c> displays formatted time from-to.</summary>
    /// <remarks>Java assigns the value 1 as well — kept verbatim, see the type remarks.</remarks>
    public const int DISPLAY_TIME_FROM_TO = 1;

    /// <summary><c>toString</c> displays formatted day time from-to.</summary>
    public const int DISPLAY_DATETIME_FROM_TO = 1;

    /// <summary><c>toString</c> displays name.</summary>
    public const int DISPLAY_NAME = 1;

    /// <summary><c>toString</c> displays name and optional description.</summary>
    public const int DISPLAY_NAME_DESCRIPTION = 1;

    /// <summary><c>toString</c> displays formatted all info.</summary>
    public const int DISPLAY_FULL = 1;

    // ---------------------------------------------------------------- state

    private DateTime m_startTime;
    private DateTime m_endTime;
    private string m_name = "";
    private string m_description = "";
    private int m_status = STATUS_NotAvailable;
    private int m_yStart;
    private int m_yEnd;
    private int m_xPos;
    private int m_xMax = 1;

    private MResourceAssignment? m_mAssignment;

    private Language m_language = Language.GetLoginLanguage();

    private int m_displayMode = DISPLAY_FULL;

    /// <summary>Comparator constructor.</summary>
    public MAssignmentSlot()
        : this(null, null, null, null, STATUS_TimeSlot)
    {
    }

    /// <summary>Timeslot constructor.</summary>
    public MAssignmentSlot(DateTime? startTime, DateTime? endTime)
        : this(startTime, endTime, null, null, STATUS_TimeSlot)
    {
        SetDisplay(DISPLAY_TIME_FROM);
    }

    /// <summary>Timeslot constructor (millisecond timestamps as in Java).</summary>
    public MAssignmentSlot(long startTime, long endTime)
        : this(DateTime.UnixEpoch.AddMilliseconds(startTime), DateTime.UnixEpoch.AddMilliseconds(endTime),
            null, null, STATUS_TimeSlot)
    {
        SetDisplay(DISPLAY_TIME_FROM);
    }

    /// <summary>Non assignment constructor.</summary>
    public MAssignmentSlot(DateTime? startTime, DateTime? endTime, string? name, string? description, int status)
    {
        SetStartTime(startTime);
        SetEndTime(endTime);
        SetName(name);
        SetDescription(description);
        SetStatus(status);
    }

    /// <summary>Assignment constructor.</summary>
    public MAssignmentSlot(MResourceAssignment assignment)
    {
        SetStatus(assignment.IsConfirmed == "Y" ? STATUS_Confirmed : STATUS_NotConfirmed);
        SetMAssignment(assignment);
    }

    // ---------------------------------------------------------------- status

    /// <summary>Sets the status (<c>STATUS_*</c>).</summary>
    public void SetStatus(int status) => m_status = status;

    /// <summary>Returns the status (<c>STATUS_*</c>).</summary>
    public int GetStatus() => m_status;

    /// <summary>Is the slot an assignment?</summary>
    public bool IsAssignment() => m_status == STATUS_NotConfirmed || m_status == STATUS_Confirmed;

    // NOTE: Java getColor(boolean) returns java.awt.Color and is intentionally omitted (no java.awt in the port).

    // ---------------------------------------------------------------- start/end

    /// <summary>Returns the start time.</summary>
    public DateTime GetStartTime() => m_startTime;

    /// <summary>Sets the start time; a null value uses the current time.</summary>
    public void SetStartTime(DateTime? startTime) => m_startTime = startTime ?? DateTime.Now;

    /// <summary>Returns the end time.</summary>
    public DateTime GetEndTime() => m_endTime;

    /// <summary>Sets the end time; a null value uses the start time.</summary>
    public void SetEndTime(DateTime? endTime) => m_endTime = endTime ?? m_startTime;

    // ---------------------------------------------------------------- assignment

    /// <summary>Sets the assignment.</summary>
    public void SetMAssignment(MResourceAssignment? assignment)
    {
        if (assignment is null)
        {
            return;
        }

        if (!IsAssignment())
        {
            throw new ArgumentException("Assignment Slot not an Assignment");
        }

        m_mAssignment = assignment;
        SetStartTime(assignment.AssignDateFrom);
        SetEndTime(assignment.AssignDateTo);
        SetName(assignment.Name);
        SetDescription(assignment.Description);
        SetStatus(assignment.IsConfirmed == "Y" ? STATUS_Confirmed : STATUS_NotConfirmed);
    }

    /// <summary>Returns the assignment.</summary>
    public MResourceAssignment? GetMAssignment() => m_mAssignment;

    /// <summary>Sets the name.</summary>
    public void SetName(string? name) => m_name = name ?? "";

    /// <summary>Returns the name.</summary>
    public string GetName() => m_name;

    /// <summary>Sets the description.</summary>
    public void SetDescription(string? description) => m_description = description ?? "";

    /// <summary>Returns the description.</summary>
    public string GetDescription() => m_description;

    // ---------------------------------------------------------------- Y/X layout

    /// <summary>Sets the Y position (zero-based start/end index).</summary>
    public void SetY(int yStart, int yEnd)
    {
        m_yStart = yStart;
        m_yEnd = yEnd;
    }

    /// <summary>Returns the zero-based Y start index.</summary>
    public int GetYStart() => m_yStart;

    /// <summary>Returns the zero-based Y end index.</summary>
    public int GetYEnd() => m_yEnd;

    /// <summary>Sets the X position (zero-based index and number of parallel columns).</summary>
    public void SetX(int xPos, int xMax)
    {
        m_xPos = xPos;
        if (xMax > m_xMax)
        {
            m_xMax = xMax;
        }
    }

    /// <summary>Returns the zero-based X position index.</summary>
    public int GetXPos() => m_xPos;

    /// <summary>Returns the number of parallel columns.</summary>
    public int GetXMax() => m_xMax;

    // ---------------------------------------------------------------- language / display

    /// <summary>Sets the language used for formatting.</summary>
    public void SetLanguage(Language language) => m_language = language;

    /// <summary>Sets the display mode of <c>toString</c> (<c>DISPLAY_*</c>).</summary>
    public void SetDisplay(int displayMode) => m_displayMode = displayMode;

    // ---------------------------------------------------------------- toString / info

    /// <inheritdoc />
    public override string ToString()
    {
        if (m_displayMode == DISPLAY_TIME_FROM)
        {
            return GetInfoTimeFrom();
        }

        if (m_displayMode == DISPLAY_TIME_FROM_TO)
        {
            return GetInfoTimeFromTo();
        }

        if (m_displayMode == DISPLAY_DATETIME_FROM_TO)
        {
            return GetInfoDateTimeFromTo();
        }

        if (m_displayMode == DISPLAY_NAME)
        {
            return m_name;
        }

        if (m_displayMode == DISPLAY_NAME_DESCRIPTION)
        {
            return GetInfoNameDescription();
        }

        if (m_displayMode == DISPLAY_FULL)
        {
            return GetInfo();
        }

        // DISPLAY_ALL
        var sb = new System.Text.StringBuilder("MAssignmentSlot[");
        sb.Append(m_startTime).Append('-').Append(m_endTime)
            .Append("-Status=").Append(m_status).Append(",Name=")
            .Append(m_name).Append(',').Append(m_description).Append(']');
        return sb.ToString();
    }

    /// <summary>Returns the info with the time from (00:00).</summary>
    public string GetInfoTimeFrom() => m_language.GetTimeFormat().Format(m_startTime);

    /// <summary>Returns the info with the time from-to (00:00 - 01:00).</summary>
    public string GetInfoTimeFromTo()
        => m_language.GetTimeFormat().Format(m_startTime) + " - " + m_language.GetTimeFormat().Format(m_endTime);

    /// <summary>Returns the info with date and time from-to.</summary>
    /// <remarks>
    /// Java has a defect in the <c>else</c> branch: it formats the end date-time but never appends it, so a slot that
    /// crosses midnight renders only the start. Reproduced verbatim to stay line-for-line; the unused expression is
    /// kept so that this remains visibly a Java bug and not a port bug.
    /// </remarks>
    public string GetInfoDateTimeFromTo()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(m_language.GetDateTimeFormat().Format(m_startTime)).Append(" - ");
        if (TimeUtil.IsSameDay(m_startTime, m_endTime))
        {
            sb.Append(m_language.GetTimeFormat().Format(m_endTime));
        }
        else
        {
            // Java discards the formatted value here (see remarks); kept for line-for-line fidelity.
            m_language.GetDateTimeFormat().Format(m_endTime);
        }

        return sb.ToString();
    }

    /// <summary>Returns the info with name and the optional description.</summary>
    public string GetInfoNameDescription()
    {
        var sb = new System.Text.StringBuilder(m_name);
        if (m_description.Length > 0)
        {
            sb.Append(" (").Append(m_description).Append(')');
        }

        return sb.ToString();
    }

    /// <summary>Returns the info with date, time from-to, name and description.</summary>
    public string GetInfo()
    {
        var sb = new System.Text.StringBuilder(GetInfoDateTimeFromTo());
        sb.Append(": ").Append(m_name);
        if (m_description.Length > 0)
        {
            sb.Append(" (").Append(m_description).Append(')');
        }

        return sb.ToString();
    }

    // ---------------------------------------------------------------- inSlot

    /// <summary>
    /// Returns true if the time is between the start and end time of this slot. The date part is ignored.
    /// </summary>
    /// <example>
    /// Slots: 0:00-9:00 - 9:00-10:00 - 10:00-11:00 ...
    /// <c>InSlot(9:00, false)</c> → true (start time); <c>InSlot(10:00, true)</c> → true (end time).
    /// </example>
    public bool InSlot(DateTime time, bool endTime)
    {
        // Compare.
        var compare = NormalizeTimeOfDay(time);
        if (endTime && compare.Hour == 0 && compare.Minute == 0)
        {
            compare = WithHourMinute(compare, 23, 59);
        }

        // Start time.
        var start = NormalizeTimeOfDay(m_startTime);
        // End time.
        var end = NormalizeTimeOfDay(m_endTime);
        if (end.Hour == 0 && end.Minute == 0)
        {
            end = WithHourMinute(end, 23, 59);
        }

        // Before start: x |---|
        if (compare < start)
        {
            return false;
        }

        // After end: |---| x
        if (compare > end)
        {
            return false;
        }

        // Start: x---|
        if (!endTime && compare == start)
        {
            return true;
        }

        // End: |---x
        if (endTime && compare == end)
        {
            return true;
        }

        // Between start/end: |-x-|
        if (compare < end)
        {
            return true;
        }

        return false;
    }

    /// <summary>Maps a timestamp to 1970-01-01 with its time of day (Java's <c>Calendar</c> normalization).</summary>
    private static DateTime NormalizeTimeOfDay(DateTime time)
        => new(1970, 1, 1, time.Hour, time.Minute, time.Second, time.Millisecond, DateTimeKind.Unspecified);

    /// <summary>Replaces the hour and minute, keeping seconds and milliseconds (Java's <c>Calendar.set</c> pairs).</summary>
    private static DateTime WithHourMinute(DateTime value, int hour, int minute)
        => new(value.Year, value.Month, value.Day, hour, minute, value.Second, value.Millisecond,
            DateTimeKind.Unspecified);

    // ---------------------------------------------------------------- comparator / equality

    /// <summary>
    /// Compares two slots by start time, then (descending) status, then end time, name and description.
    /// Java's <c>Comparator.compare(Object,Object)</c>.
    /// </summary>
    public int Compare(MAssignmentSlot? s1, MAssignmentSlot? s2)
    {
        if (s1 is null || s2 is null)
        {
            throw new ArgumentException("MAssignmentSlot.compare arguments not MAssignmentSlot");
        }

        // Start date.
        var result = s1.GetStartTime().CompareTo(s2.GetStartTime());
        if (result != 0)
        {
            return result;
        }

        // Status.
        result = s2.GetStatus() - s1.GetStatus();
        if (result != 0)
        {
            return result;
        }

        // End date.
        result = s1.GetEndTime().CompareTo(s2.GetEndTime());
        if (result != 0)
        {
            return result;
        }

        // Name.
        result = string.CompareOrdinal(s1.GetName(), s2.GetName());
        if (result != 0)
        {
            return result;
        }

        // Description.
        return string.CompareOrdinal(s1.GetDescription(), s2.GetDescription());
    }

    /// <summary>Java <c>equals(Object)</c>: value equality over start/end/status/name/description.</summary>
    public override bool Equals(object? obj)
    {
        if (obj is MAssignmentSlot cmp)
        {
            return m_startTime.Equals(cmp.GetStartTime())
                   && m_endTime.Equals(cmp.GetEndTime())
                   && m_status == cmp.GetStatus()
                   && m_name.Equals(cmp.GetName(), StringComparison.Ordinal)
                   && m_description.Equals(cmp.GetDescription(), StringComparison.Ordinal);
        }

        return false;
    }

    /// <summary>Java <c>hashCode()</c>.</summary>
    public override int GetHashCode()
        => HashCode.Combine(m_startTime, m_endTime, m_status, m_name, m_description);
}
