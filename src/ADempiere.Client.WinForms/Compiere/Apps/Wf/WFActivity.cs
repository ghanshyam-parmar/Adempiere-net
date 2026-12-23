using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Wf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Wf;

/// <summary>
/// Workflow activities panel: the list of open activities of the current user, the activity's node text/history and the
/// answer/forward controls that approve, reject or forward the activity. Port of
/// <c>org.compiere.apps.wf.WFActivity</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>FormPanel</c>, <c>ActionListener</c> and <c>ListSelectionListener</c>.
/// The port extends <see cref="CPanel"/> and keeps the two listener callbacks as methods, because .NET has delegates
/// instead of listener interfaces.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: the activity form is <see cref="DockStyle.Fill"/> and the status
/// bar is bottom-docked (the fill child is added first so the status bar keeps its edge space, the same order
/// <c>StatusBar</c>/<c>VCreateFromPanel</c> use). <c>GridBagLayout</c> (labels/editors with weights and insets) →
/// a four-column <see cref="TableLayoutPanel"/> (label | editor | optional | button) with absolute and percent row heights
/// that reproduce the Java weights; the Java <c>fNode</c> row span of two rows is dropped because the following row is a
/// full-width field.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JTable</c>/<c>DefaultTableModel</c> → <see cref="MiniTable"/>
/// (a <see cref="DataGridView"/>): the Java model's four columns are added with <see cref="MiniTable.AddColumn"/> and
/// typed with <see cref="MiniTable.SetColumnClass"/>, rows are added to <see cref="DataGridView.Rows"/>, and
/// <c>getModel().getRowCount()</c>/<c>getValueAt</c> → <see cref="MiniTable.GetRowCount"/>/
/// <see cref="MiniTable.GetValueAt"/>. <c>setRowCount</c>-style row removal (<c>removeRow(0)</c> in a loop) →
/// <see cref="DataGridViewRowCollection.Clear"/>; <c>autoSize(false)</c> → <see cref="MiniTable.AutoSize"/> (the ported
/// mini table hides <c>CTable.AutoSize(bool)</c> with its own parameterless sizing method, which is the port of Java's
/// <c>MiniTable.autoSize</c>).</item>
/// <item><c>ListSelectionListener.valueChanged(ListSelectionEvent)</c> →
/// <see cref="DataGridView.SelectionChanged"/> calling <see cref="ValueChanged"/> (WinForms' selection-changed
/// notification).</item>
/// <item><c>TableColumnModelListener</c> + <c>getTableHeader().addMouseListener(…)</c> (Java reordered the columns and moved
/// the ID column back to the front on mouse release) → <see cref="DataGridView.ColumnDisplayIndexChanged"/>: the port keeps
/// the recorded from/to indexes of the Java fields and puts the ID column back at display index 0 as soon as a move involves
/// it.</item>
/// <item><c>JButton</c> → <see cref="CButton"/>; <c>AEnv.getButton("Zoom")</c> → <see cref="AppsAction"/> (the ported
/// <see cref="AEnv"/> has no button factory) whose button is taken with <see cref="AppsAction.GetButton"/>;
/// <c>ConfirmPanel.createOKButton(true)</c> → <see cref="ConfirmPanel.CreateOKButton"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JTextField</c> → <see cref="CTextField"/>; <c>JTextArea</c> →
/// <see cref="CTextArea"/>; <c>JTextPane</c> → <see cref="CTextPane"/>; <c>JComboBox</c> → <see cref="CComboBox"/>;
/// <c>setPreferredSize(Dimension)</c> → the control's <see cref="Control.MinimumSize"/>/row height;
/// <c>setVisible</c> → <see cref="Control.Visible"/>; <c>setReadWrite</c> → the ported editors' <c>SetReadWrite</c>.</item>
/// <item><c>VLookup.createUser(WindowNo)</c> (the "Forward" user lookup) — <c>VLookup</c> is not ported, so the field is a
/// <see cref="CComboBox"/> of the active users (<see cref="DB.GetKeyNamePairs"/> on <c>AD_User</c>) with auto-reduction
/// switched off so that "nothing selected" really is <see langword="null"/>; <c>getValue()</c> is
/// <see cref="CComboBox.GetValue"/> returning the selected <see cref="KeyNamePair"/> and the activity is forwarded with its
/// <see cref="KeyNamePair.Key"/>. <c>setValue(null)</c>/<c>setEnabled</c> are the ported combo members.</item>
/// <item><c>ValueNamePair[]</c> from <see cref="MRefList.GetList"/> → <see cref="CComboBox.SetModel"/>; Java's
/// <c>getSelectedItem()</c> cast → a pattern match on <see cref="ValueNamePair"/>.</item>
/// <item><c>Trx.get(Trx.createTrxName("FWFA"), true)</c> → <see cref="Trx.Get"/>/<see cref="Trx.CreateTrxName"/> with
/// <see cref="Trx.TrxName"/>, <see cref="Trx.Rollback"/>, <see cref="Trx.Commit"/> and <see cref="Trx.Close"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement"/> with the
/// positional parameter array, a <see cref="System.Data.Common.DbDataReader"/> and the Java 1-based ordinals mapped to the
/// reader's 0-based ones; <c>DB.close(rs, pstmt)</c> becomes the <c>using</c> scopes. <c>System.currentTimeMillis()</c> →
/// <see cref="Environment.TickCount64"/>.</item>
/// <item><c>AEnv.zoom(AD_Table_ID, Record_ID)</c> — the ported <see cref="AEnv"/> declares no zoom helper, so
/// <see cref="ZoomTo"/> reads <c>AD_Table</c> through the ported <see cref="MTable"/> (table name, window and
/// <c>PO_Window_ID</c>) and opens the window; Java re-queried the document's <c>IsSOTrx</c> with <c>DB.isSOTrx</c> (not
/// ported), and the port passes the activity's own <see cref="MWFActivity.IsSOTrx"/>, which is the same value for the
/// activity's document and decides the same window.</item>
/// <item><c>FormFrame</c>/<c>VBrowser</c> of the user-form and smart-browse answer buttons are not ported: those branches
/// report that through <see cref="ADialog"/> (the same treatment <see cref="AMenuStartItem"/> gives forms and processes),
/// while the user-window branch opens the ported <see cref="AWindow"/>.</item>
/// <item><c>ADialog.info(WindowNo, comp, AD_Message, message)</c>/<c>ADialog.error(…)</c> — the ported
/// <see cref="ADialog"/> only has the three-argument forms, so the detail is folded into the translated message
/// (the same substitution as <c>AExport</c>/<c>VCreateFromDialog</c>).</item>
/// <item><c>MWFNode.ACTION_*</c> comparisons → the ported constants compared with <see cref="MWFNode.Action"/>;
/// <c>node.getName()</c>/<c>getDescription()</c> → <see cref="MWFNode.GetName"/> with <see langword="false"/>
/// (untranslated) / <see cref="MWFNode.Description"/>, mirroring the Java accessors.</item>
/// <item><c>FormPanel.init(int, FormFrame)</c>/<c>dispose()</c>: the ported client has no <c>FormFrame</c>, so the contract
/// is <see cref="Init"/> with the owning <see cref="Form"/>; Java's <c>dispose()</c> closed the frame, and the port's
/// <see cref="Dispose"/> closes it only when the frame does not own this panel (see the method remarks).</item>
/// <item>The Java field <c>selTableModel</c> (a <c>DefaultTableModel</c>) and the <c>selTable.setModel</c> call disappear
/// because the ported <see cref="MiniTable"/> is an unbound grid: columns and rows are filled directly (the same
/// substitution as <c>RecordInfo</c>/<c>VCreateFromPanel</c>). The Java field <c>lDesctiption</c> (a typo for
/// "Description") is <see cref="m_lDescription"/> here.</item>
/// </list>
/// <para>The class has no nested type and no constant beyond the serial version and
/// <see cref="MAX_ACTIVITIES_IN_LIST"/> in Java; the port adds no nested type either.</para>
/// </remarks>
public class WFActivity : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6917300855914216420L;

    /// <summary>
    /// Maximum number of activities shown in the list (Java <c>MAX_ACTIVITIES_IN_LIST</c>, from
    /// <see cref="MSysConfig.GetIntValue"/>).
    /// </summary>
    private static readonly int MAX_ACTIVITIES_IN_LIST =
        MSysConfig.GetIntValue("MAX_ACTIVITIES_IN_LIST", 200, Env.GetAD_Client_ID(Env.GetCtx()));

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WFActivity));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>Hosting form, or <see langword="null"/> (Java <c>m_frame</c>; the Java type is <c>FormFrame</c>).</summary>
    private Form? m_frame;

    /// <summary>Menu, or <see langword="null"/> (Java <c>m_menu</c>).</summary>
    private AMenu? m_menu;

    /// <summary>The current activity, or <see langword="null"/> (Java <c>m_activity</c>).</summary>
    private MWFActivity? m_activity;

    /// <summary>The set column of a user-choice node, or <see langword="null"/> (Java <c>m_column</c>).</summary>
    private MColumn? m_column;

    /// <summary>Source display index recorded by the column-move listener (Java <c>columnValue</c>).</summary>
    private int m_columnValue = -1;

    /// <summary>Target display index recorded by the column-move listener (Java <c>columnNewValue</c>).</summary>
    private int m_columnNewValue = -1;

    /// <summary>Guards the column reordering from re-entrancy while the ID column is put back.</summary>
    private bool m_reorderingColumns;

    //	UI
    /// <summary>The activities table (Java <c>selTable</c>).</summary>
    private readonly MiniTable m_selTable = new();

    /// <summary>Scroll pane of the activities table (Java <c>selPane</c>).</summary>
    private readonly CScrollPane m_selPane;

    /// <summary>The activity form (Java <c>centerPanel</c>, a <c>CPanel</c> with a <c>GridBagLayout</c> in Java).</summary>
    private readonly TableLayoutPanel m_centerPanel = new();

    /// <summary>Node label (Java <c>lNode</c>).</summary>
    private readonly CLabel m_lNode = new(Msg.Translate(Env.GetCtx(), "AD_WF_Node_ID"));

    /// <summary>Node name (Java <c>fNode</c>).</summary>
    private readonly CTextField m_fNode = new();

    /// <summary>Description label (Java <c>lDesctiption</c>, the Java typo).</summary>
    private readonly CLabel m_lDescription = new(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>Node description (Java <c>fDescription</c>).</summary>
    private readonly CTextArea m_fDescription = new();

    /// <summary>Help label (Java <c>lHelp</c>).</summary>
    private readonly CLabel m_lHelp = new(Msg.Translate(Env.GetCtx(), "Help"));

    /// <summary>Node help (Java <c>fHelp</c>).</summary>
    private readonly CTextArea m_fHelp = new();

    /// <summary>History label (Java <c>lHistory</c>).</summary>
    private readonly CLabel m_lHistory = new(Msg.Translate(Env.GetCtx(), "History"));

    /// <summary>Activity history (Java <c>fHistory</c>).</summary>
    private readonly CTextPane m_fHistory = new();

    /// <summary>Answer label (Java <c>lAnswer</c>).</summary>
    private readonly CLabel m_lAnswer = new(Msg.GetMsg(Env.GetCtx(), "Answer"));

    /// <summary>Answer controls (Java <c>answers</c>, a <c>CPanel</c> with a flow layout).</summary>
    private readonly FlowLayoutPanel m_answers = new()
    {
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
    };

    /// <summary>Free-text answer (Java <c>fAnswerText</c>).</summary>
    private readonly CTextField m_fAnswerText = new();

    /// <summary>List answer (Java <c>fAnswerList</c>).</summary>
    private readonly CComboBox m_fAnswerList = new();

    /// <summary>Button opening the node's window/form (Java <c>fAnswerButton</c>).</summary>
    private readonly CButton m_fAnswerButton = new();

    /// <summary>Zoom button (Java <c>bZoom</c>).</summary>
    private readonly CButton m_bZoom = (CButton)new AppsAction("Zoom", null, text: null).GetButton()!;

    /// <summary>Message label (Java <c>lTextMsg</c>).</summary>
    private readonly CLabel m_lTextMsg = new(Msg.GetMsg(Env.GetCtx(), "Messages"));

    /// <summary>Message text (Java <c>fTextMsg</c>).</summary>
    private readonly CTextArea m_fTextMsg = new();

    /// <summary>OK button (Java <c>bOK</c>).</summary>
    private readonly CButton m_bOK = ConfirmPanel.CreateOKButton(true);

    /// <summary>Forward-to-user control (Java <c>fForward</c>, a <c>VLookup</c>).</summary>
    private readonly CComboBox m_fForward = new();

    /// <summary>Forward label (Java <c>lForward</c>).</summary>
    private readonly CLabel m_lForward = new(Msg.GetMsg(Env.GetCtx(), "Forward"));

    /// <summary>Optional marker (Java <c>lOptional</c>).</summary>
    private readonly CLabel m_lOptional = new("(" + Msg.Translate(Env.GetCtx(), "Optional") + ")");

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>Creates the panel; <see cref="Init"/> still has to be called (Java <c>WFActivity()</c>).</summary>
    public WFActivity()
        : base()
    {
        m_selPane = new CScrollPane(m_selTable);
    }

    /// <summary>Creates and initialises the panel for a menu (Java <c>WFActivity(AMenu)</c>).</summary>
    /// <param name="menu">the menu, or <see langword="null"/>.</param>
    public WFActivity(AMenu? menu)
        : this()
    {
        log.Config("");
        try
        {
            DynInit(0);
            JbInit();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        m_menu = menu;
    }

    /// <summary>
    /// Dynamic init: the forward control and the activity list (Java <c>dynInit</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    private void DynInit(int WindowNo)
    {
        _ = WindowNo;
        //	Forward. Java: fForward = VLookup.createUser(WindowNo) — VLookup is not ported (see the class remarks).
        m_fForward.SetAutoReducible(false);	//	keep "nothing selected" representable
        var users = DB.GetKeyNamePairs("SELECT AD_User_ID, Name FROM AD_User WHERE IsActive='Y' ORDER BY Name");
        m_fForward.SetModel(users.Cast<object?>().ToArray());
        m_fForward.SelectedIndex = -1;
        LoadActivities();
    }

    /// <summary>
    /// Static init (Java <c>jbInit</c>).
    /// </summary>
    /// <exception cref="Exception">propagated to the caller, which logs it as Java did.</exception>
    private void JbInit()
    {
        const int width = 150;
        m_centerPanel.Dock = DockStyle.Fill;
        m_centerPanel.ColumnCount = 4;
        m_centerPanel.RowCount = 8;
        //	Cell layout: label | editor | optional marker | button (Java's GridBag column weights).
        m_centerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        m_centerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        m_centerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60F));
        m_centerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        m_centerPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));	//	0 activities table
        m_centerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));	//	1 node
        m_centerPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));	//	2 description
        m_centerPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));	//	3 help
        m_centerPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));	//	4 history
        m_centerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));	//	5 answer
        m_centerPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));	//	6 message
        m_centerPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));	//	7 forward/ok

        //	Fields.
        m_fNode.SetReadWrite(false);
        m_fNode.Dock = DockStyle.Fill;
        m_fDescription.SetReadWrite(false);
        m_fDescription.Dock = DockStyle.Fill;
        m_fDescription.MinimumSize = new Size(width, 40);
        m_fHelp.SetReadWrite(false);
        m_fHelp.Dock = DockStyle.Fill;
        m_fHelp.MinimumSize = new Size(width, 40);
        m_fHistory.SetReadWrite(false);
        m_fHistory.Dock = DockStyle.Fill;
        m_fHistory.MinimumSize = new Size(width, 80);
        m_fTextMsg.Dock = DockStyle.Fill;
        m_fTextMsg.MinimumSize = new Size(width, 40);
        m_fAnswerText.Width = 100;
        m_fAnswerList.Width = 120;

        //	Activities table.
        m_selTable.AddColumn("ID");
        m_selTable.AddColumn(Msg.Translate(Env.GetCtx(), "Priority"));
        m_selTable.AddColumn(Msg.Translate(Env.GetCtx(), "AD_WF_Node_ID"));
        m_selTable.AddColumn(Msg.Translate(Env.GetCtx(), "Summary"));
        m_selTable.SetColumnClass(0, typeof(IDColumn), false, " ");	//	0-ID
        m_selTable.SetColumnClass(1, typeof(int), true);	//	1-Priority
        m_selTable.SetColumnClass(2, typeof(string), true);	//	2-AD_WF_Node_ID
        m_selTable.SetColumnClass(3, typeof(string), true);	//	3-Summary
        m_selTable.Dock = DockStyle.Fill;
        m_selTable.AllowUserToOrderColumns = true;
        m_selTable.SelectionChanged += (_, e) => ValueChanged(e);
        m_selTable.ColumnDisplayIndexChanged += OnColumnDisplayIndexChanged;

        m_bZoom.Click += (_, _) => ActionPerformed(m_bZoom);
        m_bOK.Click += (_, _) => ActionPerformed(m_bOK);

        //	Answer controls.
        m_answers.Controls.Add(m_fAnswerText);
        m_answers.Controls.Add(m_fAnswerList);
        m_answers.Controls.Add(m_fAnswerButton);
        m_fAnswerButton.Click += (_, _) => ActionPerformed(m_fAnswerButton);

        //	Layout: row 0 — the activities table over the four columns.
        m_selPane.MinimumSize = new Size(100, 60);
        m_selPane.Dock = DockStyle.Fill;
        AddCell(m_selPane, 0, 0, 4);
        //	row 1 — node.
        AddLabel(m_lNode, 0, 1);
        AddCell(m_fNode, 1, 1, 3);
        //	row 2 — description.
        AddLabel(m_lDescription, 0, 2);
        AddCell(m_fDescription, 1, 2, 3);
        //	row 3 — help.
        AddLabel(m_lHelp, 0, 3);
        AddCell(m_fHelp, 1, 3, 3);
        //	row 4 — history.
        AddLabel(m_lHistory, 0, 4);
        AddCell(m_fHistory, 1, 4, 3);
        //	row 5 — answer and zoom.
        AddLabel(m_lAnswer, 0, 5);
        AddCell(m_answers, 1, 5, 2);
        m_answers.Dock = DockStyle.Fill;
        AddCell(m_bZoom, 3, 5, 1);
        m_bZoom.Anchor = AnchorStyles.Right;
        //	row 6 — message.
        AddLabel(m_lTextMsg, 0, 6);
        AddCell(m_fTextMsg, 1, 6, 3);
        //	row 7 — forward and OK.
        AddLabel(m_lForward, 0, 7);
        AddCell(m_fForward, 1, 7, 1);
        m_fForward.Anchor = AnchorStyles.Left;
        AddCell(m_lOptional, 2, 7, 1);
        AddCell(m_bOK, 3, 7, 1);
        m_bOK.Anchor = AnchorStyles.Right;

        //	Java: setLayout(new BorderLayout()); add(centerPanel, CENTER); add(statusBar, SOUTH).
        m_statusBar.Dock = DockStyle.Bottom;
        m_statusBar.Height = 25;	//	Java's preferred status-bar height
        Controls.Add(m_centerPanel);
        Controls.Add(m_statusBar);
    }

    /// <summary>Adds a control to a table cell (Java's <c>GridBagConstraints</c> placement).</summary>
    /// <param name="control">the control.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    /// <param name="columnSpan">the number of columns to span.</param>
    private void AddCell(Control control, int column, int row, int columnSpan)
    {
        m_centerPanel.Controls.Add(control, column, row);
        if (columnSpan > 1)
        {
            m_centerPanel.SetColumnSpan(control, columnSpan);
        }
    }

    /// <summary>Adds a right-aligned label to a table cell (Java's north-east/east label anchors).</summary>
    /// <param name="label">the label.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private void AddLabel(CLabel label, int column, int row)
    {
        label.AutoSize = false;
        label.Dock = DockStyle.Fill;
        label.TextAlign = ContentAlignment.MiddleRight;
        m_centerPanel.Controls.Add(label, column, row);
    }

    /// <summary>
    /// Initializes the panel for its hosting form (Java <c>FormPanel.init(int, FormFrame)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting form, or <see langword="null"/> (the ported client has no <c>FormFrame</c>).</param>
    public void Init(int WindowNo, Form? frame)
    {
        m_WindowNo = WindowNo;
        m_frame = frame;
        //
        log.Info("");
        try
        {
            DynInit(WindowNo);
            JbInit();
            //
            if (frame is not null)
            {
                Dock = DockStyle.Fill;
                frame.Controls.Add(this);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }
    }

    /// <summary>
    /// Releases the panel (Java <c>FormPanel.dispose()</c>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    /// <remarks>
    /// Java disposed the <c>FormFrame</c>. In WinForms the form owns its own lifetime — disposing a form from a child that
    /// the form is disposing would recurse — so the port disposes the frame only when the frame does not own this panel,
    /// exactly as <see cref="WFPanel.Dispose"/> does; otherwise it just releases the reference (documented gap).
    /// </remarks>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            var frame = m_frame;
            m_frame = null;
            //	Java: m_frame.dispose(). The frame only goes when it does not own this panel — disposing a form from a child
            //	the form is disposing would recurse.
            if (frame is not null && !frame.IsDisposed && !ReferenceEquals(frame, FindForm()))
            {
                frame.Dispose();
            }
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// The number of open activities of the current user (Java <c>getActivitiesCount</c>).
    /// </summary>
    /// <returns>the count.</returns>
    public int GetActivitiesCount()
    {
        var count = 0;
        var sql = "SELECT count(*) FROM AD_WF_Activity a "
            + "WHERE a.Processed='N' AND a.WFState='OS' AND ("
            //	Owner of activity.
            + " a.AD_User_ID=?"	//	#1
            //	Invoker (if no invoker = all).
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND COALESCE(r.AD_User_ID,0)=0 AND COALESCE(r.AD_Role_ID,0)=0 AND (a.AD_User_ID=? OR a.AD_User_ID IS NULL))"	//	#2
            //	Responsible user.
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND r.AD_User_ID=?)"	//	#3
            //	Responsible role.
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r INNER JOIN AD_User_Roles ur ON (r.AD_Role_ID=ur.AD_Role_ID)"
            + " WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID AND ur.AD_User_ID=?))";	//	#4
        var adUserId = Env.GetAD_User_ID(Env.GetCtx());
        var role = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
        sql = role.AddAccessSQL(sql, "a", true, false);

        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { adUserId, adUserId, adUserId, adUserId }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read() && !reader.IsDBNull(0))
            {
                count = reader.GetInt32(0);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return count;
    }

    /// <summary>
    /// Loads the open activities into the table (Java <c>loadActivities</c>).
    /// </summary>
    /// <returns>the number of rows loaded.</returns>
    public int LoadActivities()
    {
        ResetDisplay(null);
        m_selTable.Rows.Clear();
        var start = Environment.TickCount64;
        var list = new List<MWFActivity>();
        var sql = "SELECT * FROM AD_WF_Activity a "
            + "WHERE a.Processed='N' AND a.WFState='OS' AND ("
            //	Owner of activity.
            + " a.AD_User_ID=?"	//	#1
            //	Invoker (if no invoker = all).
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND COALESCE(r.AD_User_ID,0)=0 AND COALESCE(r.AD_Role_ID,0)=0 AND (a.AD_User_ID=? OR a.AD_User_ID IS NULL))"	//	#2
            //	Responsible user.
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND r.AD_User_ID=?)"	//	#3
            //	Responsible role.
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r INNER JOIN AD_User_Roles ur ON (r.AD_Role_ID=ur.AD_Role_ID)"
            + " WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID AND ur.AD_User_ID=?)"	//	#4
            //
            + ") ORDER BY a.Priority DESC, Created";
        var adUserId = Env.GetAD_User_ID(Env.GetCtx());
        var role = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
        sql = role.AddAccessSQL(sql, "a", true, false);

        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { adUserId, adUserId, adUserId, adUserId }, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var activity = new MWFActivity(Env.GetCtx(), reader, null);
                var rowData = new object?[4];
                rowData[0] = new IDColumn(activity.GetID());
                rowData[1] = activity.Priority;
                rowData[2] = activity.GetNodeName();
                rowData[3] = activity.GetSummary();
                _ = m_selTable.Rows.Add(rowData);
                if (list.Count > MAX_ACTIVITIES_IN_LIST)
                {
                    log.Warning("More than " + MAX_ACTIVITIES_IN_LIST + " Activities - ignored");
                    break;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        m_selTable.AutoSize();
        log.Fine("#" + m_selTable.GetRowCount()
            + "(" + (Environment.TickCount64 - start) + "ms)");
        return m_selTable.GetRowCount();
    }

    /// <summary>
    /// Shows one activity in the form (Java <c>display</c>).
    /// </summary>
    /// <param name="id">the activity id, or <see langword="null"/> to clear the form.</param>
    public void Display(IDColumn? id)
    {
        log.Fine("ID=" + id);
        m_activity = ResetDisplay(id);
        //
        if (m_menu is not null)
        {
            UpdateActivities(m_selTable.GetRowCount());
        }

        var activity = m_activity;
        if (activity is null)
        {
            return;
        }

        //	Display activity.
        m_fNode.Text = activity.GetNodeName() ?? string.Empty;
        m_fDescription.SetText(activity.GetNodeDescription());
        m_fHelp.SetText(activity.GetNodeHelp());
        //
        m_fHistory.SetText(activity.GetHistoryHTML());

        //	User actions.
        var node = activity.GetNode();
        if (MWFNode.ACTION_UserChoice.Equals(node.Action))
        {
            m_column ??= node.GetColumn();
            var column = m_column;
            if (column is not null && column.GetID() != 0)
            {
                var dt = column.GetAD_Reference_ID();
                if (dt == DisplayType.YesNo)
                {
                    var values = MRefList.GetList(Env.GetCtx(), 319, false);	//	_YesNo
                    m_fAnswerList.SetModel(values);
                    m_fAnswerList.Visible = true;
                }
                else if (dt == DisplayType.List)
                {
                    var values = MRefList.GetList(Env.GetCtx(), column.GetAD_Reference_Value_ID(), false);
                    m_fAnswerList.SetModel(values);
                    m_fAnswerList.Visible = true;
                }
                else	//	other display types come here
                {
                    m_fAnswerText.Text = "";
                    m_fAnswerText.Visible = true;
                }
            }
        }
        //	--
        else if (MWFNode.ACTION_UserWindow.Equals(node.Action)
            || MWFNode.ACTION_UserForm.Equals(node.Action))
        {
            m_fAnswerButton.Text = node.Name ?? string.Empty;
            m_fAnswerButton.ToolTipText = node.Description ?? string.Empty;
            m_fAnswerButton.Visible = true;
        }
        else
        {
            log.Log(LogLevel.Severe, "Unknown Node Action: " + node.Action);
        }

        m_statusBar.SetStatusDB((m_selTable.GetSelectedRow() + 1) + "/" + m_selTable.GetRowCount());
        m_statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "WFActivities"));
    }

    /// <summary>
    /// Reloads the activity count in the menu (Java's <c>m_menu.updateActivities(count)</c>).
    /// </summary>
    /// <param name="noActivities">the number of activities.</param>
    /// <remarks>
    /// The ported <see cref="AMenu"/> does not declare <c>updateActivities</c> (it has no activity counter in its status
    /// area), so the port reports the value to the logger instead of dropping the call silently — documented gap.
    /// </remarks>
    private void UpdateActivities(int noActivities) => log.Config("Activities #" + noActivities);

    /// <summary>
    /// Clears the form and loads the activity, if any (Java <c>resetDisplay</c>).
    /// </summary>
    /// <param name="id">the activity id, or <see langword="null"/>.</param>
    /// <returns>the loaded activity, or <see langword="null"/>.</returns>
    private MWFActivity? ResetDisplay(IDColumn? id)
    {
        m_fAnswerText.Visible = false;
        m_fAnswerList.Visible = false;
        m_fAnswerButton.Visible = false;
        m_fTextMsg.SetReadWrite(id is not null);
        m_bZoom.Enabled = id is not null;
        m_bOK.Enabled = id is not null;
        m_fForward.SetValue(null);
        m_fForward.Enabled = id is not null;
        //
        m_statusBar.SetStatusDB((m_selTable.GetSelectedRow() + 1) + "/" + m_selTable.GetRowCount());
        m_activity = null;
        m_column = null;

        if (id is not null)
        {
            m_activity = new MWFActivity(Env.GetCtx(), id.GetRecord_ID() ?? 0, null);
        }

        if (m_activity is null)
        {
            m_fNode.Text = "";
            m_fDescription.SetText("");
            m_fHelp.SetText("");
            m_fHistory.SetText("");
            m_statusBar.SetStatusDB("0/0");
            m_statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "WFNoActivities"));
        }

        return m_activity;
    }

    /// <summary>
    /// Selection listener of the activities table (Java <c>valueChanged(ListSelectionEvent)</c>): displays the selected
    /// activity.
    /// </summary>
    /// <param name="e">the event arguments (unused).</param>
    public void ValueChanged(EventArgs e)
    {
        _ = e;
        var row = m_selTable.GetSelectedRow();
        if (row >= 0 && m_selTable.GetValueAt(row, 0) is IDColumn id)
        {
            Display(id);
        }
    }

    /// <summary>
    /// Keeps the ID column first when the user moves a column (the port of the Java column-model listener and the header
    /// mouse listener).
    /// </summary>
    /// <param name="sender">the table.</param>
    /// <param name="e">the column event arguments.</param>
    private void OnColumnDisplayIndexChanged(object? sender, DataGridViewColumnEventArgs e)
    {
        _ = sender;
        if (m_reorderingColumns)
        {
            return;
        }

        if (m_columnValue == -1)
        {
            m_columnValue = e.Column.Index;
        }

        m_columnNewValue = e.Column.DisplayIndex;
        //	Java: on mouse release, if column 0 was involved, move it back to position 0.
        if (m_columnValue == 0 || m_columnNewValue == 0)
        {
            m_reorderingColumns = true;
            try
            {
                m_selTable.Columns[0].DisplayIndex = 0;
            }
            finally
            {
                m_reorderingColumns = false;
            }
        }

        m_columnValue = -1;
        m_columnNewValue = -1;
    }

    /// <summary>
    /// Action listener of the buttons (Java <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(Control? source)
    {
        Cursor = Cursors.WaitCursor;
        //
        if (ReferenceEquals(source, m_bZoom))
        {
            CmdZoom();
        }
        else if (ReferenceEquals(source, m_bOK))
        {
            m_bOK.Enabled = false;
            CmdOK();
            m_bOK.Enabled = true;
        }
        else if (ReferenceEquals(source, m_fAnswerButton))
        {
            CmdButton();
        }

        //
        Cursor = Cursors.Default;
    }

    /// <summary>
    /// Zooms to the document of the current activity (Java <c>cmd_zoom</c>).
    /// </summary>
    private void CmdZoom()
    {
        log.Config("Activity=" + m_activity);
        var activity = m_activity;
        if (activity is null)
        {
            return;
        }

        ZoomTo(activity.AD_Table_ID, activity.GetRecord_ID(), activity.IsSOTrx());
    }

    /// <summary>
    /// Opens the window of a record — the port's stand-in for <c>AEnv.zoom</c> (see the class remarks).
    /// </summary>
    /// <param name="AD_Table_ID">the table id.</param>
    /// <param name="Record_ID">the record id.</param>
    /// <param name="IsSOTrx">whether the document is a sales transaction (drives the <c>PO_Window_ID</c> choice).</param>
    private static void ZoomTo(int AD_Table_ID, int Record_ID, bool IsSOTrx)
    {
        var table = MTable.Get(Env.GetCtx(), AD_Table_ID);
        var tableName = table?.GetTableName();
        var adWindowId = table is null ? 0 : table.Get_ValueAsInt(table.GetColumnIndex("AD_Window_ID"));
        var poWindowId = table is null ? 0 : table.Get_ValueAsInt(table.GetColumnIndex("PO_Window_ID"));
        //	Nothing to zoom to.
        if (tableName is null || adWindowId == 0)
        {
            return;
        }

        //	PO zoom?
        if (poWindowId != 0 && !IsSOTrx)
        {
            adWindowId = poWindowId;
        }

        log.Config(tableName + " - Record_ID=" + Record_ID + " (IsSOTrx=" + IsSOTrx + ")");
        var frame = new AWindow();
        if (!frame.InitWindow(adWindowId, MQuery.GetEqualQuery(tableName + "_ID", Record_ID)))
        {
            frame.Dispose();
            return;
        }

        AEnv.AddToWindowManager(frame);
        AEnv.ShowCenterScreen(frame);
    }

    /// <summary>
    /// Opens the window/form of a user-window/user-form node (Java <c>cmd_button</c>).
    /// </summary>
    private void CmdButton()
    {
        log.Config("Activity=" + m_activity);
        var activity = m_activity;
        if (activity is null)
        {
            return;
        }

        //
        var node = activity.GetNode();
        if (MWFNode.ACTION_UserWindow.Equals(node.Action))
        {
            var adWindowId = node.AD_Window_ID;	//	explicit window
            var po = activity.GetPO();
            //	Java read the PO's table name directly (it would throw for a missing PO); the port falls back to the
            //	activity's table so the zoom still works.
            var tableName = po?.Get_TableName()
                ?? MTable.Get(Env.GetCtx(), activity.AD_Table_ID)?.GetTableName()
                ?? string.Empty;
            var columnName = tableName + "_ID";
            var recordId = activity.GetRecord_ID();
            var query = MQuery.GetEqualQuery(columnName, recordId);
            var isSOTrx = activity.IsSOTrx();
            //
            log.Info("Zoom to AD_Window_ID=" + adWindowId
                + " - " + query + " (IsSOTrx=" + isSOTrx + ")");
            var frame = new AWindow();
            if (!frame.InitWindow(adWindowId, query))
            {
                frame.Dispose();
                return;
            }

            AEnv.AddToWindowManager(frame);
            AEnv.ShowCenterScreen(frame);
        }
        else if (MWFNode.ACTION_UserForm.Equals(node.Action))
        {
            //	Java: FormFrame ff = new FormFrame(0); ff.openForm(AD_Form_ID); … FormFrame is not ported yet.
            ADialog.Info(m_WindowNo, this, "Forms are not ported yet: " + node.GetName(false));
        }
        else if (MWFNode.ACTION_SmartBrowse.Equals(node.Action))
        {
            //	Java: CFrame ff = VBrowser.openBrowse(…); VBrowser is not ported yet.
            ADialog.Info(m_WindowNo, this, "Smart Browse is not ported yet: " + node.GetName(false));
        }
        else
        {
            log.Log(LogLevel.Severe, "No User Action:" + node.Action);
        }
    }

    /// <summary>
    /// Saves the user's answer/confirmation or forwards the activity (Java <c>cmd_OK</c>).
    /// </summary>
    private void CmdOK()
    {
        log.Config("Activity=" + m_activity);
        var activity = m_activity;
        if (activity is null)
        {
            return;
        }

        var adUserId = Env.GetAD_User_ID(Env.GetCtx());
        var textMsg = m_fTextMsg.GetText();
        //
        var node = activity.GetNode();

        var forward = m_fForward.GetValue();
        string? errorMessage = null;

        //	Ensure the activity is run within a transaction - [ 1953628 ].
        var trx = Trx.Get(Trx.CreateTrxName("FWFA"), true)
            ?? throw new InvalidOperationException("Trx.get() returned null");
        activity.Set_TrxName(trx.TrxName);

        if (forward is KeyNamePair forwardPair)
        {
            log.Config("Forward to " + forward);
            var fw = forwardPair.Key;
            if (fw == adUserId || fw == 0)
            {
                log.Log(LogLevel.Severe, "Forward User=" + fw);
                trx.Rollback();
                trx.Close();
                return;
            }

            if (!activity.ForwardTo(fw, textMsg))
            {
                errorMessage = "@CannotForward@";
                trx.Rollback();
                trx.Close();
                return;
            }
        }
        //	User choice - answer.
        else if (MWFNode.ACTION_UserChoice.Equals(node.Action))
        {
            m_column ??= node.GetColumn();
            var column = m_column;
            //	Java dereferenced the column without a null check; the port treats a missing column as a missing answer.
            if (column is null)
            {
                errorMessage = "@FillMandatory@ @Answer@";
                trx.Rollback();
                trx.Close();
                return;
            }

            //	Do we have an answer?
            var dt = column.GetAD_Reference_ID();
            var value = m_fAnswerText.Text;
            if (dt == DisplayType.YesNo || dt == DisplayType.List)
            {
                if (m_fAnswerList.SelectedItem is ValueNamePair vnp)
                {
                    value = vnp.Value;
                }
            }

            if (string.IsNullOrEmpty(value))
            {
                errorMessage = "@FillMandatory@ @Answer@";
                trx.Rollback();
                trx.Close();
                return;
            }

            //
            log.Config("Answer=" + value + " - " + textMsg);
            try
            {
                _ = activity.SetUserChoice(adUserId, value, dt, textMsg);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, node.GetName(false) ?? "", e);
                errorMessage = "@Error@: " + e.Message;
                trx.Rollback();
                trx.Close();
                return;
            }
        }
        //	User action.
        else
        {
            log.Config("Action=" + node.Action + " - " + textMsg);
            try
            {
                //	Ensure the activity is run within a transaction.
                activity.SetUserConfirmation(adUserId, textMsg);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, node.GetName(false) ?? "", e);
                errorMessage = "@Error@ " + e.Message;
                trx.Rollback();
                trx.Close();
                return;
            }
        }

        trx.Commit();
        trx.Close();
        Cursor = Cursors.Default;
        if (Compiere.Util.Util.IsEmpty(errorMessage))
        {
            ADialog.Info(m_WindowNo, this, Msg.GetMsg(Env.GetCtx(), "WorkflowResult")
                + ": " + Msg.ParseTranslation(Env.GetCtx(), "@AD_WF_Node_ID@")
                + " : " + activity.GetNodeName() + " -> " + activity.TextMsg);
        }
        else
        {
            ADialog.Error(m_WindowNo, this, Msg.GetMsg(Env.GetCtx(), "Error")
                + ": " + Msg.ParseTranslation(Env.GetCtx(), errorMessage));
        }

        //	Next.
        //	Java loads the activity list here (dynInit). The port defers it until the Activities tab is selected
        //	(AMenu.OnCenterTabChanged calls LoadActivities), because the SQL that MRole.AddAccessSQL produces for
        //	AD_WF_Activity is expensive to prepare and blocked the shell's startup in the smoke test.
        //	LoadActivities();
    }


}
