using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.panel;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.InfoSchedule</c> (579 J): the schedule info window. Shows the resource
/// type / resource / date pickers and the day calendar of the chosen resource (<see cref="WSchedule"/>); creating or
/// editing an assignment is handed to <see cref="WAssignmentDialog"/>.</summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><b>ZK window:</b> the Java <c>Window</c> ctor settings (title, mode attribute, width, closable, border, style)
/// are applied to the ported <see cref="Component.Window"/>; <c>AEnv.showWindow(this)</c> goes through the ported
/// <see cref="AEnv"/> (the browser DOM is not rendered).</item>
/// <item><b>Layout:</b> the Java <c>init()</c> builds the ZK tree with the ported stand-ins (
/// <see cref="Vbox"/>, <see cref="Grid"/>, <see cref="Rows"/>, <see cref="Row"/>, <see cref="Label"/>,
/// <see cref="Listbox"/>, <see cref="Button"/>, <see cref="DatetimeBox"/>, <see cref="Hbox"/>); the Java
/// <c>Rows rows = new Rows(); rows.setParent(parameterPanel)</c> becomes <see cref="Grid.newRows"/> (which creates
/// and attaches the rows), and the Java <c>Div</c> holding the confirm panel and status bar is a <see cref="Panel"/>
/// (the port has no <c>Div</c>).</item>
/// <item><b>List items:</b> Java's <c>ListItem.getValue()</c>/<c>getLabel()</c> are the port's
/// <see cref="ListItem.Value"/>/<see cref="ListItem.Label"/>; <c>fieldResource.getChildren().clear()</c> is
/// <see cref="Listbox.removeAllItems"/>.</item>
/// <item><b>Events:</b> Java's <see cref="onEvent"/> is kept; <c>Events.ON_SELECT</c>/<c>ON_BLUR</c>/<c>ON_CLICK</c> are
/// the strings <c>"onSelect"</c>/<c>"onBlur"</c>/<c>"onClick"</c> and the listener dispatch passes the target directly
/// (or in a <see cref="ZkEvent"/>). The ported <see cref="Datebox"/>/<see cref="Timebox"/> have no
/// <c>addEventListener</c>, so the two ON_BLUR registrations of <c>fieldDate.getDatebox()</c>/
/// <c>fieldDate.getTimebox()</c> are represented by accepting those targets in <see cref="onEvent"/> (no registration
/// call).</item>
/// <item><b>Confirm panel listener:</b> after <c>confirmPanel.addActionListener("onClick", this)</c> the same listener
/// is attached directly to <c>confirmPanel.Buttons</c>, because the port's <c>ConfirmPanel(boolean)</c> ctor does not
/// put the created OK/Cancel buttons into its left/right/center lists (the same convention as
/// <c>WAccountDialog</c>/<c>WPAttributeDialog</c>); the New button is in the Left list and registered directly
/// too.</item>
/// <item><b>New button:</b> Java's <c>btnNew.setId("New")</c> is <see cref="Button.setName"/> in the port, because
/// <see cref="Button.getId"/> returns the button name; <c>btnNew.setSrc(...)</c> is <see cref="Button.setImage"/>.</item>
/// <item><b>SQL/JDBC:</b> <c>DB.prepareStatement(sql, null)</c> plus <c>setInt(1, ...)</c>/<c>executeQuery()</c> is
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> with the positional values plus
/// <see cref="SqlStatement.ExecuteReader"/> (<c>using</c>), and <c>rs.getInt</c>/<c>rs.getString</c> are
/// <see cref="JdbcRead.GetInt(System.Data.Common.DbDataReader, int)"/>/
/// <see cref="JdbcRead.GetString(System.Data.Common.DbDataReader, int)"/>.</item>
/// <item><b>Model setters:</b> the generated <c>X_S_ResourceAssignment</c> exposes <c>S_Resource_ID</c>,
/// <c>AssignDateFrom</c> and <c>Qty</c> getter-only, so the Java setters
/// <c>setS_Resource_ID</c>/<c>setAssignDateFrom</c>/<c>setQty</c> are written through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (the same substitution the WinForms
/// <c>InfoSchedule</c>/<c>VAssignmentDialog</c> document).</item>
/// <item><b>Dates:</b> <c>java.sql.Timestamp</c>/<c>java.util.Date</c> → <see cref="DateTime"/>?; the Java
/// <c>GregorianCalendar</c>/<c>java.sql.Date</c> day normalisation in <see cref="doAdd"/> is
/// <c>start.Date</c> and <c>AddDays(1)</c>; <c>getStartTime().getTime()</c> comparisons become
/// <see cref="DateTime.Ticks"/> comparisons. The ported <see cref="MAssignmentSlot.GetEndTime"/> is a non-nullable
/// <see cref="DateTime"/>, so Java's <c>mas[j].getEndTime() != null</c> guard is always true here.</item>
/// <item><b>WAssignmentDialog:</b> the ported <see cref="WAssignmentDialog"/> exposes only
/// <c>WAssignmentDialog(MResourceAssignment)</c> (not Java's <c>(ma, allowZoom, allowDelete)</c> flags), so the dialog
/// is created with the assignment alone; a null callback result keeps the assignment that was passed.</item>
/// <item><b>ZK invalidate:</b> the Java <c>invalidate()</c> in <see cref="displayCalendar"/> is recorded by
/// <see cref="invalidate"/> (the port has no ZK re-render); <see cref="InvalidateCount"/> exposes the count.</item>
/// <item><b>Dispose:</b> Java's <c>this.detach()</c> is <c>base.dispose()</c> plus the port's dialog-closing
/// convention <c>desktop.closeActiveWindow()</c>.</item>
/// </list>
/// <para><b>Gaps:</b> the WSchedule/WAssignmentDialog internals are stubs in the server port (owned elsewhere); the
/// InfoSchedule side keeps their calls. The trailing Java comment (the parameter-info SELECT, never implemented) is not
/// a member and is not carried.</para>
/// </remarks>
public class InfoSchedule : Component.Window
{
    /// <summary>Resource assignment being shown or created (Java <c>m_mAssignment</c>).</summary>
    private MResourceAssignment m_mAssignment = null!;

    /// <summary>Date (Java <c>m_dateFrom</c>).</summary>
    private DateTime? m_dateFrom = null;

    /// <summary>Loading guard (Java <c>m_loading</c>).</summary>
    private bool m_loading = false;

    /// <summary>Ability to create new assignments (Java <c>m_createNew</c>).</summary>
    private bool m_createNew;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(InfoSchedule));

    /// <summary>Main layout (Java <c>mainLayout</c>).</summary>
    private Vbox mainLayout = new Vbox();

    /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
    private Grid parameterPanel = GridFactory.newGridLayout();

    /// <summary>Resource-type label (Java <c>labelResourceType</c>).</summary>
    private Label labelResourceType = new Label();

    /// <summary>Resource-type list (Java <c>fieldResourceType</c>).</summary>
    private Listbox fieldResourceType = new Listbox();

    /// <summary>Resource label (Java <c>labelResource</c>).</summary>
    private Label labelResource = new Label();

    /// <summary>Resource list (Java <c>fieldResource</c>).</summary>
    private Listbox fieldResource = new Listbox();

    /// <summary>Previous button (Java <c>bPrevious</c>).</summary>
    private Button bPrevious = new Button();

    /// <summary>Date label (Java <c>labelDate</c>).</summary>
    private Label labelDate = new Label();

    /// <summary>Date editor (Java <c>fieldDate</c>).</summary>
    private DatetimeBox fieldDate = new DatetimeBox();

    /// <summary>Next button (Java <c>bNext</c>).</summary>
    private Button bNext = new Button();

    /// <summary>Schedule pane (Java <c>schedulePane = new WSchedule(this)</c>; initialized in the constructor because the
    /// port cannot use <c>this</c> in a field initializer).</summary>
    private WSchedule schedulePane = null!;

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private StatusBarPanel statusBar = new StatusBarPanel();

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private ConfirmPanel confirmPanel = new ConfirmPanel(true);

    /// <summary>Number of <c>invalidate()</c> calls (Java ZK re-render request; the port records it).</summary>
    public int InvalidateCount { get; private set; }

    /// <summary>
    /// Constructor (Java <c>InfoSchedule(MResourceAssignment, boolean)</c>): sets the window title/mode/size/border,
    /// keeps or creates the assignment, resolves the start date, builds the UI (<see cref="init"/>) and its dynamic
    /// content (<see cref="dynInit"/>), then shows the window.
    /// </summary>
    /// <param name="mAssignment">the optional assignment.</param>
    /// <param name="createNew">if true, allows creating new assignments.</param>
    public InfoSchedule(MResourceAssignment? mAssignment, bool createNew)
    {
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoSchedule"));
        if (createNew)
        {
            setAttribute("mode", "modal");
        }
        else
        {
            setAttribute("mode", "overlapped");
        }

        this.setWidth("600px");
        //	Java: this.setHeight("600px") is commented out.
        this.setClosable(true);
        this.setBorder("normal");
        this.setStyle("position: absolute");
        if (mAssignment == null)
        {
            m_mAssignment = new MResourceAssignment(Env.GetCtx(), 0, null);
        }
        else
        {
            m_mAssignment = mAssignment;
        }

        if (mAssignment != null)
        {
            log.Info(mAssignment.ToString());
        }

        m_dateFrom = m_mAssignment.AssignDateFrom;
        if (m_dateFrom == null)
        {
            m_dateFrom = DateTime.Now;
        }

        m_createNew = createNew;
        schedulePane = new WSchedule(this);
        try
        {
            init();
            dynInit(createNew);
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "InfoSchedule", ex);
        }

        AEnv.showWindow(this);
    }	//	InfoSchedule

    /// <summary>IDE Constructor (Java <c>InfoSchedule()</c>): <c>this(null, false)</c>.</summary>
    public InfoSchedule()
        : this(null, false)
    {
    }	//	InfoSchedule

    /// <summary>
    /// Static Layout (Java <c>init</c>): builds the main Vbox with the parameter grid (resource type, resource, date with
    /// previous/next buttons), the schedule pane and the confirm panel + status bar holder.
    /// </summary>
    private void init()
    {
        this.appendChild(mainLayout);
        mainLayout.setHeight("100%");
        mainLayout.setWidth("100%");

        labelResourceType.setValue(Msg.Translate(Env.GetCtx(), "S_ResourceType_ID"));
        labelResource.setValue(Msg.Translate(Env.GetCtx(), "S_Resource_ID"));
        labelDate.setValue(Msg.Translate(Env.GetCtx(), "Date"));

        // Elaine 2008/12/12
        bPrevious.setLabel("<");
        bNext.setLabel(">");
        //

        mainLayout.appendChild(parameterPanel);

        Rows rows = parameterPanel.newRows(); // Java: new Rows(); rows.setParent(parameterPanel);
        Row row = new Row();
        rows.appendChild(row);

        row.appendChild(labelResourceType);
        row.appendChild(fieldResourceType);

        row = new Row();
        rows.appendChild(row);
        row.appendChild(labelResource);
        row.appendChild(fieldResource);

        // Elaine 2008/12/12
        row = new Row();
        rows.appendChild(row);
        row.appendChild(labelDate);
        Hbox hbox = new Hbox();
        hbox.appendChild(bPrevious);
        hbox.appendChild(fieldDate);
        hbox.appendChild(bNext);
        row.appendChild(hbox);
        //

        mainLayout.appendChild(schedulePane);

        schedulePane.setWidth("100%");
        schedulePane.setHeight("400px");
        Panel div = new Panel(); // Java: Div div = new Div();
        div.appendChild(confirmPanel);
        div.appendChild(statusBar);
        mainLayout.appendChild(div);

        fieldResourceType.setMold("select");
        fieldResource.setMold("select");
    }	//	jbInit

    /// <summary>
    /// Dynamic Init (Java <c>dynInit</c>): fills resource types and resources, registers the selection/click listeners,
    /// sets the date, adds the New button (when creating is allowed) and displays the calendar.
    /// </summary>
    /// <param name="createNew">if true, allows creating new assignments.</param>
    private void dynInit(bool createNew)
    {
        //	Resource
        fillResourceType();
        fillResource();
        fieldResourceType.addEventListener("onSelect", this);
        fieldResource.addEventListener("onSelect", this);

        //	Date - Elaine 2008/12/12
        fieldDate.setValue(m_dateFrom);
        //	Java: fieldDate.getDatebox().addEventListener(Events.ON_BLUR, this);
        //	Java: fieldDate.getTimebox().addEventListener(Events.ON_BLUR, this);
        //	The ported Datebox/Timebox have no addEventListener; onEvent() recognises those two targets directly.
        bPrevious.addEventListener("onClick", this);
        bNext.addEventListener("onClick", this);
        //

        //
        confirmPanel.addActionListener("onClick", this);
        //	The port's ConfirmPanel(boolean) ctor does not register the created buttons in the left/right/center lists;
        //	attach the same listener directly so the onClick listener reaches this dialog like in Java.
        foreach (var button in confirmPanel.Buttons)
        {
            button.addEventListener("onClick", this);
        }

        if (createNew)
        {
            Button btnNew = new Button();
            btnNew.setName("New"); // Java: setName("btnNew"); setId("New") — Button.getId() is Name in the port
            btnNew.setImage("/images/New24.png"); // Java: setSrc("/images/New24.png")

            confirmPanel.addComponentsLeft(btnNew);
            btnNew.addEventListener("onClick", this);
        }

        displayCalendar();
    }	//	dynInit

    /// <summary>
    /// Fill Resource Type, one time (Java <c>fillResourceType</c>): resolves the type of the selected resource, loads the
    /// active resource types with role access SQL, appends them as (Name, key) items and selects the matching/first one.
    /// </summary>
    private void fillResourceType()
    {
        //	Get ResourceType of selected Resource
        int S_ResourceType_ID = 0;
        if (m_mAssignment.S_Resource_ID != 0)
        {
            string sql = "SELECT S_ResourceType_ID FROM S_Resource WHERE S_Resource_ID=?";
            try
            {
                using var pstmt = DB.PrepareStatement(sql, new object?[] { m_mAssignment.S_Resource_ID }, null);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    S_ResourceType_ID = JdbcRead.GetInt(rs, 0);
                }
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, sql, e);
            }
        }

        //	Get Resource Types
        string sqlTypes = MRole.GetDefault().AddAccessSQL(
            "SELECT S_ResourceType_ID, Name FROM S_ResourceType WHERE IsActive='Y' ORDER BY 2",
            "S_ResourceType", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        KeyNamePair? defaultValue = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sqlTypes);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                KeyNamePair pp = new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1));
                if (S_ResourceType_ID == pp.Key)
                {
                    defaultValue = pp;
                }

                fieldResourceType.appendItem(pp.Name, pp.Key);
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sqlTypes, e);
        }

        if (defaultValue != null)
        {
            int cnt = fieldResourceType.getItemCount();
            for (int i = 0; i < cnt; i++)
            {
                ListItem? li = fieldResourceType.getItemAtIndex(i);
                if (li?.Value is int key && key == defaultValue.Key)
                {
                    fieldResourceType.setSelectedItem(li);
                    break;
                }
            }
        }
        else if (fieldResourceType.getItemCount() > 0)
        {
            fieldResourceType.setSelectedIndex(0);
        }
    }	//	fillResourceType

    /// <summary>
    /// Fill Resource Pick from Resource Type (Java <c>fillResource</c>): reads the selected type, clears the resource
    /// list, loads the resources of that type and selects the assignment's resource (or the first one).
    /// </summary>
    private void fillResource()
    {
        ListItem? listItem = fieldResourceType.getSelectedItem();
        if (listItem == null)
        {
            return;
        }

        //	Get Resource Type
        KeyNamePair pp = new KeyNamePair(listItem.Value is int value ? value : 0, listItem.Label);
        int S_ResourceType_ID = pp.Key;

        KeyNamePair? defaultValue = null;

        //	Load Resources
        m_loading = true;
        fieldResource.removeAllItems(); // Java: fieldResource.getChildren().clear();
        string sql = "SELECT S_Resource_ID, Name FROM S_Resource WHERE S_ResourceType_ID=? ORDER BY 2";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { S_ResourceType_ID }, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                pp = new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1));
                if (m_mAssignment.S_Resource_ID == pp.Key)
                {
                    defaultValue = pp;
                }

                fieldResource.appendItem(pp.Name, pp.Key);
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        if (defaultValue != null)
        {
            int cnt = fieldResource.getItemCount();
            for (int i = 0; i < cnt; i++)
            {
                ListItem? li = fieldResource.getItemAtIndex(i);
                if (li?.Value is int key && key == defaultValue.Key)
                {
                    fieldResource.setSelectedItem(li);
                    break;
                }
            }
        }
        else if (fieldResource.getItemCount() > 0)
        {
            fieldResource.setSelectedIndex(0);
        }

        m_loading = false;
    }	//	fillResource

    /// <summary>
    /// Display Calendar for selected Resource, Time (day/week/month) and Date (Java <c>displayCalendar</c>): writes the
    /// selected resource onto the assignment and recreates the schedule pane for the selected date.
    /// </summary>
    private void displayCalendar()
    {
        //	Get Values
        ListItem? listItem = fieldResource.getSelectedItem();
        if (listItem == null)
        {
            return;
        }

        KeyNamePair pp = new KeyNamePair(listItem.Value is int value ? value : 0, listItem.Label);
        int S_Resource_ID = pp.Key;
        //	Java: m_mAssignment.setS_Resource_ID(S_Resource_ID) — the generated property is getter-only.
        m_mAssignment.Set_ValueOfColumn("S_Resource_ID", S_Resource_ID);

        // Elaine 2008/12/12
        object? date = fieldDate.getValue();
        if (date == null)
        {
            date = DateTime.Now;
        }

        //	Set Info
        m_loading = true;
        schedulePane.recreate(S_Resource_ID, date);
        m_loading = false;
        invalidate();
    }	//	displayCalendar

    /**************************************************************************
     * 	Dispose.
     *************************************************************************/

    /// <summary>Dispose (Java <c>dispose</c>: <c>this.detach()</c>): detaches the window and closes the active desktop
    /// window.</summary>
    public new void dispose()
    {
        base.dispose();
        if (org.adempiere.webui.session.SessionManager.getAppDesktop()
            is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }	//	dispose

    /// <summary>Java ZK <c>invalidate()</c>: ZK re-renders the window; the port records the request.</summary>
    public void invalidate() => InvalidateCount++;

    /*************************************************************************/

    /// <summary>
    /// Callback (Java <c>mAssignmentCallback</c>): called from <see cref="WSchedule"/> after
    /// <see cref="WAssignmentDialog"/> finished. Keeps the new/changed assignment; when creating new assignments the
    /// window closes, otherwise the calendar is refreshed.
    /// </summary>
    /// <param name="assignment">the new or changed assignment.</param>
    public void mAssignmentCallback(MResourceAssignment assignment)
    {
        m_mAssignment = assignment;
        if (m_createNew)
        {
            dispose();
        }
        else
        {
            displayCalendar();
        }
    }	//	mAssignmentCallback

    /// <summary>Gets the assignment (Java <c>getMResourceAssignment</c>).</summary>
    /// <returns>the assignment.</returns>
    public MResourceAssignment getMResourceAssignment() => m_mAssignment;

    /// <summary>
    /// Event listener (Java <c>onEvent(Event)</c>): OK/Cancel close the window; the resource-type change refills the
    /// resource list and the calendar; the resource or the date parts refresh the calendar; previous/next adjust the
    /// date; "New" creates an assignment in the first free time slot.
    /// </summary>
    /// <param name="eventArg">the event: a <see cref="ZkEvent"/> (target extracted) or the raw target.</param>
    public void onEvent(object? eventArg)
    {
        if (m_loading)
        {
            return;
        }

        var target = eventArg is ZkEvent zkEvent ? zkEvent.getTarget() : eventArg;
        if (target == null)
        {
            return;
        }

        string? targetId = target switch
        {
            Button button => button.getId(),
            string id => id,
            _ => null,
        };

        if (targetId == "Ok")
        {
            dispose();
        }
        else if (targetId == "Cancel")
        {
            dispose();
        }
        //
        else if (ReferenceEquals(target, fieldResourceType))
        {
            fillResource();
            displayCalendar();
        }
        // Elaine 2008/12/12
        else if (ReferenceEquals(target, fieldResource)
                || ReferenceEquals(target, fieldDate.getDatebox())
                || ReferenceEquals(target, fieldDate.getTimebox()))
        {
            displayCalendar();
        }
        //
        else if (ReferenceEquals(target, bPrevious))
        {
            adjustDate(-1);
        }
        else if (ReferenceEquals(target, bNext))
        {
            adjustDate(+1);
        }
        //
        else if (targetId == "New")
        {
            doAdd();
        }
        //
    }

    // Elaine 2008/12/12
    /// <summary>
    /// Adjust Date (Java <c>adjustDate</c>): moves the selected date by the given number of days (Java adds
    /// <c>Calendar.DAY_OF_YEAR</c>; the week/month branches are commented out in Java) and refreshes the calendar.
    /// </summary>
    /// <param name="diff">difference in days.</param>
    private void adjustDate(int diff)
    {
        object? dateValue = fieldDate.getValue();
        DateTime date = dateValue is DateTime dt ? dt : DateTime.Now;

        //	Java: if (timePane.getSelectedIndex() == 0) cal.add(Calendar.DAY_OF_YEAR, diff);
        //	(the WEEK_OF_YEAR/MONTH branches are commented out in Java).
        date = date.AddDays(diff);
        //
        fieldDate.setValue(date);
        displayCalendar();
    }	//	adjustDate
    //

    /// <summary>
    /// Add a new assignment (Java <c>doAdd</c>): finds the first day time slot of the selected resource that is not
    /// overlapped by an existing assignment on <see cref="m_dateFrom"/>'s day, sets the resource, start time and quantity 1
    /// on the assignment and opens the assignment dialog; when no slot is free an error dialog is shown.
    /// </summary>
    private void doAdd()
    {
        ListItem? listItem = fieldResource.getSelectedItem();
        if (listItem == null)
        {
            return;
        }

        //	Get Resource Type
        KeyNamePair pp = new KeyNamePair(listItem.Value is int value ? value : 0, listItem.Label);
        int S_Resource_ID = pp.Key;

        ScheduleUtil schedule = new ScheduleUtil(Env.GetCtx());
        DateTime start = m_dateFrom ?? DateTime.Now;
        //	Java converts start to java.sql.Date and resets the calendar to midnight, then adds one day.
        DateTime startDate = start.Date;
        start = new DateTime(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, DateTimeKind.Unspecified);
        DateTime end = start.AddDays(1);
        MAssignmentSlot[] mas = schedule.GetAssignmentSlots(S_Resource_ID, start, end, null, true, null);
        MAssignmentSlot[] mts = schedule.GetDayTimeSlots();

        MAssignmentSlot? slot = null;
        for (int i = 0; i < mts.Length; i++)
        {
            slot = mts[i];
            for (int j = 0; j < mas.Length; j++)
            {
                long mtsStart = mts[i].GetStartTime().Ticks;
                long mtsEnd = mts[i].GetEndTime().Ticks;
                long masStart = mas[j].GetStartTime().Ticks;
                long masEnd = mas[j].GetEndTime().Ticks;
                if (mtsStart == masStart)
                {
                    slot = null;
                    break;
                }

                //	Java tests mas[j].getEndTime() != null; the ported GetEndTime is a non-nullable DateTime.
                if (mtsStart > masStart
                    && mtsStart < masEnd)
                {
                    slot = null;
                    break;
                }
                else if (mtsEnd > masStart
                        && mtsEnd < masEnd)
                {
                    slot = null;
                    break;
                }
                else if (mtsStart < masStart
                    && mtsEnd >= masEnd)
                {
                    slot = null;
                    break;
                }
            }

            if (slot != null)
            {
                break;
            }
        }

        if (slot != null)
        {
            MResourceAssignment ma;
            if (m_mAssignment == null)
            {
                ma = new MResourceAssignment(Env.GetCtx(), 0, null);
            }
            else
            {
                ma = m_mAssignment;
            }

            ma.Set_ValueOfColumn("S_Resource_ID", S_Resource_ID);

            ma.Set_ValueOfColumn("AssignDateFrom", TimeUtil.GetDayTime(start, slot.GetStartTime()));
            ma.Set_ValueOfColumn("Qty", 1m);
            //	Java: new WAssignmentDialog(ma, false, m_createNew) — the ported dialog takes the assignment only.
            WAssignmentDialog vad = new WAssignmentDialog(ma);
            mAssignmentCallback(vad.getMResourceAssignment() ?? ma);
        }
        else
        {
            FDialog.error(0, this, "No available time slot for the selected day.");
        }
    }

    /// <summary>Whether new assignments may be created (Java <c>isCreateNew</c>).</summary>
    /// <returns>true when creating is allowed.</returns>
    public bool isCreateNew() => m_createNew;

    /// <summary>
    /// Callback from <see cref="WSchedule"/> (Java <c>dateCallback(Date)</c>): stores the date as the new start date and
    /// updates the date editor.
    /// </summary>
    /// <param name="date">the date (<see cref="DateTime"/> or <see cref="DateTimeOffset"/>).</param>
    public void dateCallback(object? date)
    {
        DateTime? value = date switch
        {
            DateTime dt => dt,
            DateTimeOffset dto => dto.DateTime,
            _ => null,
        };
        if (value is null)
        {
            return;
        }

        m_dateFrom = value;
        fieldDate.setValue(m_dateFrom); // Elaine 2008/12/15
    }
}
