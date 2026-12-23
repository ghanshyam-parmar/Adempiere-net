using System.Globalization;
using System.Text;
using Compiere.Apps;
using Compiere.Grid;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Lookup;
using Compiere.MiniGrid;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Dialog to enter/find an account combination (<c>C_ValidCombination</c>): shows the combination grid of window 153 with a
/// parameter panel built from the accounting schema's elements, lets the user create/update an account and returns the
/// selected <c>C_ValidCombination_ID</c>. Port of <c>org.compiere.grid.ed.VAccountDialog</c> (1,202 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/>; <c>super(frame, title, true)</c> keeps the Java owner/title/modal
/// arguments. Java's <c>setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE)</c> is WinForms' behaviour for a form shown with
/// <see cref="Form.ShowDialog()"/> (see <see cref="CDialog"/>).</item>
/// <item><c>implements ActionListener, DataStatusListener, VetoableChangeListener</c> → <see cref="ActionPerformed"/><c>(string?,
/// Control?)</c> (the <see cref="AppsAction.ActionListenerHandler"/> signature the ported buttons use),
/// <see cref="DataStatusListener"/> and <see cref="IVetoableChangeListener"/>.</item>
/// <item><c>GridBagLayout</c>/<c>GridBagConstraints</c>/<c>BorderLayout</c> have no WinForms value counterpart: the Java
/// BorderLayout nesting becomes docking — <c>panel</c> fills the form with <c>statusBar</c> docked bottom, <c>northPanel</c>
/// docked top and <c>confirmPanel</c> bottom inside <c>panel</c>, <c>parameterPanel</c> filling the north panel with the toolbar
/// docked right. The newspaper-style GridBagLayout of the parameter panel becomes the port-only
/// <see cref="TableLayoutPanel"/> <c>m_grid</c> with four columns (label, field, label, field) and one row per Java
/// <c>m_gbc.gridy</c>; <c>Insets</c> → <see cref="Padding"/> (left, top, right, bottom) and
/// <c>fill = HORIZONTAL</c> → <see cref="AnchorStyles.Left"/> | <see cref="AnchorStyles.Right"/>. The Java layout-manager
/// fields (<c>panelLayout</c>, <c>northLayout</c>, <c>parameterLayout</c>) and <c>m_gbc</c> are therefore not carried over; the
/// Java <c>m_line</c>/<c>m_newRow</c> pair still drives the placement in <see cref="AddLine"/>.</item>
/// <item><c>JToolBar</c> (vertical, in the EAST of the north panel) → a <see cref="ToolStrip"/> with
/// <see cref="ToolStripLayoutStyle.VerticalStackWithOverflow"/> and no grip, hosted by a right-docked <see cref="CPanel"/>: a
/// docked strip forces the horizontal layout style (<see cref="VTreePanel"/>'s documented behaviour), and a
/// <see cref="ToolStrip"/> hosts <see cref="ToolStripItem"/>s rather than controls, so the ported <see cref="CButton"/>s are
/// hosted through <see cref="ToolStripControlHost"/> (the idiom of <c>Find</c>). <c>setFloatable(false)</c> →
/// <see cref="ToolStrip.GripStyle"/>, <c>setMargin(Insets)</c> → <see cref="Control.Padding"/>,
/// <c>setRequestFocusEnabled(false)</c> → <see cref="Control.TabStop"/>. A <see cref="ToolStrip"/> is neither floatable nor
/// bordered and paints through its renderer, so <c>setBorder(null)</c>/<c>setBorderPainted(false)</c> have no counterpart and
/// are recorded rather than faked. The toolbar width is computed from the strip's preferred size (Java's BorderLayout EAST
/// sized to the preferred width).</item>
/// <item><c>Env.getImageIcon("Save24.gif"/"Refresh24.gif"/"Ignore24.gif")</c> and
/// <c>new ImageIcon(Adempiere.class.getResource("images/…24.gif"))</c> → Font Awesome glyphs through <see cref="AIcon"/>
/// (the port ships no GIF resources): <see cref="AIcon.Save"/>, <see cref="AIcon.Refresh"/> and <see cref="AIcon.Cancel"/>.
/// <c>setToolTipText</c> → the ported <see cref="CButton"/>'s <see cref="CButton.ToolTipText"/>.</item>
/// <item><c>TitledBorder</c>/<c>BorderFactory.createEtchedBorder</c> → the ported <see cref="BorderFactory"/> and
/// <see cref="TitledBorder"/>; the title is the translated <c>Parameter</c> message, as in Java.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>setFont(getFont().deriveFont(ITALIC))</c> →
/// <see cref="Font"/> built from the label's font with <see cref="FontStyle.Italic"/> (there is no <c>deriveFont</c>).</item>
/// <item><c>ActionListener</c> → <see cref="ConfirmPanel.AddActionListener"/> plus <see cref="ConfirmPanel.WireButton"/> (the
/// ported confirm panel does not wire its own buttons, see <see cref="VLocationDialog"/>); the toolbar buttons' clicks raise
/// <see cref="ActionPerformed"/> with a <see langword="null"/> command, because a WinForms control carries no action command.</item>
/// <item><c>m_gridController.getTable().addMouseListener(...)</c> → the ported table's
/// <see cref="Control.MouseDoubleClick"/> event; <c>e.getClickCount() &gt; 1</c> is the double-click itself and
/// <c>e.getSource() instanceof JTable</c> is the table the handler is registered on.</item>
/// <item><c>m_mTab.getField(...)</c>: the ported <see cref="GridTab.GetField(string)"/>/<see cref="GridTab.GetField(int)"/>
/// return <see langword="null"/> when the column does not exist, where Java's grid assumptions were non-null; the
/// null-forgiving operator marks those Java assumptions (<c>initAccount</c> fails fast when the tab itself is missing).</item>
/// <item><c>MAcctSchema.isHasAlias()</c> and <c>MAcctSchemaElement.isMandatory()</c> are <c>"Y".Equals(...)</c> tests in Java
/// over the generated string flags; the ported generated classes expose the raw flags (<see cref="MAcctSchema.HasAlias"/>,
/// <see cref="MAcctSchemaElement.IsMandatory"/>), so the local <see cref="IsHasAlias"/>/<see cref="IsMandatory"/> helpers keep
/// the same test. <c>ase.getElementType()</c>/<c>getName()</c> are the generated <c>ElementType</c>/<c>Name</c> properties.</item>
/// <item><c>VEditorFactory</c> (the last class of <c>org.compiere.grid.ed</c>) is ported in this same namespace;
/// <c>getEditor(GridTab, GridField, boolean)</c>/<c>getLabel(GridField)</c> are <see cref="VEditorFactory.GetEditor(GridTab,GridField,bool)"/>
/// and <see cref="VEditorFactory.GetLabel"/>. Its returns are nullable (the ported factory documents the heading/unknown-type
/// <see langword="null"/> paths), while the account fields below are always real display types, so Java's non-null assumption
/// is expressed with the null-forgiving operator at those call sites.</item>
/// <item><c>GridController</c> (the grid host) is <b>not ported yet</b> — it is the last class of <c>org.compiere.grid</c>, so it
/// is the documented gap of this file. The port name is used with exactly the Java members this dialog calls:
/// <c>new GridController()</c>, <c>InitGrid(GridTab, boolean, int, APanel, GridWindow)</c> (returning <c>boolean</c>, the
/// Java five-argument overload is called with <see langword="null"/> for the panel and the window),
/// <c>GetTable()</c> (a <see cref="CTable"/>), <c>AddDataStatusListener(DataStatusListener)</c> and <c>Dispose()</c>; the
/// dialog compiles once that class lands. The port adds the controller to the already-docked panel and moves it to the front
/// of the z-order (<see cref="Control.ControlCollection.SetChildIndex"/>) so the top/bottom docked siblings keep their space —
/// WinForms docks by z-order, which Java's BorderLayout CENTER expressed directly. Java's
/// <c>setPreferredSize(new Dimension(300,100))</c> becomes <see cref="Control.MinimumSize"/>: a fill-docked control's
/// preferred size is read-only and the ported dialog does not pack.</item>
/// <item><c>AEnv.showCenterWindow(frame, this)</c> is keep-and-pack in Java (<c>pack()</c>, centre, show). The ported
/// <see cref="AEnv.PositionCenterScreen"/> neither packs nor shows, so the constructor ends with the local
/// <see cref="PackDialog"/> and the caller shows the dialog with <see cref="Form.ShowDialog()"/>; when
/// <see cref="InitAccount"/> fails the dialog disposes itself, exactly as Java does (the caller must not show a disposed
/// form — see <see cref="VAccount"/>).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/>
/// plus a <see cref="System.Data.Common.DbDataReader"/> read through <see cref="JdbcRead"/>; <c>setInt</c>/<c>setString</c> →
/// the positional parameter array; <c>DB.close</c> → the <c>using</c> declarations. The updatable statement of the alias
/// <c>UPDATE</c> → a plain <see cref="DB.PrepareStatement(string,string?)"/> + <see cref="SqlStatement.ExecuteUpdate"/>, and the
/// alias literal is quoted with <see cref="DB.To_String(string?)"/> (Java concatenated the quotes itself).
/// <c>MAccount.get(...)</c> → <see cref="MAccount.Get(IDictionary{string,object?},int,int,int,int,int,int,int,int,int,int,int,int,int,int,int,int,int,int,int,int,int,string?)"/>;
/// <c>saveEx</c> → <see cref="PO.SaveEx()"/>; <c>get_ID</c> → <see cref="PO.GetID"/>; <c>setAlias</c> →
/// <see cref="Adempiere.Core.Domains.Models.X_C_ValidCombination.Alias"/>.</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo, context, onlyWindow)</c> is not an overload of the ported
/// <see cref="Env"/> (it only exposes the string reader); <see cref="GetContextAsInt"/> reproduces it with
/// <see cref="Env.GetContext(IDictionary{string,object?}?,int,string?,bool)"/> plus an invariant parse.
/// <c>Env.clearWinContext(WindowNo)</c> → <see cref="Env.ClearWinContext(IDictionary{string,object?},int)"/>, and
/// <see cref="Env.ClearWinContext(object?)"/> releases the window number in <see cref="Dispose(bool)"/> — Java's
/// <c>clearWinContext</c> and <c>Container</c> bookkeeping in one.</item>
/// <item><c>removeAll()</c> (Java's dispose) is not repeated: a WinForms form disposes its children with it, which is the same
/// outcome; the model objects are released exactly as in Java.</item>
/// <item><c>m_mTab.navigate(0)</c> → <see cref="GridTab.Navigate(int)"/>; <c>m_mTab.getValue(row, column)</c> →
/// <see cref="GridTab.GetValue(int,string)"/>; <c>m_mTab.getValue(column)</c> → <see cref="GridTab.GetValue(string?)"/>;
/// <c>setQuery</c>/<c>query(false)</c>/<c>getRowCount</c>/<c>isLoadComplete</c> keep their Java names in PascalCase.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>BigDecimal</c> → <see langword="decimal"/> (not used here);
/// <c>getValue().toString()</c> on a Java <c>String</c> → the value's <see cref="object.ToString"/> with a null fallback, where
/// Java would have thrown (documented at the call sites).</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// </remarks>
public class VAccountDialog : CDialog, DataStatusListener, IVetoableChangeListener
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -1980622319541357651L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VAccountDialog));

    /// <summary>The window number created for this dialog (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Whether the selection changed (Java <c>m_changed</c>).</summary>
    protected bool m_changed;

    /// <summary>The accounting schema, cached between dialogs (Java <c>s_AcctSchema</c>).</summary>
    private static MAcctSchema? s_AcctSchema;

    /// <summary>The window model of the account-combination window (Java <c>m_mWindow</c>).</summary>
    private GridWindow? m_mWindow;

    /// <summary>The tab of the account-combination window (Java <c>m_mTab</c>).</summary>
    private GridTab? m_mTab;

    /// <summary>
    /// The grid host that shows the valid account combinations (Java <c>m_gridController</c>): the ported
    /// <see cref="GridController"/> binds the <c>VTable</c> to the <c>GridTab</c> model, exactly as in
    /// <c>VAccountDialog.java:302-306</c>.
    /// </summary>
    private GridController? m_gridController;

    /// <summary>The account whose valid combination is edited (Java <c>m_mAccount</c>).</summary>
    private MAccountLookup? m_mAccount;

    /// <summary>The selected <c>C_ValidCombination_ID</c> (Java <c>m_C_ValidCombination_ID</c>).</summary>
    private int m_C_ValidCombination_ID;

    /// <summary>The accounting schema id (Java <c>m_C_AcctSchema_ID</c>).</summary>
    private readonly int m_C_AcctSchema_ID;

    /// <summary>The client id (Java <c>m_AD_Client_ID</c>).</summary>
    private int m_AD_Client_ID;

    /// <summary>The where clause used for the combination search (Java <c>m_query</c>).</summary>
    private MQuery? m_query;

    //  Editors for Query (Java fields f_Alias … f_User4_ID).

    /// <summary>Alias editor (Java <c>f_Alias</c>).</summary>
    private VEditor? f_Alias;

    /// <summary>Combination editor (Java <c>f_Combination</c>).</summary>
    private VEditor? f_Combination;

    /// <summary>Organization editor (Java <c>f_AD_Org_ID</c>).</summary>
    private VEditor? f_AD_Org_ID;

    /// <summary>Account editor (Java <c>f_Account_ID</c>).</summary>
    private VEditor? f_Account_ID;

    /// <summary>Sub-account editor (Java <c>f_SubAcct_ID</c>).</summary>
    private VEditor? f_SubAcct_ID;

    /// <summary>Product editor (Java <c>f_M_Product_ID</c>).</summary>
    private VEditor? f_M_Product_ID;

    /// <summary>Business partner editor (Java <c>f_C_BPartner_ID</c>).</summary>
    private VEditor? f_C_BPartner_ID;

    /// <summary>Campaign editor (Java <c>f_C_Campaign_ID</c>).</summary>
    private VEditor? f_C_Campaign_ID;

    /// <summary>Location-from editor (Java <c>f_C_LocFrom_ID</c>).</summary>
    private VEditor? f_C_LocFrom_ID;

    /// <summary>Location-to editor (Java <c>f_C_LocTo_ID</c>).</summary>
    private VEditor? f_C_LocTo_ID;

    /// <summary>Project editor (Java <c>f_C_Project_ID</c>).</summary>
    private VEditor? f_C_Project_ID;

    /// <summary>Sales-region editor (Java <c>f_C_SalesRegion_ID</c>).</summary>
    private VEditor? f_C_SalesRegion_ID;

    /// <summary>Organization-transaction editor (Java <c>f_AD_OrgTrx_ID</c>).</summary>
    private VEditor? f_AD_OrgTrx_ID;

    /// <summary>Activity editor (Java <c>f_C_Activity_ID</c>).</summary>
    private VEditor? f_C_Activity_ID;

    /// <summary>User-list-1 editor (Java <c>f_User1_ID</c>).</summary>
    private VEditor? f_User1_ID;

    /// <summary>User-list-2 editor (Java <c>f_User2_ID</c>).</summary>
    private VEditor? f_User2_ID;

    /// <summary>User-list-3 editor (Java <c>f_User3_ID</c>).</summary>
    private VEditor? f_User3_ID;

    /// <summary>User-list-4 editor (Java <c>f_User4_ID</c>).</summary>
    private VEditor? f_User4_ID;

    /// <summary>The combination description (Java <c>f_Description</c>).</summary>
    private readonly CLabel f_Description = new(string.Empty, SwingConstants.CENTER);

    /// <summary>The port-only replacement of Java's GridBagLayout (see the type remarks).</summary>
    private readonly TableLayoutPanel m_grid = new();

    /// <summary>Label insets — Java <c>m_labelInsets</c> (<c>Insets(2, 15, 2, 0)</c>).</summary>
    private readonly Padding m_labelInsets = new(15, 2, 0, 2);

    /// <summary>Field insets — Java <c>m_fieldInsets</c> (<c>Insets(2, 5, 2, 10)</c>).</summary>
    private readonly Padding m_fieldInsets = new(5, 2, 10, 2);

    /// <summary>The current parameter line (Java <c>m_line</c>).</summary>
    private int m_line;

    /// <summary>Whether a new line is started (Java <c>m_newRow</c>).</summary>
    private bool m_newRow = true;

    /// <summary>The dialog panel (Java <c>panel</c>).</summary>
    private readonly CPanel panel = new();

    /// <summary>The confirm bar with OK and Cancel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The parameter panel border (Java <c>titledBorder</c>).</summary>
    private TitledBorder? titledBorder;

    /// <summary>The status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar statusBar = new();

    /// <summary>The north panel (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel = new();

    /// <summary>The parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel parameterPanel = new();

    /// <summary>The vertical toolbar (Java <c>toolBar</c>).</summary>
    private readonly ToolStrip toolBar = new();

    /// <summary>Hosts the <see cref="toolBar"/> in the north panel's east edge (port-only, see the type remarks).</summary>
    private readonly CPanel toolBarHost = new();

    /// <summary>The refresh button (Java <c>bRefresh</c>).</summary>
    private readonly CButton bRefresh = new();

    /// <summary>The save/create button (Java <c>bSave</c>).</summary>
    private readonly CButton bSave = new();

    /// <summary>The ignore/reset button (Java <c>bIgnore</c>).</summary>
    private readonly CButton bIgnore = new();

    /// <summary>
    /// Creates the account dialog (Java <c>VAccountDialog(Frame, String, MAccountLookup, int)</c>).
    /// </summary>
    /// <param name="frame">the owner form (Java <c>Frame</c>), or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="mAccount">the account whose valid combination is edited.</param>
    /// <param name="C_AcctSchema_ID">the accounting schema id.</param>
    public VAccountDialog(Form? frame, string? title, MAccountLookup mAccount, int C_AcctSchema_ID)
        : base(frame, title, true)
    {
        log.Config("C_AcctSchema_ID=" + C_AcctSchema_ID.ToString(CultureInfo.InvariantCulture)
            + ", C_ValidCombination_ID=" + mAccount.C_ValidCombination_ID.ToString(CultureInfo.InvariantCulture));
        m_mAccount = mAccount;
        m_C_AcctSchema_ID = C_AcctSchema_ID;
        m_WindowNo = Env.CreateWindowNo(this);
        try
        {
            JbInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, ex.ToString());
        }

        if (InitAccount())
        {
            PackDialog();
            AEnv.PositionCenterScreen(this);
        }
        else
        {
            Dispose();
        }
    }	//	VLocationDialog

    /// <summary>
    /// Mouse listener of the combination grid (Java <c>VAccountDialog_mouseAdapter</c>): a double click on the table selects
    /// the row and closes the dialog.
    /// </summary>
    private sealed class VAccountDialog_mouseAdapter
    {
        /// <summary>The dialog this adapter serves (Java <c>adaptee</c>).</summary>
        private readonly VAccountDialog m_adaptee;

        /// <summary>Creates the adapter (Java <c>VAccountDialog_mouseAdapter(VAccountDialog)</c>).</summary>
        /// <param name="adaptee">the dialog.</param>
        public VAccountDialog_mouseAdapter(VAccountDialog adaptee) => m_adaptee = adaptee;

        /// <summary>Handles the click (Java <c>mouseClicked</c>).</summary>
        /// <param name="sender">the table.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            //	Table => select.
            if (sender is CTable && e.Clicks > 1)
            {
                m_adaptee.m_changed = true;
                m_adaptee.Dispose();
            }
        }
    }	//	VAccountDialog_mouseListener

    /// <summary>
    /// Static component init (Java <c>jbInit</c>): the docking layout, the toolbar with its three buttons and the
    /// titled parameter panel.
    /// </summary>
    /// <remarks>
    /// The Java body declares <c>throws Exception</c>; the ported constructors it uses do not throw, so the port method does
    /// not either. The constructor keeps Java's <c>try/catch</c>.
    /// </remarks>
    private void JbInit()
    {
        //	[ 1707303 ] Account Combination Form(VAccountDialog) translation issue.
        titledBorder = BorderFactory.CreateTitledBorder(
            BorderFactory.CreateEtchedBorder(),
            Msg.GetMsg(Env.GetCtx(), "Parameter"));

        //	Java: this.getContentPane().add(panel); add(statusBar, BorderLayout.SOUTH) — the fill control is added first so
        //	that the docked bottom edge keeps its space (WinForms docks by z-order).
        Controls.Add(panel);
        panel.Dock = DockStyle.Fill;
        Controls.Add(statusBar);
        statusBar.Dock = DockStyle.Bottom;

        //	Java: panel.add(confirmPanel, BorderLayout.SOUTH); panel.add(northPanel, BorderLayout.NORTH).
        panel.Controls.Add(northPanel);
        northPanel.Dock = DockStyle.Top;
        panel.Controls.Add(confirmPanel);
        confirmPanel.Dock = DockStyle.Bottom;

        //	Java: parameterPanel.setLayout(parameterLayout); setBorder(titledBorder).
        parameterPanel.SetBorder(titledBorder);

        //	The port-only replacement of the parameter GridBagLayout.
        m_grid.ColumnCount = 4;
        m_grid.RowCount = 0;
        m_grid.AutoSize = true;
        m_grid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_grid.Dock = DockStyle.Top;
        m_grid.BackColor = Color.Transparent;
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        m_grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        parameterPanel.Controls.Add(m_grid);

        //	Java: northPanel.add(parameterPanel, BorderLayout.CENTER); northPanel.add(toolBar, BorderLayout.EAST).
        northPanel.Controls.Add(parameterPanel);
        parameterPanel.Dock = DockStyle.Fill;
        northPanel.Controls.Add(toolBarHost);
        toolBarHost.Dock = DockStyle.Right;

        //	ToolBar: Java's vertical JToolBar with a separator, Refresh, Ignore and Save.
        toolBar.LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow;
        toolBar.GripStyle = ToolStripGripStyle.Hidden;	//	Java: setFloatable(false)
        toolBar.TabStop = false;				//	Java: setRequestFocusEnabled(false)
        toolBar.Padding = new Padding(5);		//	Java: setMargin(new Insets(5, 5, 5, 5))
        toolBar.AutoSize = true;
        toolBarHost.Controls.Add(toolBar);

        bSave.Image = AIcon.GetIcon(AIcon.Save, AIcon.LargeIconSize);
        bSave.Padding = new Padding(2);	//	Java: setMargin(new Insets(2, 2, 2, 2))
        bSave.ToolTipText = Msg.GetMsg(Env.GetCtx(), "AccountNewUpdate");
        bSave.Click += (_, _) => ActionPerformed(null, bSave);
        bRefresh.Image = AIcon.GetIcon(AIcon.Refresh, AIcon.LargeIconSize);
        bRefresh.Padding = new Padding(2);
        bRefresh.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Refresh");
        bRefresh.Click += (_, _) => ActionPerformed(null, bRefresh);
        bIgnore.Image = AIcon.GetIcon(AIcon.Cancel, AIcon.LargeIconSize);
        bIgnore.Padding = new Padding(2);
        bIgnore.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Ignore");
        bIgnore.Click += (_, _) => ActionPerformed(null, bIgnore);
        //
        _ = toolBar.Items.Add(new ToolStripSeparator());
        toolBar.Items.Add(new ToolStripControlHost(bRefresh));
        toolBar.Items.Add(new ToolStripControlHost(bIgnore));
        toolBar.Items.Add(new ToolStripControlHost(bSave));

        //	Java: BorderLayout EAST sizes the toolbar to its preferred width.
        toolBar.PerformLayout();
        var toolBarSize = toolBar.GetPreferredSize(Size.Empty);
        toolBar.Size = toolBarSize;
        toolBarHost.Width = Math.Max(36, toolBarSize.Width + 10);

        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
    }	//	jbInit

    /// <summary>
    /// Dynamic init (Java <c>initAccount</c>): loads the accounting schema, the account-combination window/tab (window 153),
    /// builds the parameter editors in element order and queries the tab.
    /// </summary>
    /// <returns>whether the dialog was initialized.</returns>
    private bool InitAccount()
    {
        m_AD_Client_ID = GetContextAsInt(m_WindowNo, "AD_Client_ID", false);
        //	Get AcctSchema Info.
        if (s_AcctSchema is null || s_AcctSchema.C_AcctSchema_ID != m_C_AcctSchema_ID)
        {
            s_AcctSchema = new MAcctSchema(Env.GetCtx(), m_C_AcctSchema_ID, null);
        }

        var acctSchema = s_AcctSchema;
        log.Config(acctSchema.ToString()
            + ", #" + acctSchema.GetAcctSchemaElements().Length.ToString(CultureInfo.InvariantCulture));
        Env.SetContext(Env.GetCtx(), m_WindowNo, "C_AcctSchema_ID", m_C_AcctSchema_ID);

        //	Model.
        const int AD_Window_ID = 153;	//	Maintain Account Combinations
        var wVO = AEnv.GetMWindowVO(m_WindowNo, AD_Window_ID, 0);
        if (wVO is null)
        {
            return false;
        }

        m_mWindow = new GridWindow(wVO);
        m_mTab = m_mWindow.GetTab(0);
        if (m_mTab is null)
        {
            return false;
        }

        //	Make sure the tab is loaded - teo_sarca [ 1659124 ].
        if (!m_mTab.IsLoadComplete())
        {
            m_mWindow.InitTab(0);
        }

        //	ParameterPanel restrictions.
        m_mTab.GetField("Alias")!.SetDisplayLength(15);
        m_mTab.GetField("Combination")!.SetDisplayLength(15);
        //	Grid restrictions.
        m_mTab.GetField("AD_Client_ID")!.SetDisplayed(false);
        m_mTab.GetField("C_AcctSchema_ID")!.SetDisplayed(false);
        m_mTab.GetField("IsActive")!.SetDisplayed(false);
        m_mTab.GetField("IsFullyQualified")!.SetDisplayed(false);
        //	don't show fields not being displayed in this environment.
        for (var i = 0; i < m_mTab.GetFieldCount(); i++)
        {
            var tabField = m_mTab.GetField(i);
            if (tabField is not null && !tabField.IsDisplayed(true))	//	check context
            {
                tabField.SetDisplayed(false);
            }
        }

        //	GridController (VAccountDialog.java:302-306): new GridController(); initGrid(m_mTab, true, m_WindowNo, null, null);
        //	setPreferredSize(new Dimension(300, 100)); panel.add(m_gridController, BorderLayout.CENTER).
        m_gridController = new GridController();
        _ = m_gridController.InitGrid(m_mTab, onlyMultiRow: true, m_WindowNo, aPanel: null, mWindow: null);
        //	Java's setPreferredSize has no WinForms counterpart on a Control; MinimumSize keeps the grid browsable and lets the
        //	docked layout give it the remaining space (the CENTER band).
        m_gridController.MinimumSize = new Size(300, 100);
        m_gridController.Dock = DockStyle.Fill;
        panel.Controls.Add(m_gridController);
        //	Java adds it to the BorderLayout CENTER; the port moves it to the front of the z-order so the top/bottom
        //	docked siblings keep their space.
        panel.Controls.SetChildIndex(m_gridController, 0);

        //	Prepare Parameter: Java resets the GridBagConstraints here; the port-only grid is reset instead.
        m_line = 0;
        m_newRow = true;
        m_grid.Controls.Clear();
        m_grid.RowStyles.Clear();
        m_grid.RowCount = 0;

        //	Alias.
        if (IsHasAlias(acctSchema))
        {
            var alias = m_mTab.GetField("Alias")!;
            var aliasEditor = VEditorFactory.GetEditor(m_mTab, alias, false)!;
            f_Alias = aliasEditor;
            AddLine(alias, aliasEditor, false);
        }	//	Alias

        //	Combination.
        var combination = m_mTab.GetField("Combination")!;
        var combinationEditor = VEditorFactory.GetEditor(m_mTab, combination, false)!;
        f_Combination = combinationEditor;
        AddLine(combination, combinationEditor, false);
        m_newRow = true;

        //	Create Fields in Element Order.
        var elements = acctSchema.GetAcctSchemaElements();
        foreach (var ase in elements)
        {
            var type = ase.ElementType;
            var mandatory = IsMandatory(ase);
            //
            if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Organization, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("AD_Org_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_AD_Org_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Account, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("Account_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_Account_ID = editor;
                //	((VLookup)f_Account_ID).setWidth(400);
                AddLine(field, editor, mandatory);
                editor.AddVetoableChangeListener(this);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_SubAccount, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("C_SubAcct_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_SubAcct_ID = editor;
                //	((VLookup)f_SubAcct_ID).setWidth(400);
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Product, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("M_Product_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_M_Product_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_BPartner, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("C_BPartner_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_C_BPartner_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Campaign, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("C_Campaign_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_C_Campaign_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_LocationFrom, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("C_LocFrom_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_C_LocFrom_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_LocationTo, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("C_LocTo_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_C_LocTo_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Project, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("C_Project_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_C_Project_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_SalesRegion, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("C_SalesRegion_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_C_SalesRegion_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_OrgTrx, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("AD_OrgTrx_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_AD_OrgTrx_ID = editor;
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Activity, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("C_Activity_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_C_Activity_ID = editor;
                AddLine(field, editor, mandatory);
            }
            //	User1
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_UserList1, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("User1_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_User1_ID = editor;
                var newFieldVO = editor.GetField()!.GetVO();
                newFieldVO.Header = editor.GetName();
                field = new GridField(newFieldVO);
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_UserList2, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("User2_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_User2_ID = editor;
                var newFieldVO = editor.GetField()!.GetVO();
                newFieldVO.Header = editor.GetName();
                field = new GridField(newFieldVO);
                AddLine(field, editor, mandatory);
            }
            //	User3
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_UserList3, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("User3_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_User3_ID = editor;
                var newFieldVO = editor.GetField()!.GetVO();
                newFieldVO.Header = editor.GetName();
                field = new GridField(newFieldVO);
                AddLine(field, editor, mandatory);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_UserList4, StringComparison.Ordinal))
            {
                var field = m_mTab.GetField("User4_ID")!;
                var editor = VEditorFactory.GetEditor(m_mTab, field, false)!;
                f_User4_ID = editor;
                var newFieldVO = editor.GetField()!.GetVO();
                newFieldVO.Header = editor.GetName();
                field = new GridField(newFieldVO);
                AddLine(field, editor, mandatory);
            }
        }	//	Create Fields in Element Order

        //	Add description.
        m_newRow = true;
        var descriptionRow = m_line++;
        EnsureRow(descriptionRow);
        f_Description.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	no per-class style: the theme font is used
        f_Description.AutoSize = true;
        f_Description.Margin = new Padding(15, 5, 0, 2);	//	Java: new Insets(5, 15, 2, 0)
        f_Description.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        m_grid.Controls.Add(f_Description, 0, descriptionRow);
        m_grid.SetColumnSpan(f_Description, 4);

        //	Finish.
        var account = m_mAccount!;
        m_query = new MQuery();
        m_query.AddRestriction("C_AcctSchema_ID", MQuery.EQUAL, m_C_AcctSchema_ID);
        m_query.AddRestriction("IsFullyQualified", MQuery.EQUAL, "Y");
        if (account.C_ValidCombination_ID == 0)
        {
            m_mTab.SetQuery(MQuery.GetEqualQuery("1", "2"));
        }
        else
        {
            var query = new MQuery();
            query.AddRestriction("C_AcctSchema_ID", MQuery.EQUAL, m_C_AcctSchema_ID);
            query.AddRestriction("C_ValidCombination_ID", MQuery.EQUAL, account.C_ValidCombination_ID);
            m_mTab.SetQuery(query);
        }

        m_mTab.Query(false);
        //	Java's VTable read the GridTab live; the ported table needs the rows pushed after the query (see SynchronizeTableRows).
        m_gridController?.SynchronizeTableRows();
        //	Java: m_gridController.getTable().addMouseListener(new VAccountDialog_mouseAdapter(this)); — a double click on a
        //	combination row sets m_changed and closes the dialog.
        if (m_gridController?.GetTable() is { } gridTable)
        {
            var gridMouseAdapter = new VAccountDialog_mouseAdapter(this);
            gridTable.MouseClick += gridMouseAdapter.MouseClicked;
            gridTable.MouseDoubleClick += (sender, e) => gridMouseAdapter.MouseClicked(sender, new MouseEventArgs(e.Button, 2, e.X, e.Y, 0));
        }

        //	Java: m_gridController.addDataStatusListener(this) — the controller forwards it to the tab.
        m_gridController?.AddDataStatusListener(this);

        statusBar.SetStatusLine(acctSchema.ToString());
        statusBar.SetStatusDB("?");

        //	Initial value.
        if (account.C_ValidCombination_ID != 0)
        {
            _ = m_mTab.Navigate(0);
        }

        log.Config("fini");
        return true;
    }	//	initAccount

    /// <summary>
    /// Adds an editor to the parameter panel, right/left depending on <see cref="m_newRow"/> (Java <c>addLine</c>). Field
    /// value changes update the editors through the field's property-change event.
    /// </summary>
    /// <param name="field">the field.</param>
    /// <param name="editor">the editor.</param>
    /// <param name="mandatory">whether the field is mandatory.</param>
    private void AddLine(GridField field, VEditor editor, bool mandatory)
    {
        log.Fine("Field=" + field);
        var label = VEditorFactory.GetLabel(field)!;
        label.SetLabelFor((Control)editor);
        editor.SetReadWrite(true);
        editor.SetMandatory(mandatory);
        //  MField => VEditor.
        field.AddPropertyChangeListener((_, e) => editor.PropertyChange(e));

        //	label.
        int row;
        int labelColumn;
        if (m_newRow)
        {
            row = m_line++;
            labelColumn = 0;
        }
        else
        {
            row = m_line - 1;
            labelColumn = 2;
        }

        EnsureRow(row);
        label.TextAlign = ContentAlignment.MiddleRight;
        label.AutoSize = true;
        label.Margin = m_labelInsets;
        label.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        m_grid.Controls.Add(label, labelColumn, row);

        //	Field.
        var fieldControl = (Control)editor;
        fieldControl.Margin = m_fieldInsets;
        fieldControl.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        m_grid.Controls.Add(fieldControl, labelColumn + 1, row);
        //
        m_newRow = !m_newRow;
    }	//	addLine

    /// <summary>Makes sure the port-only grid has a row and a row style at <paramref name="row"/>.</summary>
    /// <param name="row">the row index.</param>
    private void EnsureRow(int row)
    {
        while (m_grid.RowCount <= row)
        {
            m_grid.RowCount++;
        }

        while (m_grid.RowStyles.Count < m_grid.RowCount)
        {
            m_grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }
    }

    /// <summary>
    /// Sizes the dialog from the parameter panel and the grid (Java's <c>pack()</c>, invoked by <c>AEnv.showCenterWindow</c>).
    /// </summary>
    private void PackDialog()
    {
        PerformLayout();
        var parameterSize = parameterPanel.GetPreferredSize(Size.Empty);
        var northHeight = northPanel.GetPreferredSize(Size.Empty).Height;
        var width = Math.Max(520, parameterSize.Width + 60);
        var height = northHeight + Math.Max(32, confirmPanel.Height) + 132;	//	grid minimum (100) + status bar (32)
        ClientSize = new Size(width, height);
    }

    /// <summary>
    /// Loads the stored combination into the editors (Java <c>loadInfo</c>).
    /// </summary>
    /// <param name="C_ValidCombination_ID">the valid-combination id.</param>
    /// <param name="C_AcctSchema_ID">the accounting schema id.</param>
    private void LoadInfo(int C_ValidCombination_ID, int C_AcctSchema_ID)
    {
        log.Fine("C_ValidCombination_ID=" + C_ValidCombination_ID.ToString(CultureInfo.InvariantCulture));
        const string sql = "SELECT * FROM C_ValidCombination WHERE C_ValidCombination_ID=? AND C_AcctSchema_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { C_ValidCombination_ID, C_AcctSchema_ID }, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                if (f_Alias is not null)
                {
                    f_Alias.SetValue(JdbcRead.GetString(rs, "Alias"));
                }

                f_Combination!.SetValue(JdbcRead.GetString(rs, "Combination"));
                //
                LoadInfoOf(rs, f_AD_Org_ID, "AD_Org_ID");
                LoadInfoOf(rs, f_Account_ID, "Account_ID");
                LoadInfoOf(rs, f_SubAcct_ID, "C_SubAcct_ID");
                //
                LoadInfoOf(rs, f_M_Product_ID, "M_Product_ID");
                LoadInfoOf(rs, f_C_BPartner_ID, "C_BPartner_ID");
                LoadInfoOf(rs, f_C_Campaign_ID, "C_Campaign_ID");
                LoadInfoOf(rs, f_C_LocFrom_ID, "C_LocFrom_ID");
                LoadInfoOf(rs, f_C_LocTo_ID, "C_LocTo_ID");
                LoadInfoOf(rs, f_C_Project_ID, "C_Project_ID");
                LoadInfoOf(rs, f_C_SalesRegion_ID, "C_SalesRegion_ID");
                LoadInfoOf(rs, f_AD_OrgTrx_ID, "AD_OrgTrx_ID");
                LoadInfoOf(rs, f_C_Activity_ID, "C_Activity_ID");
                LoadInfoOf(rs, f_User1_ID, "User1_ID");
                LoadInfoOf(rs, f_User2_ID, "User2_ID");
                LoadInfoOf(rs, f_User3_ID, "User3_ID");
                LoadInfoOf(rs, f_User4_ID, "User4_ID");
                //
                f_Description.Text = JdbcRead.GetString(rs, "Description") ?? string.Empty;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
    }	//	loadInfo

    /// <summary>
    /// Sets the value of one editor from the result set (Java <c>loadInfoOf</c>); a SQL NULL clears the editor.
    /// </summary>
    /// <param name="rs">the reader.</param>
    /// <param name="editor">the editor, or <see langword="null"/> when the element is not used.</param>
    /// <param name="name">the column name.</param>
    private static void LoadInfoOf(System.Data.Common.DbDataReader rs, VEditor? editor, string name)
    {
        if (editor is null)
        {
            return;
        }

        var ordinal = rs.GetOrdinal(name);
        if (rs.IsDBNull(ordinal))
        {
            editor.SetValue(null);
        }
        else
        {
            editor.SetValue(JdbcRead.GetInt(rs, ordinal));
        }
    }	//	loadInfoOf

    /// <summary>
    /// Releases the dialog model (Java <c>dispose</c>): saves the selection, disposes the grid host, the window model and the
    /// window context.
    /// </summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SaveSelection();
            //  Java: m_gridController.dispose();
            m_gridController?.Dispose();
            m_gridController = null;
            //  Model.
            m_mTab = null;
            m_mWindow?.Dispose();
            m_mWindow = null;

            Env.ClearWinContext(Env.GetCtx(), m_WindowNo);
            Env.ClearWinContext(this);
        }

        base.Dispose(disposing);
    }	//	dispose

    /// <summary>
    /// Saves the selected combination of the grid (Java <c>saveSelection</c>).
    /// </summary>
    private void SaveSelection()
    {
        if (m_changed && m_mTab is not null)
        {
            //	Java: int row = m_gridController.getTable().getSelectedRow(); — the ported VTable is a DataGridView, so the
            //	selected row is CurrentCell.RowIndex (port-only equivalently documented).
            var row = m_gridController?.GetTable() is { } table && table.CurrentCell is { } cell
                ? cell.RowIndex
                : m_mTab.GetCurrentRow();
            if (row >= 0)
            {
                m_C_ValidCombination_ID = ToInt(m_mTab.GetValue(row, "C_ValidCombination_ID"));
            }

            log.Config("(" + row.ToString(CultureInfo.InvariantCulture) + ") - "
                + m_C_ValidCombination_ID.ToString(CultureInfo.InvariantCulture));
        }
    }	//	saveSelection

    /// <summary>
    /// Handles the confirm bar and the toolbar (Java <c>actionPerformed(ActionEvent)</c>): OK/Cancel close the dialog, Save
    /// creates/updates the combination, Ignore clears the parameters and every other command re-queries the tab.
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            m_changed = true;
            Dispose();
        }
        else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            m_changed = false;
            Dispose();
        }
        //
        else if (ReferenceEquals(source, bSave))
        {
            ActionSave();
        }
        else if (ReferenceEquals(source, bIgnore))
        {
            ActionIgnore();
        }
        //	all other.
        else
        {
            ActionFind(true);
        }
    }	//	actionPerformed

    /// <summary>
    /// Status change listener (Java <c>dataStatusChanged</c>): shows the current row's description.
    /// </summary>
    /// <param name="e">the status event.</param>
    public void DataStatusChanged(DataStatusEvent e)
    {
        log.Config(e.ToString());
        var info = m_mTab?.GetValue("Description") as string;
        f_Description.Text = info ?? string.Empty;
        //
        //	log.info( ">> Field=" + m_mTab.getValue("AD_Org_ID"),
        //		"Editor=" + f_AD_Org_ID.getValue());
    }	//	statusChanged

    /// <summary>
    /// Re-queries the tab from the parameter editors (Java <c>action_Find</c>).
    /// </summary>
    /// <param name="includeAliasCombination">whether the alias and combination editors restrict the query.</param>
    private void ActionFind(bool includeAliasCombination)
    {
        log.Info("");
        Cursor = Cursors.WaitCursor;

        //	Create where Clause.
        var query = m_query?.DeepCopy() ?? new MQuery();
        //	Alias.
        if (includeAliasCombination && f_Alias is not null)
        {
            var aliasValue = f_Alias.GetValue()?.ToString() ?? string.Empty;
            if (aliasValue.Length > 0)
            {
                var value = aliasValue.ToUpperInvariant();
                if (!value.EndsWith('%'))
                {
                    value += "%";
                }

                query.AddRestriction("UPPER(Alias)", MQuery.LIKE, value);
            }
        }

        //	Combination (mandatory).
        if (includeAliasCombination && f_Combination is not null)
        {
            var combinationValue = f_Combination.GetValue()?.ToString() ?? string.Empty;
            if (combinationValue.Length > 0)
            {
                var value = combinationValue.ToUpperInvariant();
                if (!value.EndsWith('%'))
                {
                    value += "%";
                }

                query.AddRestriction("UPPER(Combination)", MQuery.LIKE, value);
            }
        }

        //	Org (mandatory).
        if (f_AD_Org_ID is not null && f_AD_Org_ID.GetValue() is not null)
        {
            query.AddRestriction("AD_Org_ID", MQuery.EQUAL, f_AD_Org_ID.GetValue());
        }
        //	Account (mandatory).
        if (f_Account_ID is not null && f_Account_ID.GetValue() is not null)
        {
            query.AddRestriction("Account_ID", MQuery.EQUAL, f_Account_ID.GetValue());
        }
        if (f_SubAcct_ID is not null && f_SubAcct_ID.GetValue() is not null)
        {
            query.AddRestriction("C_SubAcct_ID", MQuery.EQUAL, f_SubAcct_ID.GetValue());
        }

        //	Product.
        if (f_M_Product_ID is not null && f_M_Product_ID.GetValue() is not null)
        {
            query.AddRestriction("M_Product_ID", MQuery.EQUAL, f_M_Product_ID.GetValue());
        }
        //	BPartner.
        if (f_C_BPartner_ID is not null && f_C_BPartner_ID.GetValue() is not null)
        {
            query.AddRestriction("C_BPartner_ID", MQuery.EQUAL, f_C_BPartner_ID.GetValue());
        }
        //	Campaign.
        if (f_C_Campaign_ID is not null && f_C_Campaign_ID.GetValue() is not null)
        {
            query.AddRestriction("C_Campaign_ID", MQuery.EQUAL, f_C_Campaign_ID.GetValue());
        }
        //	Loc From.
        if (f_C_LocFrom_ID is not null && f_C_LocFrom_ID.GetValue() is not null)
        {
            query.AddRestriction("C_LocFrom_ID", MQuery.EQUAL, f_C_LocFrom_ID.GetValue());
        }
        //	Loc To.
        if (f_C_LocTo_ID is not null && f_C_LocTo_ID.GetValue() is not null)
        {
            query.AddRestriction("C_LocTo_ID", MQuery.EQUAL, f_C_LocTo_ID.GetValue());
        }
        //	Project.
        if (f_C_Project_ID is not null && f_C_Project_ID.GetValue() is not null)
        {
            query.AddRestriction("C_Project_ID", MQuery.EQUAL, f_C_Project_ID.GetValue());
        }
        //	SRegion.
        if (f_C_SalesRegion_ID is not null && f_C_SalesRegion_ID.GetValue() is not null)
        {
            query.AddRestriction("C_SalesRegion_ID", MQuery.EQUAL, f_C_SalesRegion_ID.GetValue());
        }
        //	Org Trx.
        if (f_AD_OrgTrx_ID is not null && f_AD_OrgTrx_ID.GetValue() is not null)
        {
            query.AddRestriction("AD_OrgTrx_ID", MQuery.EQUAL, f_AD_OrgTrx_ID.GetValue());
        }
        //	Activity.
        if (f_C_Activity_ID is not null && f_C_Activity_ID.GetValue() is not null)
        {
            query.AddRestriction("C_Activity_ID", MQuery.EQUAL, f_C_Activity_ID.GetValue());
        }
        //	User 1.
        if (f_User1_ID is not null && f_User1_ID.GetValue() is not null)
        {
            query.AddRestriction("User1_ID", MQuery.EQUAL, f_User1_ID.GetValue());
        }
        //	User 2.
        if (f_User2_ID is not null && f_User2_ID.GetValue() is not null)
        {
            query.AddRestriction("User2_ID", MQuery.EQUAL, f_User2_ID.GetValue());
        }
        //	User 3.
        if (f_User3_ID is not null && f_User3_ID.GetValue() is not null)
        {
            query.AddRestriction("User3_ID", MQuery.EQUAL, f_User3_ID.GetValue());
        }
        //	User 4.
        if (f_User4_ID is not null && f_User4_ID.GetValue() is not null)
        {
            query.AddRestriction("User4_ID", MQuery.EQUAL, f_User4_ID.GetValue());
        }

        //	Query.
        var tab = m_mTab;
        if (tab is not null)
        {
            tab.SetQuery(query);
            tab.Query(false);
            statusBar.SetStatusDB(tab.GetRowCount());
        }

        Cursor = Cursors.Default;
    }	//	action_Find

    /// <summary>
    /// Creates or updates the account combination (Java <c>action_Save</c>).
    /// </summary>
    private void ActionSave()
    {
        log.Info("");
        var acctSchema = s_AcctSchema!;
        /*
         *	Check completeness (mandatory fields) ... and for duplicates
         */
        var sb = new StringBuilder();
        var sql = new StringBuilder("SELECT C_ValidCombination_ID, Alias FROM C_ValidCombination WHERE ");
        object? value = null;
        if (IsHasAlias(acctSchema))
        {
            value = f_Alias?.GetValue()?.ToString();
            if (value is null)
            {
                _ = sb.Append(Msg.Translate(Env.GetCtx(), "Alias")).Append(", ");
            }
        }

        foreach (var ase in acctSchema.GetAcctSchemaElements())
        {
            var type = ase.ElementType;
            //
            if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Organization, StringComparison.Ordinal))
            {
                value = f_AD_Org_ID?.GetValue();
                AppendEqualsClause(sql, "AD_Org_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Account, StringComparison.Ordinal))
            {
                value = f_Account_ID?.GetValue();
                AppendEqualsClause(sql, "Account_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_SubAccount, StringComparison.Ordinal))
            {
                value = f_SubAcct_ID?.GetValue();
                AppendEqualsClause(sql, "C_SubAcct_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Product, StringComparison.Ordinal))
            {
                value = f_M_Product_ID?.GetValue();
                AppendEqualsClause(sql, "M_Product_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_BPartner, StringComparison.Ordinal))
            {
                value = f_C_BPartner_ID?.GetValue();
                AppendEqualsClause(sql, "C_BPartner_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Campaign, StringComparison.Ordinal))
            {
                value = f_C_Campaign_ID?.GetValue();
                AppendEqualsClause(sql, "C_Campaign_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_LocationFrom, StringComparison.Ordinal))
            {
                value = f_C_LocFrom_ID?.GetValue();
                AppendEqualsClause(sql, "C_LocFrom_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_LocationTo, StringComparison.Ordinal))
            {
                value = f_C_LocTo_ID?.GetValue();
                AppendEqualsClause(sql, "C_LocTo_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Project, StringComparison.Ordinal))
            {
                value = f_C_Project_ID?.GetValue();
                AppendEqualsClause(sql, "C_Project_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_SalesRegion, StringComparison.Ordinal))
            {
                value = f_C_SalesRegion_ID?.GetValue();
                AppendEqualsClause(sql, "C_SalesRegion_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_OrgTrx, StringComparison.Ordinal))
            {
                value = f_AD_OrgTrx_ID?.GetValue();
                AppendEqualsClause(sql, "AD_OrgTrx_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_Activity, StringComparison.Ordinal))
            {
                value = f_C_Activity_ID?.GetValue();
                AppendEqualsClause(sql, "C_Activity_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_UserList1, StringComparison.Ordinal))
            {
                value = f_User1_ID?.GetValue();
                AppendEqualsClause(sql, "User1_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_UserList2, StringComparison.Ordinal))
            {
                value = f_User2_ID?.GetValue();
                AppendEqualsClause(sql, "User2_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_UserList3, StringComparison.Ordinal))
            {
                value = f_User3_ID?.GetValue();
                AppendEqualsClause(sql, "User3_ID", value);
            }
            else if (string.Equals(type, MAcctSchemaElement.ELEMENTTYPE_UserList4, StringComparison.Ordinal))
            {
                value = f_User4_ID?.GetValue();
                AppendEqualsClause(sql, "User4_ID", value);
            }
            //
            if (IsMandatory(ase) && value is null)
            {
                _ = sb.Append(ase.Name).Append(", ");
            }
        }	//	Fields in Element Order

        if (sb.Length != 0)
        {
            //	Java: ADialog.error(m_WindowNo, this, "FillMandatory", sb.substring(0, sb.length()-2)) — the ported
            //	ADialog.Error takes one text, so the token is formatted here (the VLocationDialog substitution).
            ADialog.Error(m_WindowNo, this,
                Msg.GetMsg(Env.GetCtx(), "FillMandatory", new object?[] { sb.ToString(0, sb.Length - 2) }));
            return;
        }

        var orgValue = f_AD_Org_ID?.GetValue();
        if (f_AD_Org_ID is null || orgValue is null)
        {
            ADialog.Error(m_WindowNo, this,
                Msg.GetMsg(Env.GetCtx(), "FillMandatory", new object?[] { Msg.GetElement(Env.GetCtx(), "AD_Org_ID") }));
            return;
        }

        var accountValue = f_Account_ID?.GetValue();
        if (f_Account_ID is null || accountValue is null)
        {
            ADialog.Error(m_WindowNo, this,
                Msg.GetMsg(Env.GetCtx(), "FillMandatory", new object?[] { Msg.GetElement(Env.GetCtx(), "Account_ID") }));
            return;
        }

        /*
         *	Check if already exists
         */
        _ = sql.Append("AD_Client_ID=? AND C_AcctSchema_ID=?");
        log.Fine("Check = " + sql.ToString());
        var IDvalue = 0;
        string? Alias = null;
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { m_AD_Client_ID, acctSchema.C_AcctSchema_ID }, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                IDvalue = JdbcRead.GetInt(rs, 0);
                Alias = JdbcRead.GetString(rs, 1);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
            IDvalue = 0;
        }

        log.Fine("ID=" + IDvalue.ToString(CultureInfo.InvariantCulture) + ", Alias=" + Alias);

        if (Alias is null)
        {
            Alias = string.Empty;
        }

        var aliasText = f_Alias?.GetValue()?.ToString() ?? string.Empty;

        //	We have an account like this already - check alias.
        if (IDvalue != 0 && IsHasAlias(acctSchema) && !string.Equals(aliasText, Alias, StringComparison.Ordinal))
        {
            var updateSql = new StringBuilder("UPDATE C_ValidCombination SET Alias=");
            if (aliasText.Length == 0)
            {
                _ = updateSql.Append("NULL");
            }
            else
            {
                _ = updateSql.Append(DB.To_String(aliasText));
            }

            _ = updateSql.Append(" WHERE C_ValidCombination_ID=").Append(IDvalue.ToString(CultureInfo.InvariantCulture));
            var updated = 0;
            try
            {
                using var stmt = DB.PrepareStatement(updateSql.ToString());
                updated = stmt.ExecuteUpdate();
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, updateSql.ToString(), e);
            }

            if (updated == 0)
            {
                ADialog.Error(m_WindowNo, this, "AccountNotUpdated");
            }
        }

        //	load and display.
        if (IDvalue != 0)
        {
            LoadInfo(IDvalue, acctSchema.C_AcctSchema_ID);
            ActionFind(false);
            return;
        }

        log.Config("New");
        var alias = f_Alias?.GetValue()?.ToString();
        var C_SubAcct_ID = ToInt(f_SubAcct_ID?.GetValue());
        var M_Product_ID = ToInt(f_M_Product_ID?.GetValue());
        var C_BPartner_ID = ToInt(f_C_BPartner_ID?.GetValue());
        var AD_OrgTrx_ID = ToInt(f_AD_OrgTrx_ID?.GetValue());
        var C_LocFrom_ID = ToInt(f_C_LocFrom_ID?.GetValue());
        var C_LocTo_ID = ToInt(f_C_LocTo_ID?.GetValue());
        var C_SRegion_ID = ToInt(f_C_SalesRegion_ID?.GetValue());
        var C_Project_ID = ToInt(f_C_Project_ID?.GetValue());
        var C_Campaign_ID = ToInt(f_C_Campaign_ID?.GetValue());
        var C_Activity_ID = ToInt(f_C_Activity_ID?.GetValue());
        var User1_ID = ToInt(f_User1_ID?.GetValue());
        var User2_ID = ToInt(f_User2_ID?.GetValue());
        var User3_ID = ToInt(f_User3_ID?.GetValue());
        var User4_ID = ToInt(f_User4_ID?.GetValue());

        var acct = MAccount.Get(Env.GetCtx(), m_AD_Client_ID,
            ToInt(orgValue),
            acctSchema.C_AcctSchema_ID,
            ToInt(accountValue), C_SubAcct_ID,
            M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID,
            C_LocFrom_ID, C_LocTo_ID, C_SRegion_ID,
            C_Project_ID, C_Campaign_ID, C_Activity_ID,
            User1_ID, User2_ID, User3_ID, User4_ID, 0, 0, null);
        if (acct is not null && acct.GetID() == 0)
        {
            acct.SaveEx();
        }

        //  Show Info.
        if (acct is null || acct.GetID() == 0)
        {
            LoadInfo(0, 0);
        }
        else
        {
            //	Update Account with optional Alias.
            if (!string.IsNullOrEmpty(alias))
            {
                acct.Alias = alias;
                acct.SaveEx();
            }

            LoadInfo(acct.GetID(), acctSchema.C_AcctSchema_ID);
        }

        ActionFind(false);
    }	//	action_Save

    /// <summary>
    /// Appends the Java SQL equality fragment of one element to <paramref name="sql"/> (Java inlined this per element).
    /// </summary>
    /// <param name="sql">the statement being built.</param>
    /// <param name="columnName">the column name.</param>
    /// <param name="value">the value, or <see langword="null"/> for <c>IS NULL</c>.</param>
    private static void AppendEqualsClause(StringBuilder sql, string columnName, object? value)
    {
        _ = sql.Append(columnName);
        if (value is null)
        {
            _ = sql.Append(" IS NULL AND ");
        }
        else
        {
            _ = sql.Append('=').Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append(" AND ");
        }
    }

    /// <summary>
    /// Ignores the entered parameters (Java <c>action_Ignore</c>).
    /// </summary>
    private void ActionIgnore()
    {
        f_Alias?.SetValue(string.Empty);
        f_Combination?.SetValue(string.Empty);
        f_Description.Text = string.Empty;
        //
        //	Org (mandatory).
        f_AD_Org_ID?.SetValue(null);
        //	Account (mandatory).
        f_Account_ID?.SetValue(null);
        f_SubAcct_ID?.SetValue(null);

        //	Product.
        f_M_Product_ID?.SetValue(null);
        //	BPartner.
        f_C_BPartner_ID?.SetValue(null);
        //	Campaign.
        f_C_Campaign_ID?.SetValue(null);
        //	Loc From.
        f_C_LocFrom_ID?.SetValue(null);
        //	Loc To.
        f_C_LocTo_ID?.SetValue(null);
        //	Project.
        f_C_Project_ID?.SetValue(null);
        //	SRegion.
        f_C_SalesRegion_ID?.SetValue(null);
        //	Org Trx.
        f_AD_OrgTrx_ID?.SetValue(null);
        //	Activity.
        f_C_Activity_ID?.SetValue(null);
        //	User 1.
        f_User1_ID?.SetValue(null);
        //	User 2.
        f_User2_ID?.SetValue(null);
        //	User 3.
        f_User3_ID?.SetValue(null);
        //	User 4.
        f_User4_ID?.SetValue(null);
    }	//	action_Ignore

    /// <summary>
    /// The selected account (Java <c>getValue</c>): <see langword="null"/> when nothing was selected.
    /// </summary>
    /// <returns>the <c>C_ValidCombination_ID</c>, or <see langword="null"/>.</returns>
    public int? GetValue()
    {
        log.Config("C_ValidCombination_ID=" + m_C_ValidCombination_ID.ToString(CultureInfo.InvariantCulture)
            + ", Changed=" + m_changed);
        if (!m_changed || m_C_ValidCombination_ID == 0)
        {
            return null;
        }

        return m_C_ValidCombination_ID;
    }

    /// <summary>
    /// Vetoable change listener — account changed (Java <c>vetoableChange</c>): keeps the window context's
    /// <c>Account_ID</c> in sync with the editor.
    /// </summary>
    /// <param name="evt">the event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        if (evt.NewValue is int value)
        {
            Env.SetContext(Env.GetCtx(), m_WindowNo, "Account_ID", value);
        }
    }	//	vetoableChange

    /// <summary>
    /// Whether the accounting schema uses the alias column (Java <c>MAcctSchema.isHasAlias()</c>): the generated property is
    /// the raw flag.
    /// </summary>
    /// <param name="acctSchema">the accounting schema.</param>
    /// <returns>the flag.</returns>
    private static bool IsHasAlias(MAcctSchema acctSchema)
        => string.Equals(acctSchema.HasAlias, "Y", StringComparison.Ordinal);

    /// <summary>
    /// Whether the accounting schema element is mandatory (Java <c>MAcctSchemaElement.isMandatory()</c>): the generated
    /// property is the raw flag.
    /// </summary>
    /// <param name="element">the schema element.</param>
    /// <returns>the flag.</returns>
    private static bool IsMandatory(MAcctSchemaElement element)
        => string.Equals(element.IsMandatory, "Y", StringComparison.Ordinal);

    /// <summary>
    /// Converts an editor value to an integer key (Java cast the value to <c>Integer</c> and called <c>intValue</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <returns>the key, or 0.</returns>
    private static int ToInt(object? value)
    {
        switch (value)
        {
            case int number:
                return number;
            case decimal amount:
                return decimal.ToInt32(amount);
            case string text:
                return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
            default:
                return 0;
        }
    }

    /// <summary>
    /// Returns a window context value as an integer (Java <c>Env.getContextAsInt(Properties, int, String, boolean)</c>):
    /// the ported <see cref="Env"/> only exposes the string reader for a window, so the parse is done here.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <param name="onlyWindow">whether only the window (not the global/default) context is searched.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(int windowNo, string context, bool onlyWindow)
    {
        var value = Env.GetContext(Env.GetCtx(), windowNo, context, onlyWindow);
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }
}	//	VAccountDialog
