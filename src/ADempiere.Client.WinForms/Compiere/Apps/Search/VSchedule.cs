using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Visual and control part of the schedule: contains the time panel and the schedule panel, recreates them for a resource
/// and a date, and forwards the create-new flag. Port of <c>org.compiere.apps.search.VSchedule</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and keeps a <c>ScheduleUtil</c> model; the port does the same on the ported
/// <see cref="CPanel"/> and model. The three type constants keep Java's <c>Calendar</c> values because they are passed to
/// <see cref="ScheduleUtil"/>'s date arithmetic and to <see cref="VSchedulePanel.SetType"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> has no WinForms value counterpart: WEST → <see cref="DockStyle.Left"/> and CENTER →
/// <see cref="DockStyle.Fill"/> (the port's usual mapping).</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>, constructed with the same vertical-scrollbar policy
/// (<c>VERTICAL_SCROLLBAR_NEVER</c>); <c>setPreferredSize(new Dimension(200, 200))</c> → <see cref="Control.MinimumSize"/>
/// (a preferred size is read-only); <c>setBorder(null)</c> → <see cref="BorderSupport.Apply"/> with
/// <see langword="null"/>.</item>
/// <item><c>getStartDate</c> → <see cref="GetStartDate"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>.</item>
/// <item><c>GregorianCalendar.set/setTime/add</c> → <see cref="DateTime"/> arithmetic: the start date is the day, the
/// locale's first day of the week (week view) or the first day of the month (month view); the end date is one
/// <see cref="TYPE_DAY"/>/<see cref="TYPE_WEEK"/>/<see cref="TYPE_MONTH"/> period later.</item>
/// <item><c>MAssignmentSlot[]</c>/<c>ScheduleUtil.getAssignmentSlots</c>/<c>getDayTimeSlots</c> → the ported
/// <see cref="ScheduleUtil"/> members (the ported model returns <see cref="DateTime"/> and takes a nullable end date).</item>
/// <item><c>dispose()</c> → <see cref="Dispose(bool)"/> (Java's <c>dispose</c> name is taken by
/// <see cref="Control.Dispose()"/>); it disposes the schedule panel exactly as Java did.</item>
/// </list>
/// <para><b>Port gaps:</b> none. Java's commented-out <c>repaint()</c> in <c>recreate</c> is not carried.</para>
/// </remarks>
public class VSchedule : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 604084538933601239L;

    /// <summary>Day display (Java <c>TYPE_DAY = Calendar.DAY_OF_MONTH</c>, value 5).</summary>
    public const int TYPE_DAY = 5;

    /// <summary>Week display (Java <c>TYPE_WEEK = Calendar.WEEK_OF_YEAR</c>, value 3).</summary>
    public const int TYPE_WEEK = 3;

    /// <summary>Month display (Java <c>TYPE_MONTH = Calendar.MONTH</c>, value 2).</summary>
    public const int TYPE_MONTH = 2;

    /// <summary>Type (Java <c>m_type</c>).</summary>
    private readonly int m_type = TYPE_DAY;

    /// <summary>Model (Java <c>m_model</c>).</summary>
    private ScheduleUtil? m_model;

    /// <summary>Start date (Java <c>m_startDate</c>).</summary>
    private DateTime m_startDate;

    /// <summary>End date (Java <c>m_endDate</c>).</summary>
    private DateTime m_endDate;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(VSchedule));

    /// <summary>Time panel (Java <c>timePanel</c>).</summary>
    private VScheduleTimePanel? timePanel = new();

    /// <summary>Schedule panel (Java <c>schedulePanel</c>).</summary>
    private VSchedulePanel? schedulePanel = new();

    /// <summary>The scroll pane around the schedule panel (Java <c>schedulePane</c>).</summary>
    private readonly CScrollPane schedulePane;

    /// <summary>
    /// Constructor (Java <c>VSchedule(InfoSchedule, int)</c>).
    /// </summary>
    /// <param name="is">the <see cref="InfoSchedule"/> for the callback.</param>
    /// <param name="type">the type of the schedule — one of the <c>TYPE_</c> constants.</param>
    public VSchedule(InfoSchedule is_, int type)
    {
        m_type = type;
        m_model = new ScheduleUtil(Env.GetCtx());
        schedulePanel!.SetType(m_type);
        schedulePanel.SetTimePanel(timePanel!);
        schedulePanel.SetInfoSchedule(is_);     //  for callback
        schedulePane = new CScrollPane(schedulePanel,
            CScrollPane.VERTICAL_SCROLLBAR_NEVER, CScrollPane.HORIZONTAL_SCROLLBAR_AS_NEEDED);
        try
        {
            JbInit();
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "VSchedule", e);
        }
    }   //  VSchedule

    /// <summary>
    /// Static init (Java <c>jbInit</c>):
    /// <pre>
    ///     timePanel (West)
    ///     schedulePanel (in schedulePane - Center)
    /// </pre>
    /// </summary>
    private void JbInit()
    {
        timePanel!.Dock = DockStyle.Left;
        Controls.Add(timePanel);
        //
        schedulePane.Dock = DockStyle.Fill;
        BorderSupport.Apply(schedulePane, null);    //  Java: setBorder(null)
        schedulePane.MinimumSize = new Size(200, 200);
        Controls.Add(schedulePane);
    }   //  jbInit

    /// <summary>
    /// Recreates the view for a resource and a date (Java <c>recreate</c>).
    /// </summary>
    /// <param name="sResourceId">the resource.</param>
    /// <param name="date">the date.</param>
    public void Recreate(int sResourceId, DateTime date)
    {
        //  Calculate Start Day
        var cal = new DateTime(date.Year, date.Month, date.Day);
        if (m_type == TYPE_WEEK)
        {
            //  Java: cal.set(Calendar.DAY_OF_WEEK, cal.getFirstDayOfWeek()) — back to the locale's first day of the week.
            var firstDay = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            var delta = ((int)cal.DayOfWeek - (int)firstDay + 7) % 7;
            cal = cal.AddDays(-delta);
        }
        else if (m_type == TYPE_MONTH)
        {
            cal = new DateTime(cal.Year, cal.Month, 1);
        }

        m_startDate = cal;
        //  Calculate End Date
        m_endDate = AddPeriod(cal);
        //
        s_log.Config("(" + m_type + ") Resource_ID=" + sResourceId + ": " + m_startDate + "->" + m_endDate);
        //  Create Slots
        var mas = m_model!.GetAssignmentSlots(sResourceId, m_startDate, m_endDate, null, true, null);
        var mts = m_model.GetDayTimeSlots();
        //  Set Panels
        timePanel!.SetTimeSlots(mts);
        schedulePanel!.SetAssignmentSlots(mas, sResourceId, m_startDate, m_endDate);
        //  Set Height
        schedulePanel.SetHeight(timePanel.PreferredSize.Height);
    }   //  recreate

    /// <summary>
    /// Adds one period of the schedule's type to a date (Java <c>cal.add(m_type, 1)</c> where <c>m_type</c> is the
    /// <see cref="TYPE_DAY"/>/<see cref="TYPE_WEEK"/>/<see cref="TYPE_MONTH"/> calendar field).
    /// </summary>
    /// <param name="date">the date.</param>
    /// <returns>the date one period later.</returns>
    private DateTime AddPeriod(DateTime date)
    {
        if (m_type == TYPE_WEEK)
        {
            return date.AddDays(7);
        }

        if (m_type == TYPE_MONTH)
        {
            return date.AddMonths(1);
        }

        return date.AddDays(1);
    }

    /// <summary>Enables or disables creating new assignments (Java <c>setCreateNew</c>).</summary>
    /// <param name="createNew">whether new assignments may be created.</param>
    public void SetCreateNew(bool createNew)
    {
        schedulePanel?.SetCreateNew(createNew);
    }   //  setCreateNew

    /// <summary>Gets the start date (Java <c>getStartDate</c>).</summary>
    /// <returns>the start date.</returns>
    public DateTime GetStartDate() => m_startDate;

    /// <summary>Disposes the schedule's model and panels (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_model = null;
            timePanel = null;
            schedulePanel?.Dispose();
            schedulePanel = null;
            Controls.Clear();
        }

        base.Dispose(disposing);
    }   //  dispose
}   //  VSchedule
