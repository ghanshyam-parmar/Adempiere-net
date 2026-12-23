using System.Data.Common;
using Compiere.Model.Core;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Scheduling utilities.
/// Port of <c>org.compiere.model.ScheduleUtil</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>; <c>java.sql.PreparedStatement</c>/<c>ResultSet</c> →
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c> + <see cref="DbDataReader"/> with
/// <see cref="JdbcRead"/> for the 1-based Java column indices (C# ordinals are 0-based, so every index is shifted
/// down by one).</item>
/// <item><c>java.util.GregorianCalendar</c> day-by-day iteration → <see cref="DateTime"/> arithmetic. For the
/// Gregorian calendars used by the login locale the produced timestamps are identical; the locale-specific calendar
/// system is not modelled.</item>
/// <item><c>java.sql.Time</c> comparisons inside <see cref="MAssignmentSlot.InSlot"/> are already expressed as
/// normalized <see cref="DateTime"/> values.</item>
/// <item><c>Env.ONE</c> (a <c>BigDecimal</c>) → the literal <c>1m</c> — the ported <c>Env</c> does not declare the
/// numeric constants.</item>
/// <item><c>ArrayList</c> → <see cref="List{T}"/>, <c>ArrayList[][]</c> → jagged
/// <see cref="List{T}"/> arrays, <c>Arrays.sort(array, comparator)</c> → <see cref="Array.Sort{T}(T[], IComparer{T})"/>.</item>
/// <item><c>MUOM uom = MUOM.get(...)</c> is a dead local in Java (never read); it is omitted rather than kept as an
/// unused variable. Likewise the Java <c>m_isSingleAssignment</c> field is only ever assigned from a column the query
/// selects as the literal <c>NULL</c> and is never read, so the port omits it.</item>
/// <item><c>Set&lt;MAssignmentSlot&gt; m_timeSlots</c> is initialized to an empty array so callers never observe
/// <see langword="null"/> (Java returned <see langword="null"/> before the first <c>getAssignmentSlots</c> call). For
/// the same reason <c>m_startDate</c> is a default <see cref="DateTime"/> instead of a nullable timestamp: Java's
/// <c>getStartDate()</c> returned <see langword="null"/> before the first call, which the C# value type cannot express
/// without making every internal date computation nullable.</item>
/// </list>
/// </remarks>
public class ScheduleUtil
{
    /// <summary>Constructor.</summary>
    public ScheduleUtil(IDictionary<string, object?> ctx) => m_ctx = ctx;

    private readonly IDictionary<string, object?> m_ctx;
    private int m_S_Resource_ID;
    private bool m_isAvailable = true;
    private int m_S_ResourceType_ID;
    private int m_C_UOM_ID;

    private DateTime m_startDate;
    private DateTime? m_endDate;

    /// <summary>Resource type name.</summary>
    private string? m_typeName;

    /// <summary>Resource type start time.</summary>
    private DateTime? m_slotStartTime;

    /// <summary>Resource type end time.</summary>
    private DateTime? m_slotEndTime;

    /// <summary>Time slots.</summary>
    private MAssignmentSlot[] m_timeSlots = [];

    /// <summary>Begin timestamp 1/1/1970.</summary>
    public static readonly DateTime EARLIEST = new(1970, 1, 1);

    /// <summary>End timestamp 12/31/2070.</summary>
    public static readonly DateTime LATEST = new(2070, 12, 31);

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ScheduleUtil));

    // ------------------------------------------------------------------ getAssignmentSlots

    /// <summary>
    /// Get assignments for timeframe.
    /// <pre>
    /// - Resource is Active and Available
    /// - Resource UnAvailability
    /// - NonBusinessDay
    /// - ResourceType Available
    /// </pre>
    /// </summary>
    /// <param name="sResourceId">resource</param>
    /// <param name="startDate">start date</param>
    /// <param name="endDate">optional end date, need to provide qty to calculate it</param>
    /// <param name="qty">optional qty in ResourceType UOM - ignored, if end date is not null</param>
    /// <param name="getAll">if true return all errors</param>
    /// <param name="trxName">transaction</param>
    /// <returns>Array of existing assignments or null - if free</returns>
    public MAssignmentSlot[] GetAssignmentSlots(int sResourceId, DateTime startDate, DateTime? endDate,
        decimal? qty, bool getAll, string? trxName)
    {
        log.Config(startDate.ToString());
        if (m_S_Resource_ID != sResourceId)
        {
            GetBaseInfo(sResourceId);
        }

        var list = new List<MAssignmentSlot>();
        MAssignmentSlot? ma = null;

        if (!m_isAvailable)
        {
            ma = new MAssignmentSlot(EARLIEST, LATEST,
                Msg.GetMsg(m_ctx, "ResourceNotAvailable"), "", MAssignmentSlot.STATUS_NotAvailable);
            if (!getAll)
            {
                return [ma];
            }

            list.Add(ma);
        }

        m_startDate = startDate;
        m_endDate = endDate ?? MUOMConversion.GetEndDate(m_ctx, m_startDate, m_C_UOM_ID, qty);
        log.Fine("- EndDate=" + m_endDate);

        // Resource Unavailability -------------------------------------------
        const string unavailabilitySql = "SELECT Description, DateFrom, DateTo "
                                          + "FROM S_ResourceUnavailable "
                                          + "WHERE S_Resource_ID=?"                    // #1
                                          + " AND DateTo >= ?"                        // #2 start
                                          + " AND DateFrom <= ?"                      // #3 end
                                          + " AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(unavailabilitySql,
                [m_S_Resource_ID, m_startDate, m_endDate ?? m_startDate], trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                ma = new MAssignmentSlot(TimeUtil.GetDay(JdbcRead.GetTimestamp(rs, 1)),
                    TimeUtil.GetNextDay(JdbcRead.GetTimestamp(rs, 2)), // user entered date need to convert to not including end time
                    Msg.GetMsg(m_ctx, "ResourceUnAvailable"), JdbcRead.GetString(rs, 0),
                    MAssignmentSlot.STATUS_UnAvailable);
                if (getAll)
                {
                    CreateDaySlot(list, ma);
                }
                else
                {
                    list.Add(ma);
                }
            }
        }
        catch (DbException e)
        {
            log.Log(LogLevel.Severe, unavailabilitySql, e);
            ma = new MAssignmentSlot(EARLIEST, LATEST,
                Msg.GetMsg(m_ctx, "ResourceUnAvailable"), e.ToString(),
                MAssignmentSlot.STATUS_UnAvailable);
        }

        if (ma is not null && !getAll)
        {
            return [ma];
        }

        // NonBusinessDay ----------------------------------------------------
        // "WHERE TRUNC(Date1) BETWEEN TRUNC(?) AND TRUNC(?)" causes
        // ORA-00932: inconsistent datatypes: expected NUMBER got TIMESTAMP
        var nonBusinessDaySql = MRole.GetDefault(m_ctx, false).AddAccessSQL(
            "SELECT Name, Date1 FROM C_NonBusinessDay "
            + "WHERE TRUNC(Date1, 'DD') BETWEEN ? AND ?",
            "C_NonBusinessDay", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        try
        {
            var startDay = TimeUtil.GetDay(m_startDate);
            var endDay = TimeUtil.GetDay(m_endDate ?? m_startDate);
            using var pstmt = DB.PrepareStatement(nonBusinessDaySql, [startDay, endDay], trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                ma = new MAssignmentSlot(TimeUtil.GetDay(JdbcRead.GetTimestamp(rs, 1)),
                    TimeUtil.GetNextDay(JdbcRead.GetTimestamp(rs, 1)), // user entered date need to convert to not including end time
                    Msg.GetMsg(m_ctx, "NonBusinessDay"), JdbcRead.GetString(rs, 0),
                    MAssignmentSlot.STATUS_NonBusinessDay);
                log.Finer("- NonBusinessDay " + ma);
                list.Add(ma);
            }
        }
        catch (DbException e)
        {
            log.Log(LogLevel.Severe, nonBusinessDaySql, e);
            ma = new MAssignmentSlot(EARLIEST, LATEST,
                Msg.GetMsg(m_ctx, "NonBusinessDay"), e.ToString(),
                MAssignmentSlot.STATUS_NonBusinessDay);
        }

        if (ma is not null && !getAll)
        {
            return [ma];
        }

        // ResourceType Available --------------------------------------------
        const string resourceTypeSql = "SELECT Name, IsTimeSlot,TimeSlotStart,TimeSlotEnd, " // 1..4
                                       + "IsDateSlot,OnMonday,OnTuesday,OnWednesday,"        // 5..8
                                       + "OnThursday,OnFriday,OnSaturday,OnSunday "         // 9..12
                                       + "FROM S_ResourceType "
                                       + "WHERE S_ResourceType_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(resourceTypeSql, [m_S_ResourceType_ID], trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                m_typeName = JdbcRead.GetString(rs, 0);
                var slotEndDate = m_endDate ?? m_startDate;
                // TimeSlot
                if ("Y".Equals(JdbcRead.GetString(rs, 1)))
                {
                    if (JdbcRead.GetTimestamp(rs, 2) is { } tsSlotStart
                        && JdbcRead.GetTimestamp(rs, 3) is { } tsSlotEnd)
                    {
                        var slotStart = TimeUtil.GetDayTime(m_startDate, tsSlotStart);
                        var slotEnd = TimeUtil.GetDayTime(slotEndDate, tsSlotEnd);
                        m_slotStartTime = slotStart;
                        m_slotEndTime = slotEnd;
                        if (TimeUtil.InRange(m_startDate, slotEndDate, slotStart, slotEnd))
                        {
                            ma = new MAssignmentSlot(slotStart, slotEnd,
                                Msg.GetMsg(m_ctx, "ResourceNotInSlotTime"), m_typeName,
                                MAssignmentSlot.STATUS_NotInSlotTime);
                            if (getAll)
                            {
                                CreateTimeSlot(list, tsSlotStart, tsSlotEnd);
                            }
                        }
                    }
                } // TimeSlot

                // DaySlot
                if ("Y".Equals(JdbcRead.GetString(rs, 4)))
                {
                    var onMonday = "Y".Equals(JdbcRead.GetString(rs, 5));
                    var onTuesday = "Y".Equals(JdbcRead.GetString(rs, 6));
                    var onWednesday = "Y".Equals(JdbcRead.GetString(rs, 7));
                    var onThursday = "Y".Equals(JdbcRead.GetString(rs, 8));
                    var onFriday = "Y".Equals(JdbcRead.GetString(rs, 9));
                    var onSaturday = "Y".Equals(JdbcRead.GetString(rs, 10));
                    var onSunday = "Y".Equals(JdbcRead.GetString(rs, 11));
                    if (TimeUtil.InRange(m_startDate, slotEndDate,
                            onMonday, onTuesday,                      // Mo..Tu
                            onWednesday, onThursday, onFriday,        // We..Fr
                            onSaturday, onSunday))
                    {
                        ma = new MAssignmentSlot(m_startDate, slotEndDate,
                            Msg.GetMsg(m_ctx, "ResourceNotInSlotDay"), m_typeName,
                            MAssignmentSlot.STATUS_NotInSlotDay);
                        if (getAll)
                        {
                            CreateDaySlot(list,
                                onMonday, onTuesday,                  // Mo..Tu
                                onWednesday, onThursday, onFriday,    // We..Fr
                                onSaturday, onSunday);
                        }
                    }
                } // DaySlot
            }
        }
        catch (DbException e)
        {
            log.Log(LogLevel.Severe, resourceTypeSql, e);
            ma = new MAssignmentSlot(EARLIEST, LATEST,
                Msg.GetMsg(m_ctx, "ResourceNotInSlotDay"), e.ToString(),
                MAssignmentSlot.STATUS_NonBusinessDay);
        }

        if (ma is not null && !getAll)
        {
            return [ma];
        }

        // Assignments -------------------------------------------------------
        const string assignmentSql = "SELECT S_ResourceAssignment_ID "
                                     + "FROM S_ResourceAssignment "
                                     + "WHERE S_Resource_ID=?"              // #1
                                     + " AND AssignDateTo >= ?"            // #2 start
                                     + " AND AssignDateFrom <= ?"          // #3 end
                                     + " AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(assignmentSql,
                [m_S_Resource_ID, m_startDate, m_endDate ?? m_startDate], trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var mAssignment = new MResourceAssignment(Env.GetCtx(), JdbcRead.GetInt(rs, 0), trxName);
                ma = new MAssignmentSlot(mAssignment);
                if (!getAll)
                {
                    break;
                }

                list.Add(ma);
            }
        }
        catch (DbException e)
        {
            log.Log(LogLevel.Severe, assignmentSql, e);
            ma = new MAssignmentSlot(EARLIEST, LATEST,
                Msg.Translate(m_ctx, "S_R"), e.ToString(),
                MAssignmentSlot.STATUS_NotConfirmed);
        }

        if (ma is not null && !getAll)
        {
            return [ma];
        }

        /*********************************************************************/

        // fill m_timeSlots (required for layout)
        CreateTimeSlots();

        // Clean list - date range
        var clean = new List<MAssignmentSlot>(list.Count);
        var cleanEndDate = m_endDate ?? m_startDate;
        for (var i = 0; i < list.Count; i++)
        {
            var mas = list[i];
            if (mas.GetStartTime() >= m_startDate
                && mas.GetEndTime() <= cleanEndDate)
            {
                clean.Add(mas);
            }
        }

        // Delete Unavailability TimeSlots when all day assignments exist
        var sorted = clean.ToArray();
        Array.Sort(sorted, new MAssignmentSlot()); // sorted by start/end date
        list.Clear(); // used as day list
        clean.Clear(); // cleaned days
        DateTime? sortedDay = null;
        for (var i = 0; i < sorted.Length; i++)
        {
            if (sortedDay is null)
            {
                sortedDay = TimeUtil.GetDay(sorted[i].GetStartTime());
            }

            if (sortedDay == TimeUtil.GetDay(sorted[i].GetStartTime()))
            {
                list.Add(sorted[i]);
            }
            else
            {
                // process info list -> clean
                LayoutSlots(list, clean);
                // prepare next
                list.Clear();
                list.Add(sorted[i]);
                sortedDay = TimeUtil.GetDay(sorted[i].GetStartTime());
            }
        }

        // process info list -> clean
        LayoutSlots(list, clean);

        // Return
        var retValue = clean.ToArray();
        Array.Sort(retValue, new MAssignmentSlot()); // sorted by start/end date
        return retValue;
    } // getAssignmentSlots

    /// <summary>Copy valid slots of a day from list to clean and layout.</summary>
    private void LayoutSlots(List<MAssignmentSlot> list, List<MAssignmentSlot> clean)
    {
        var size = list.Count;
        if (size == 0)
        {
            return;
        }

        if (size == 1)
        {
            var mas = list[0];
            LayoutY(mas);
            clean.Add(mas);
            return;
        }

        // Delete Unavailability TimeSlots when all day assignments exist
        var allDay = false;
        for (var i = 0; !allDay && i < size; i++)
        {
            var mas = list[i];
            if (mas.GetStatus() == MAssignmentSlot.STATUS_NotAvailable
                || mas.GetStatus() == MAssignmentSlot.STATUS_UnAvailable
                || mas.GetStatus() == MAssignmentSlot.STATUS_NonBusinessDay
                || mas.GetStatus() == MAssignmentSlot.STATUS_NotInSlotDay)
            {
                allDay = true;
            }
        }

        if (allDay)
        {
            // delete Time Slot
            for (var i = 0; i < list.Count; i++)
            {
                var mas = list[i];
                if (mas.GetStatus() == MAssignmentSlot.STATUS_NotInSlotTime)
                {
                    list.RemoveAt(i--);
                }
            }
        }

        // Copy & Y layout remaining
        for (var i = 0; i < list.Count; i++)
        {
            var mas = list[i];
            LayoutY(mas);
            clean.Add(mas);
        }

        // X layout
        var maxYslots = m_timeSlots.Length;
        var xSlots = new int[maxYslots]; // number of parallel slots
        for (var i = 0; i < list.Count; i++)
        {
            var mas = list[i];
            for (var y = mas.GetYStart(); y < mas.GetYEnd(); y++)
            {
                xSlots[y]++;
            }
        }

        // Max parallel X Slots
        var maxXslots = 0;
        for (var y = 0; y < xSlots.Length; y++)
        {
            if (xSlots[y] > maxXslots)
            {
                maxXslots = xSlots[y];
            }
        }

        // Only one column
        if (maxXslots < 2)
        {
            for (var i = 0; i < list.Count; i++)
            {
                list[i].SetX(0, 1);
            }

            return;
        }

        // Create xy Matrix
        var matrix = new List<MAssignmentSlot>[maxXslots][];
        for (var x = 0; x < maxXslots; x++)
        {
            matrix[x] = new List<MAssignmentSlot>[maxYslots];
            for (var y = 0; y < maxYslots; y++)
            {
                matrix[x][y] = [];
            }
        }

        // Populate Matrix first column
        for (var y = 0; y < maxYslots; y++)
        {
            // see if one assignment fits into slot
            for (var i = 0; i < list.Count; i++)
            {
                var mas = list[i];
                if (y >= mas.GetYStart() && y <= mas.GetYEnd())
                {
                    matrix[0][y].Add(mas);
                }
            }
        } // for all y slots

        /**
         *  (AB)()  ->  (B)(A)  ->  (B)(A)
         *  (BC)()  ->  (BC)()  ->  (B)(C)
         *  - if the row above is empty, move the first one right
         *  - else - check col_1..x above and move any content if the same
         *      - if size > 0
         *          - if the element is not the same as above,
         *              move to the first empty column on the right
         */
        // if in one column cell, there is more than one, move it to the right
        for (var y = 0; y < maxYslots; y++)
        {
            // if an element is the same as the line above, move it there
            if (y > 0 && matrix[0][y].Count > 0)
            {
                for (var x = 1; x < maxXslots; x++)
                {
                    if (matrix[x][y - 1].Count > 0) // above slot is not empty
                    {
                        var above = matrix[x][y - 1][0];
                        var cell = matrix[0][y];
                        for (var i = 0; i < cell.Count; i++)
                        {
                            if (above.Equals(cell[i])) // same - move it
                            {
                                matrix[x][y].Add(cell[i]);
                                cell.RemoveAt(i--);
                            }
                        }
                    }
                }
            } // if an element is the same as the line above, move it there

            // we need to move items to the right
            if (matrix[0][y].Count > 1)
            {
                MAssignmentSlot? above = null;
                if (y > 0 && matrix[0][y - 1].Count > 0)
                {
                    above = matrix[0][y - 1][0];
                }

                var cell = matrix[0][y];
                for (var i = 0; i < cell.Count; i++)
                {
                    MAssignmentSlot? move = cell[i];
                    if (move is not null && !move.Equals(above)) // we can move it
                    {
                        for (var x = 1; move is not null && x < maxXslots; x++)
                        {
                            if (matrix[x][y].Count == 0) // found an empty slot
                            {
                                matrix[x][y].Add(move);
                                cell.RemoveAt(i--);
                                move = null;
                            }
                        }
                    }
                }
            } // we need to move items to the right
        } // for all y slots

        // go through the matrix and assign the X position
        for (var y = 0; y < maxYslots; y++)
        {
            for (var x = 0; x < maxXslots; x++)
            {
                if (matrix[x][y].Count > 0)
                {
                    var mas = matrix[x][y][0];
                    mas.SetX(x, xSlots[y]);
                }
            }
        }

        // Java clears the local matrix reference at this point; nothing to do in C#.
    } // layoutSlots

    /// <summary>Layout Y axis.</summary>
    private void LayoutY(MAssignmentSlot mas)
    {
        var timeSlotStart = GetTimeSlotIndex(mas.GetStartTime(), false);
        var timeSlotEnd = GetTimeSlotIndex(mas.GetEndTime(), true);
        if (TimeUtil.IsAllDay(mas.GetStartTime(), mas.GetEndTime()))
        {
            timeSlotEnd = m_timeSlots.Length - 1;
        }

        mas.SetY(timeSlotStart, timeSlotEnd);
    } // layoutY

    /// <summary>
    /// Return the Time Slot index for the time. Based on start time and not including end time.
    /// </summary>
    /// <param name="time">time (day is ignored)</param>
    /// <param name="endTime">if true, the end time is included</param>
    /// <returns>slot index</returns>
    private int GetTimeSlotIndex(DateTime time, bool endTime)
    {
        // Just one slot
        if (m_timeSlots.Length <= 1)
        {
            return 0;
        }

        // search for it
        for (var i = 0; i < m_timeSlots.Length; i++)
        {
            if (m_timeSlots[i].InSlot(time, endTime))
            {
                return i;
            }
        }

        log.Log(LogLevel.Severe,
            "MSchedule.getTimeSlotIndex - did not find Slot for " + time + " end=" + endTime);
        return 0;
    } // getTimeSlotIndex

    /// <summary>Get basic info.</summary>
    private void GetBaseInfo(int sResourceId)
    {
        // Resource is Active and Available
        var sql = MRole.GetDefault(m_ctx, false).AddAccessSQL(
            "SELECT r.IsActive,r.IsAvailable,null," // r.IsSingleAssignment,"
            + "r.S_ResourceType_ID,rt.C_UOM_ID "
            + "FROM S_Resource r, S_ResourceType rt "
            + "WHERE r.S_Resource_ID=?"
            + " AND r.S_ResourceType_ID=rt.S_ResourceType_ID",
            "r", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [sResourceId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                if (!"Y".Equals(JdbcRead.GetString(rs, 0))) // Active
                {
                    m_isAvailable = false;
                }

                if (m_isAvailable && !"Y".Equals(JdbcRead.GetString(rs, 1))) // Available
                {
                    m_isAvailable = false;
                }

                // Java: m_isSingleAssignment = "Y".equals(rs.getString(3)). The SQL selects the literal NULL for that
                // column and Java never reads the field again; the dead assignment/field is omitted (see remarks).
                //
                m_S_ResourceType_ID = JdbcRead.GetInt(rs, 3);
                m_C_UOM_ID = JdbcRead.GetInt(rs, 4);
            }
            else
            {
                m_isAvailable = false;
            }
        }
        catch (DbException e)
        {
            log.Log(LogLevel.Severe, sql, e);
            m_isAvailable = false;
        }

        m_S_Resource_ID = sResourceId;
    } // getBaseInfo

    /// <summary>
    /// Create unavailable timeslots. For every day from startDay..endDay create unavailable slots for
    /// 00:00..startTime and endTime..24:00.
    /// </summary>
    private void CreateTimeSlot(List<MAssignmentSlot> list, DateTime startTime, DateTime endTime)
    {
        var cal = m_startDate;
        // End Date for Comparison
        var calEnd = m_endDate ?? m_startDate;

        while (cal < calEnd)
        {
            // 00:00..startTime
            var day = cal.Date;
            var start = day;
            var end = day
                .AddHours(startTime.Hour)
                .AddMinutes(startTime.Minute)
                .AddSeconds(startTime.Second);
            //
            var ma = new MAssignmentSlot(start, end,
                Msg.GetMsg(m_ctx, "ResourceNotInSlotTime"), "",
                MAssignmentSlot.STATUS_NotInSlotTime);
            list.Add(ma);

            // endTime .. 00:00 next day
            start = day
                .AddHours(endTime.Hour)
                .AddMinutes(endTime.Minute)
                .AddSeconds(endTime.Second);
            end = day.AddDays(1);
            //
            ma = new MAssignmentSlot(start, end,
                Msg.GetMsg(m_ctx, "ResourceNotInSlotTime"), "",
                MAssignmentSlot.STATUS_NotInSlotTime);
            list.Add(ma);

            // Java advances the calendar through the end-slot computation above (00:00 of the next day).
            cal = day.AddDays(1);
        }
    } // createTimeSlot

    /// <summary>
    /// Create unavailable dayslots. For every day from startDay..endDay create unavailable slots.
    /// </summary>
    private void CreateDaySlot(List<MAssignmentSlot> list,
        bool onMonday, bool onTuesday, bool onWednesday,
        bool onThursday, bool onFriday, bool onSaturday, bool onSunday)
    {
        var cal = m_startDate;
        // End Date for Comparison
        var calEnd = m_endDate ?? m_startDate;

        while (cal < calEnd)
        {
            var weekday = cal.DayOfWeek;
            if ((!onSaturday && weekday == DayOfWeek.Saturday)
                || (!onSunday && weekday == DayOfWeek.Sunday)
                || (!onMonday && weekday == DayOfWeek.Monday)
                || (!onTuesday && weekday == DayOfWeek.Tuesday)
                || (!onWednesday && weekday == DayOfWeek.Wednesday)
                || (!onThursday && weekday == DayOfWeek.Thursday)
                || (!onFriday && weekday == DayOfWeek.Friday))
            {
                // 00:00..00:00 next day
                var start = cal.Date;
                var end = start.AddDays(1);

                var ma = new MAssignmentSlot(start, end,
                    Msg.GetMsg(m_ctx, "ResourceNotInSlotDay"), "",
                    MAssignmentSlot.STATUS_NotInSlotDay);
                list.Add(ma);
            }

            // next day
            cal = cal.Date.AddDays(1);
        }
    } // createDaySlot

    /// <summary>Create a day slot for range.</summary>
    private void CreateDaySlot(List<MAssignmentSlot> list, MAssignmentSlot ma)
    {
        var calStart = ma.GetStartTime().Date;
        var calEnd = ma.GetEndTime().Date;
        //
        while (calStart < calEnd)
        {
            var xStart = calStart;
            calStart = calStart.AddDays(1);
            var xEnd = calStart;
            var myMa = new MAssignmentSlot(xStart, xEnd,
                ma.GetName(), ma.GetDescription(), ma.GetStatus());
            list.Add(myMa);
        }
    } // createDaySlot

    /*************************************************************************/

    /// <summary>Get day time slots for the date.</summary>
    /// <returns>"heading" or null</returns>
    public MAssignmentSlot[] GetDayTimeSlots() => m_timeSlots;

    /// <summary>Create time slots.</summary>
    private void CreateTimeSlots()
    {
        // development error
        if (m_typeName is null)
        {
            throw new InvalidOperationException("ResourceTypeName not set");
        }

        var list = new List<MAssignmentSlot>();
        // Java declares MUOM uom = MUOM.get(m_ctx, m_C_UOM_ID) and never reads it - dead local, omitted.
        var minutes = MUOMConversion.ConvertToMinutes(m_ctx, m_C_UOM_ID, 1m);
        log.Config("Minutes=" + minutes);
        //
        if (minutes > 0 && minutes < 60 * 24)
        {
            // Set Start Time
            var cal = m_startDate.Date;
            // we have slots - create first
            if (m_slotStartTime is { } slotStartTime)
            {
                var start = cal;
                var slotStart = TimeUtil.GetDayTime(m_startDate, slotStartTime);
                slotStart = new DateTime(slotStart.Year, slotStart.Month, slotStart.Day,
                    slotStart.Hour, slotStart.Minute, 0, 0, DateTimeKind.Unspecified);
                list.Add(new MAssignmentSlot(start, slotStart));
                cal = slotStart;
            }

            // Set End Time
            DateTime calEnd;
            if (m_slotEndTime is { } slotEndTime)
            {
                var end = TimeUtil.GetDayTime(m_startDate, slotEndTime);
                calEnd = new DateTime(end.Year, end.Month, end.Day, end.Hour, end.Minute, 0, 0,
                    DateTimeKind.Unspecified);
            }
            else // No Slot - all day
            {
                calEnd = m_startDate.Date.AddDays(1);
            }

            // Set end Slot Time
            var calEndSlot = cal.AddMinutes(minutes);

            while (cal < calEnd)
            {
                list.Add(new MAssignmentSlot(cal, calEndSlot));
                // Next Slot
                cal = cal.AddMinutes(minutes);
                calEndSlot = calEndSlot.AddMinutes(minutes);
            }

            // create last slot
            calEndSlot = cal.Date.AddDays(1); // 00:00 next day
            list.Add(new MAssignmentSlot(cal, calEndSlot));
        }
        else // Day, ....
        {
            list.Add(new MAssignmentSlot(TimeUtil.GetDay(m_startDate), TimeUtil.GetNextDay(m_startDate)));
        }

        //
        m_timeSlots = [.. list];
    } // createTimeSlots

    /*************************************************************************/

    /// <summary>Get resource ID. Set by getAssignmentSlots.</summary>
    public int GetS_Resource_ID() => m_S_Resource_ID;

    /// <summary>Return start date. Set by getAssignmentSlots.</summary>
    public DateTime GetStartDate() => m_startDate;

    /// <summary>Return end date. Set by getAssignmentSlots.</summary>
    public DateTime? GetEndDate() => m_endDate;
} // MSchedule
