using System.Globalization;
using System.Threading;
using Compiere.Grid.Tree;
using Compiere.Model;
using Compiere.Model.Core;
using Adempiere.Plaf;
using Compiere.Swing;
using Compiere.Util;
using GridWFActivity = Compiere.Apps.Wf.WFActivity;
using GridWFPanel = Compiere.Apps.Wf.WFPanel;

namespace Compiere.Apps;

/// <summary>
/// The application's main window: the menu tree, the workflow pages, the info panel (notes / requests / memory) and the window manager
/// that owns every opened window. Port of <c>org.compiere.apps.AMenu</c>.
/// </summary>
/// <remarks>
/// <para><b>Structure (Java <c>jbInit</c>):</b></para>
/// <code>
/// mainPanel
///   centerPane : Performance | Menu (tree) | Workflow Activities | Workflow
///   southPanel
///     infoPanel : bNotes | bRequests | memoryBar   (GridLayout, 2 columns)
///     progressBar
/// </code>
/// <para><b>Documented substitutions</b> (no Swing/AWT type is referenced):</para>
/// <list type="bullet">
/// <item><c>CFrame</c> → the ported <see cref="CFrame"/>; <c>JMenuBar</c>/<c>JMenu</c>/<c>JMenuItem</c> → <see cref="MenuStrip"/> and the
/// ported <see cref="AEnv.GetMenu"/>/<c>AddMenuItem</c>; <c>JTabbedPane</c> → <see cref="CTabbedPane"/>.</item>
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: WinForms docks in <b>reverse z-order</b>, so a <c>Fill</c> child is added before its
/// <c>Top</c>/<c>Bottom</c> siblings — the source order is preserved in the comments, not in the call order.</item>
/// <item><c>GridLayout</c> of the info panel → the ported <see cref="Compiere.Swing.Layout.GridLayout"/> (Java keeps rows=1 with
/// <c>setColumns(2)</c>, so the three children form one row of three equal cells).</item>
/// <item><c>JProgressBar</c> (with <c>setStringPainted(true)</c>) → the ported <see cref="CProgressBar"/>, which paints the string;
/// the value is the bar's <see cref="CProgressBar.Value"/>.</item>
/// <item><c>Runtime.totalMemory/freeMemory</c> → <see cref="GC.GetTotalMemory"/> and the working set.</item>
/// <item><c>WindowListener</c>/<c>ActionListener</c>/<c>PropertyChangeListener</c>/<c>ChangeListener</c> → the .NET events wired in
/// <see cref="InitComponents"/>/<see cref="CreateMenu"/> (<c>FormClosing</c>, the menu items' <c>Click</c>, the tree's
/// <c>NodeSelected</c>, the tab pane's <c>SelectedIndexChanged</c>).</item>
/// <item><c>JFrame.pack()</c> → <see cref="Ini.GetWindowDimension"/> as the packed size (Java <c>getPreferredSize</c>).</item>
/// </list>
/// <para><b>Port-only members</b> (documented at their declaration): the diagnostics accessors used by the headless self-test
/// (<see cref="GetTreeRootCount"/>, <see cref="GetDocumentCount"/>, <see cref="GetWindowNo"/>, <see cref="GetProgressValue"/>,
/// <see cref="SetProgressValue"/>, <see cref="SetProgressText"/>) and <see cref="OpenWindowTab"/>, which is Java
/// <c>AMenuStartItem.startWindow</c> exposed for the <c>--open-window</c> switch.</para>
/// </remarks>
public sealed class AMenu : CFrame
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 5255914306969824011L;

    /// <summary>Java's <c>static {}</c> initialiser.</summary>
    static AMenu() => AdempierePLAF.SetPLAF();

    //	----------------------------------------------------------------------------------------------------------
    //	Fields (Java: UI + links + InfoUpdater)
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Window number of the main window (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>The context (Java <c>m_ctx</c>).</summary>
    private readonly IDictionary<string, object?> m_ctx = Env.GetCtx();

    /// <summary>Java <c>m_startingItem</c>: set while a menu item is starting (suppresses tree launches).</summary>
    private bool m_startingItem;

    /// <summary>The user (Java <c>m_AD_User_ID</c>).</summary>
    private int m_AD_User_ID;

    /// <summary>The role (Java <c>m_AD_Role_ID</c>).</summary>
    private int m_AD_Role_ID;

    /// <summary>Centre tab index of the activities page (Java <c>m_tabActivities</c>).</summary>
    private int m_tabActivities = 1;

    /// <summary>Centre tab index of the workflow page (Java <c>m_tabWorkflow</c>).</summary>
    private int m_tabWorkflow = 2;

    /// <summary>Centre tab index of the menu tree (Java selects it explicitly; the port opens on the tree).</summary>
    private int m_tabMenu = 1;

    /// <summary>Menu of the note window (Java <c>m_request_Menu_ID</c> … <c>m_note_Menu_ID</c>).</summary>
    private int m_note_Menu_ID;

    /// <summary>Menu of the request window (Java <c>m_request_Menu_ID</c>).</summary>
    private int m_request_Menu_ID;

    /// <summary>The request count SQL, cached (Java <c>m_requestSQL</c>).</summary>
    private string? m_requestSQL;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AMenu));

    /// <summary>The info updater (Java <c>infoUpdater</c>).</summary>
    private InfoUpdater? m_infoUpdater;

    /// <summary>The info updater thread (Java <c>infoUpdaterThread</c>).</summary>
    private Thread? m_infoUpdaterThread;

    /// <summary>The window manager (Java <c>windowManager</c>).</summary>
    private readonly WindowManager m_windowManager = new();

    /// <summary>Main panel (Java <c>mainPanel</c>): a one-column table, CENTER tab pane over the SOUTH info/progress strip.</summary>
    /// <summary>Main panel (Java <c>mainPanel</c>): a CPanel with the ported BorderLayout.</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>The ported layout of <see cref="m_mainPanel"/> (Java's <c>mainLayout</c>, hgap 0/vgap 2).</summary>
    private Compiere.Swing.Layout.BorderLayout? m_mainLayout;

    /// <summary>Centre tab pane (Java <c>centerPane</c>).</summary>
    private readonly CTabbedPane m_centerPane = new();

    /// <summary>South panel (Java <c>southPanel</c>): the info panel over the progress bar.</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>Menu bar (Java <c>menuBar</c>).</summary>
    private readonly MenuStrip m_menuBar = new();

    /// <summary>Progress bar (Java <c>progressBar</c>: <c>new JProgressBar(0,100)</c>, <c>setStringPainted(true)</c>, <c>setOpaque(false)</c>).</summary>
    private readonly CProgressBar m_progressBar = new() { Minimum = 0, Maximum = 100, StringPainted = true };

    /// <summary>Info panel (Java <c>infoPanel</c>).</summary>
    private readonly CPanel m_infoPanel = new();

    /// <summary>Notes button (Java <c>bNotes</c>).</summary>
    private readonly CButton m_bNotes = new();

    /// <summary>Requests button (Java <c>bRequests</c>).</summary>
    private readonly CButton m_bRequests = new();

    /// <summary>Memory bar (Java <c>memoryBar</c>: <c>setStringPainted(true)</c>, <c>setOpaque(false)</c>, <c>setBorderPainted(false)</c>).</summary>
    private readonly CProgressBar m_memoryBar = new() { StringPainted = true, BorderPainted = false };

    /// <summary>Tooltip of the memory bar (Java <c>memoryBar.setToolTipText</c>).</summary>
    private readonly ToolTip m_memoryTip = new();

    /// <summary>Performance panel (Java <c>paPanel</c>).</summary>
    private global::Adempiere.Apps.Graph.PAPanel? m_paPanel;

    /// <summary>Menu tree panel (Java <c>treePanel</c>).</summary>
    private VTreePanel? m_treePanel;

    /// <summary>Workflow activities page (Java <c>wfActivity</c>).</summary>
    private GridWFActivity? m_wfActivity;

    /// <summary>Workflow page (Java <c>wfPanel</c>).</summary>
    private GridWFPanel? m_wfPanel;

    /// <summary>Window menu (Java <c>m_WindowMenu</c>).</summary>
    private WindowMenu? m_windowMenu;

    /// <summary>The splash screen (Java keeps it local to the constructor).</summary>
    private Splash? m_splash;

    //	----------------------------------------------------------------------------------------------------------
    //	Constructor (Java AMenu())
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Creates and shows the main window (Java <c>AMenu()</c>).</summary>
    public AMenu()
    {
        m_splash = Splash.GetSplash();

        m_WindowNo = Env.CreateWindowNo(this);
        //	Register as the main window: Java's Env.getWindow(0) returned this frame; the ported AEnv keeps the same reference so that
        //	ADialog's owner fallback, AEnv.ActionPerformed, AMenuStartItem's window shell and the form frames find it.
        AEnv.SetMainMenu(this);

        //	Login
        InitSystem(m_splash);
        m_splash.SetText(Msg.GetMsg(m_ctx, "Loading"));
        m_splash.BringToFront();
        m_splash.Refresh();

        //	Load Environment
        if (!global::Compiere.Adempiere.StartupEnvironment(true))
        {
            AEnv.Exit(1);
        }

        _ = MSession.Get(Env.GetCtx(), true);		//	Start Session

        //	Setting close operation/listener — teo_sarca [ 1684168 ]
        FormClosing += OnFormClosing;

        //	Preparation
        m_wfActivity = new GridWFActivity(this);
        m_wfPanel = new GridWFPanel(this);
        m_treePanel = new VTreePanel(m_WindowNo, hasBar: true, editable: false);	//	!editable & hasBar

        try
        {
            InitComponents();		//	jbInit
            CreateMenu();
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "AMenu", ex);
        }

        //	Initialize & load tree
        var adRoleId = Env.GetAD_Role_ID(Env.GetCtx());
        var adTreeId = DB.GetSQLValue(null,
            "SELECT COALESCE(r.AD_Tree_Menu_ID, ci.AD_Tree_Menu_ID)"
            + " FROM AD_ClientInfo ci"
            + " INNER JOIN AD_Role r ON (ci.AD_Client_ID=r.AD_Client_ID)"
            + " WHERE AD_Role_ID=?", adRoleId);
        if (adTreeId <= 0)
        {
            adTreeId = 10;	//	Menu
        }

        _ = (m_treePanel?.InitTree(adTreeId) ?? false);

        //	Translate
        Env.SetContext(m_ctx, m_WindowNo, "WindowName", Msg.GetMsg(m_ctx, "Menu"));
        Text = Env.GetHeader(m_ctx, m_WindowNo);

        SetProgressText(Msg.GetMsg(m_ctx, "SelectProgram"));

        //	Finish UI
        var location = Ini.GetWindowLocation(0) ?? Point.Empty;
        Location = location;
        //	Java AMenu.getPreferredSize (AMenu.java:387-393): the stored window dimension, else 350x500.
        Size = Ini.GetWindowDimension(0) ?? new Size(350, 500);
        AEnv.ApplyTheme(this);
        Show();
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            WindowState = FormWindowState.Normal;
        }

        PerformLayout();
        m_AD_User_ID = Env.GetContextAsInt(m_ctx, "#AD_User_ID");
        m_AD_Role_ID = Env.GetContextAsInt(m_ctx, "#AD_Role_ID");
        UpdateInfo();

        //	Info updater
        m_infoUpdater = new InfoUpdater(this);
        m_infoUpdaterThread = new Thread(m_infoUpdater.Run) { Name = "InfoUpdater", IsBackground = true };
        m_infoUpdaterThread.Start();

        //	Done
        m_splash.Dispose();
        m_splash = null;
    }

    //	----------------------------------------------------------------------------------------------------------
    //	initSystem — login and the database checks (Java initSystem(Splash))
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Login and database checks (Java <c>initSystem(Splash)</c>).</summary>
    /// <param name="splash">the splash window.</param>
    /// <summary>Whether <see cref="Logout"/> is disposing the frame (Java calls <c>super.dispose()</c>).</summary>
    private bool m_loggingOut;

    private void InitSystem(Splash splash)
    {
        //	Default Image
        Icon = EnvImages.WindowIcon();

        Log.Finer("Login");

        //	Show Login Screen - if not successful - exit
        using var login = new ALogin(splash);
        if (!login.InitLogin())		//	no automatic login
        {
            try
            {
                //	Java: AEnv.showCenterScreen(login) on a modal JDialog — setVisible(true) blocks until the user is done.
                //	A WinForms form shown with Show() is non-modal, so the port returned immediately with no connection and exited
                //	(a normal launch from Explorer ended after 250 ms). ShowDialog is the modal equivalent.
                _ = login.ShowDialog();
            }
            catch (Exception ex)
            {
                Log.Severe(ex.ToString());
            }

            if (!login.IsConnected() || !login.IsOKpressed())
            {
                AEnv.Exit(1);
            }
        }

        //	Check Build
        if (!DB.IsBuildOK(m_ctx))
        {
            AEnv.Exit(1);
        }

        //	Check DB (AppsServer Version checked in Login)
        _ = DB.IsDatabaseOK(m_ctx);
    }

    //	----------------------------------------------------------------------------------------------------------
    //	jbInit (Java jbInit())
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    /// <remarks>
    /// <para>Java: <c>getContentPane().add(mainPanel)</c>; <c>mainPanel</c> = BorderLayout with <c>centerPane</c> CENTER, <c>southPanel</c>
    /// SOUTH and 3 px struts EAST/WEST (hgap 0, vgap 2). The port reproduces the struts as padding, the vgap as a 2 px spacer and the
    /// docking order the way WinForms requires it.</para>
    /// <para>Tabs, in Java's order: <c>PAPanel</c> (when configured), <c>Menu</c> (the tree), <c>WorkflowActivities</c>,
    /// <c>WorkflowPanel</c>. Windows are not tabs in Java — they are <see cref="AWindow"/> frames tracked by
    /// <see cref="m_windowManager"/> — so no documents page exists here.</para>
    /// </remarks>
    private void InitComponents()
    {
        Name = "Menu";
        MainMenuStrip = m_menuBar;

        //	Java: getContentPane().add(mainPanel) — mainPanel is a BorderLayout (hgap 0, vgap 2) with centerPane CENTER and southPanel
        //	SOUTH, plus the two 3 px horizontal struts, which the port keeps as the panel's padding.
        m_mainPanel.Dock = DockStyle.Fill;
        m_mainLayout = new Compiere.Swing.Layout.BorderLayout(0, 2);
        m_mainPanel.SetLayout(m_mainLayout);
        m_mainPanel.Padding = new Padding(3, 0, 3, 0);						//	the two 3 px horizontal struts
        //	WinForms docks the highest z-order index first: the main panel is added before the menu strip so the strip takes the top
        //	28 px and the panel fills the rest (adding the strip first let the panel cover it and hid the tab strip behind it).
        Controls.Add(m_mainPanel);
        Controls.Add(m_menuBar);
        m_mainLayout.Add(m_mainPanel, m_centerPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        m_mainLayout.Add(m_mainPanel, m_southPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);

        //	Java: centerPane.setFont(centerPane.getFont().deriveFont(size + 1)) — one point larger.
        var centerFont = m_centerPane.Font;
        m_centerPane.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	Java derived one point larger; the theme default is used

        //	Java AMenu.java:356-367 — the tabs.
        m_paPanel = global::Adempiere.Apps.Graph.PAPanel.Get();
        if (m_paPanel is not null)
        {
            m_paPanel.Dock = DockStyle.Fill;
            m_centerPane.InsertTab(Msg.GetMsg(m_ctx, "PAPanel"), AIcon.GetIcon(AIcon.Calculator, 16), m_paPanel, null, 0);
            m_tabActivities++;
            m_tabWorkflow++;
        }

        //	Java jbInit: treePanel.addPropertyChangeListener(VTreePanel.NODE_SELECTION, this) — without this subscription a click in the
        //	menu tree raised the selection event but nothing listened, so menu items did nothing.
        m_treePanel!.NodeSelected += OnNodeSelected;

        //	Java: treePanel.setBorder(createEmptyBorder(2,3,2,3)).
        m_treePanel!.Padding = new Padding(3, 2, 3, 2);
        m_treePanel.Dock = DockStyle.Fill;
        m_tabMenu = m_centerPane.TabCount;
        m_centerPane.InsertTab(Msg.GetMsg(m_ctx, "Menu"), AIcon.GetIcon(AIcon.Home, 16), m_treePanel, null,
            m_centerPane.TabCount);

        m_wfActivity!.Dock = DockStyle.Fill;
        var activitiesScroll = new CScrollPane(m_wfActivity) { Dock = DockStyle.Fill };
        m_centerPane.InsertTab(Msg.GetMsg(m_ctx, "WorkflowActivities") + ": 0",
            AIcon.GetIcon(AIcon.Query, 16), activitiesScroll, null, m_centerPane.TabCount);

        m_wfPanel!.Dock = DockStyle.Fill;
        var workflowScroll = new CScrollPane(m_wfPanel) { Dock = DockStyle.Fill };
        m_centerPane.InsertTab(Msg.GetMsg(m_ctx, "WorkflowPanel"),
            AIcon.GetIcon(AIcon.Next, 16), workflowScroll, null, m_centerPane.TabCount);

        m_centerPane.SelectedIndexChanged += OnCenterTabChanged;
        //	Start on the menu tree. Java adds the tabs and never sets an index (JTabbedPane then shows tab 0, the Performance page when
        //	PAPanel exists), but the tree is the screen the application is used from — the port opens the Menu tab explicitly, a documented
        //	deviation recorded in CLIENT_PORT_PLAN.md.
        m_centerPane.SelectedIndex = m_tabMenu;

        //	Java AMenu.java:334-335, 370-372 — southLayout hgap 0, vgap 1; southPanel(NORTH infoPanel, SOUTH progressBar).
        //	The info panel is configured below before it is added: its preferred height must come from the real GridLayout, not from
        //	the WinForms default panel size (which made the band 100 px tall).
        var southLayout = new Compiere.Swing.Layout.BorderLayout(0, 1);
        m_southPanel.SetLayout(southLayout);

        //	Java: bNotes.setActionCommand("Notes"); bNotes.addActionListener(this); bNotes.setIcon(getImageIcon("GetMail24.gif"));
        //	Java: bNotes.setToolTipText(""); bNotes.setMargin(new Insets(0,0,0,0)); the icon sits left of the centred label.
        //	AutoSize stays false: with it on, WinForms reports the current bounds as the preferred size, and the GridLayout would
        //	freeze the band at whatever height the panel happened to have.
        m_bNotes.AutoSize = false;
        m_bNotes.ToolTipText = string.Empty;
        m_bNotes.Text = Msg.Translate(m_ctx, "AD_Note_ID");
        m_bNotes.Image = AIcon.GetIcon(AIcon.Mail, 16);
        m_bNotes.TextImageRelation = TextImageRelation.ImageBeforeText;
        m_bNotes.ImageAlign = ContentAlignment.MiddleCenter;
        m_bNotes.TextAlign = ContentAlignment.MiddleCenter;
        m_bNotes.Padding = Padding.Empty;
        m_bNotes.Tag = "Notes";
        m_bNotes.Click += (_, _) => GotoNotes();

        //	Java: bRequests.setActionCommand("Requests"); bRequests.addActionListener(this); icon Request24.gif.
        m_bRequests.AutoSize = false;
        m_bRequests.Text = Msg.Translate(m_ctx, "R_Request_ID");
        m_bRequests.Image = AIcon.GetIcon(AIcon.Query, 16);
        m_bRequests.TextImageRelation = TextImageRelation.ImageBeforeText;
        m_bRequests.ImageAlign = ContentAlignment.MiddleCenter;
        m_bRequests.TextAlign = ContentAlignment.MiddleCenter;
        m_bRequests.Padding = Padding.Empty;
        m_bRequests.Tag = "Requests";
        m_bRequests.Click += (_, _) => GotoRequests();

        //	Java: memoryBar.setStringPainted(true); setOpaque(false); setBorderPainted(false); addMouseListener(new AMenu_MouseAdapter()).
        //	(The flags are set in the field initialisers; the ported CProgressBar paints the string.)
        m_memoryBar.MouseClick += OnMemoryBarClick;

        //	Java AMenu.java:318-321, 374-376 — infoPanel's GridLayout has setColumns(2); Java keeps rows=1, so the three children
        //	(bNotes, bRequests, memoryBar) get one row of three equal cells with hgap 4, vgap 0.
        var infoLayout = new Compiere.Swing.Layout.GridLayout(1, 2, 4, 0);
        m_infoPanel.SetLayout(infoLayout);
        m_bNotes.Dock = DockStyle.None;
        m_bRequests.Dock = DockStyle.None;
        m_memoryBar.Dock = DockStyle.None;
        //	WinForms reports a parented button's current bounds as its preferred size, so the band height has to be seeded from the
        //	unparented buttons before the first GridLayout pass (the panel's default 100 px height would freeze the cells at 100 px).
        m_infoPanel.Size = new Size(
            600,
            Math.Max(m_bNotes.GetPreferredSize(Size.Empty).Height, m_bRequests.GetPreferredSize(Size.Empty).Height));
        infoLayout.Add(m_infoPanel, m_bNotes);
        infoLayout.Add(m_infoPanel, m_bRequests);
        infoLayout.Add(m_infoPanel, m_memoryBar);
        southLayout.Add(m_southPanel, m_infoPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        //	Java: southPanel.add(progressBar, BorderLayout.SOUTH) — the bar spans the full width and paints the status string itself.
        m_progressBar.Dock = DockStyle.Fill;
        southLayout.Add(m_southPanel, m_progressBar, Compiere.Swing.Layout.BorderLayout.SOUTH);

        //	Java: int loc = Ini.getDividerLocation(); if (loc > 0) treePanel.setDividerLocation(loc).
        var divider = Ini.GetDividerLocation();
        if (divider > 0)
        {
            m_treePanel.SetDividerLocation(divider);
        }
    }

    //	----------------------------------------------------------------------------------------------------------
    //	createMenu (Java createMenu())
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Builds the menu bar (Java <c>createMenu</c>).</summary>
    private void CreateMenu()
    {
        var role = MRole.GetDefault();
        void Add(string action, Keys? keys, CMenuItem menu)
            => _ = AEnv.AddMenuItem(action, null, keys, menu, Dispatch);

        //	File
        var mFile = AEnv.GetMenu("File");
        _ = m_menuBar.Items.Add(mFile);
        Add("PrintScreen", Keys.PrintScreen, mFile);
        Add("ScreenShot", Keys.Shift | Keys.PrintScreen, mFile);
        _ = mFile.DropDownItems.Add(new ToolStripSeparator());
        Add("Logout", Keys.Shift | Keys.Alt | Keys.L, mFile);
        Add("Exit", Keys.Shift | Keys.Alt | Keys.X, mFile);

        //	View — Java gates every entry on the role's Allow_Info_* flag (the generated isAllow_Info_X() is the 'Y' comparison).
        var mView = AEnv.GetMenu("View");
        _ = m_menuBar.Items.Add(mView);

        if (IsAllowed(role.Allow_Info_Product))
        {
            Add("InfoProduct", Keys.Alt | Keys.I, mView);
        }

        if (IsAllowed(role.Allow_Info_BPartner))
        {
            Add("InfoBPartner", Keys.Alt | Keys.Control | Keys.I, mView);
        }

        if (string.Equals(role.IsShowAcct, "Y", StringComparison.OrdinalIgnoreCase) && IsAllowed(role.Allow_Info_Account))
        {
            Add("InfoAccount", Keys.Alt | Keys.Control | Keys.I, mView);
        }

        if (IsAllowed(role.Allow_Info_Schedule))
        {
            Add("InfoSchedule", null, mView);
        }

        //	FR [ 1966328 ]
        if (IsAllowed(role.Allow_Info_MRP))
        {
            _ = AEnv.AddMenuItem("InfoMRP", "Info", null, mView, Dispatch);
        }

        if (IsAllowed(role.Allow_Info_CRP))
        {
            _ = AEnv.AddMenuItem("InfoCRP", "Info", null, mView, Dispatch);
        }

        _ = mView.DropDownItems.Add(new ToolStripSeparator());
        if (IsAllowed(role.Allow_Info_Order))
        {
            _ = AEnv.AddMenuItem("InfoOrder", "Info", null, mView, Dispatch);
        }

        if (IsAllowed(role.Allow_Info_Invoice))
        {
            _ = AEnv.AddMenuItem("InfoInvoice", "Info", null, mView, Dispatch);
        }

        if (IsAllowed(role.Allow_Info_InOut))
        {
            _ = AEnv.AddMenuItem("InfoInOut", "Info", null, mView, Dispatch);
        }

        if (IsAllowed(role.Allow_Info_Payment))
        {
            _ = AEnv.AddMenuItem("InfoPayment", "Info", null, mView, Dispatch);
        }

        if (IsAllowed(role.Allow_Info_CashJournal))
        {
            _ = AEnv.AddMenuItem("InfoCashLine", "Info", null, mView, Dispatch);
        }

        if (IsAllowed(role.Allow_Info_Resource))
        {
            _ = AEnv.AddMenuItem("InfoAssignment", "Info", null, mView, Dispatch);
        }

        if (IsAllowed(role.Allow_Info_Asset))
        {
            _ = AEnv.AddMenuItem("InfoAsset", "Info", null, mView, Dispatch);
        }

        //	Tools
        var mTools = AEnv.GetMenu("Tools");
        _ = m_menuBar.Items.Add(mTools);
        Add("Calculator", null, mTools);
        Add("Calendar", null, mTools);
        Add("Editor", null, mTools);
        var user = MUser.Get(Env.GetCtx());
        if (user.IsAdministrator())
        {
            Add("Script", null, mTools);
        }

        if (AEnv.IsWorkflowProcess())
        {
            Add("WorkFlow", null, mTools);
        }

        if (role.IsShowPreference())
        {
            _ = mTools.DropDownItems.Add(new ToolStripSeparator());
            Add("Preference", null, mTools);
        }

        //	Window Menu — the ported WindowMenu over the WindowManager carries the "Show All Windows" entry with Ctrl+W.
        m_windowMenu = new WindowMenu(m_windowManager, this);
        _ = m_menuBar.Items.Add(m_windowMenu);

        //	Help
        var mHelp = AEnv.GetMenu("Help");
        _ = m_menuBar.Items.Add(mHelp);
        Add("Online", null, mHelp);
        Add("EMailSupport", null, mHelp);
        Add("About", null, mHelp);

        //	Java's generated role accessors are booleans (isAllow_Info_X()); the port's generator emits the raw Y/N column, so this is the
        //	same test the generated getter performed.
        static bool IsAllowed(string? flag) => string.Equals(flag, "Y", StringComparison.OrdinalIgnoreCase);
    }

    //	----------------------------------------------------------------------------------------------------------
    //	actionPerformed (Java actionPerformed(ActionEvent))
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Dispatches a menu action (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the action command.</param>
    private void Dispatch(string actionCommand)
    {
        //	Buttons are wired directly; the remaining commands are the Java action commands of AEnv.
        if (string.Equals(actionCommand, "ShowAllWindow", StringComparison.Ordinal))
        {
            m_windowMenu?.Expose();
            return;
        }

        if (!AEnv.ActionPerformed(actionCommand, m_WindowNo, this))
        {
            Log.Log(LogLevel.Severe, "unknown action=" + actionCommand);
        }
    }

    //	----------------------------------------------------------------------------------------------------------
    //	getNotes / gotoNotes / getRequests / gotoRequests
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Number of open notes (Java <c>getNotes</c>).</summary>
    /// <returns>the count.</returns>
    private int GetNotes()
    {
        const string sql = "SELECT COUNT(1) FROM AD_Note "
                           + "WHERE AD_Client_ID=? AND AD_User_ID IN (0,?)"
                           + " AND Processed='N'";
        return DB.GetSQLValue(null, sql, Env.GetAD_Client_ID(Env.GetCtx()), m_AD_User_ID);
    }

    /// <summary>Opens the note window (Java <c>gotoNotes</c>).</summary>
    private void GotoNotes()
    {
        //	AD_Table_ID for AD_Note = 389		HARDCODED
        if (m_note_Menu_ID == 0)
        {
            m_note_Menu_ID = DB.GetSQLValue(null, "SELECT AD_Menu_ID "
                                                   + "FROM AD_Menu m"
                                                   + " INNER JOIN AD_TABLE t ON (t.AD_Window_ID=m.AD_Window_ID) "
                                                   + "WHERE t.AD_Table_ID=?", 389);
        }

        if (m_note_Menu_ID == 0)
        {
            m_note_Menu_ID = 233;	//	fallback HARDCODED
        }

        new AMenuStartItem(m_note_Menu_ID, true, Msg.Translate(m_ctx, "AD_Note_ID"), this).Start();	//	async load
    }

    /// <summary>Number of open requests (Java <c>getRequests</c>).</summary>
    /// <returns>the count.</returns>
    private int GetRequests()
    {
        if (m_requestSQL is null)
        {
            m_requestSQL = MRole.GetDefault().AddAccessSQL("SELECT COUNT(1) FROM R_Request "
                                                            + "WHERE (SalesRep_ID=? OR AD_Role_ID=?) AND Processed='N'"
                                                            + " AND (DateNextAction IS NULL OR TRUNC(DateNextAction, 'DD') <= TRUNC(SysDate, 'DD'))"
                                                            + " AND (R_Status_ID IS NULL OR R_Status_ID IN (SELECT R_Status_ID FROM R_Status WHERE IsClosed='N'))",
                "R_Request", false, true);	//	not qualified - RW
        }

        return DB.GetSQLValue(null, m_requestSQL, m_AD_User_ID, m_AD_Role_ID);
    }

    /// <summary>Opens the request window (Java <c>gotoRequests</c>).</summary>
    private void GotoRequests()
    {
        if (m_request_Menu_ID == 0)
        {
            m_request_Menu_ID = 237;	//	My Requests
        }

        new AMenuStartItem(m_request_Menu_ID, true, Msg.Translate(m_ctx, "R_Request_ID"), this).Start();	//	async load
    }

    //	----------------------------------------------------------------------------------------------------------
    //	updateInfo / updateActivities (Java updateInfo / updateActivities)
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Updates the memory bar and the notes/requests/activities counters (Java <c>updateInfo</c>).</summary>
    public void UpdateInfo()
    {
        //	Java: Runtime.totalMemory/freeMemory in KB. The port reads the GC's view of the heap, which is the .NET equivalent.
        var total = GC.GetTotalMemory(false) / 1024d;
        var managed = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024d;
        var free = Math.Max(0, managed - total);
        var used = total;
        var percent = managed <= 0 ? 0d : used * 100 / managed;

        m_memoryBar.Maximum = (int)Math.Max(1, managed);
        m_memoryBar.Value = (int)Math.Clamp(used, 0, m_memoryBar.Maximum);
        var msg = string.Format(CultureInfo.CurrentCulture, "{0:N0} MB - {1:N0}%",
            Math.Round(managed / 1024), Math.Round(percent));
        //	Java: memoryBar.setString(msg) — the ported CProgressBar paints the string.
        m_memoryBar.SetString(msg);

        var memoryInfo = Msg.GetMsg(m_ctx, "MemoryInfo", new object[] { (decimal)managed, (decimal)free });
        m_memoryTip.SetToolTip(m_memoryBar, memoryInfo);

        if (DB.IsConnected())
        {
            //	Requests
            var requests = GetRequests();
            m_bRequests.Text = Msg.Translate(m_ctx, "R_Request_ID") + ": " + requests;
            //	Memo
            var notes = GetNotes();
            m_bNotes.Text = Msg.Translate(m_ctx, "AD_Note_ID") + ": " + notes;
            //	Activities
            var activities = m_wfActivity?.GetActivitiesCount() ?? 0;
            m_centerPane.SetTitleAt(m_tabActivities, Msg.GetMsg(m_ctx, "WorkflowActivities") + ": " + activities);
            _ = MSystem.Get(m_ctx)?.SetInfo();
        }
    }

    /// <summary>Updates the activities tab label (Java <c>updateActivities</c>).</summary>
    /// <param name="act_length">the activity count.</param>
    public void UpdateActivities(int act_length)
        => m_centerPane.SetTitleAt(m_tabActivities, Msg.GetMsg(m_ctx, "WorkflowActivities") + ": " + act_length);

    //	----------------------------------------------------------------------------------------------------------
    //	startWorkFlow (Java startWorkFlow)
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Starts a workflow in the workflow page (Java <c>startWorkFlow</c>).</summary>
    /// <param name="AD_Workflow_ID">the workflow id.</param>
    public void StartWorkFlow(int AD_Workflow_ID)
    {
        m_centerPane.SelectedIndex = m_tabWorkflow;		//	switch
        m_wfPanel?.Load(AD_Workflow_ID, false);
    }

    //	----------------------------------------------------------------------------------------------------------
    //	stateChanged (Java stateChanged(ChangeEvent))
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Tab change listener (Java <c>stateChanged</c>).</summary>
    /// <param name="sender">the tab pane.</param>
    /// <param name="e">the event.</param>
    private void OnCenterTabChanged(object? sender, EventArgs e)
    {
        //	show activities
        if (m_centerPane.SelectedIndex == m_tabActivities)
        {
            _ = (m_wfActivity?.LoadActivities() ?? 0);
        }
    }

    //	----------------------------------------------------------------------------------------------------------
    //	getWindowManager (Java getWindowManager)
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>The window manager of this frame (Java <c>getWindowManager</c>).</summary>
    /// <returns>the manager.</returns>
    public WindowManager GetWindowManager() => m_windowManager;

    //	----------------------------------------------------------------------------------------------------------
    //	AMenu_MouseAdapter (Java inner class): double click frees memory
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Double click on the memory bar frees memory (Java <c>AMenu_MouseAdapter.mouseClicked</c>).</summary>
    /// <param name="sender">the memory bar.</param>
    /// <param name="e">the mouse event.</param>
    private void OnMemoryBarClick(object? sender, MouseEventArgs e)
    {
        if (e.Clicks > 1)
        {
            GC.Collect();
            UpdateInfo();
        }
    }

    //	----------------------------------------------------------------------------------------------------------
    //	main (Java main(String[] args))
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Starts the application (Java <c>main</c>).</summary>
    /// <param name="args">the arguments (ignored by Java).</param>
    public static void RunMain(string[] args)
    {
        _ = Splash.GetSplash();
        _ = global::Compiere.Adempiere.Startup(true);	//	needs to be here for UI
        _ = new AMenu();
    }

    //	----------------------------------------------------------------------------------------------------------
    //	InfoUpdater (Java inner class)
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>Background updater of the info panel (Java <c>InfoUpdater implements Runnable</c>).</summary>
    public sealed class InfoUpdater
    {
        private readonly AMenu m_menu;

        /// <summary>Creates the updater.</summary>
        /// <param name="menu">the main window.</param>
        public InfoUpdater(AMenu menu) => m_menu = menu;

        /// <summary>Stops the loop (Java <c>stop</c>).</summary>
        public bool Stop { get; set; }

        /// <summary>Runs the loop (Java <c>run</c>).</summary>
        public void Run()
        {
            var sleep = MSysConfig.GetIntValue("MENU_INFOUPDATER_SLEEP_MS", 60000, Env.GetAD_Client_ID(Env.GetCtx()));
            while (!Stop)
            {
                if (m_menu.IsHandleCreated && !m_menu.IsDisposed)
                {
                    m_menu.BeginInvoke(new Action(m_menu.UpdateInfo));
                }

                try
                {
                    Thread.Sleep(sleep);
                }
                catch (ThreadInterruptedException)
                {
                    //	Java catches InterruptedException the same way.
                }
            }
        }
    }

    //	----------------------------------------------------------------------------------------------------------
    //	Lifecycle: dispose / preDispose / logout / windowClosing / processWindowEvent / setBusy / propertyChange
    //	----------------------------------------------------------------------------------------------------------

    /// <inheritdoc />
    /// <remarks>
    /// Java <c>AMenu.dispose()</c> (AMenu.java:506-512): <c>preDispose(); super.dispose(); AEnv.exit(0);</c>. Java's <c>logout()</c> calls
    /// <c>super.dispose()</c> to bypass the exit, so the port needs the same distinction: <see cref="Logout"/> sets <see cref="m_loggingOut"/>
    /// and this override must not terminate the process in that case (it used to call <c>AEnv.Exit(0)</c> before <c>AEnv.Logout()</c> ran).
    /// </remarks>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            PreDispose();
        }

        base.Dispose(disposing);
        if (disposing && !m_loggingOut)
        {
            AEnv.Exit(0);
        }
    }

    /// <summary>Clean up - save window state (Java <c>preDispose</c>).</summary>
    private void PreDispose()
    {
        Ini.SetWindowDimension(0, Size);
        Ini.SetDividerLocation(m_treePanel?.GetDividerLocation() ?? 0);
        Ini.SetWindowLocation(0, Location);
        Ini.SaveProperties(true);

        if (m_infoUpdater is not null)
        {
            m_infoUpdater.Stop = true;
        }

        try
        {
            m_infoUpdaterThread?.Join(50);
        }
        catch (ThreadInterruptedException)
        {
            //	Java catches InterruptedException the same way.
        }
        finally
        {
            m_infoUpdaterThread = null;
            m_infoUpdater = null;
        }
    }

    /// <summary>Logs out and closes the windows (Java <c>logout</c>).</summary>
    public void Logout()
    {
        m_windowManager.Close();
        PreDispose();
        //	Java: super.dispose() — bypass the AMenu.dispose() exit so that AEnv.logout() (restart to the login) is reached.
        m_loggingOut = true;
        base.Dispose();
        AEnv.Logout();
    }

    /// <summary>Window closing (Java <c>windowClosing</c>): confirm, then dispose.</summary>
    /// <param name="sender">the frame.</param>
    /// <param name="e">the event.</param>
    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason is CloseReason.ApplicationExitCall or CloseReason.FormOwnerClosing)
        {
            return;
        }

        if (!ADialog.Ask(0, this, "ExitApplication?"))
        {
            e.Cancel = true;
            return;
        }

        //	Java: dispose() — preDispose + super.dispose + AEnv.exit(0).
        e.Cancel = true;
        Dispose();
    }

    /// <summary>Window opened (Java <c>processWindowEvent</c> → WINDOW_OPENED focuses the tree search field).</summary>
    /// <param name="e">the event.</param>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        m_treePanel?.GetSearchField().Focus();
    }

    /// <summary>Sets the busy state (Java <c>setBusy</c>).</summary>
    /// <param name="value">whether a menu item is starting.</param>
    public void SetBusy(bool value)
    {
        m_startingItem = value;
        UseWaitCursor = value;
        Cursor = value ? Cursors.WaitCursor : Cursors.Default;
    }

    /// <summary>Tree selection listener (Java <c>propertyChange</c>): launches the selected application.</summary>
    /// <param name="sender">the tree panel.</param>
    /// <param name="e">the selection event.</param>
    private void OnNodeSelected(object? sender, PropertyChangeEvent e)
    {
        if (e.NewValue is not MTreeNode nd)
        {
            return;
        }

        Log.Info("propertyChange: node=" + nd.GetNode_ID() + " - " + nd + " summary=" + nd.IsSummary() + " starting=" + m_startingItem);

        //	ignore summary items & when loading
        if (m_startingItem || nd.IsSummary())
        {
            return;
        }

        var sta = nd.ToString() ?? string.Empty;
        SetProgressText(sta);
        var cmd = nd.GetNode_ID();

        new AMenuStartItem(cmd, true, sta, this).Start();		//	async load
    }

    //	----------------------------------------------------------------------------------------------------------
    //	Port-only members (documented): diagnostics accessors, the tree/selection wrappers and the window-tab helper
    //	----------------------------------------------------------------------------------------------------------

    /// <summary>The menu tree panel (port-only accessor for the diagnostics and the self-test).</summary>
    /// <returns>the tree panel, or <see langword="null"/>.</returns>
    public VTreePanel? GetTreePanel() => m_treePanel;

    /// <summary>The tab pane that hosts the Java tabs (port-only accessor for the diagnostics and the self-test).</summary>
    /// <returns>the tab control.</returns>
    public TabControl GetDocumentPane() => m_centerPane;

    /// <summary>Number of top-level menu nodes loaded (port-only: the Java client had no accessor, the self-test reports it).</summary>
    /// <returns>the root count.</returns>
    public int GetTreeRootCount() => m_treePanel?.GetRootCount() ?? 0;

    /// <summary>The window number of the main window (port-only accessor; Java read <c>Env.getWindowNo(frame)</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_WindowNo;

    /// <summary>Number of open windows (port-only: Java used <c>windowManager.getWindows().length</c>).</summary>
    /// <returns>the count.</returns>
    public int GetDocumentCount() => m_windowManager.GetWindowCount();

    /// <summary>Sets the progress text (Java <c>progressBar.setString</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetProgressText(string? text) => m_progressBar.SetString(string.IsNullOrEmpty(text) ? null : text);

    /// <summary>Sets the status line text (port-only alias used by <see cref="APanel"/>).</summary>
    /// <param name="text">the text.</param>
    public void SetStatusLine(string? text) => SetProgressText(text);

    /// <summary>Reloads the menu tree (Java <c>treePanel.initTree(AD_Tree_ID)</c>; the port keeps the id for diagnostics).</summary>
    /// <param name="treeId">the tree id.</param>
    public void InitTree(int treeId) => _ = (m_treePanel?.InitTree(treeId) ?? false);

    /// <summary>Selects a centre tab (Java <c>centerPane.setSelectedIndex</c>).</summary>
    /// <param name="index">the tab index.</param>
    public void SelectTab(int index)
    {
        if (index >= 0 && index < m_centerPane.TabCount)
        {
            m_centerPane.SelectedIndex = index;
        }
    }

    /// <summary>Brings the window list forward (Java <c>m_WindowMenu.expose()</c>).</summary>
    public void ShowAllDocuments() => m_windowMenu?.Expose();

    /// <summary>
    /// Opens a dictionary window as its own frame (Java <c>AMenuStartItem.startWindow</c>), exposed for the <c>--open-window</c>
    /// diagnostics switch and the headless self-test.
    /// </summary>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <returns>the panel of the window, or <see langword="null"/> when it could not be loaded.</returns>
    public APanel? OpenWindowTab(int AD_Window_ID) => OpenWindowTab(AD_Window_ID, null);

    /// <summary>Opens a dictionary window as its own frame with an initial query (see <see cref="OpenWindowTab(int)"/>).</summary>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <param name="query">the initial query, or <see langword="null"/>.</param>
    /// <returns>the panel of the window, or <see langword="null"/> when it could not be loaded.</returns>
    public APanel? OpenWindowTab(int AD_Window_ID, object? query)
    {
        //	Java: AWindow frame = (AWindow)AEnv.showWindow(AD_Window_ID) — re-show a hidden window first.
        if (AEnv.ShowWindow(AD_Window_ID) is { } hidden)
        {
            AEnv.AddToWindowManager(hidden);
            return hidden.GetAPanel();
        }

        //	Java: menu.getWindowManager().find(AD_Window_ID) when P_SINGLE_INSTANCE_PER_WINDOW is set.
        if (Ini.IsPropertyBool("SingleInstancePerWindow") && AEnv.FindWindow(AD_Window_ID) is { } existing)
        {
            existing.Activate();
            return existing.GetAPanel();
        }

        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, query))	//	No Query Value
        {
            frame.Dispose();
            return null;
        }

        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            AEnv.ShowMaximized(frame);
        }
        else
        {
            frame.PerformLayout();
            AEnv.ShowCenterScreen(frame);
        }

        m_windowManager.Add(frame);
        return frame.GetAPanel();
    }

    /// <summary>The progress bar value (Java <c>progressBar.getValue()</c>; used by <see cref="AMenuStartItem"/>).</summary>
    /// <returns>the value.</returns>
    public int GetProgressValue() => m_progressBar.Value;

    /// <summary>The progress bar maximum (Java <c>progressBar.getMaximum()</c>).</summary>
    /// <returns>the maximum.</returns>
    public int GetProgressMaximum() => m_progressBar.Maximum;

    /// <summary>The progress bar minimum (Java <c>progressBar.getMinimum()</c>).</summary>
    /// <returns>the minimum.</returns>
    public int GetProgressMinimum() => m_progressBar.Minimum;

    /// <summary>Sets the progress bar value (Java <c>progressBar.setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetProgressValue(int value) => m_progressBar.Value = Math.Clamp(value, m_progressBar.Minimum, m_progressBar.Maximum);
}
