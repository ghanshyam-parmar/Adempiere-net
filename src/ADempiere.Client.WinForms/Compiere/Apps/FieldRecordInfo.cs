using System.Globalization;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Change history of one field (one column of one record): reads <c>AD_ChangeLog</c>, formats the old/new values per display
/// type and shows them in a grid. Port of the deprecated <c>org.compiere.apps.FieldRecordInfo</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>CDialog</c> → the ported <see cref="CDialog"/>; <c>Frame</c> owner → <see cref="Form"/>; <c>pack()</c> has no
/// counterpart, so the client area is sized from the Java preferred size (1000×512) after the dialog is centred.</item>
/// <item><c>VTable</c> + <c>DefaultTableModel</c> → <see cref="CTable"/>: the ported <c>Compiere.Grid.VTable</c> requires a
/// <c>GridTab</c> for its columns, which this dialog does not have, so the same columns/rows are added explicitly and
/// <c>table.autoSize(false)</c> → <see cref="CTable.AutoSize(bool)"/> (the same substitution the ported
/// <see cref="RecordInfo"/> documents).</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/> (its own viewport); <c>getViewport().add(table)</c> →
/// <see cref="CScrollPane.GetViewport"/>; <c>setPreferredSize(new Dimension(500,100))</c> → <see cref="Control.MinimumSize"/>.
/// </item>
/// <item><c>Text</c>/<c>Date</c>/<c>Amount</c>/<c>Integer</c>/<c>Number</c> formats: <c>DisplayType.getDateFormat(int,
/// Language)</c>/<c>getNumberFormat(int, Language)</c> → the ported <see cref="SimpleDateFormat"/>/<see cref="DecimalFormat"/>;
/// <c>BigDecimal</c> → <see cref="decimal"/>; <c>new Integer(String)</c> → <see cref="int.Parse(string)"/>; <c>Timestamp.valueOf
/// (String)</c> → <see cref="DateTime.Parse(string, IFormatProvider)"/> (an unparsable value fails into the same
/// <c>catch</c> block Java uses). The Java source builds <c>m_dateFormat</c> with <c>DisplayType.DateTime</c> (a known Java
/// quirk, the date format is never requested with <c>DisplayType.Date</c>); the port keeps it verbatim.</item>
/// <item><c>MRole.PREFERENCETYPE_Client</c> is not declared by the ported <see cref="MRole"/> (only <c>None</c>/<c>Organization</c>
/// are), so <see cref="PREFERENCETYPE_Client"/> carries the Java value <c>"C"</c>; <c>MRole.getDefault().getPreferenceType()</c>
/// → the generated <c>PreferenceType</c> property.</item>
/// <item><c>MLookupFactory.get(...)</c> → the ported <see cref="MLookupFactory.Get(IDictionary{string,object?},int,int,int,Language,string,int,bool,string?)"/>;
/// <c>lookup.get(key)</c> → <see cref="MLookup.Get(object?)"/>; <c>NamePair.getName()</c> → <see cref="NamePair.Name"/>.</item>
/// <item><c>MTable.get(...).getName()</c> → <see cref="MTable.Get(IDictionary{string,object?},int)"/> plus
/// <see cref="MTable.GetTableName"/>: the ported <see cref="MTable"/> derives from <see cref="PO"/> (not from the generated
/// <c>X_AD_Table</c>), so it exposes the table name through <c>GetTableName()</c> instead of a <c>Name</c> property;
/// <c>MColumn.get(...)</c>/<c>MUser.get(...)</c> → the ported statics.</item>
/// <item><c>ImageIcon(Adempiere.class.getResource("images/dark/ChangeLog16.png"))</c> → <see cref="AIcon.GetIcon(char)"/> with
/// <see cref="AIcon.Previous"/>, the glyph the ported <see cref="RecordInfo"/> uses for the same change-log icon (the port
/// ships no image set); when the icon font is unavailable the icon is <see langword="null"/> and the text-only menu item
/// constructor is used.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem.setActionCommand</c> has no counterpart and is kept in
/// <see cref="ToolStripItem.Tag"/>; <c>ActionListener</c> → the ported <see cref="AppsAction.ActionListenerHandler"/> invoked with
/// the Java action command (identical to <see cref="RecordInfo.AddMenu"/>).</item>
/// <item><c>Env.getWindow(WindowNo)</c> has no port in the ported <see cref="Env"/>: <see cref="Start"/> looks the opened
/// <see cref="AWindow"/> up by its window number in <see cref="Application.OpenForms"/> and falls back to
/// <see cref="Form.ActiveForm"/> (the same substitution <see cref="RecordInfo.Start"/> uses).</item>
/// <item><c>AEnv.positionCenterWindow(owner, this)</c> → the private <see cref="PositionCenterWindow"/> (the Java body over
/// <see cref="Screen.WorkingArea"/>, as in the ported <c>AChat</c>/<c>Attachment</c>).</item>
/// <item>Java's <c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?)"/>
/// plus a <see cref="System.Data.Common.DbDataReader"/> read with <see cref="JdbcRead"/>; <c>DB.close</c> → <c>using</c>.</item>
/// <item><c>@Deprecated</c> is documented here instead of mapped to <see cref="ObsoleteAttribute"/>: the class still calls
/// its own constructor from <see cref="Start"/>, and an <see cref="ObsoleteAttribute"/> on the type would make that internal
/// use a compile-time obsolete warning (warnings are errors in this port). The Java deprecation is therefore recorded in the
/// remarks only.</item>
/// </list>
/// <para>All Java members are ported: the serial version, <see cref="CHANGE_LOG_COMMAND"/>, <c>s_icon</c>, the four id fields,
/// the constructor, <c>jbInit</c>, <c>dynInit</c>, <c>addLine</c>, <c>actionPerformed</c>, <c>addMenu</c> and <c>start</c>. The
/// class has no nested type.</para>
/// </remarks>
public sealed class FieldRecordInfo : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -2860082302140462690L;

    /// <summary>Action command of the change-log menu item (Java <c>CHANGE_LOG_COMMAND</c>).</summary>
    public const string CHANGE_LOG_COMMAND = "ChangeLog";

    /// <summary>
    /// Preference type "Client" (Java <c>MRole.PREFERENCETYPE_Client</c>; the ported <see cref="MRole"/> does not declare it).
    /// </summary>
    public const string PREFERENCETYPE_Client = "C";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(FieldRecordInfo));

    /// <summary>The menu icon (Java <c>s_icon</c>, the <c>ChangeLog16.png</c> resource).</summary>
    private static readonly Image? s_icon = AIcon.GetIcon(AIcon.Previous);

    /// <summary>Table (Java <c>AD_Table_ID</c>).</summary>
    private readonly int m_AD_Table_ID;

    /// <summary>Column (Java <c>AD_Column_ID</c>).</summary>
    private readonly int m_AD_Column_ID;

    /// <summary>Record (Java <c>Record_ID</c>).</summary>
    private readonly int m_Record_ID;

    /// <summary>Record UUID (Java <c>UUID</c>).</summary>
    private readonly string? m_UUID;

    private readonly CPanel m_mainPanel = new();
    private readonly CScrollPane m_scrollPane = new();
    private readonly CTable m_table = new();
    private readonly ConfirmPanel m_confirmPanel = new(false);

    /// <summary>The data (Java <c>m_data</c>).</summary>
    private readonly List<List<string?>> m_data = [];

    /// <summary>Date/time format (Java <c>m_dateTimeFormat</c>).</summary>
    private readonly SimpleDateFormat m_dateTimeFormat =
        DisplayType.GetDateFormat(DisplayType.DateTime, Env.GetLanguage(Env.GetCtx()));

    /// <summary>Date format (Java <c>m_dateFormat</c> — built with <c>DisplayType.DateTime</c> in Java too).</summary>
    private readonly SimpleDateFormat m_dateFormat =
        DisplayType.GetDateFormat(DisplayType.DateTime, Env.GetLanguage(Env.GetCtx()));

    /// <summary>Number format (Java <c>m_numberFormat</c>).</summary>
    private readonly DecimalFormat m_numberFormat =
        DisplayType.GetNumberFormat(DisplayType.Number, Env.GetLanguage(Env.GetCtx()));

    /// <summary>Amount format (Java <c>m_amtFormat</c>).</summary>
    private readonly DecimalFormat m_amtFormat =
        DisplayType.GetNumberFormat(DisplayType.Amount, Env.GetLanguage(Env.GetCtx()));

    /// <summary>Integer format (Java <c>m_intFormat</c>).</summary>
    private readonly DecimalFormat m_intFormat =
        DisplayType.GetNumberFormat(DisplayType.Integer, Env.GetLanguage(Env.GetCtx()));

    /// <summary>
    /// Creates and shows the field change history (Java
    /// <c>FieldRecordInfo(Frame, String, int, int, int, String)</c>).
    /// </summary>
    /// <param name="owner">the owner window, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="AD_Table_ID">the table id.</param>
    /// <param name="AD_Column_ID">the column id.</param>
    /// <param name="Record_ID">the record id.</param>
    /// <param name="uuid">the record UUID, or <see langword="null"/>.</param>
    public FieldRecordInfo(Form? owner, string? title, int AD_Table_ID, int AD_Column_ID, int Record_ID, string? uuid)
        : base(owner, title, true)
    {
        m_AD_Table_ID = AD_Table_ID;
        m_AD_Column_ID = AD_Column_ID;
        m_Record_ID = Record_ID;
        m_UUID = uuid;

        try
        {
            JbInit(DynInit(title));
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, string.Empty, ex);
        }

        //	Java: setPreferredSize(new Dimension(1000,512)); pack() has no counterpart, so the client area carries the size.
        ClientSize = new Size(1000, 512);
        MinimumSize = new Size(600, 200);
        PositionCenterWindow(owner, this);
        AEnv.ShowCenterScreen(this);
    }

    /// <summary>
    /// The record UUID the dialog was opened with (port-only read accessor for Java's <c>UUID</c> field, which Java assigns and
    /// never reads).
    /// </summary>
    /// <returns>the UUID, or <see langword="null"/>.</returns>
    public string? GetUUID() => m_UUID;

    /// <summary>
    /// Static layout (Java <c>jbInit(boolean)</c>).
    /// </summary>
    /// <param name="showTable">whether the change-log grid is shown.</param>
    private void JbInit(bool showTable)
    {
        //	Java: getContentPane().add(mainPanel) — a WinForms form is its own content pane.
        m_mainPanel.Dock = DockStyle.Fill;
        Controls.Add(m_mainPanel);
        //
        if (showTable)
        {
            //	The Fill child is added first so the bottom child keeps its edge space.
            m_mainPanel.Controls.Add(m_scrollPane);
            m_scrollPane.Dock = DockStyle.Fill;
            //	Java: scrollPane.getViewport().add(table) — the ported pane is its own viewport.
            m_scrollPane.GetViewport().Controls.Add(m_table);
            m_table.Dock = DockStyle.Fill;
            //	Java: scrollPane.setPreferredSize(new Dimension(500,100)).
            m_scrollPane.MinimumSize = new Size(500, 100);
        }

        //
        m_mainPanel.Controls.Add(m_confirmPanel);
        m_confirmPanel.Dock = DockStyle.Bottom;
        m_confirmPanel.AddActionListener(ActionPerformed);
        //	The ported ConfirmPanel registers the listener but does not connect its buttons (Java's addActionListener did).
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
    }

    /// <summary>
    /// Dynamic initialisation: title, role check and the change-log query (Java <c>dynInit</c>).
    /// </summary>
    /// <param name="title">the dialog title.</param>
    /// <returns><see langword="true"/> when the table was initialised.</returns>
    private bool DynInit(string? title)
    {
        //	Title
        if (m_AD_Table_ID != 0)
        {
            var table = MTable.Get(Env.GetCtx(), m_AD_Table_ID);
            Text = title + " - " + table?.GetTableName();
        }

        //	Only Client Preference can view Change Log
        if (!string.Equals(PREFERENCETYPE_Client, MRole.GetDefault().PreferenceType, StringComparison.Ordinal))
        {
            return false;
        }

        if (m_Record_ID == 0)
        {
            return false;
        }

        //	Data
        const string sql = "SELECT AD_Column_ID, Updated, UpdatedBy, OldValue, NewValue "
            + "FROM AD_ChangeLog "
            + "WHERE AD_Table_ID=? AND Record_ID=? AND AD_Column_ID=? "
            + "ORDER BY Updated DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_AD_Table_ID, m_Record_ID, m_AD_Column_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                AddLine(JdbcRead.GetInt(rs, 1), JdbcRead.GetTimestamp(rs, 2), JdbcRead.GetInt(rs, 3),
                    JdbcRead.GetString(rs, 4), JdbcRead.GetString(rs, 5));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        //
        var columnNames = new List<string>
        {
            Msg.Translate(Env.GetCtx(), "NewValue"),
            Msg.Translate(Env.GetCtx(), "OldValue"),
            Msg.Translate(Env.GetCtx(), "UpdatedBy"),
            Msg.Translate(Env.GetCtx(), "Updated"),
        };
        m_table.Columns.Clear();
        m_table.Rows.Clear();
        foreach (var columnName in columnNames)
        {
            _ = m_table.Columns.Add(columnName, columnName);
        }

        foreach (var line in m_data)
        {
            var values = new object?[line.Count];
            for (var index = 0; index < values.Length; index++)
            {
                values[index] = line[index];
            }

            _ = m_table.Rows.Add(values);
        }

        m_table.AutoSize(false);
        return true;
    }

    /// <summary>
    /// Adds one change-log line with its formatted old/new values (Java <c>addLine</c>).
    /// </summary>
    /// <param name="AD_Column_ID">the column id.</param>
    /// <param name="Updated">the update timestamp, or <see langword="null"/>.</param>
    /// <param name="UpdatedBy">the updating user id.</param>
    /// <param name="OldValue">the old value, or <see langword="null"/>.</param>
    /// <param name="NewValue">the new value, or <see langword="null"/>.</param>
    private void AddLine(int AD_Column_ID, DateTime? Updated, int UpdatedBy, string? OldValue, string? NewValue)
    {
        var line = new List<string?>();
        //	Column
        var column = MColumn.Get(Env.GetCtx(), AD_Column_ID);
        //
        if (OldValue is not null && OldValue == MChangeLog.NULL)
        {
            OldValue = null;
        }

        var showOldValue = OldValue;
        if (NewValue is not null && NewValue == MChangeLog.NULL)
        {
            NewValue = null;
        }

        var showNewValue = NewValue;
        //
        try
        {
            var referenceId = column.GetAD_Reference_ID();
            if (DisplayType.IsText(referenceId))
            {
                //	nothing to format
            }
            else if (referenceId == DisplayType.YesNo)
            {
                if (OldValue is not null)
                {
                    var yes = OldValue == "true" || OldValue == "Y";
                    showOldValue = Msg.GetMsg(Env.GetCtx(), yes ? "Y" : "N");
                }

                if (NewValue is not null)
                {
                    var yes = NewValue == "true" || NewValue == "Y";
                    showNewValue = Msg.GetMsg(Env.GetCtx(), yes ? "Y" : "N");
                }
            }
            else if (referenceId == DisplayType.Amount)
            {
                if (OldValue is not null)
                {
                    showOldValue = m_amtFormat.Format(decimal.Parse(OldValue, CultureInfo.InvariantCulture));
                }

                if (NewValue is not null)
                {
                    showNewValue = m_amtFormat.Format(decimal.Parse(NewValue, CultureInfo.InvariantCulture));
                }
            }
            else if (referenceId == DisplayType.Integer)
            {
                if (OldValue is not null)
                {
                    showOldValue = m_intFormat.Format(int.Parse(OldValue, CultureInfo.InvariantCulture));
                }

                if (NewValue is not null)
                {
                    showNewValue = m_intFormat.Format(int.Parse(NewValue, CultureInfo.InvariantCulture));
                }
            }
            else if (DisplayType.IsNumeric(referenceId))
            {
                if (OldValue is not null)
                {
                    showOldValue = m_numberFormat.Format(decimal.Parse(OldValue, CultureInfo.InvariantCulture));
                }

                if (NewValue is not null)
                {
                    showNewValue = m_numberFormat.Format(decimal.Parse(NewValue, CultureInfo.InvariantCulture));
                }
            }
            else if (referenceId == DisplayType.Date)
            {
                if (OldValue is not null)
                {
                    showOldValue = m_dateFormat.Format(ParseTimestamp(OldValue));
                }

                if (NewValue is not null)
                {
                    showNewValue = m_dateFormat.Format(ParseTimestamp(NewValue));
                }
            }
            else if (referenceId == DisplayType.DateTime)
            {
                if (OldValue is not null)
                {
                    showOldValue = m_dateTimeFormat.Format(ParseTimestamp(OldValue));
                }

                if (NewValue is not null)
                {
                    showNewValue = m_dateTimeFormat.Format(ParseTimestamp(NewValue));
                }
            }
            else if (DisplayType.IsLookup(referenceId))
            {
                var lookup = MLookupFactory.Get(Env.GetCtx(), 0, AD_Column_ID, referenceId,
                    Env.GetLanguage(Env.GetCtx()), column.GetColumnName() ?? string.Empty,
                    column.GetAD_Reference_Value_ID(), column.IsParent(), null);
                if (OldValue is not null)
                {
                    object key = OldValue;
                    var pp = lookup.Get(key);
                    if (pp is not null)
                    {
                        showOldValue = pp.Name;
                    }
                }

                if (NewValue is not null)
                {
                    object key = NewValue;
                    var pp = lookup.Get(key);
                    if (pp is not null)
                    {
                        showNewValue = pp.Name;
                    }
                }
            }
            else if (DisplayType.IsLOB(referenceId))
            {
                //	nothing to format
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Warning, OldValue + "->" + NewValue, ex);
        }

        //
        line.Add(showNewValue);
        line.Add(showOldValue);
        //	UpdatedBy
        var user = MUser.Get(Env.GetCtx(), UpdatedBy);
        line.Add(user.Name);
        //	Updated
        line.Add(Updated is { } updated ? m_dateFormat.Format(updated) : null);

        m_data.Add(line);
    }

    /// <summary>
    /// Parses a JDBC timestamp (Java <c>Timestamp.valueOf(String)</c>; a malformed value throws, so the caller's
    /// <c>catch</c> keeps Java's behaviour).
    /// </summary>
    /// <param name="value">the stored value.</param>
    /// <returns>the timestamp.</returns>
    private static DateTime ParseTimestamp(string value)
        => DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.None);

    /// <summary>
    /// Action listener: closes the dialog on any action (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = actionCommand;
        _ = source;
        Dispose();
    }

    /// <summary>
    /// Adds the change-log menu item to a popup menu (Java <c>addMenu(ActionListener, JPopupMenu)</c>).
    /// </summary>
    /// <param name="l">the action listener, invoked with <see cref="CHANGE_LOG_COMMAND"/>.</param>
    /// <param name="popupMenu">the popup menu receiving the item.</param>
    /// <returns>the added menu item.</returns>
    public static CMenuItem AddMenu(AppsAction.ActionListenerHandler l, ContextMenuStrip popupMenu)
    {
        var text = Msg.GetElement(Env.GetCtx(), "AD_ChangeLog_ID");
        //	Java: new CMenuItem(text, s_icon) — without the icon font the text-only constructor is the equivalent.
        var icon = s_icon;
        var mi = icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
        //	Java: mi.setActionCommand(CHANGE_LOG_COMMAND) — a ToolStripMenuItem keeps it in Tag.
        mi.Tag = CHANGE_LOG_COMMAND;
        mi.Click += (_, _) => l(CHANGE_LOG_COMMAND, null);
        popupMenu.Items.Add(mi);
        return mi;
    }

    /// <summary>
    /// Opens the field change history for a grid field (Java <c>start(GridField)</c>).
    /// </summary>
    /// <param name="mField">the field whose change log is shown.</param>
    public static void Start(GridField mField)
    {
        var windowNo = mField.GetWindowNo();
        //	Java: Frame frame = Env.getWindow(WindowNo) — the ported Env has no window-by-number lookup, so the opened
        //	AWindow carrying that number is used and the active form is the fallback.
        Form? frame = null;
        foreach (Form openForm in Application.OpenForms)
        {
            if (openForm is AWindow aWindow && aWindow.GetWindowNo() == windowNo)
            {
                frame = aWindow;
                break;
            }
        }

        frame ??= Form.ActiveForm;
        //	Java reads the tab id/uuid through the field's grid tab; the ported GridField/GridTab expose the same members.
        var gridTab = mField.GetGridTab();
        _ = new FieldRecordInfo(frame, mField.GetColumnName(), gridTab?.GetAD_Table_ID() ?? 0,
            mField.GetAD_Column_ID(), gridTab?.GetRecord_ID() ?? 0, gridTab?.GetUUID());
    }

    /// <summary>
    /// Positions a window centred over its parent (Java <c>AEnv.positionCenterWindow</c>; the ported <see cref="AEnv"/> only
    /// centres on the screen, so the Java body is reproduced here).
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to position.</param>
    private static void PositionCenterWindow(Form? parent, Form window)
    {
        if (parent is null)
        {
            AEnv.PositionCenterScreen(window);
            return;
        }

        var screen = Screen.FromControl(window).WorkingArea;

        var size = window.Size;
        if (size.Height > screen.Height)
        {
            size.Height = screen.Height;
        }

        if (size.Width > screen.Width)
        {
            size.Width = screen.Width;
        }

        window.Size = size;

        var parentBounds = parent.Bounds;
        if (parentBounds.X == parentBounds.Y && parentBounds.X == 0)
        {
            AEnv.PositionCenterScreen(window);
            return;
        }

        var x = parentBounds.X + ((parentBounds.Width - size.Width) / 2);
        if (x < 0)
        {
            x = 0;
        }

        var y = parentBounds.Y + ((parentBounds.Height - size.Height) / 2);
        if (y < 0)
        {
            y = 0;
        }

        if (x + size.Width > screen.Width)
        {
            x = screen.Width - size.Width;
        }

        if (y + size.Height > screen.Height)
        {
            y = screen.Height - size.Height;
        }

        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(screen.X + x, screen.Y + y);
    }
}
