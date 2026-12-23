using Compiere.Apps;
using Compiere.MiniGrid;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Display product attribute instance info: lists the attribute set instances of a product (with their description, lot,
/// serial number, guarantee date, locator and the storage quantities) and returns the chosen one. Port of
/// <c>org.compiere.apps.search.PAttributeInstance</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); Java's two constructors (a
/// <c>JFrame</c> owner and a <c>JDialog</c> owner) collapse into the single <see cref="Form"/>-owner constructor, exactly as
/// <see cref="CDialog"/> documents for its own two families. <c>getContentPane()</c> work disappears because a WinForms form
/// <i>is</i> its content pane.</item>
/// <item><b>Showing the dialog:</b> Java's constructor ends with <c>AEnv.showCenterWindow(parent, this)</c>, i.e. it packs
/// <i>and shows</i> the dialog itself. The port keeps construction side-effect-free like the sibling dialogs
/// (<see cref="Compiere.Grid.Ed.VLocationDialog"/>, <see cref="Compiere.Grid.Ed.VLocatorDialog"/>): the constructor centres
/// the dialog with <see cref="AEnv.PositionCenterScreen"/> and the caller shows it with <see cref="Form.ShowDialog()"/>
/// (<see cref="Compiere.Grid.Ed.VPAttributeDialog.CmdSelect"/> does).</item>
/// <item><c>BorderLayout</c>/<c>ALayout</c>: the Java <c>BorderLayout</c> nesting becomes docking — <c>mainPanel</c>
/// (<see cref="DockStyle.Fill"/>) holds the scroll pane in the centre and the confirm panel at the bottom, and
/// <c>northPanel</c> docks at the top of the dialog. The Java <c>ALayout</c> of <c>northPanel</c> is the ported
/// <see cref="ALayout"/>, with <see cref="ALayout.AddLayoutComponent(Control, object?)"/> receiving the constraint Java passed
/// to <c>Container.add(Component, Object)</c>.</item>
/// <item><c>mainPanel.setPreferredSize(new Dimension(SCREEN_WIDTH, SCREEN_HEIGHT))</c> → the dialog's
/// <see cref="Form.ClientSize"/> (a WinForms control's preferred size is read-only); <c>Toolkit.getDefaultToolkit().getScreenSize()</c>
/// → <see cref="Screen"/>'s primary bounds (<see cref="SystemInformation.VirtualScreen"/> as the fallback), and
/// <c>SCREEN_HEIGHT</c>'s Java expression (<c>height &gt; 600 ? 250 : 105</c>) is kept verbatim.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JTable</c> → the ported <see cref="MiniTable"/> (a
/// <see cref="DataGridView"/>). <c>MiniTable.setRowSelectionAllowed(true)</c> has no port member — the ported grid is always in
/// full-row mode (its own remarks), and the same mode is set explicitly here.</item>
/// <item><c>JCheckBox</c> "Show all" → <see cref="CCheckBox"/>; <c>JButton</c> → the ported <see cref="CButton"/> through
/// <see cref="ConfirmPanel"/>.</item>
/// <item><c>ActionListener</c>/<c>actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>(command, source), the
/// signature of <see cref="AppsAction.ActionListenerHandler"/>; the Java data-line comparisons on <c>e.getActionCommand()</c>
/// and <c>e.getSource()</c> are kept as a string comparison against <see cref="ConfirmPanel.A_OK"/>/<see cref="ConfirmPanel.A_CANCEL"/>
/// and a reference comparison on the check box. The confirm panel is wired with <see cref="ConfirmPanel.AddActionListener"/>
/// plus <see cref="ConfirmPanel.WireButton"/>; the check box uses <see cref="Control.Click"/>.</item>
/// <item><c>ListSelectionListener.valueChanged(ListSelectionEvent)</c> → <see cref="ValueChanged"/> with the ported
/// <see cref="MiniTable.RowSelectionEvent"/> raised by <see cref="DataGridView.SelectionChanged"/> (the substitution
/// <c>Info</c> documents); <c>getSelectionModel().addListSelectionListener(this)</c> is that event.</item>
/// <item><c>MouseListener.mouseClicked</c> → <see cref="Control.MouseDoubleClick"/> calling <see cref="MouseClicked"/>
/// (<c>e.getClickCount() &gt; 1</c> is <see cref="MouseEventArgs.Clicks"/>).</item>
/// <item><c>KeyStroke</c>/<c>InputMap</c>/<c>AbstractAction</c>/<c>ActionMap</c> (the ENTER key mapped to <c>doDispose</c>) →
/// <see cref="Control.KeyDown"/> with <see cref="Keys.Enter"/> calling <see cref="DoDispose"/>; the inner
/// <c>AbstractAction</c> is the private method, as <c>Info</c> does. <c>setMultiSelection(false)</c> is
/// <see cref="MiniTable.SetMultiSelection"/>.</item>
/// <item><c>ColumnInfo</c>/<c>IDColumn</c> → the ported <see cref="ColumnInfo"/> and <see cref="IDColumn"/>; the column
/// <c>Class</c> values become <see cref="Type"/>s (<see cref="string"/>, <see cref="DateTime"/>, <see cref="double"/>,
/// <see cref="int"/>, <see cref="KeyNamePair"/>, <see cref="IDColumn"/>). <c>m_table.prepareTable(...)</c> is
/// <see cref="MiniTable.PrepareTable"/> and <c>loadTable(rs)</c> is <see cref="MiniTable.LoadTable(System.Data.Common.DbDataReader)"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// with the Java <c>setInt</c> calls folded into its positional parameter array, plus a
/// <see cref="System.Data.Common.DbDataReader"/> read through <see cref="JdbcRead"/> (Java's 1-based ordinals become 0-based,
/// and <c>getTimestamp</c>/<c>getBigDecimal</c> read through it as the house rules require); <c>DB.close(rs, pstmt)</c> is the
/// <c>using</c> scope.</item>
/// <item><c>BigDecimal</c>/<c>Integer</c>/<c>Double</c>: only used as the column types (<see cref="Type"/>s) here — the table
/// reads the values itself. <c>Toolkit</c>/<c>Dimension</c> fields become <see cref="Size"/>.</item>
/// <item><c>refresh()</c> cannot keep its name: <see cref="Control.Refresh"/> exists, so the Java private method is the port's
/// <see cref="RefreshTable"/>.</item>
/// <item><c>AEnv.showScreen</c>/<c>AEnv.showCenterWindow</c> are replaced by <see cref="AEnv.PositionCenterScreen"/> in the
/// constructor (Java packed and centred; the port sets the client size from the Java constants and centres).</item>
/// </list>
/// <para><b>Preserved Java behaviour:</b> the static from/where clauses, the zero-quantity and minimum-shelf-life additions of
/// <c>refresh</c>, the <c>ORDER BY</c> split at the last <c>" ORDER BY "</c>, the static (per type, i.e. shared) minimum
/// shelf-life clause of <c>dynInit</c>, the <c>-1</c> sentinel for "cancelled" and the exact button enabling logic are
/// unchanged. The Java quirks are kept: <c>dynInit</c> assigns <c>ShelfLifeMinDays</c> twice (the second assignment wins),
/// and the <c>IDColumn</c> key column is the first column of the table.</para>
/// </remarks>
public class PAttributeInstance : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -3743466565716139916L;

    /// <summary>The screen size Java read from <c>Toolkit.getDefaultToolkit().getScreenSize()</c>.</summary>
    private static readonly Size s_screenSize = GetScreenSize();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(PAttributeInstance));

    /// <summary>The dialog width Java derives from the screen width (Java <c>SCREEN_WIDTH</c>).</summary>
    protected readonly int SCREEN_WIDTH = s_screenSize.Width > 1500 ? 1500 : s_screenSize.Width - 100;

    /// <summary>The dialog height Java derives from the screen height (Java <c>SCREEN_HEIGHT</c>).</summary>
    protected readonly int SCREEN_HEIGHT = s_screenSize.Height > 600 ? 250 : 105;

    /// <summary>Table column layout info (Java <c>s_layout</c>).</summary>
    private static readonly ColumnInfo[] s_layout =
    [
        new ColumnInfo(" ", "asi.M_AttributeSetInstance_ID", typeof(IDColumn)),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "Description"), "asi.Description", typeof(string)),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "Lot"), "asi.Lot", typeof(string)),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "SerNo"), "asi.SerNo", typeof(string)),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "GuaranteeDate"), "asi.GuaranteeDate", typeof(DateTime)),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "M_Locator_ID"), "l.Value", typeof(KeyNamePair), "s.M_Locator_ID"),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "s.QtyOnHand", typeof(double)),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "QtyReserved"), "s.QtyReserved", typeof(double)),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "QtyOrdered"), "s.QtyOrdered", typeof(double)),
        //	See RV_Storage
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "GoodForDays"),
            "(daysbetween(asi.GuaranteeDate, SYSDATE))-p.GuaranteeDaysMin", typeof(int), true, true, null),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "ShelfLifeDays"), "daysbetween(asi.GuaranteeDate, SYSDATE)",
            typeof(int)),
        new ColumnInfo(Msg.Translate(Env.GetCtx(), "ShelfLifeRemainingPct"),
            "CASE WHEN p.GuaranteeDays > 0 THEN TRUNC(((daysbetween(asi.GuaranteeDate, SYSDATE))/p.GuaranteeDays)*100) ELSE 0 END",
            typeof(int)),
    ];

    /// <summary>From clause (Java <c>s_sqlFrom</c>).</summary>
    private static readonly string s_sqlFrom = "M_AttributeSetInstance asi"
                                               + " INNER JOIN M_AttributeSet st ON (st.M_AttributeSet_ID=asi.M_AttributeSet_ID )"
                                               + " LEFT OUTER JOIN M_Storage s ON (s.M_AttributeSetInstance_ID=asi.M_AttributeSetInstance_ID)"
                                               + " LEFT OUTER JOIN M_Locator l ON (s.M_Locator_ID=l.M_Locator_ID)"
                                               + " LEFT OUTER JOIN M_Product p ON (s.M_Product_ID=p.M_Product_ID) ";

    //	To see all related Attribute Sets, add OR
    //	"(asi.M_AttributeSet_ID = p.M_AttributeSet_ID AND p.M_AttributeSetInstance_ID = 0)"
    //	to the last join clause.

    /// <summary>Where clause without the warehouse (Java <c>s_sqlWhereWithoutWarehouse</c>).</summary>
    private static readonly string s_sqlWhereWithoutWarehouse = " p.M_Product_ID=?";

    /// <summary>Where clause for the same warehouse (Java <c>s_sqlWhereSameWarehouse</c>).</summary>
    private static readonly string s_sqlWhereSameWarehouse = " AND (? in (0, l.M_Warehouse_ID))";

    /// <summary>Where clause for non-zero quantities (Java <c>s_sqlNonZero</c>).</summary>
    private static readonly string s_sqlNonZero = " AND (s.QtyOnHand<>0 OR s.QtyReserved<>0 OR s.QtyOrdered<>0)";

    /// <summary>
    /// The minimum shelf-life clause (Java <c>s_sqlMinLife</c>). Java declares it static, so the clauses accumulate across
    /// dialogs of one client session; the port keeps that field.
    /// </summary>
    private static string s_sqlMinLife = "";

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The north panel with the "show all" check box (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel;

    /// <summary>The Java <c>ALayout</c> of the north panel (Java's inline layout manager).</summary>
    private readonly ALayout northLayout = new();

    /// <summary>The centre scroll pane (Java <c>centerScrollPane</c>).</summary>
    private readonly CScrollPane centerScrollPane = new();

    /// <summary>The confirm panel with OK and Cancel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The "show all" check box (Java <c>showAll</c>).</summary>
    private readonly CCheckBox showAll = new(Msg.GetMsg(Env.GetCtx(), "ShowAll"));

    /// <summary>The instance table (Java <c>m_table</c>).</summary>
    private readonly MiniTable m_table = new();

    /// <summary>Parameter: the warehouse (Java <c>m_M_Warehouse_ID</c>).</summary>
    private int m_M_Warehouse_ID;

    /// <summary>Parameter: the locator (Java <c>m_M_Locator_ID</c>).</summary>
    private int m_M_Locator_ID;

    /// <summary>Parameter: the product (Java <c>m_M_Product_ID</c>).</summary>
    private int m_M_Product_ID;

    /// <summary>The selected instance id (Java <c>m_M_AttributeSetInstance_ID</c>, <c>-1</c> for cancelled).</summary>
    private int m_M_AttributeSetInstance_ID = -1;

    /// <summary>The selected instance name (Java <c>m_M_AttributeSetInstanceName</c>).</summary>
    private string? m_M_AttributeSetInstanceName;

    /// <summary>The generated table SQL (Java <c>m_sql</c>).</summary>
    private string? m_sql;

    /// <summary>Whether the dialog was cancelled (Java <c>m_wasCancelled</c>).</summary>
    private bool m_wasCancelled;

    /// <summary>Creates the product attribute instance dialog (Java's constructor).</summary>
    /// <param name="parent">the parent form, or <see langword="null"/>.</param>
    /// <param name="title">the title detail appended to the "PAttributeInstance" message.</param>
    /// <param name="M_Warehouse_ID">the warehouse id (0 for any).</param>
    /// <param name="M_Locator_ID">the locator id (0 for any).</param>
    /// <param name="M_Product_ID">the product id.</param>
    /// <param name="C_BPartner_ID">the business partner id (0 for none).</param>
    public PAttributeInstance(Form? parent, string? title,
        int M_Warehouse_ID, int M_Locator_ID, int M_Product_ID, int C_BPartner_ID)
        : base(parent, Msg.GetMsg(Env.GetCtx(), "PAttributeInstance") + ": " + title, true)
    {
        northPanel = new CPanel(northLayout);
        Init(M_Warehouse_ID, M_Locator_ID, M_Product_ID, C_BPartner_ID);
        AEnv.PositionCenterScreen(this);
    }

    /// <summary>Initialisation (Java <c>init</c>).</summary>
    /// <param name="M_Warehouse_ID">the warehouse id.</param>
    /// <param name="M_Locator_ID">the locator id.</param>
    /// <param name="M_Product_ID">the product id.</param>
    /// <param name="C_BPartner_ID">the business partner id.</param>
    private void Init(int M_Warehouse_ID, int M_Locator_ID, int M_Product_ID, int C_BPartner_ID)
    {
        Log.Info("M_Warehouse_ID=" + M_Warehouse_ID
                 + ", M_Locator_ID=" + M_Locator_ID
                 + ", M_Product_ID=" + M_Product_ID);
        m_M_Warehouse_ID = M_Warehouse_ID;
        m_M_Locator_ID = M_Locator_ID;
        m_M_Product_ID = M_Product_ID;
        try
        {
            JbInit();
            DynInit(C_BPartner_ID);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
        }
    }

    /// <summary>Static init (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        //	Java: mainPanel.setLayout(mainLayout); getContentPane().add(mainPanel, CENTER).
        Controls.Add(mainPanel);
        mainPanel.Dock = DockStyle.Fill;
        //	North
        northPanel.Controls.Add(showAll);
        northLayout.AddLayoutComponent(showAll, new ALayoutConstraint(0, 0));
        showAll.Click += (_, _) => ActionPerformed(string.Empty, showAll);
        Controls.Add(northPanel);
        northPanel.Dock = DockStyle.Top;
        //	Center
        mainPanel.Controls.Add(centerScrollPane);
        centerScrollPane.Dock = DockStyle.Fill;
        //	Java: centerScrollPane.getViewport().add(m_table, null).
        centerScrollPane.Controls.Add(m_table);
        m_table.Dock = DockStyle.Fill;
        //	South
        mainPanel.Controls.Add(confirmPanel);
        confirmPanel.Dock = DockStyle.Bottom;
        //	Java: mainPanel.setPreferredSize(new Dimension(SCREEN_WIDTH, SCREEN_HEIGHT)).
        ClientSize = new Size(SCREEN_WIDTH, SCREEN_HEIGHT);
        confirmPanel.AddActionListener((command, source) => ActionPerformed(command, source));
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        AcceptButton = confirmPanel.GetOKButton();
        CancelButton = confirmPanel.GetCancelButton();
    }

    /// <summary>Dynamic init: builds the SQL and loads the table (Java <c>dynInit</c>).</summary>
    /// <param name="C_BPartner_ID">the business partner id.</param>
    private void DynInit(int C_BPartner_ID)
    {
        Log.Config("C_BPartner_ID=" + C_BPartner_ID);
        if (C_BPartner_ID != 0)
        {
            var shelfLifeMinPct = 0;
            var shelfLifeMinDays = 0;
            var sql = "SELECT bp.ShelfLifeMinPct, bpp.ShelfLifeMinPct, bpp.ShelfLifeMinDays "
                      + "FROM C_BPartner bp "
                      + " LEFT OUTER JOIN C_BPartner_Product bpp"
                      + " ON (bp.C_BPartner_ID=bpp.C_BPartner_ID AND bpp.M_Product_ID=?) "
                      + "WHERE bp.C_BPartner_ID=?";
            try
            {
                using var pstmt = DB.PrepareStatement(sql, [m_M_Product_ID, C_BPartner_ID], null);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    shelfLifeMinPct = JdbcRead.GetInt(rs, 0);	//	BP
                    var pct = JdbcRead.GetInt(rs, 1);			//	BP_P
                    if (pct > 0)								//	overwrite
                    {
                        shelfLifeMinDays = pct;
                    }

                    shelfLifeMinDays = JdbcRead.GetInt(rs, 2);
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            if (shelfLifeMinPct > 0)
            {
                s_sqlMinLife =
                    " AND COALESCE(TRUNC(((daysbetween(asi.GuaranteeDate, SYSDATE))/p.GuaranteeDays)*100),0)>="
                    + shelfLifeMinPct;
                Log.Config("PAttributeInstance.dynInit - ShelfLifeMinPct=" + shelfLifeMinPct);
            }

            if (shelfLifeMinDays > 0)
            {
                s_sqlMinLife += " AND COALESCE((daysbetween(asi.GuaranteeDate, SYSDATE)),0)>=" + shelfLifeMinDays;
                Log.Config("PAttributeInstance.dynInit - ShelfLifeMinDays=" + shelfLifeMinDays);
            }
        }	//	BPartner != 0

        m_sql = m_table.PrepareTable(s_layout, s_sqlFrom, s_sqlWhereWithoutWarehouse, false, "asi")
                + " ORDER BY asi.GuaranteeDate, s.QtyOnHand";	//	oldest, smallest first
        //
        //	Java: setRowSelectionAllowed(true) — the ported grid is always full-row (see the type remarks).
        m_table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        m_table.SetMultiSelection(false);
        m_table.MouseDoubleClick += (_, e) => MouseClicked(e);
        m_table.SelectionChanged += (_, _) => ValueChanged(new MiniTable.RowSelectionEvent(m_table, 0));
        //
        RefreshTable();

        //	The minitable class overrides the Enter key if multi-selection is false.
        m_table.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.SuppressKeyPress = true;
            DoDispose();
        };
    }

    /// <summary>The action that disposes the dialog (Java's <c>doDispose</c> <c>AbstractAction</c>).</summary>
    private void DoDispose() => Dispose();

    /// <summary>Refreshes the query (Java <c>refresh</c>; renamed because <see cref="Control.Refresh"/> exists).</summary>
    private void RefreshTable()
    {
        var sql = m_sql!;
        var pos = sql.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
        if (!showAll.Checked)
        {
            sql = m_sql!.Substring(0, pos) + s_sqlWhereSameWarehouse + s_sqlNonZero;
            if (s_sqlMinLife.Length > 0)
            {
                sql += s_sqlMinLife;
            }

            sql += m_sql!.Substring(pos);
        }

        //
        Log.Finest(sql);
        var parameters = new List<object?> { m_M_Product_ID };
        if (!showAll.Checked)
        {
            parameters.Add(m_M_Warehouse_ID);
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            m_table.LoadTable(rs);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        EnableButtons();
    }

    /// <summary>Handles the confirm bar and the "show all" check box (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the Java action command (OK/Cancel), or the empty string for the check box.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            Dispose();
            m_wasCancelled = false;
        }
        else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            Dispose();
            m_M_AttributeSetInstance_ID = -1;
            m_M_AttributeSetInstanceName = null;
            m_wasCancelled = true;
        }
        else if (ReferenceEquals(source, showAll))
        {
            RefreshTable();
        }
    }

    /// <summary>Table selection changed (Java <c>valueChanged(ListSelectionEvent)</c>).</summary>
    /// <param name="e">the selection event (the port's <see cref="MiniTable.RowSelectionEvent"/>).</param>
    public void ValueChanged(MiniTable.RowSelectionEvent e)
    {
        _ = e;
        m_M_AttributeSetInstance_ID = -1;
        m_M_AttributeSetInstanceName = null;
        m_M_Locator_ID = 0;

        var row = m_table.GetSelectedRow();
        if (row > -1)
        {
            var id = m_table.GetSelectedRowKey();
            if (id is not null)
            {
                m_M_AttributeSetInstance_ID = id.Value;
                m_M_AttributeSetInstanceName = m_table.GetValueAt(row, 1) as string;
                //
                var oo = m_table.GetValueAt(row, 5);
                if (oo is KeyNamePair pp)
                {
                    m_M_Locator_ID = pp.Key;
                }
            }
        }

        Log.Fine("M_AttributeSetInstance_ID=" + m_M_AttributeSetInstance_ID
                 + " - " + m_M_AttributeSetInstanceName
                 + "; M_Locator_ID=" + m_M_Locator_ID);

        EnableButtons();
    }

    /// <summary>Enables/disables the OK button from the selection (Java <c>enableButtons</c>).</summary>
    private void EnableButtons()
    {
        var row = m_table.GetSelectedRow();
        var enabled = row > -1;
        confirmPanel.GetOKButton().Enabled = enabled;
    }

    /// <summary>Mouse clicked: a double click with a selected row exits (Java <c>mouseClicked</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public new void MouseClicked(MouseEventArgs e)
    {
        //	Double click with selected row => exit
        if (e.Clicks > 1 && m_table.GetSelectedRow() > -1)
        {
            Dispose();
        }
    }

    /// <summary>Gets the attribute set instance id (Java <c>getM_AttributeSetInstance_ID</c>).</summary>
    /// <returns>the <c>M_AttributeSetInstance_ID</c>, or <c>-1</c> when cancelled / nothing was selected.</returns>
    public int GetM_AttributeSetInstance_ID() => m_M_AttributeSetInstance_ID;

    /// <summary>Gets the instance name (Java <c>getM_AttributeSetInstanceName</c>).</summary>
    /// <returns>the instance name, or <see langword="null"/>.</returns>
    public string? GetM_AttributeSetInstanceName() => m_M_AttributeSetInstanceName;

    /// <summary>Gets the locator (Java <c>getM_Locator_ID</c>).</summary>
    /// <returns>the <c>M_Locator_ID</c>, or 0.</returns>
    public int GetM_Locator_ID() => m_M_Locator_ID;

    /// <summary>Whether the dialog was cancelled (Java <c>wasCancelled</c>).</summary>
    /// <returns>the flag.</returns>
    public bool WasCancelled() => m_wasCancelled;

    /// <summary>
    /// The screen size Java read from the default toolkit: the primary screen's bounds, or the virtual screen when Windows
    /// reports no primary monitor.
    /// </summary>
    /// <returns>the screen size.</returns>
    private static Size GetScreenSize()
        => Screen.PrimaryScreen is { } screen ? screen.Bounds.Size : SystemInformation.VirtualScreen.Size;
}
