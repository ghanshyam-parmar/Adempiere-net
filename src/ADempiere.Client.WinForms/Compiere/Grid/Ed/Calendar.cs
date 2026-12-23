using System.Globalization;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Pop-up calendar and time picker: a month grid of day buttons, a month/year selector, an hour/minute/AM-PM time row and
/// the OK/Cancel/Today/Clear buttons. Port of <c>org.compiere.grid.ed.Calendar</c> (Jorg Janke; the Thai-date fix
/// BUG:3075946KTU, teo_sarca's changes and the 1660164 ESC cancellation).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CDialog</c> and implements <c>ActionListener</c>, <c>MouseListener</c>, <c>ChangeListener</c> and
/// <c>KeyListener</c>. The port derives from <see cref="CDialog"/> and keeps <b>every</b> field, both constructors, every
/// method and the second class of the Java compilation unit (<c>MinuteModel</c>, ported as <see cref="MinuteModel"/> with
/// the port-only <see cref="MinuteSpinner"/> that applies it). The three outcomes of the Java dialog are preserved exactly:
/// OK returns the selected value, Cancel returns <see langword="null"/> and Clear returns the
/// <see cref="ClearSentinel"/> (<c>new Timestamp(-1)</c>).</para>
/// <para><b>Coherence with the ported <c>VDate</c>.</b> In Java, <c>VDate.startCalendar</c> creates this dialog, shows it with
/// <c>AEnv.showCenterWindow</c> and maps the result (<c>null</c> → original value, <c>new Timestamp(-1)</c> → cleared field).
/// The ported <c>VDate.StartCalendar</c> currently calls its own port-only nested <c>VDateCalendarDialog</c> (a
/// <see cref="DateTimePicker"/>), because this class was not ported when it was written. The two paths stay coherent: this
/// dialog returns exactly the values that <c>VDate.StartCalendar</c> already consumes — a <see cref="DateTime"/> normalised
/// per display type, <see langword="null"/> for Cancel and <see cref="ClearSentinel"/> for Clear (the same
/// <c>DateTime.UnixEpoch.AddMilliseconds(-1)</c> value that dialog uses), and it is shown modally, so
/// <c>VDate.StartCalendar</c> can be pointed at <c>new Calendar(frame, title, value, displayType)</c> without any change to
/// its result mapping. <b>This class does not edit <c>VDate.cs</c></b> (outside the scope of the port wave); the substitution
/// is documented there and the mapping is identical, so both paths remain consistent.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>CDialog</c> → <see cref="CDialog"/>; <c>Frame</c> → <see cref="Form"/>;
/// <c>setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE)</c> has no counterpart to set (a WinForms form is disposed when it
/// closes, as <see cref="CDialog"/> documents). <c>processWindowEvent(WINDOW_OPENED)</c> → the
/// <see cref="Form.OnShown"/> override, which is the WinForms "the window was opened" notification.</item>
/// <item><c>BorderLayout</c>/<c>GridLayout</c>/<c>GridBagLayout</c> are values without a WinForms counterpart, so the Java
/// layout fields (<c>mainLayout</c>, <c>dayLayout</c>, <c>monthLayout</c>, <c>timeLayout</c>) are not kept: the arrangement is
/// docking (month row on top, day grid in the centre, time row at the bottom) plus the port-only
/// <see cref="TableLayoutPanel"/>s that reproduce the Java grids (7×7 for the day/weekday grid, one row of four for the
/// month/year selector). <c>GridBagConstraints</c> anchors/weights have no counterpart; the stretchy Java columns become
/// proportional column styles. <c>Insets</c> → <see cref="Padding"/>, and because Java's <c>Insets(top,left,bottom,right)</c>
/// and WinForms' <c>Padding(left,top,right,bottom)</c> order the four values differently, each padding below names its Java
/// original. <c>pack()</c> has no counterpart, so the client area is sized explicitly.</item>
/// <item><c>JButton</c> → the ported <see cref="CButton"/>; <c>setBorder(BorderFactory.createEmptyBorder())</c> →
/// <see cref="CButton.SetBorder"/>, <c>setMargin(Insets)</c> → <see cref="Control.Padding"/>,
/// <c>setFocusPainted(false)</c> and <c>putClientProperty("Plastic.is3D", FALSE)</c> → a flat button style without a bevel
/// (WinForms always draws a focus cue; the flat style is the closest documented equivalent).
/// <c>Env.getImageIcon("Parent16.gif"/"Detail16.gif"/"Ok16.gif")</c> → the <see cref="AIcon"/> glyphs
/// <see cref="AIcon.Previous"/>/<see cref="AIcon.Next"/>/<see cref="AIcon.Ok"/> (the port ships no GIF resources).</item>
/// <item><c>JLabel</c> → the ported <see cref="CLabel"/> (its <c>setOpaque(true)</c> is the background colour it is given,
/// as <c>createWeekday</c> needs); <c>JCheckBox</c> → the ported <see cref="CCheckBox"/>.</item>
/// <item><c>JComboBox</c> → the ported <see cref="CComboBox"/>; <c>addItem</c> → <see cref="CComboBox.AddElement"/>,
/// <c>getItemCount</c> → <see cref="CComboBox.GetItemCount"/>, <c>setSelectedIndex</c>/<c>getSelectedIndex</c> →
/// <see cref="ComboBox.SelectedIndex"/>. <c>AutoCompletion.enable(fHour)</c> → <see cref="AutoCompletion.Enable(CComboBox)"/>.</item>
/// <item><c>JSpinner</c> (and <c>SpinnerNumberModel</c>/<c>NumberEditor</c>) → <see cref="NumericUpDown"/>, the WinForms spin
/// box: the year spinner becomes a numeric box with Java's 1900..3000 range and step 1, and the minute spinner becomes the
/// port-only <see cref="MinuteSpinner"/>, which applies <see cref="MinuteModel"/>'s snapping in its
/// <see cref="UpDownBase.UpButton"/>/<see cref="UpDownBase.DownButton"/> overrides — Java's model returns a snapped value only
/// when the spinner buttons are used, and that is exactly what the overrides do (typing any minute still works).
/// Java's <c>NumberEditor(cYear, "0000")</c> four-digit padding has no <see cref="NumericUpDown"/> counterpart (it formats the
/// value, there is no per-control format string), a cosmetic gap documented here. <c>JSpinner</c> ignores
/// <c>KeyListener</c>s in Java, which is why Java attaches the key listener to the spinner's editor text field; the port
/// attaches <see cref="Control.KeyUp"/> to the numeric box itself, which is the same surface.</item>
/// <item><c>ChangeListener</c> → <see cref="StateChanged"/>; a WinForms change event carries no source, so the control is
/// passed as the parameter (Java's <c>e.getSource() == fMinute</c> test becomes a reference comparison).
/// <c>ActionListener</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>, the listener dialect of the ported
/// dialogs, so Java's <c>e.getSource() == bOK/bBack/bNext/cbPM</c> and <c>instanceof JButton</c> chain is preserved verbatim.
/// <c>MouseListener</c> → <see cref="MouseClicked"/>/<see cref="MousePressed"/>/<see cref="MouseEntered"/>/
/// <see cref="MouseExited"/>/<see cref="MouseReleased"/> (the first one hides the inherited empty <see cref="CDialog"/>
/// method, as Java overrides it); <c>getClickCount() == 2</c> → <see cref="MouseEventArgs.Clicks"/>.
/// <c>KeyListener</c> → <see cref="KeyPressed"/>/<see cref="KeyTyped"/>/<see cref="KeyReleased"/> wired to the dialog's
/// <see cref="Control.KeyUp"/> with <see cref="Form.KeyPreview"/> on (Java's <c>this.addKeyListener(this)</c>), so one handler
/// sees every key of the dialog. Java also attaches key listeners to the day buttons, the hour combo, the minute spinner and
/// the PM box; in WinForms those events would reach both the control and the previewing dialog and dispatch the same key
/// twice, so the dialog-level handler is the single dispatch point and Java's <c>e.getSource() instanceof JButton</c> test
/// becomes "the focused control is one of the day buttons" (<see cref="Container.ActiveControl"/>).
/// <c>KeyEvent.VK_ENTER/ESCAPE/PAGE_UP/PAGE_DOWN/LEFT/RIGHT/UP/DOWN</c> map to the <see cref="Keys"/> values.</item>
/// <item><c>java.util.Calendar</c> → a <see cref="DateTime"/> field with lenient arithmetic:
/// <c>Calendar.set(y,m,d,h,min,0)</c> (lenient, so a day beyond the month rolls over) is the private
/// <see cref="CreateCalendarValue"/> (it starts from the first of the month and adds the day offset — the same roll-over),
/// <c>Calendar.add(DAY_OF_YEAR, offset)</c> is <see cref="DateTime.AddDays"/>, and
/// <c>Calendar.getActualMaximum(DATE)</c> is <see cref="DateTime.DaysInMonth"/>. The Thai-date bug fix (BUG:3075946KTU) is
/// kept: the calendar is created from the login language's locale, which for the port means the
/// <see cref="CultureInfo"/> of the <see cref="Language"/>, and its <see cref="CultureInfo.Calendar"/> is used implicitly by
/// <see cref="DateTime"/>'s Gregorian arithmetic — a non-Gregorian login calendar (Thai Buddhist) is therefore <b>not</b>
/// reproduced; that is the one fidelity gap of the ported date arithmetic and is reported rather than hidden.</item>
/// <item><c>DateFormat.getDateInstance(LONG, loc)</c>/<c>getTimeInstance(SHORT, loc)</c> and
/// <c>DateFormatSymbols</c> are not ported: the month names, the abbreviated weekdays, the AM/PM strings and the "is there an
/// AM/PM marker" test come from the culture's <see cref="DateTimeFormatInfo"/> (the ported
/// <see cref="SimpleDateFormat"/> carries no symbol table) — <see cref="DateTimeFormatInfo.MonthNames"/>,
/// <see cref="DateTimeFormatInfo.AbbreviatedDayNames"/> and <see cref="DateTimeFormatInfo.PMDesignator"/>, with Java's
/// <c>SimpleDateFormat.toPattern().indexOf('a')</c> becoming a search for the .NET half-day pattern character <c>t</c> in
/// <see cref="DateTimeFormatInfo.ShortTimePattern"/>. <c>Calendar.getFirstDayOfWeek()</c> →
/// <see cref="DateTimeFormatInfo.FirstDayOfWeek"/> shifted to Java's 1..7 (Sunday = 1) numbering.</item>
/// <item><c>TimeZone.getDisplayName(inDaylightTime, SHORT)</c> → <see cref="TimeZoneInfo.StandardName"/>/
/// <see cref="TimeZoneInfo.DaylightName"/>: .NET has no short time-zone abbreviation, so the label shows the standard or
/// daylight name instead — a documented cosmetic difference.</item>
/// <item><c>System.currentTimeMillis()</c> (the double-click window) → <see cref="Environment.TickCount64"/>; the 1000 ms
/// window is unchanged.</item>
/// <item><c>dispose()</c> → <see cref="Control.Dispose()"/> (the Java dialog disposed itself on OK, Cancel, Clear, a double
/// click and the ENTER/ESC keys, and the port does the same).</item>
/// <item><c>System.out.println</c> debug output in <c>keyReleased</c> is not carried over (it is console noise, not
/// behaviour); <c>log.info</c>/<c>log.log(SEVERE, …)</c> become <see cref="CLogger"/> calls.</item>
/// <item><c>m_calendar</c> is a value type, so the field cannot be <see langword="null"/>; the initializer is "now", which is
/// what <c>loadData</c> would set for a <see langword="null"/> start value anyway.</item>
/// </list>
/// </remarks>
public class Calendar : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>; hidden from the base <see cref="CDialog"/> constant, as in
    /// Java, where each class declares its own).</summary>
    public new const long SerialVersionUid = 6482995795697809468L;

    /// <summary>
    /// The "clear" sentinel, Java's <c>new Timestamp(-1)</c>: the epoch minus one millisecond. <c>VDate.StartCalendar</c>
    /// maps exactly this value to a cleared field, so the port keeps it as the public contract of
    /// <see cref="GetTimestamp"/>, and the ported <c>VDate</c>'s private sentinel has the same value.
    /// </summary>
    public static readonly DateTime ClearSentinel = DateTime.UnixEpoch.AddMilliseconds(-1);

    /// <summary>Zero insets (Java <c>ZERO_INSETS</c>), used as the empty button padding.</summary>
    private static readonly Padding ZERO_INSETS = Padding.Empty;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Calendar));

    /// <summary>The display type (Java <c>m_displayType</c>): <see cref="DisplayType.Date"/>,
    /// <see cref="DisplayType.DateTime"/> or <see cref="DisplayType.Time"/>.</summary>
    private readonly int m_displayType;

    /// <summary>
    /// The date/time being edited (Java <c>m_calendar</c>, a <c>java.util.Calendar</c>; the Thai-date fix BUG:3075946KTU
    /// keeps the locale-based calendar instead of a <c>GregorianCalendar</c>). A <see cref="DateTime"/> is a value, so it is
    /// initialized to "now" — the value a <see langword="null"/> start would produce in <see cref="LoadData"/> anyway.
    /// </summary>
    private DateTime m_calendar = DateTime.Now;

    /// <summary>Whether the time format has an AM/PM marker (Java <c>m_hasAM_PM</c>, the KTU fix).</summary>
    private bool m_hasAM_PM;

    /// <summary>The 42 day buttons (Java <c>m_days</c>).</summary>
    private CButton[]? m_days;

    /// <summary>The button of the current day (Java <c>m_today</c>).</summary>
    private CButton? m_today;

    /// <summary>The first day of the week, Java numbering 1 = Sunday (Java <c>m_firstDay</c>).</summary>
    private int m_firstDay;

    /// <summary>The selected day (Java <c>m_currentDay</c>).</summary>
    private int m_currentDay;

    /// <summary>The selected month, 1-based (Java <c>m_currentMonth</c>).</summary>
    private int m_currentMonth;

    /// <summary>The selected year (Java <c>m_currentYear</c>).</summary>
    private int m_currentYear;

    /// <summary>The selected hour, 0..23 (Java <c>m_current24Hour</c>).</summary>
    private int m_current24Hour;

    /// <summary>The selected minute (Java <c>m_currentMinute</c>).</summary>
    private int m_currentMinute;

    /// <summary>Whether the UI is being updated from the model, so the listeners must not react (Java <c>m_setting</c>).</summary>
    private bool m_setting = true;

    /// <summary>Abort = ignore the value (Java <c>m_abort</c>).</summary>
    private bool m_abort = true;

    /// <summary>Cancel = set <see langword="null"/> (Java <c>m_cancel</c>).</summary>
    private bool m_cancel;

    /// <summary>Clear = set the <see cref="ClearSentinel"/> (Java <c>m_clear</c>).</summary>
    private bool m_clear;

    /// <summary>The time of the last day click, for the one-second double-click window (Java <c>m_lastClick</c>).</summary>
    private long m_lastClick = Environment.TickCount64;

    /// <summary>The day of the last click (Java <c>m_lastDay</c>).</summary>
    private int m_lastDay = -1;

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The month/year panel (Java <c>monthPanel</c>).</summary>
    private readonly CPanel monthPanel = new();

    /// <summary>The month combo (Java <c>cMonth</c>).</summary>
    private readonly CComboBox cMonth = new();

    /// <summary>The year spinner (Java <c>cYear</c>; a <c>JSpinner</c> with <c>SpinnerNumberModel(2000, 1900, 3000, 1)</c>).</summary>
    private readonly NumericUpDown cYear = new()
    {
        Minimum = 1900,
        Maximum = 3000,
        Increment = 1,
        Value = 2000,
    };

    /// <summary>The day panel (Java <c>dayPanel</c>).</summary>
    private readonly CPanel dayPanel = new();

    /// <summary>The day panel's 7×7 grid — the ported <c>GridLayout(7, 7)</c> of Java's <c>dayLayout</c>.</summary>
    private readonly CPanel dayGrid = new();

    /// <summary>The ported layout of the day grid (Java <c>dayLayout</c>).</summary>
    private readonly Compiere.Swing.Layout.GridLayout dayLayout = new(7, 7);

    /// <summary>The next-month button (Java <c>bNext</c>).</summary>
    private readonly CButton bNext = new();

    /// <summary>The previous-month button (Java <c>bBack</c>).</summary>
    private readonly CButton bBack = new();

    /// <summary>The time panel (Java <c>timePanel</c>).</summary>
    private readonly CPanel timePanel = new();

    /// <summary>The hour combo (Java <c>fHour</c>, created from <c>getHours()</c>).</summary>
    private readonly CComboBox fHour;

    /// <summary>The time separator label (Java <c>lTimeSep</c>).</summary>
    private readonly CLabel lTimeSep = new();

    /// <summary>The minute spinner with the 5-minute snap model (Java <c>fMinute</c> with <c>new MinuteModel(5)</c>).</summary>
    private readonly MinuteSpinner fMinute = new(new MinuteModel(5));

    /// <summary>The PM check box (Java <c>cbPM</c>).</summary>
    private readonly CCheckBox cbPM = new();

    /// <summary>The time-zone label (Java <c>lTZ</c>).</summary>
    private readonly CLabel lTZ = new();

    /// <summary>The OK button (Java <c>bOK</c>).</summary>
    private readonly CButton bOK = new();

    /// <summary>Whether the user changed the time (Java <c>userTime</c>).</summary>
    private bool userTime = true;

    /// <summary>Creates the date calendar (Java <c>Calendar(Frame)</c>).</summary>
    /// <param name="frame">the owner frame.</param>
    public Calendar(Form? frame)
        : this(frame, Msg.GetMsg(Env.GetCtx(), "Calendar"), null, DisplayType.Date)
    {
    }

    /// <summary>Creates the calendar/time dialog (Java <c>Calendar(Frame, String, Timestamp, int)</c>).</summary>
    /// <param name="frame">the owner frame.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="startTS">the date/time to start with, or <see langword="null"/> for "now".</param>
    /// <param name="displayType">the display type (<see cref="DisplayType.Date"/>, <see cref="DisplayType.DateTime"/> or
    /// <see cref="DisplayType.Time"/>).</param>
    public Calendar(Form? frame, string? title, DateTime? startTS, int displayType)
        : base(frame, title, true)
    {
        Log.Info(startTS is null
            ? "null"
            : startTS.Value.ToString(CultureInfo.InvariantCulture) + " - DT=" + displayType);
        m_displayType = displayType;
        //
        //	Java: the fields are created before jbInit; fHour is built from getHours().
        fHour = new CComboBox(GetHours());
        try
        {
            JbInit();
            //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE) — a WinForms form is disposed when it closes.
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "Calendar", ex);
        }

        //
        LoadData(startTS);
    }

    /// <summary>Static layout (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        //	Java: this.addKeyListener(this) — with KeyPreview the dialog sees the key events of its controls.
        KeyPreview = true;
        KeyUp += OnDialogKeyUp;

        //	Java (Calendar.java:181-190): mainPanel is a BorderLayout(2,2) — monthPanel NORTH, dayPanel CENTER, timePanel SOUTH; the day
        //	panel is a GridLayout(7,7) and the month panel a GridBagLayout. The port uses the ported managers for all of them.
        //	Java: mainPanel.setBorder(EmptyBorder(4,4,4,2)).
        mainPanel.Padding = new Padding(4, 4, 2, 4);
        mainPanel.Dock = DockStyle.Fill;
        Controls.Add(mainPanel);
        var mainLayout = new Compiere.Swing.Layout.BorderLayout(2, 2);
        mainPanel.SetLayout(mainLayout);

        //	*** Day panel (Java BorderLayout.CENTER) ***
        dayPanel.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        dayGrid.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        dayGrid.SetLayout(dayLayout);
        dayPanel.SetLayout(new Compiere.Swing.Layout.BorderLayout());
        ((Compiere.Swing.Layout.BorderLayout)dayPanel.GetLayout()!).Add(dayPanel, dayGrid, Compiere.Swing.Layout.BorderLayout.CENTER);
        mainLayout.Add(mainPanel, dayPanel, Compiere.Swing.Layout.BorderLayout.CENTER);

        //	*** Month panel (Java BorderLayout.NORTH) ***
        //	Java: monthPanel.setBorder(EmptyBorder(3,0,3,0)); monthPanel.setLayout(monthLayout) — a GridBagLayout.
        monthPanel.Padding = new Padding(0, 3, 0, 3);
        var monthGrid = new Compiere.Swing.Layout.GridBagLayout();
        monthPanel.SetLayout(monthGrid);
        mainLayout.Add(mainPanel, monthPanel, Compiere.Swing.Layout.BorderLayout.NORTH);

        //	Java GridBagConstraints: bBack at (0,0) EAST, cMonth at (1,0) CENTER HORIZONTAL, bNext at (2,0) WEST,
        //	cYear at (3,0) SOUTHEAST HORIZONTAL.
        bBack.Image = AIcon.GetIcon(AIcon.Previous, 16);	//	Java: Env.getImageIcon("Parent16.gif").
        bBack.Padding = Padding.Empty;			//	Java: setMargin(new Insets(0,0,0,0)).
        bBack.Click += OnMonthBackClick;
        monthGrid.Add(monthPanel, bBack, new Compiere.Swing.Layout.GridBagConstraints(0, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE, Padding.Empty, 0, 0));

        cMonth.Dock = DockStyle.Fill;
        cMonth.SelectedIndexChanged += OnMonthSelectionChanged;
        monthGrid.Add(monthPanel, cMonth, new Compiere.Swing.Layout.GridBagConstraints(1, 0, 1, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL, Padding.Empty, 0, 0));

        bNext.Image = AIcon.GetIcon(AIcon.Next, 16);	//	Java: Env.getImageIcon("Detail16.gif").
        bNext.Padding = Padding.Empty;
        bNext.Click += OnMonthNextClick;
        monthGrid.Add(monthPanel, bNext, new Compiere.Swing.Layout.GridBagConstraints(2, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE, Padding.Empty, 0, 0));

        cYear.Dock = DockStyle.Fill;
        cYear.ValueChanged += OnYearValueChanged;
        monthGrid.Add(monthPanel, cYear, new Compiere.Swing.Layout.GridBagConstraints(3, 0, 1, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.SOUTHEAST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL, Padding.Empty, 0, 0));

        //	*** Time panel (Java BorderLayout.SOUTH) ***
        //	Java: timePanel.setLayout(timeLayout) — a GridBagLayout whose cells hold hour, separator, minute, PM, time zone and OK.
        var timeFlow = new Compiere.Swing.Layout.MigLayout(string.Empty, null, null);
        timePanel.SetLayout(timeFlow);
        mainLayout.Add(mainPanel, timePanel, Compiere.Swing.Layout.BorderLayout.SOUTH);

        //	Java GridBagConstraints for the time row: hour, separator, minute, PM, time zone, OK.
        fHour.Width = 48;			//	Java: the combo's preferred width
        timeFlow.Add(timePanel, fHour);

        lTimeSep.Text = " : ";			//	Java: lTimeSep.setText(" : ")
        lTimeSep.TextAlign = ContentAlignment.MiddleCenter;
        lTimeSep.Margin = new Padding(0, 4, 0, 0);
        timeFlow.Add(timePanel, lTimeSep);

        fMinute.Width = 48;			//	Java: the spinner's preferred width
        fMinute.ValueChanged += OnMinuteValueChanged;
        timeFlow.Add(timePanel, fMinute);

        cbPM.Margin = new Padding(5, 4, 0, 0);
        cbPM.Click += OnPmClick;		//	Java: cbPM.addActionListener(this) fires on user interaction only.
        timeFlow.Add(timePanel, cbPM);

        lTZ.Margin = new Padding(4, 4, 0, 0);
        timeFlow.Add(timePanel, lTZ);

        bOK.Image = AIcon.GetIcon(AIcon.Ok, 16);	//	Java: Env.getImageIcon("Ok16.gif").
        bOK.Padding = new Padding(1, 0, 1, 0);	//	Java: setMargin(new Insets(0,1,0,1)).
        bOK.Margin = new Padding(6, 0, 2, 0);
        bOK.Click += OnOkClick;
        timeFlow.Add(timePanel, bOK);

        //	Java: AutoCompletion.enable(fHour).
        AutoCompletion.Enable(fHour);

        //	Java: pack() — a WinForms dialog has no preferred-size pass, so it is sized explicitly from the 7×7 grid.
        ClientSize = new Size(280, 300);
        PerformLayout();
    }

    /// <summary>
    /// Focuses the hour combo or the current day when the dialog opens (Java <c>processWindowEvent</c> on
    /// <c>WINDOW_OPENED</c>).
    /// </summary>
    /// <param name="e">the event arguments.</param>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (m_displayType == DisplayType.Time)
        {
            fHour.Focus();
        }
        else if (m_today is not null)
        {
            m_today.Focus();
        }
    }

    /// <summary>
    /// Loads the data: years, month names, day names and the current day/time (Java <c>loadData</c>).
    /// </summary>
    /// <param name="startTS">the date/time to start with, or <see langword="null"/> for "now".</param>
    private void LoadData(DateTime? startTS)
    {
        //	BUG:3075946KTU — the calendar of the login language's locale (see the type remarks for the non-Gregorian gap).
        var culture = Language.GetLoginLanguage().GetLocale();

        m_calendar = startTS ?? DateTime.Now;
        //	[ 1948445 ] Time field problem on daylight — Java's Calendar.set(1970, 1, 1) is 1 February 1970 (month is
        //	zero-based); kept for parity, invisible because the date panels are hidden and a Time value is normalised to
        //	1970-01-01 by getTimestamp.
        if (m_displayType == DisplayType.Time)
        {
            m_calendar = new DateTime(1970, 2, 1, m_calendar.Hour, m_calendar.Minute, 0);
        }

        m_firstDay = ((int)culture.DateTimeFormat.FirstDayOfWeek) + 1;
        //
        //	SimpleDateFormat formatDate = DateFormat.getDateInstance(LONG, loc) and the SHORT time format; only the
        //	AM/PM marker and the symbol tables are used (see the type remarks).
        m_hasAM_PM = culture.DateTimeFormat.ShortTimePattern.Contains('t', StringComparison.Ordinal);
        if (m_hasAM_PM)
        {
            cbPM.Text = culture.DateTimeFormat.PMDesignator;
        }
        else
        {
            cbPM.Visible = false;
        }

        //	Years
        m_currentYear = m_calendar.Year;
        //	Java: cYear.setEditor(new JSpinner.NumberEditor(cYear, "0000")) — no format counterpart (see the type remarks).
        cYear.Value = Math.Clamp(m_currentYear, (int)cYear.Minimum, (int)cYear.Maximum);

        //	Months	-> 0=Jan 12=_
        var months = culture.DateTimeFormat.MonthNames;
        for (var i = 0; i < months.Length; i++)
        {
            var p = new KeyNamePair(i + 1, months[i]);
            if (months[i].Length > 0)
            {
                cMonth.AddElement(p);
            }
        }

        m_currentMonth = m_calendar.Month;	//	Java: get(MONTH)+1 (Jan=0)
        cMonth.SelectedIndex = m_currentMonth - 1;

        //	Week Days	-> 0=_  1=Su  .. 7=Sa
        for (var i = m_firstDay; i < 7 + m_firstDay; i++)
        {
            var index = i > 7 ? i - 7 : i;
            AddToDayGrid(CreateWeekday(GetShortWeekday(culture, index)));
        }

        //	Days
        m_days = new CButton[6 * 7];
        m_currentDay = m_calendar.Day;
        for (var i = 0; i < 6; i++)		//	six weeks a month maximum
        {
            for (var j = 0; j < 7; j++)	//	seven days
            {
                var index = (i * 7) + j;
                m_days[index] = CreateDay();
                AddToDayGrid(m_days[index]);
            }
        }

        //	Today button
        m_days[^1].BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary3();
        m_days[^1].Text = "*";
        m_days[^1].ToolTipText = Msg.GetMsg(Env.GetCtx(), "Today");
        //	Cancel
        m_days[^2].BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary3();
        m_days[^2].Text = "x";
        m_days[^2].ToolTipText = Msg.GetMsg(Env.GetCtx(), "Cancel");
        //	Clear
        m_days[^3].BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary3();
        m_days[^3].Text = Msg.GetMsg(Env.GetCtx(), "Key_Clear");
        m_days[^3].ToolTipText = Msg.GetMsg(Env.GetCtx(), "Clear");

        //	Date/Time
        m_current24Hour = m_calendar.Hour;
        m_currentMinute = m_calendar.Minute;

        //	What to show
        timePanel.Visible = m_displayType is DisplayType.DateTime or DisplayType.Time;
        monthPanel.Visible = m_displayType != DisplayType.Time;
        dayPanel.Visible = m_displayType != DisplayType.Time;

        //	update UI from m_current...
        m_setting = false;
        SetCalendar();
        userTime = false;
    }

    /// <summary>
    /// Returns the abbreviated weekday for a Java weekday index (1 = Sunday, 7 = Saturday; 0 is blank), the counterpart of
    /// <c>DateFormatSymbols.getShortWeekdays()</c> (Java <c>getDateFormatSymbols().getShortWeekdays()</c>).
    /// </summary>
    /// <param name="culture">the login culture.</param>
    /// <param name="javaIndex">the Java weekday index.</param>
    /// <returns>the abbreviated name.</returns>
    private static string GetShortWeekday(CultureInfo culture, int javaIndex)
        => javaIndex <= 0 || javaIndex > 7 ? string.Empty : culture.DateTimeFormat.AbbreviatedDayNames[javaIndex - 1];

    /// <summary>Adds a control to the next free cell of the day grid (Java's <c>GridLayout</c> flow).</summary>
    /// <param name="control">the control.</param>
    private void AddToDayGrid(Control control)
    {
        //	Java: dayPanel/GridLayout(7,7) adds the components in flow order; the ported GridLayout does the same.
        dayLayout.Add(dayGrid, control);
    }

    /// <summary>Creates a weekday label (Java <c>createWeekday</c>).</summary>
    /// <param name="title">the weekday title.</param>
    /// <returns>the label.</returns>
    private CLabel CreateWeekday(string title)
    {
        var label = new CLabel(title);
        label.TextAlign = ContentAlignment.MiddleCenter;
        label.TabStop = false;			//	Java: setRequestFocusEnabled(false)
        label.BackColor = AdempierePLAF.GetPrimary1();	//	Java: setBackground(getPrimary1()) + setOpaque(true)
        label.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        return label;
    }

    /// <summary>Creates a day button (Java <c>createDay</c>).</summary>
    /// <returns>the button.</returns>
    private CButton CreateDay()
    {
        var button = new CButton();
        button.SetBorder(BorderFactory.CreateEmptyBorder());	//	Java: setBorder(createEmptyBorder())
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.Padding = ZERO_INSETS;				//	Java: setMargin(ZERO_INSETS)
        button.Click += (_, _) => ActionPerformed(null, button);
        button.MouseClick += OnDayMouseClick;
        //	Java: setFocusPainted(false) + putClientProperty("Plastic.is3D", FALSE) — the flat, bevel-free look.
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    /// <summary>
    /// Returns the hour choices: 1..12 with a leading blank or 0..23, and re-detects the AM/PM marker
    /// (Java <c>getHours</c>).
    /// </summary>
    /// <returns>the hour labels.</returns>
    private object?[] GetHours()
    {
        var culture = Language.GetLoginLanguage().GetLocale();
        //	Java: formatTime.toPattern().indexOf('a') != -1 — .NET's half-day pattern character is 't'.
        m_hasAM_PM = culture.DateTimeFormat.ShortTimePattern.Contains('t', StringComparison.Ordinal);
        //
        var retValue = new object?[m_hasAM_PM ? 12 : 24];
        if (m_hasAM_PM)
        {
            retValue[0] = "12";
            for (var i = 1; i < 10; i++)
            {
                retValue[i] = " " + i.ToString(CultureInfo.InvariantCulture);
            }

            for (var i = 10; i < 12; i++)
            {
                retValue[i] = i.ToString(CultureInfo.InvariantCulture);
            }
        }
        else
        {
            for (var i = 0; i < 10; i++)
            {
                retValue[i] = "0" + i.ToString(CultureInfo.InvariantCulture);
            }

            for (var i = 10; i < 24; i++)
            {
                retValue[i] = i.ToString(CultureInfo.InvariantCulture);
            }
        }

        return retValue;
    }

    /// <summary>
    /// Sets the calendar from the <c>m_current…</c> fields and updates the UI (Java <c>setCalendar</c>).
    /// </summary>
    private void SetCalendar()
    {
        if (m_setting)
        {
            return;
        }

        //  --- Set Month &amp; Year
        m_setting = true;
        cMonth.SelectedIndex = m_currentMonth - 1;
        cYear.Value = Math.Clamp(m_currentYear, (int)cYear.Minimum, (int)cYear.Maximum);
        m_setting = false;

        //  --- Set Day
        //	what is the first day in the selected month?
        var dayOne = (int)new DateTime(m_currentYear, m_currentMonth, 1).DayOfWeek + 1;	//	Java: get(DAY_OF_WEEK), 1=Sunday
        var lastDate = DateTime.DaysInMonth(m_currentYear, m_currentMonth);
        //	convert to index
        dayOne -= m_firstDay;
        if (dayOne < 0)
        {
            dayOne += 7;
        }

        lastDate += dayOne - 1;
        var days = m_days;
        if (days is null)
        {
            return;
        }

        //	for all buttons but the last
        var curDay = 1;
        for (var i = 0; i < days.Length - 3; i++)
        {
            if (i >= dayOne && i <= lastDate)
            {
                if (m_currentDay == curDay)
                {
                    days[i].BackColor = global::Adempiere.Plaf.AdempierePLAF.GetPrimary1();
                    days[i].ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
                    m_today = days[i];
                    m_today.Focus();
                }
                else
                {
                    days[i].BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
                    days[i].ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
                }

                days[i].Text = (curDay++).ToString(CultureInfo.InvariantCulture);
                days[i].SetReadWrite(true);
            }
            else
            {
                days[i].Text = string.Empty;
                days[i].SetReadWrite(false);
                days[i].BackColor = AdempierePLAF.GetFieldBackground_Inactive();
            }
        }

        if (!userTime)
        {
            m_current24Hour = 0;
            m_currentMinute = 0;
        }

        //	Set Hour
        var pm = m_current24Hour > 11;
        var index = m_current24Hour;
        if (pm && m_hasAM_PM)
        {
            index -= 12;
        }

        if (index < 0 || index >= fHour.GetItemCount())
        {
            index = 0;
        }

        fHour.SelectedIndex = index;
        //	Set Minute
        var m = m_currentMinute;
        fMinute.Value = Math.Clamp(m, (int)fMinute.Minimum, (int)fMinute.Maximum);
        //	Set PM
        cbPM.Checked = pm;
        //	Set TZ
        var tz = TimeZoneInfo.Local;
        lTZ.Text = tz.IsDaylightSavingTime(m_calendar) ? tz.DaylightName : tz.StandardName;

        //	Update Calendar
        m_calendar = CreateCalendarValue(m_currentYear, m_currentMonth, m_currentDay,
            m_current24Hour, m_currentMinute);
    }

    /// <summary>
    /// Sets the current time from the UI (Java <c>setTime</c>): reads the hour combo, the PM box and the minute spinner.
    /// </summary>
    private void SetTime()
    {
        //	Hour
        var h = fHour.SelectedIndex;
        if (h != m_current24Hour)
        {
            userTime = true;
        }

        m_current24Hour = h;
        if (m_hasAM_PM && cbPM.Checked)
        {
            m_current24Hour += 12;
        }

        if (m_current24Hour is < 0 or > 23)
        {
            m_current24Hour = 0;
        }

        //	Minute
        var ii = (int)fMinute.Value;
        if (m_currentMinute != ii)
        {
            userTime = true;
        }

        m_currentMinute = ii;
        if (m_currentMinute is < 0 or > 59)
        {
            m_currentMinute = 0;
        }
    }

    /// <summary>
    /// Returns the selected date/time, normalised per display type (Java <c>getTimestamp</c>).
    /// </summary>
    /// <returns><see langword="null"/> when the dialog was cancelled, <see cref="ClearSentinel"/> when Clear was pressed,
    /// otherwise the value: date-only for <see cref="DisplayType.Date"/>, time-of-day on 1970-01-01 for
    /// <see cref="DisplayType.Time"/> and a second-truncated date-time otherwise.</returns>
    public DateTime? GetTimestamp()
    {
        //	Set Calendar
        m_calendar = CreateCalendarValue(m_currentYear, m_currentMonth, m_currentDay,
            m_current24Hour, m_currentMinute);

        //	Return value
        if (m_abort || m_cancel)
        {
            if (m_clear)
            {
                //	Java: new Timestamp(-1) — 1970-01-01 04:59:59.999 in the default zone.
                return ClearSentinel;
            }

            return null;
        }

        var time = m_calendar;
        if (m_displayType == DisplayType.Date)
        {
            //	Java: new java.sql.Date(time).getTime().
            time = time.Date;
        }
        else if (m_displayType == DisplayType.Time)
        {
            //	Java: new Time(time).getTime() — based on 1970-01-01.
            time = new DateTime(1970, 1, 1, time.Hour, time.Minute, 0);
        }

        return time;
    }

    /// <summary>Whether the dialog was cancelled (Java <c>isCancel</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsCancel() => m_cancel;

    /// <summary>Whether the Clear button was pressed (Java <c>isClear</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsClear() => m_clear;

    /// <summary>
    /// Handles the month/year selector, the date buttons and the OK button (Java <c>actionPerformed</c>). Double clicking a
    /// date closes the dialog.
    /// </summary>
    /// <param name="actionCommand">the action command (unused: Java switches on the source only).</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        _ = actionCommand;
        if (m_setting)
        {
            return;
        }

        SetTime();

        if (ReferenceEquals(source, bOK))
        {
            m_abort = false;
            Dispose();
            return;
        }

        if (ReferenceEquals(source, bBack))
        {
            if (--m_currentMonth < 1)
            {
                m_currentMonth = 12;
                m_currentYear--;
            }

            m_lastDay = -1;
        }
        else if (ReferenceEquals(source, bNext))
        {
            if (++m_currentMonth > 12)
            {
                m_currentMonth = 1;
                m_currentYear++;
            }

            m_lastDay = -1;
        }
        else if (source is CButton b)
        {
            var text = b.Text;
            //	Today - Set to today's date
            if (text == "*")
            {
                m_calendar = DateTime.Now;
                m_currentDay = m_calendar.Day;
                m_currentMonth = m_calendar.Month;
                m_currentYear = m_calendar.Year;
                m_current24Hour = m_calendar.Hour;
                m_currentMinute = m_calendar.Minute;
            }
            //	Cancel
            else if (text == "x")
            {
                m_cancel = true;
                Dispose();
                return;
            }
            //	Clear
            else if (text == Msg.GetMsg(Env.GetCtx(), "Key_Clear"))
            {
                m_clear = true;
                Dispose();
                return;
            }
            //	we have a day
            else if (text.Length > 0)
            {
                m_currentDay = int.Parse(text, CultureInfo.InvariantCulture);
                var currentClick = Environment.TickCount64;
                if (m_currentDay == m_lastDay && currentClick - m_lastClick < 1000)	//	double click 1 second
                {
                    m_abort = false;
                    Dispose();
                    return;
                }

                m_lastClick = currentClick;
                m_lastDay = m_currentDay;
            }
        }
        else if (ReferenceEquals(source, cbPM))
        {
            SetTime();
            m_lastDay = -1;
        }
        else
        {
            //	Set Month — Java: cMonth.getSelectedIndex()+1.
            var index = cMonth.SelectedIndex;
            m_currentMonth = index < 0 ? 1 : index + 1;
            m_lastDay = -1;
        }

        SetCalendar();
    }

    /// <summary>
    /// Handles a change of the year spinner or the minute spinner (Java <c>stateChanged</c>).
    /// </summary>
    /// <param name="source">the spinner that raised the change (WinForms change events carry no source).</param>
    public void StateChanged(Control? source)
    {
        if (m_setting)
        {
            return;
        }

        //	Set Minute
        if (ReferenceEquals(source, fMinute))
        {
            SetTime();
            return;
        }

        //	Set Year
        m_currentYear = (int)cYear.Value;
        m_lastDay = -1;
        SetCalendar();
    }

    /// <summary>Handles a double click on a day button: it accepts the value (Java <c>mouseClicked</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public new void MouseClicked(MouseEventArgs e)
    {
        if (e.Clicks == 2)		//	Java: e.getClickCount() == 2
        {
            m_abort = false;
            Dispose();
        }
    }

    /// <summary>Empty, as in Java (Java <c>mousePressed</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public new void MousePressed(MouseEventArgs e) => _ = e;

    /// <summary>Empty, as in Java (Java <c>mouseEntered</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public new void MouseEntered(MouseEventArgs e) => _ = e;

    /// <summary>Empty, as in Java (Java <c>mouseExited</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public new void MouseExited(MouseEventArgs e) => _ = e;

    /// <summary>Empty, as in Java (Java <c>mouseReleased</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public new void MouseReleased(MouseEventArgs e) => _ = e;

    /// <summary>
    /// Handles the key releases of the dialog: ENTER accepts, ESC cancels, and on a focused day button PAGE UP/DOWN change
    /// the month while the arrow keys move by a day (Java <c>keyReleased</c>).
    /// </summary>
    /// <param name="e">the key event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        //	Day Buttons — Java: e.getSource() instanceof JButton.
        if (m_days is not null && ActiveControl is CButton active && Array.IndexOf(m_days, active) >= 0)
        {
            if (e.KeyCode == Keys.PageDown)
            {
                if (++m_currentMonth > 12)
                {
                    m_currentMonth = 1;
                    m_currentYear++;
                }

                SetCalendar();
                return;
            }

            if (e.KeyCode == Keys.PageUp)
            {
                if (--m_currentMonth < 1)
                {
                    m_currentMonth = 12;
                    m_currentYear--;
                }

                SetCalendar();
                return;
            }

            //	Arrows
            var offset = 0;
            if (e.KeyCode == Keys.Right)
            {
                offset = 1;
            }
            else if (e.KeyCode == Keys.Left)
            {
                offset = -1;
            }
            else if (e.KeyCode == Keys.Up)
            {
                offset = -7;
            }
            else if (e.KeyCode == Keys.Down)
            {
                offset = 7;
            }

            if (offset != 0)
            {
                m_calendar = m_calendar.AddDays(offset);	//	Java: add(DAY_OF_YEAR, offset)
                m_currentDay = m_calendar.Day;
                m_currentMonth = m_calendar.Month;
                m_currentYear = m_calendar.Year;
                SetCalendar();
                return;
            }

            //	something else
            ActionPerformed(string.Empty, active);
        }

        //	Pressed Enter anywhere
        if (e.KeyCode == Keys.Enter)
        {
            m_abort = false;
            SetTime();
            Dispose();
            return;
        }

        //	ESC = Cancel - teo_sarca, [ 1660164 ]
        if (e.KeyCode == Keys.Escape)
        {
            m_cancel = true;
            Dispose();
            return;
        }

        //	Modified Hour/Minute
        SetTime();
        m_lastDay = -1;
    }

    /// <summary>Empty, as in Java (Java <c>keyTyped</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyTyped(KeyPressEventArgs e) => _ = e;

    /// <summary>Empty, as in Java (Java <c>keyPressed</c>).</summary>
    /// <param name="e">the key event.</param>
    public void KeyPressed(KeyEventArgs e) => _ = e;

    /// <summary>
    /// Builds a calendar value, reproducing the lenient <c>java.util.Calendar.set(year, month, day, hour, minute, 0)</c>:
    /// a day beyond the month rolls into the next month (and a day below 1 into the previous one).
    /// </summary>
    /// <param name="year">the year.</param>
    /// <param name="month">the month, 1-based.</param>
    /// <param name="day">the day, 1-based.</param>
    /// <param name="hour">the hour, 0..23.</param>
    /// <param name="minute">the minute.</param>
    /// <returns>the value, with seconds and milliseconds zero.</returns>
    private static DateTime CreateCalendarValue(int year, int month, int day, int hour, int minute)
    {
        var value = new DateTime(Math.Clamp(year, 1, 9999), Math.Clamp(month, 1, 12), 1);
        value = value.AddDays(day - 1).AddHours(hour).AddMinutes(minute);
        return new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);
    }

    /// <summary>Forwards the dialog's key-up to <see cref="KeyReleased"/> (Java <c>this.addKeyListener(this)</c>).</summary>
    /// <param name="sender">the dialog.</param>
    /// <param name="e">the key event.</param>
    private void OnDialogKeyUp(object? sender, KeyEventArgs e)
    {
        _ = sender;
        KeyReleased(e);
    }

    /// <summary>Forwards a day button's mouse click to <see cref="MouseClicked"/> (Java <c>createDay().addMouseListener(this)</c>).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the mouse event.</param>
    private void OnDayMouseClick(object? sender, MouseEventArgs e)
    {
        _ = sender;
        MouseClicked(e);
    }

    /// <summary>Handles the minute spinner's value change (Java <c>fMinute.addChangeListener(this)</c>).</summary>
    /// <param name="sender">the numeric box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnMinuteValueChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        StateChanged(fMinute);
    }

    /// <summary>Handles the year spinner's value change (Java <c>cYear.addChangeListener(this)</c>).</summary>
    /// <param name="sender">the numeric box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnYearValueChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        StateChanged(cYear);
    }

    /// <summary>Handles a click on the previous-month button (Java <c>bBack.addActionListener(this)</c>).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnMonthBackClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, bBack);
    }

    /// <summary>Handles a click on the next-month button (Java <c>bNext.addActionListener(this)</c>).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnMonthNextClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, bNext);
    }

    /// <summary>Handles a change of the month combo (Java <c>cMonth.addActionListener(this)</c>).</summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnMonthSelectionChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, cMonth);
    }

    /// <summary>Handles a click on the PM box (Java <c>cbPM.addActionListener(this)</c>).</summary>
    /// <param name="sender">the check box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnPmClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, cbPM);
    }

    /// <summary>Handles a click on the OK button (Java <c>bOK.addActionListener(this)</c>).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnOkClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, bOK);
    }
}

/// <summary>
/// Minute spinner model: a 0..59 model with a snap size, whose next/previous values are snapped to a multiple of the snap
/// size. Port of the package-private class <c>MinuteModel</c> (a <c>SpinnerNumberModel</c>) from
/// <c>Calendar.java</c>.
/// </summary>
/// <remarks>
/// <para>Java's <c>SpinnerNumberModel</c> is not ported (there is no WinForms model/view split for a spin box), so the model
/// keeps the Java state (<c>minimum</c>, <c>maximum</c>, <c>stepSize</c>, the current value and <c>m_snapSize</c>) and the two
/// algorithms verbatim; <see cref="MinuteSpinner"/> applies them when its spinner buttons are used, which is exactly the
/// Java contract ("allows to manually set any minute, but return even snap value when spinner buttons are used").</para>
/// <para><b>Documented substitution:</b> <c>getNextValue()</c>/<c>getPreviousValue()</c> return <c>Object</c> (a boxed
/// <c>Integer</c>) in Java because the Swing model is untyped; the port returns <see cref="int"/>, the only type this model
/// ever holds.</para>
/// </remarks>
internal sealed class MinuteModel
{
    /// <summary>Creates the model (Java <c>MinuteModel(int snapSize)</c>: <c>super(0,0,59,1)</c>).</summary>
    /// <param name="snapSize">the snap size.</param>
    public MinuteModel(int snapSize)
    {
        Minimum = 0;
        Maximum = 59;
        StepSize = 1;
        m_snapSize = snapSize;
    }

    /// <summary>The minimum, 0 (Java <c>SpinnerNumberModel</c> minimum).</summary>
    public int Minimum { get; }

    /// <summary>The maximum, 59 (Java <c>SpinnerNumberModel</c> maximum).</summary>
    public int Maximum { get; }

    /// <summary>The step size, 1 (Java <c>SpinnerNumberModel</c> step size).</summary>
    public int StepSize { get; }

    /// <summary>The snap size (Java <c>m_snapSize</c>).</summary>
    private readonly int m_snapSize;

    /// <summary>The current value (Java's inherited model value).</summary>
    private int m_value;

    /// <summary>The snap size (Java has no getter; used by <see cref="MinuteSpinner"/> for documentation only).</summary>
    public int SnapSize => m_snapSize;

    /// <summary>The current value (Java <c>getValue</c>).</summary>
    /// <returns>the value.</returns>
    public int GetValue() => m_value;

    /// <summary>Sets the current value (Java <c>setValue</c>); the port does not fire a change event, the control propagates
    /// its own.</summary>
    /// <param name="value">the value.</param>
    public void SetValue(int value) => m_value = Math.Clamp(value, Minimum, Maximum);

    /// <summary>Returns the next full snap value (Java <c>getNextValue</c>).</summary>
    /// <returns>the next snap value.</returns>
    public int GetNextValue()
    {
        var minutes = m_value + m_snapSize;
        if (minutes >= 60)
        {
            minutes -= 60;
        }

        //
        var steps = minutes / m_snapSize;
        return steps * m_snapSize;
    }

    /// <summary>Returns the previous full snap value (Java <c>getPreviousValue</c>).</summary>
    /// <returns>the previous snap value.</returns>
    public int GetPreviousValue()
    {
        var minutes = m_value - m_snapSize;
        if (minutes < 0)
        {
            minutes += 60;
        }

        //
        var steps = minutes / m_snapSize;
        if (minutes % m_snapSize != 0)
        {
            steps++;
        }

        if (steps * m_snapSize > 59)
        {
            steps = 0;
        }

        return steps * m_snapSize;
    }
}

/// <summary>
/// The minute spin box: a <see cref="NumericUpDown"/> whose spinner buttons advance through the snap values of a
/// <see cref="MinuteModel"/> (the port-only counterpart of the Java <c>JSpinner</c> that is driven by <c>MinuteModel</c>).
/// </summary>
/// <remarks>
/// <para>Java passes <c>new MinuteModel(5)</c> to <c>JSpinner</c>; the WinForms spin box owns its value, so the model is kept
/// beside it and consulted only when the up/down buttons are pressed — typing an arbitrary minute is unaffected, exactly as
/// Java's model documents.</para>
/// </remarks>
internal sealed class MinuteSpinner : NumericUpDown
{
    /// <summary>The snap model (Java <c>JSpinner</c>'s <c>SpinnerNumberModel</c>).</summary>
    private readonly MinuteModel m_model;

    /// <summary>Creates the spin box around a minute model (Java <c>new JSpinner(new MinuteModel(5))</c>).</summary>
    /// <param name="model">the model.</param>
    public MinuteSpinner(MinuteModel model)
    {
        m_model = model;
        Minimum = model.Minimum;
        Maximum = model.Maximum;
        Increment = model.StepSize;
        Value = model.Minimum;
    }

    /// <summary>Advances to the next snap value (Java <c>MinuteModel.getNextValue</c> when the spinner's up button is used).</summary>
    public override void UpButton()
    {
        m_model.SetValue((int)Value);
        Value = Math.Clamp(m_model.GetNextValue(), (int)Minimum, (int)Maximum);
    }

    /// <summary>Moves to the previous snap value (Java <c>MinuteModel.getPreviousValue</c> when the down button is used).</summary>
    public override void DownButton()
    {
        m_model.SetValue((int)Value);
        Value = Math.Clamp(m_model.GetPreviousValue(), (int)Minimum, (int)Maximum);
    }
}
