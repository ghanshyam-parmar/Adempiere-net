using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Schedule — resource availability and assignment: lets the user pick a resource type, a resource and a date, and shows
/// the day/week/month schedule of that resource; creating or changing an assignment is handed to
/// <see cref="VAssignmentDialog"/>. Port of <c>org.compiere.apps.search.InfoSchedule</c>.
/// </summary>
/// <remarks>
/// <para>Java is a <c>CDialog</c> implementing <c>ActionListener</c>/<c>ChangeListener</c>, holding three
/// <see cref="VSchedule"/> views in a <see cref="CTabbedPane"/>; the port keeps that structure on the ported controls. This
/// is the class the ported <c>VAssignmentDialog</c> documented as its unported zoom target: its constructor matches the
/// Java signature, so <c>VAssignmentDialog</c> can create it with <c>(m_frame, m_mAssignment, true)</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); the Java <c>JFrame</c> parameter is the
/// port's <see cref="Form"/>.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>JButton</c> →
/// <see cref="CButton"/>; <c>JComboBox</c> → <see cref="CComboBox"/>; <c>JTabbedPane</c> →
/// <see cref="CTabbedPane"/>; <c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>StatusBar</c>/<c>ConfirmPanel</c> → the
/// ported classes of the same names; <c>VDate</c> → the ported <see cref="VDate"/>.</item>
/// <item><c>BorderLayout</c>/<c>GridBagLayout</c> have no WinForms value counterpart: NORTH/SOUTH/CENTER become
/// <see cref="DockStyle.Top"/>/<see cref="DockStyle.Bottom"/>/<see cref="DockStyle.Fill"/>, and the parameter panel's
/// <c>GridBagLayout</c> becomes a <see cref="TableLayoutPanel"/> with the same 5-column, 2-row grid
/// (<see cref="BuildParameterPanel"/>), the substitution the ported <c>PLAFEditor</c> documents.</item>
/// <item><c>setMargin(new Insets(0,0,0,0))</c> → <see cref="Control.Margin"/> = <see cref="Padding.Empty"/>.</item>
/// <item><c>ActionListener</c> → <see cref="ConfirmPanel.AddActionListener"/> with the command string plus the controls'
/// own events; the three <c>JComboBox</c> action events are the ported <see cref="CComboBox"/>'s
/// <see cref="ListControl.SelectedIndexChanged"/> (a <c>JComboBox</c> fires <c>actionPerformed</c> on selection, a
/// WinForms combo box fires <c>SelectedIndexChanged</c>), and <see cref="VDate.AddActionListener"/> is the ported editor's
/// action event.</item>
/// <item><c>ChangeListener</c> on the tabbed pane → <see cref="CTabbedPane.SelectedIndexChanged"/>.</item>
/// <item><c>GregorianCalendar.add(DAY_OF_YEAR/WEEK_OF_YEAR/MONTH, diff)</c> → <see cref="DateTime.AddDays(double)"/> /
/// <see cref="DateTime.AddMonths(int)"/> (day/week/month per the selected tab); <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>.</item>
/// <item><c>Env.ZERO</c>-style values are not used here; <c>DB.getSQLValue(null, sql, id)</c> → the ported
/// <see cref="DB.GetSQLValue(string?,string,object?[])"/>; <c>MRole.getDefault().addAccessSQL</c> → the ported
/// <see cref="MRole.AddAccessSQL"/>; <c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement"/> plus a
/// <see cref="System.Data.Common.DbDataReader"/> and <see cref="JdbcRead"/>.</item>
/// <item><c>AEnv.showCenterWindow(frame, this)</c> → <see cref="ShowCenterWindow"/>: the ported <see cref="AEnv"/> has no
/// owner-relative centring, so the window is shown with its screen-centred member (the same substitution the ported
/// <c>AChat</c> records).</item>
/// <item><c>dispose()</c> → <see cref="Dispose(bool)"/> (Java's <c>dispose</c> name is taken by
/// <see cref="Control.Dispose()"/>); it disposes the three schedule views and drops the children as Java did.</item>
/// <item><c>m_mAssignment.setS_Resource_ID(...)</c> → <see cref="Compiere.Model.PO.Set_ValueOfColumn"/>: the generated
/// <c>X_S_ResourceAssignment</c> exposes <c>S_Resource_ID</c> getter-only, the same substitution
/// <see cref="Compiere.Grid.Ed.VAssignmentDialog"/> documents.</item>
/// </list>
/// <para><b>Port gaps:</b> none. The Java class's trailing documentation comment (the parameter-info SELECT that was never
/// implemented there) is not a member and is not carried.</para>
/// </remarks>
public class InfoSchedule : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 7364837484557281167L;

    /// <summary>The resource assignment shown or created (Java <c>m_mAssignment</c>).</summary>
    private MResourceAssignment m_mAssignment = null!;

    /// <summary>The date (Java <c>m_dateFrom</c>).</summary>
    private DateTime m_dateFrom;

    /// <summary>Whether the calendar is being loaded (Java <c>m_loading</c>).</summary>
    private bool m_loading;

    /// <summary>Whether new assignments may be created (Java <c>m_createNew</c>).</summary>
    private readonly bool m_createNew;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(InfoSchedule));

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel parameterPanel = new();

    /// <summary>The main panel's BorderLayout (Java's <c>mainLayout</c>); kept so <see cref="JbInit"/> can add the time pane.</summary>
    private Compiere.Swing.Layout.BorderLayout? m_mainLayout;

    /// <summary>Resource-type label (Java <c>labelResourceType</c>).</summary>
    private readonly CLabel labelResourceType = new();

    /// <summary>Resource-type combo box (Java <c>fieldResourceType</c>).</summary>
    private readonly CComboBox fieldResourceType = new();

    /// <summary>Resource label (Java <c>labelResource</c>).</summary>
    private readonly CLabel labelResource = new();

    /// <summary>Resource combo box (Java <c>fieldResource</c>).</summary>
    private readonly CComboBox fieldResource = new();

    /// <summary>Previous-period button (Java <c>bPrevious</c>).</summary>
    private readonly CButton bPrevious = new();

    /// <summary>Date label (Java <c>labelDate</c>).</summary>
    private readonly CLabel labelDate = new();

    /// <summary>Date editor (Java <c>fieldDate</c>).</summary>
    private readonly VDate fieldDate = new();

    /// <summary>Next-period button (Java <c>bNext</c>).</summary>
    private readonly CButton bNext = new();

    /// <summary>The tabbed pane of the three schedule views (Java <c>timePane</c>).</summary>
    private readonly CTabbedPane timePane = new();

    /// <summary>Day view (Java <c>daySchedule</c>).</summary>
    private readonly VSchedule daySchedule;

    /// <summary>Week view (Java <c>weekSchedule</c>).</summary>
    private readonly VSchedule weekSchedule;

    /// <summary>Month view (Java <c>monthSchedule</c>).</summary>
    private readonly VSchedule monthSchedule;

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar statusBar = new();

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>
    /// Constructor (Java <c>InfoSchedule(Frame, MResourceAssignment, boolean)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="mAssignment">the optional assignment.</param>
    /// <param name="createNew">whether new assignments may be created.</param>
    public InfoSchedule(Form? frame, MResourceAssignment? mAssignment, bool createNew)
        : base(frame, Msg.GetMsg(Env.GetCtx(), "InfoSchedule"), frame is not null && createNew)
    {
        if (mAssignment is null)
        {
            m_mAssignment = new MResourceAssignment(Env.GetCtx(), 0, null);
        }
        else
        {
            m_mAssignment = mAssignment;
        }

        if (mAssignment is not null)
        {
            s_log.Info(mAssignment.ToString());
        }

        m_dateFrom = m_mAssignment.AssignDateFrom ?? DateTime.Now;
        m_createNew = createNew;
        daySchedule = new VSchedule(this, VSchedule.TYPE_DAY);
        weekSchedule = new VSchedule(this, VSchedule.TYPE_WEEK);
        monthSchedule = new VSchedule(this, VSchedule.TYPE_MONTH);
        try
        {
            JbInit();
            DynInit(createNew);
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, "InfoSchedule", ex);
        }

        ShowCenterWindow(frame, this);
    }   //  InfoSchedule

    /// <summary>IDE constructor (Java <c>InfoSchedule()</c>).</summary>
    public InfoSchedule()
        : this(null, null, false)
    {
    }   //  InfoSchedule

    /// <summary>Static layout (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        mainPanel.Dock = DockStyle.Fill;
        Controls.Add(mainPanel);
        //
        BuildParameterPanel();
        //	Java (InfoSchedule.java:158-188): mainPanel is a BorderLayout — parameterPanel NORTH, the time pane CENTER, the confirm
        //	panel SOUTH; the status bar sits on the content pane's SOUTH. The ported layout in BuildParameterPanel wires mainPanel.
        var timeScroll = new CScrollPane(timePane);
        m_mainLayout!.Add(mainPanel, timeScroll, Compiere.Swing.Layout.BorderLayout.CENTER);
        timePane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Day"), null, daySchedule, null, timePane.TabPages.Count);
        timePane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Week"), null, weekSchedule, null, timePane.TabPages.Count);
        timePane.InsertTab(Msg.GetMsg(Env.GetCtx(), "Month"), null, monthSchedule, null, timePane.TabPages.Count);
        timePane.SelectedIndexChanged += (_, _) => StateChanged();
        //
        statusBar.Dock = DockStyle.Bottom;
        Controls.Add(statusBar);
    }   //  jbInit

    /// <summary>
    /// Builds the parameter panel as a two-row, five-column <see cref="TableLayoutPanel"/> with the Java
    /// <c>GridBagLayout</c> coordinates (labels in row 0, fields in row 1).
    /// </summary>
    private void BuildParameterPanel()
    {
        labelResourceType.Text = Msg.Translate(Env.GetCtx(), "S_ResourceType_ID");
        labelResource.Text = Msg.Translate(Env.GetCtx(), "S_Resource_ID");
        labelDate.Text = Msg.Translate(Env.GetCtx(), "Date");
        bPrevious.Text = "<";
        bPrevious.Margin = Padding.Empty;
        bNext.Text = ">";
        bNext.Margin = Padding.Empty;
        //
        //	Java (InfoSchedule.java:148-175): parameterPanel is a GridBagLayout with the five columns used below; mainPanel is a
        //	BorderLayout with parameterPanel NORTH, the time pane CENTER and the confirm panel SOUTH.
        var layout = new Compiere.Swing.Layout.GridBagLayout();
        var mainLayout = m_mainLayout ??= new Compiere.Swing.Layout.BorderLayout();
        mainPanel.SetLayout(mainLayout);
        parameterPanel.SetLayout(layout);
        mainLayout.Add(mainPanel, parameterPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        mainLayout.Add(mainPanel, confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //	The Java constraints, cell by cell.
        layout.Add(parameterPanel, labelResourceType, new Compiere.Swing.Layout.GridBagConstraints(0, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(0, 8, 0, 8), 0, 0));
        layout.Add(parameterPanel, fieldResourceType, new Compiere.Swing.Layout.GridBagConstraints(0, 1, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(4, 0, 8, 8), 0, 0));
        layout.Add(parameterPanel, labelResource, new Compiere.Swing.Layout.GridBagConstraints(1, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(4, 8, 4, 0), 0, 0));
        layout.Add(parameterPanel, fieldResource, new Compiere.Swing.Layout.GridBagConstraints(1, 1, 1, 1, 0.5, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(4, 0, 4, 8), 0, 0));
        layout.Add(parameterPanel, bPrevious, new Compiere.Swing.Layout.GridBagConstraints(2, 1, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(0, 0, 0, 8), 0, 0));
        layout.Add(parameterPanel, labelDate, new Compiere.Swing.Layout.GridBagConstraints(3, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(0, 8, 0, 0), 0, 0));
        layout.Add(parameterPanel, fieldDate, new Compiere.Swing.Layout.GridBagConstraints(3, 1, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(0, 0, 0, 8), 0, 0));
        layout.Add(parameterPanel, bNext, new Compiere.Swing.Layout.GridBagConstraints(4, 1, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(8, 0, 8, 8), 0, 0));
    }   //  BuildParameterPanel

    /// <summary>Dynamic init (Java <c>dynInit</c>).</summary>
    /// <param name="createNew">whether new assignments may be created.</param>
    private void DynInit(bool createNew)
    {
        //  Resource
        FillResourceType();
        FillResource();
        fieldResourceType.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, fieldResourceType);
        fieldResource.SelectedIndexChanged += (_, _) => ActionPerformed(string.Empty, fieldResource);

        //  Date
        fieldDate.SetValue(m_dateFrom);
        fieldDate.AddActionListener((_, _) => ActionPerformed(string.Empty, fieldDate));
        bPrevious.Click += (_, _) => ActionPerformed(string.Empty, bPrevious);
        bNext.Click += (_, _) => ActionPerformed(string.Empty, bNext);

        //  Set Init values
        daySchedule.SetCreateNew(createNew);
        weekSchedule.SetCreateNew(createNew);
        monthSchedule.SetCreateNew(createNew);
        //
        confirmPanel.AddActionListener(ActionPerformed);
        DisplayCalendar();
    }   //  dynInit

    /// <summary>Fills the resource type, once (Java <c>fillResourceType</c>).</summary>
    private void FillResourceType()
    {
        //  Get ResourceType of selected Resource
        var sResourceTypeId = 0;
        if (m_mAssignment.S_Resource_ID != 0)
        {
            const string resourceSql = "SELECT S_ResourceType_ID FROM S_Resource WHERE S_Resource_ID=?";
            sResourceTypeId = DB.GetSQLValue(null, resourceSql, m_mAssignment.S_Resource_ID);
        }

        //  Get Resource Types
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT S_ResourceType_ID, Name FROM S_ResourceType WHERE IsActive='Y' ORDER BY 2",
            "S_ResourceType", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        KeyNamePair? defaultValue = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var pp = new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1));
                if (sResourceTypeId == pp.Key)
                {
                    defaultValue = pp;
                }

                fieldResourceType.AddElement(pp);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (defaultValue is not null)
        {
            fieldResourceType.SetSelectedItem(defaultValue);
        }
    }   //  fillResourceType

    /// <summary>Fills the resource pick from the resource type (Java <c>fillResource</c>).</summary>
    private void FillResource()
    {
        //  Get Resource Type
        if (fieldResourceType.GetValue() is not KeyNamePair pp)
        {
            return;
        }

        var sResourceTypeId = pp.Key;

        KeyNamePair? defaultValue = null;

        //  Load Resources
        m_loading = true;
        fieldResource.RemoveAllItems();
        const string sql = "SELECT S_Resource_ID, Name FROM S_Resource WHERE IsActive='Y' AND S_ResourceType_ID=? ORDER BY 2";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [sResourceTypeId], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var resourcePair = new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1));
                if (m_mAssignment.S_Resource_ID == resourcePair.Key)
                {
                    defaultValue = resourcePair;
                }

                fieldResource.AddElement(resourcePair);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (defaultValue is not null)
        {
            fieldResource.SetSelectedItem(defaultValue);
        }

        m_loading = false;
    }   //  fillResource

    /// <summary>
    /// Displays the calendar for the selected resource, time (day/week/month) and date (Java <c>displayCalendar</c>).
    /// </summary>
    private void DisplayCalendar()
    {
        //  Get Values
        if (fieldResource.GetValue() is not KeyNamePair pp)
        {
            return;
        }

        var sResourceId = pp.Key;
        //	The generated X_S_ResourceAssignment exposes S_Resource_ID getter-only, so the value is written through the PO
        //	value layer (the same substitution VAssignmentDialog documents).
        m_mAssignment.Set_ValueOfColumn("S_Resource_ID", sResourceId);
        var date = fieldDate.GetTimestamp() ?? DateTime.Now;
        var index = timePane.SelectedIndex;
        s_log.Config("Index=" + index + ", ID=" + sResourceId + " - " + date);

        //  Set Info
        m_loading = true;
        if (index == 0)
        {
            daySchedule.Recreate(sResourceId, date);
        }
        else if (index == 1)
        {
            weekSchedule.Recreate(sResourceId, date);
        }
        else
        {
            monthSchedule.Recreate(sResourceId, date);
        }

        m_loading = false;
        Invalidate();   //  Java: repaint()
    }   //  displayCalendar

    /**************************************************************************
     *  Dispose.
     *************************************************************************/

    /// <summary>Disposes the schedule views and drops the children (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            daySchedule.Dispose();
            weekSchedule.Dispose();
            monthSchedule.Dispose();
            Controls.Clear();
        }

        base.Dispose(disposing);
    }   //  dispose

    /// <summary>Action listener (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    private void ActionPerformed(string actionCommand, Control? source)
    {
        if (m_loading)
        {
            return;
        }

        Cursor = Cursors.WaitCursor;

        if (actionCommand.Equals(ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            Dispose();
        }
        else if (actionCommand.Equals(ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            Dispose();
        }
        //
        else if (ReferenceEquals(source, fieldResourceType))
        {
            FillResource();
            DisplayCalendar();
        }
        //
        else if (ReferenceEquals(source, fieldResource) || ReferenceEquals(source, fieldDate))
        {
            DisplayCalendar();
        }
        //
        else if (ReferenceEquals(source, bPrevious))
        {
            AdjustDate(-1);
        }
        else if (ReferenceEquals(source, bNext))
        {
            AdjustDate(+1);
        }

        //
        Cursor = Cursors.Default;
    }   //  actionPerformed

    /// <summary>Tab changed (Java <c>stateChanged</c>): redisplays the calendar.</summary>
    private void StateChanged()
    {
        DisplayCalendar();
    }   //  stateChanged

    /// <summary>Adjusts the date (Java <c>adjustDate</c>).</summary>
    /// <param name="diff">the difference.</param>
    private void AdjustDate(int diff)
    {
        var date = fieldDate.GetTimestamp() ?? DateTime.Now;
        if (timePane.SelectedIndex == 0)
        {
            date = date.AddDays(diff);          //  Java: Calendar.DAY_OF_YEAR
        }
        else if (timePane.SelectedIndex == 1)
        {
            date = date.AddDays(7 * diff);      //  Java: Calendar.WEEK_OF_YEAR
        }
        else
        {
            date = date.AddMonths(diff);        //  Java: Calendar.MONTH
        }

        //
        fieldDate.SetValue(date);
        DisplayCalendar();
    }   //  adjustDate

    /*************************************************************************/

    /// <summary>
    /// Callback: called from <see cref="VSchedulePanel"/> after <see cref="VAssignmentDialog"/> finished (Java
    /// <c>mAssignmentCallback</c>).
    /// </summary>
    /// <param name="assignment">the new or changed assignment.</param>
    public void MAssignmentCallback(MResourceAssignment assignment)
    {
        m_mAssignment = assignment;
        if (m_createNew)
        {
            Dispose();
        }
        else
        {
            DisplayCalendar();
        }
    }   //  mAssignmentCallback

    /// <summary>Gets the assignment (Java <c>getMResourceAssignment</c>).</summary>
    /// <returns>the assignment.</returns>
    public MResourceAssignment GetMResourceAssignment() => m_mAssignment;

    /// <summary>
    /// Shows the dialog centred over its parent (Java <c>AEnv.showCenterWindow(frame, this)</c>; the ported
    /// <see cref="AEnv"/> has no owner-relative centring, so it falls back to its screen-centred member — the same
    /// substitution the ported <c>AChat</c> records).
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to show.</param>
    private static void ShowCenterWindow(Form? parent, Form window)
    {
        _ = parent;
        AEnv.ShowCenterScreen(window);
    }
}   //  InfoSchedule
