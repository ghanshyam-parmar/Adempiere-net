using System.Globalization;
using System.Text;
using Compiere.Grid;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;
using Spin.Util;

namespace Compiere.Apps;

/// <summary>
/// Main panel of an application window: toolbar, tab pane and status bar, plus every window command (new/save/delete,
/// navigation, print/report/export, zoom, request, archive, attachment, chat, history, lock, process buttons).
/// Port of <c>org.compiere.apps.APanel</c> (2,920 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Structure.</b> Java lays the panel out with a <c>BorderLayout</c>: <c>northPanel</c> (a <c>JToolBar</c>),
/// <c>tabPanel</c> (a <c>VTabbedPane</c> whose tabs are <c>GridController</c>/<c>VSortTab</c> elements) and
/// <c>statusBar</c> (a <c>StatusBar</c>); the window menu bar is owned by the panel and handed to the frame. The port
/// keeps exactly that structure on a <see cref="Panel"/>: a <see cref="CPanel"/> docked top holds the
/// <see cref="ToolStrip"/>, the <see cref="VTabbedPane"/> is docked fill (Java's <c>dummy</c> wrapper panel around it with
/// its 2-pixel right border has no WinForms purpose and is collapsed into the pane itself, which also keeps the pane a
/// direct child of the panel for the ported classes that look it up with <c>Controls.OfType&lt;VTabbedPane&gt;()</c> â€”
/// <c>AExport</c> and <c>AProcessAction</c>), a <see cref="StatusBar"/> is docked bottom, and <see cref="GetMenuStrip"/>
/// returns the <see cref="MenuStrip"/> the frame installs as <c>MainMenuStrip</c>.</para>
/// <para><b>Documented substitutions (Java â†’ port):</b></para>
/// <list type="bullet">
/// <item><c>CPanel</c> â†’ <see cref="Panel"/>/<see cref="CPanel"/>; <c>BorderLayout</c>/<c>FlowLayout</c> â†’
/// <see cref="DockStyle"/>/<see cref="ToolStrip"/> layout (WinForms has no layout-manager value).</item>
/// <item><c>JToolBar</c> â†’ <see cref="ToolStrip"/>; a <c>JToolBar.add(Component)</c> of an <see cref="AppsAction"/>
/// button â†’ a <see cref="ToolStripControlHost"/> wrapping the action's <see cref="AppsAction.GetButton"/> (a
/// <see cref="ToolStrip"/> hosts <see cref="ToolStripItem"/>s, not controls). <c>setFloatable(false)</c>/
/// <c>setBorderPainted(false)</c> â†’ <see cref="ToolStrip.GripStyle"/> hidden.</item>
/// <item><c>JMenuBar</c>/<c>JMenu</c>/<c>JMenuItem</c> â†’ <see cref="MenuStrip"/> built through the ported
/// <see cref="AEnv.GetMenu"/> and <see cref="AEnv.AddMenuItem"/>; <c>KeyStroke</c> accelerators â†’
/// <see cref="ToolStripMenuItem.ShortcutKeys"/> (set by <see cref="AppsAction.GetMenuItem"/>).</item>
/// <item><c>KeyStroke</c> bound in the window <c>InputMap</c>/<c>ActionMap</c> (Java <c>addAction</c> and
/// <c>initSwitchLineAction</c>) â†’ the same accelerators are matched by
/// <see cref="ProcessCmdKey(ref Message, Keys)"/>, because a WinForms control has no input/action map. That keeps the Java
/// behaviour (every window command works from any control of the window) and also gives the commands their shortcut when
/// the panel is not the frame's <c>MainMenuStrip</c> (an embedded window tab).</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> â†’ <see cref="ActionPerformed(string, Control?)"/>, the port
/// idiom documented on <see cref="AppsAction"/>; the Java <c>e.getActionCommand()</c>/<c>e.getModifiers()</c> become the
/// command string and <see cref="Control.ModifierKeys"/> read at dispatch time (a WinForms click carries no modifier
/// mask). <see cref="GridController"/> routes its field-button clicks through the port-only
/// <see cref="GridController.ActionListener"/> hook (Java passed the <c>APanel</c> as the <c>ActionListener</c>); the
/// constructor assigns <see cref="ActionPerformed"/> to it for every controller, so a <see cref="VButton"/> click still
/// reaches <see cref="ActionButton"/> after <see cref="ProcessButtonCallout"/>.</item>
/// <item><c>ChangeListener.stateChanged(ChangeEvent)</c> â†’ <see cref="StateChanged"/>, raised from
/// <see cref="TabControl.SelectedIndexChanged"/> of the tab pane (WinForms' change event for a tab strip). Java's listener
/// fired while the tabs were added; the port attaches the listener after the initial tabs are built and applies the
/// initial state with one explicit <see cref="StateChanged"/> call.</item>
/// <item><c>DataStatusListener</c> â†’ <see cref="Compiere.MiniGrid.DataStatusListener"/>; registered on every
/// <see cref="GridController"/> of the window, exactly as in Java, and the tab scroll logic is re-evaluated with
/// <see cref="VTabbedPane.Evaluate"/>.</item>
/// <item><c>GridWorkbench</c> is <b>not ported</b> and Java itself rejects a workbench (<c>AD_Workbench_ID != 0</c>
/// returns <c>false</c> with <c>"Workbench Not implemented yet"</c>, which the port reproduces verbatim). The
/// single-window accessors of <c>GridWorkbench</c> that <c>initPanel</c> really uses (window count, name, description,
/// image, window size, window type, window model) are carried as the private members of this class
/// (<see cref="GetWindowCount"/>, <see cref="GetWorkbenchName"/>, â€¦) with the same Java semantics; the window size has no
/// ported source (<see cref="GridWindow"/> declares no <c>getWindowSize</c>) and stays <see langword="null"/>.</item>
/// <item><c>JTabbedPane.getSelectedComponent()</c> â†’ <see cref="GetSelectedPaneComponent"/>, which returns the element
/// the panel registered for the selected tab (the <see cref="GridController"/>/<see cref="VSortTab"/>) and falls back to
/// the page's first control. <c>getComponentAt(int)</c> â†’ <see cref="GetGridControllerAt"/>.</item>
/// <item><b>Port-only detail of the ported tab pane.</b> <see cref="VTabbedPane"/> can also build a page's content itself
/// from the model when a page becomes visible (its <c>GridWindow</c> constructor path). The panel therefore keeps the tab
/// element registered per tab and re-attaches it to the page (<see cref="EnsureTabElement"/>) after building and after
/// every tab change, so the Java structure (one controller per tab) is preserved whatever the pane decided to show.</item>
/// <item>The pane's first query of a page runs on a worker thread (that same port-only loading behaviour), so a
/// <see cref="DataStatusEvent"/> may arrive off the UI thread; <see cref="DataStatusChanged"/> marshals to the UI thread
/// first, because Java always received the event on the event thread. Java's <c>gc.getPreferredSize()+4</c> screen sizing
/// of the first grid is not applied: the panel is docked, so the frame and the pane's layout own the size.</item>
/// <item><c>Env.getFrame(Component)</c> â†’ <see cref="Control.FindForm"/>; <c>Env.getWindow(0)</c> â†’
/// <see cref="AEnv.GetAMenu"/>; <c>Env.getWindow(WindowNo)</c> (not ported) â†’ <see cref="FindForm"/> (the dialog loops
/// of the ported classes use the same substitution).</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo, name)</c>, <c>Env.parseContext(...)</c>, <c>Env.isAutoCommit</c>,
/// <c>Env.setAutoCommit</c>, <c>Env.isAutoNew</c>, <c>Env.setAutoNew</c> are <b>not</b> declared by the ported
/// <see cref="Env"/>; the private helpers <see cref="GetContextAsInt"/>, <see cref="ParseContext"/>,
/// <see cref="IsAutoCommit"/>/<see cref="SetAutoCommit"/> and <see cref="IsAutoNew"/>/<see cref="SetAutoNew"/> carry the
/// Java bodies (the same temporary local substitutes that <c>Find</c>, <c>Preference</c> and <c>AcctViewerData</c>
/// already use). Delete them once <see cref="Env"/> gains the members.</item>
/// <item><c>AEnv.zoom(int, int)</c>, <c>AEnv.startWorkflowProcess(int, int)</c>, <c>AEnv.postImmediate(...)</c>,
/// <c>DB.isSOTrx(TableName, whereClause)</c> and <c>AEnv.showCenterWindow(...)</c> have no ported counterpart;
/// <see cref="ZoomRecord"/>, <see cref="StartWorkflowProcess"/>, <see cref="PostImmediate"/>,
/// <see cref="IsSOTrxRecord"/> are behaviour-verbatim private copies (the same substitution <c>AcctViewer</c> and
/// <c>AEnv.Menus</c> document), and the dialogs are centred with <see cref="AEnv.ShowCenterScreen"/>.</item>
/// <item><c>ADialog.error/info/warn/ask(WindowNo, c, adMessage, info)</c> (four arguments) are not ported â€” only the
/// three-argument overloads exist; the private <c>Error</c>/<c>InfoDialog</c>/<c>Warn</c>/<c>Ask</c> helpers compose the
/// Java message (translated message + info) and call the ported three-argument overloads, the pattern
/// <c>ProcessPanel</c> uses. <see cref="ADialog"/> itself is not modified.</item>
/// <item><c>Action.setEnabled</c>/<c>isEnabled</c> do not exist on the ported <see cref="AppsAction"/>;
/// <see cref="SetActionEnabled"/>/<see cref="IsActionEnabled"/> set and read the action's button and menu item (the two
/// places a Swing action's state showed), which also disables the menu shortcut exactly like <c>Action.setEnabled(false)</c>.
/// <c>AbstractButton.isSelected</c> â†’ <see cref="IsActionPressed"/> (the ported toggle button is a
/// <see cref="CheckBox"/>).</item>
/// <item><c>MRecentItem.addWindowChange(ctx, â€¦)</c> is the ported static member of the same name.</item>
/// <item><c>GridTab.getTrxInfo()</c>/<c>getFieldTrxInfo()</c> are not ported (the SPIN <c>ContextInfo</c> helper is
/// absent, as the ported <see cref="GridTab"/> documents), so the transaction-info line of the status bar is not fed
/// from the tab; the field reload (<c>reloadFieldTrxInfo</c>) is still called on the selected controller.</item>
/// <item><c>Language.getLoginLanguage().getLocale()</c>/<c>setLocale</c>: WinForms has no per-control locale; the editors
/// format with the thread culture the login sets. No code is emitted for that call.</item>
/// <item><c>Util.printActionInputMap(this)</c> (debug dump under <c>CLogMgt.isLevelAll()</c>) is not ported â€” the ported
/// <c>Util</c> documents the same omission; the level is still inspected and logged.</item>
/// <item><c>WindowMenu</c> requires a <see cref="CFrame"/> and a <c>WindowManager</c>; the owning frame of a panel is an
/// <see cref="AWindow"/> (<see cref="Form"/>), and the ported <see cref="AEnv"/> does not expose its window manager. The
/// Java <c>m_WindowMenu.expose()</c> (the "show all windows" preview) therefore becomes
/// <see cref="AMenu.ShowAllDocuments"/> on the main menu frame, and the Window menu is a plain menu holding the
/// "ShowAllWindow" item (with its Ctrl+W shortcut).</item>
/// <item><c>CmdExport</c> â†’ <see cref="AExport"/>; <c>CmdReport</c> â†’ <see cref="Compiere.Print.AReport"/>;
/// <c>CmdPrint</c> â†’ <see cref="ProcessCtl.Process"/>; <c>CmdFind</c> â†’ <see cref="ASearch"/>; <c>CmdLock</c> â†’
/// <see cref="RecordAccessDialog"/>/<see cref="GridTab.Lock"/>; <c>CmdHistory</c> â†’ <see cref="VOnlyCurrentDays"/>;
/// <c>CmdHelp</c> â†’ <see cref="Help"/>; <c>CmdWinSize</c> â†’ <see cref="MWindow.SetWindowSize"/> +
/// <see cref="PO.SaveEx(string?)"/>; <c>CmdArchive</c> â†’ <see cref="AArchive"/>; <c>CmdRequest</c> â†’
/// <see cref="ARequest"/>; <c>CmdZoomAcross</c> â†’ <see cref="AZoomAcross"/>; <c>CmdAttachment</c> â†’
/// <see cref="Attachment"/>; <c>CmdChat</c> â†’ <see cref="AChat"/>; the payment/document-action/create-from/posted
/// branches of <c>actionButton</c> â†’ <see cref="VPayment"/>, <see cref="VDocAction"/>, <see cref="VCreateFromFactory"/>,
/// <see cref="AcctViewer"/>/<see cref="DocumentEngine.PostImmediate"/>; the process branches â†’
/// <see cref="MProcess"/>, <see cref="FormFrame"/>, <see cref="VBrowser"/> and <see cref="ProcessModalDialog"/>.</item>
/// <item><c>APanel(AWindow)</c> has no nullable Java counterpart; the port keeps <see cref="AWindow"/> nullable because
/// <see cref="AMenu"/> builds its window panels without a frame (<c>new APanel(null)</c>). The window number is allocated
/// by the constructor in the port (Java allocated it in <c>initPanel</c>); the methods use <see cref="GetWindowNo"/>,
/// so the ordering is invisible to callers.</item>
/// <item><c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/> (no Java serialization in .NET).</item>
/// <item>Java's commented-out code is not code and is kept as a comment where it explains a branch (the
/// <c>isNeedToSaveParent</c> block, <c>Env.getFrame</c> checks, â€¦).</item>
/// </list>
/// </remarks>
public partial class APanel : Panel, DataStatusListener, ASyncProcess
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6066778919781303581L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(APanel));

    /// <summary>The context (Java <c>ctx</c>).</summary>
    private readonly IDictionary<string, object?> ctx;

    /// <summary>Whether this panel is nested in a form (Java <c>isNested</c>).</summary>
    private readonly bool isNested;

    /// <summary>The owning frame, or <see langword="null"/> (Java <c>m_window</c>).</summary>
    private readonly AWindow? m_window;

    /// <summary>The window number allocated for the panel (the Java <c>Env.createWindowNo</c> result).</summary>
    private readonly int m_windowNo;

    /// <summary>The <c>AD_Window_ID</c> loaded (port-only, read by the frame).</summary>
    private int m_AD_Window_ID;

    /// <summary>The load error, or <see langword="null"/> (Java <c>loadError</c>).</summary>
    private string? m_loadError;

    /// <summary>The current tab (Java <c>currentTab</c>).</summary>
    private GridTab? currentTab;

    /// <summary>The current grid controller, or <see langword="null"/> in a nested panel panel before its first tab
    /// (Java <c>m_curGC</c>).</summary>
    private GridController? m_curGC;

    /// <summary>The current window tab pane (Java <c>m_curWinTab</c>).</summary>
    private VTabbedPane? m_curWinTab;

    /// <summary>The tab pane of the window (Java <c>tabPanel</c>).</summary>
    private VTabbedPane? m_tabPanel;

    /// <summary>The window model (Java <c>mainWindow</c>).</summary>
    private GridWindow? m_mainWindow;

    /// <summary>The registered tab element per tab name (port-only, see <see cref="EnsureTabElement"/>).</summary>
    private readonly Dictionary<string, Control> m_tabElements = new(StringComparer.Ordinal);

    /// <summary>The registered tab element per model tab (port-only, the counterpart of <c>getComponentAt</c>).</summary>
    private readonly Dictionary<GridTab, Control> m_tabElementByTab = [];

    /// <summary>The status bar (Java <c>statusBar</c>).</summary>
    private StatusBar m_statusBar = null!;

    /// <summary>The north panel that holds the tool bar (Java <c>northPanel</c>).</summary>
    private CPanel m_northPanel = null!;


    /// <summary>The tool bar (Java <c>toolBar</c>).</summary>
    private ToolStrip m_toolBar = null!;

    /// <summary>The menu bar handed to the frame (Java <c>menuBar</c>).</summary>
    private MenuStrip m_menuBar = null!;

    /// <summary>The current window number (Java <c>m_curWindowNo</c>).</summary>
    private int m_curWindowNo;

    /// <summary>The current tab index (Java <c>currentTabIndex</c>).</summary>
    private int currentTabIndex = -1;

    /// <summary>The current <see cref="APanelTab"/>, e.g. a sort tab (Java <c>currentAPanelTab</c>).</summary>
    private APanelTab? currentAPanelTab;

    /// <summary>Dispose active (Java <c>m_disposing</c>).</summary>
    private bool m_disposing;

    /// <summary>Save error message indicator (Java <c>m_errorDisplayed</c>).</summary>
    private bool m_errorDisplayed;

    /// <summary>Only current row flag (Java <c>m_onlyCurrentRows</c>).</summary>
    private bool m_onlyCurrentRows = true;

    /// <summary>Number of days to show; 0 = all (Java <c>m_onlyCurrentDays</c>).</summary>
    private int m_onlyCurrentDays;

    /// <summary>Whether the user interface is locked (Java <c>m_isLocked</c>).</summary>
    private bool m_isLocked;

    /// <summary>Whether the personal lock button is shown (Java <c>m_isPersonalLock</c>).</summary>
    private bool m_isPersonalLock;

    /// <summary>The modifiers of the last action event (Java <c>m_lastModifiers</c>).</summary>
    private Keys m_lastModifiers;

    /// <summary>The cancel flag of the initial query (Java <c>isCancel</c>).</summary>
    private bool isCancel;

    /// <summary>The workbench window count (Java <c>m_mWorkBench.getWindowCount()</c>; 0 before <see cref="InitPanel"/>).</summary>
    private int m_windowCount;

    /// <summary>The window name (Java <c>m_mWorkBench.getName()</c>).</summary>
    private string m_windowName = "";

    /// <summary>The window description (Java <c>m_mWorkBench.getDescription(wb)</c>).</summary>
    private string? m_windowDescription;

    /// <summary>The window size (Java <c>m_mWorkBench.getWindowSize()</c>; the ported <see cref="GridWindow"/> has none).</summary>
    private Size? m_windowSize;

    /// <summary>The included-tab map (Java <c>includedMap</c>): included tab id â†’ the controller of its parent tab.</summary>
    private readonly Dictionary<int, GridController> m_includedMap = [];

    //	Actions, in Java declaration order.

    /// <summary>The previous-record action (Java <c>aPrevious</c>).</summary>
    private AppsAction aPrevious = null!;

    /// <summary>The next-record action (Java <c>aNext</c>).</summary>
    private AppsAction aNext = null!;

    /// <summary>The parent-tab action (Java <c>aParent</c>).</summary>
    private AppsAction aParent = null!;

    /// <summary>The detail-tab action (Java <c>aDetail</c>).</summary>
    private AppsAction aDetail = null!;

    /// <summary>The first-record action (Java <c>aFirst</c>).</summary>
    private AppsAction aFirst = null!;

    /// <summary>The last-record action (Java <c>aLast</c>).</summary>
    private AppsAction aLast = null!;

    /// <summary>The new-record action (Java <c>aNew</c>).</summary>
    private AppsAction aNew = null!;

    /// <summary>The copy-record action (Java <c>aCopy</c>).</summary>
    private AppsAction aCopy = null!;

    /// <summary>The delete-record action (Java <c>aDelete</c>).</summary>
    private AppsAction aDelete = null!;

    /// <summary>The print action (Java <c>aPrint</c>).</summary>
    private AppsAction aPrint = null!;

    /// <summary>The print-preview action (Java <c>aPrintPreview</c>).</summary>
    private AppsAction aPrintPreview = null!;

    /// <summary>The export action, when the role may export (Java <c>aExport</c>).</summary>
    private AppsAction? aExport;

    /// <summary>The refresh action (Java <c>aRefresh</c>).</summary>
    private AppsAction aRefresh = null!;

    /// <summary>The history action (Java <c>aHistory</c>).</summary>
    private AppsAction aHistory = null!;

    /// <summary>The attachment action (Java <c>aAttachment</c>).</summary>
    private AppsAction aAttachment = null!;

    /// <summary>The chat action (Java <c>aChat</c>).</summary>
    private AppsAction aChat = null!;

    /// <summary>The single/multi row action (Java <c>aMulti</c>).</summary>
    private AppsAction aMulti = null!;

    /// <summary>The find action (Java <c>aFind</c>).</summary>
    private AppsAction aFind = null!;

    /// <summary>The workflow action, when workflow processes are enabled (Java <c>aWorkflow</c>).</summary>
    private AppsAction? aWorkflow;

    /// <summary>The zoom-across action (Java <c>aZoomAcross</c>).</summary>
    private AppsAction aZoomAcross = null!;

    /// <summary>The request action (Java <c>aRequest</c>).</summary>
    private AppsAction aRequest = null!;

    /// <summary>The process action (Java <c>aProcess = AProcessAction.createAppsAction(this)</c>).</summary>
    private AppsAction aProcess = null!;

    /// <summary>The window-size action, for system administrators (Java <c>aWinSize</c>).</summary>
    private AppsAction? aWinSize;

    /// <summary>The archive action (Java <c>aArchive</c>).</summary>
    private AppsAction aArchive = null!;

    /// <summary>The report action (Java <c>aReport</c>).</summary>
    private AppsAction aReport = null!;

    /// <summary>The end (close window) action (Java <c>aEnd</c>).</summary>
    private AppsAction aEnd = null!;

    /// <summary>The home/menu action (Java <c>aHome</c>).</summary>
    private AppsAction aHome = null!;

    /// <summary>The help action (Java <c>aHelp</c>).</summary>
    private AppsAction aHelp = null!;

    /// <summary>The info-product action, when allowed (Java <c>aProduct</c>).</summary>
    private AppsAction? aProduct;

    /// <summary>The logout action (Java <c>aLogout</c>).</summary>
    private AppsAction aLogout = null!;

    /// <summary>The info-account action, when allowed (Java <c>aAccount</c>).</summary>
    private AppsAction? aAccount;

    /// <summary>The calculator action (Java <c>aCalculator</c>).</summary>
    private AppsAction aCalculator = null!;

    /// <summary>The calendar action (Java <c>aCalendar</c>).</summary>
    private AppsAction aCalendar = null!;

    /// <summary>The editor action (Java <c>aEditor</c>).</summary>
    private AppsAction aEditor = null!;

    /// <summary>The preference action, when shown (Java <c>aPreference</c>).</summary>
    private AppsAction? aPreference;

    /// <summary>The script-editor action, for administrators (Java <c>aScript</c>).</summary>
    private AppsAction? aScript;

    /// <summary>The online-help action (Java <c>aOnline</c>).</summary>
    private AppsAction aOnline = null!;

    /// <summary>The e-mail support action (Java <c>aMailSupport</c>).</summary>
    private AppsAction aMailSupport = null!;

    /// <summary>The about action (Java <c>aAbout</c>).</summary>
    private AppsAction aAbout = null!;

    /// <summary>The print-screen action (Java <c>aPrintScr</c>).</summary>
    private AppsAction aPrintScr = null!;

    /// <summary>The screen-shot action (Java <c>aScrShot</c>).</summary>
    private AppsAction aScrShot = null!;

    /// <summary>The exit action (Java <c>aExit</c>).</summary>
    private AppsAction aExit = null!;

    /// <summary>The info-business-partner action, when allowed (Java <c>aBPartner</c>).</summary>
    private AppsAction? aBPartner;

    /// <summary>The delete-selection action (Java <c>aDeleteSelection</c>).</summary>
    private AppsAction aDeleteSelection = null!;

    /// <summary>The show-all-windows action (Java <c>aShowAllWindow</c>).</summary>
    private AppsAction aShowAllWindow = null!;

    /// <summary>The save button (Java public field <c>aSave</c>).</summary>
    public AppsAction SaveAction { get; private set; } = null!;

    /// <summary>The ignore (undo) button (Java public field <c>aIgnore</c>).</summary>
    public AppsAction IgnoreAction { get; private set; } = null!;

    /// <summary>The personal-lock button, or <see langword="null"/> (Java public field <c>aLock</c>).</summary>
    public AppsAction? LockAction { get; private set; }

    /// <summary>The switch-lines-down action (Java <c>aSwitchLinesDownAction</c>).</summary>
    private SwitchAction aSwitchLinesDownAction = null!;

    /// <summary>The switch-lines-up action (Java <c>aSwitchLinesUpAction</c>).</summary>
    private SwitchAction aSwitchLinesUpAction = null!;

    /// <summary>The Window menu (Java <c>m_WindowMenu</c>; a <see cref="CMenuItem"/>, see the type remarks).</summary>
    private CMenuItem m_WindowMenu = null!;

    /// <summary>
    /// Creates the panel for a frame (Java <c>APanel(AWindow)</c>): initialises the layout and the menu/toolbar. The
    /// window content is filled later by <see cref="InitPanel"/>.
    /// </summary>
    /// <param name="frame">the owning frame, or <see langword="null"/> for a window panel of the main menu.</param>
    public APanel(AWindow? frame)
    {
        m_window = frame;
        ctx = Env.GetCtx();
        m_windowNo = Env.CreateWindowNo(this);
        m_curWindowNo = m_windowNo;
        JbInit();
        CreateMenu();
        InitSwitchLineAction();
    }

    /// <summary>
    /// Creates a nested panel for a single tab (Java <c>APanel(GridController, int)</c>): the panel shows the controller
    /// itself, as Java's <c>jbInit</c> does for <c>isNested</c>.
    /// </summary>
    /// <param name="gc">the grid controller.</param>
    /// <param name="windowNo">the window number.</param>
    public APanel(GridController gc, int windowNo)
    {
        ArgumentNullException.ThrowIfNull(gc);

        isNested = true;
        ctx = Env.GetCtx();
        m_windowNo = windowNo;
        m_curWindowNo = windowNo;
        try
        {
            m_curGC = gc;
            gc.ActionListener = ActionPerformed;
            gc.AddDataStatusListener(this);
            currentTab = gc.GetMTab();
            //	Java builds a VTabbedPane(false) and adds one tab with the controller as its component; a nested panel is
            //	laid out with the controller itself (Java's jbInit branch for isNested), so no pane is built here.
            JbInit();
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "", exception);
        }

        CreateMenu();
        InitSwitchLineAction();

        var role = MRole.GetDefault();
        gc.Query(m_onlyCurrentRows, m_onlyCurrentDays, role.MaxQueryRecords);
        currentTab?.NavigateCurrent();	//	updates counter
        gc.DynamicDisplay(0);
    }

    /// <summary>Disposes the panel (Java <c>dispose</c>).</summary>
    public new void Dispose()
    {
        DisposePanel();
        base.Dispose();
    }

    /// <summary>
    /// Releases the panel resources (Java <c>dispose</c>): unregisters the <see cref="APanelTab"/>, disposes the tab
    /// pane and its controllers, resets the auto-commit flag of the windows, clears the workbench model, the menu bar and
    /// the tool bar and removes every child.
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Panel.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposePanel();
        }

        base.Dispose(disposing);
    }

    /// <summary>Carries the Java <c>dispose()</c> body once (called from both dispose paths).</summary>
    private void DisposePanel()
    {
        if (m_disposing)
        {
            return;
        }

        //	Ignore changes.
        m_disposing = true;
        if (currentAPanelTab is not null)
        {
            currentAPanelTab.UnregisterPanel();
            currentAPanelTab = null;
        }

        //	Close panels.
        m_tabPanel?.Dispose(this);
        m_tabPanel = null;
        m_curWinTab = null;
        m_tabElements.Clear();
        m_tabElementByTab.Clear();

        //	All workbenches: the port runs exactly one window per panel.
        if (m_windowCount > 0)
        {
            Log.Info("#" + m_curWindowNo);
            SetAutoCommit(ctx, m_curWindowNo, false);
            m_mainWindow?.Dispose();
            Env.ClearWinContext(ctx, m_curWindowNo);
        }

        //	Get rid of the remaining model.
        m_mainWindow = null;
        m_windowCount = 0;

        //	Menu bar.
        if (m_menuBar is not null)
        {
            m_menuBar.Items.Clear();
        }

        //	Tool bar.
        if (m_toolBar is not null)
        {
            m_toolBar.Items.Clear();
        }

        currentTab = null;
        m_curGC = null;

        //	Prepare the panel.
        if (!IsDisposed)
        {
            Controls.Clear();
        }
    }

    /// <summary>
    /// Lays out the panel (Java <c>jbInit</c>): tool bar in the north panel, tab pane in the centre, status bar south.
    /// </summary>
    /// <exception cref="Exception">propagated as in Java (the constructors catch it).</exception>
    private void JbInit()
    {
        //	Java: setLocale(Language.getLoginLanguage().getLocale()) - WinForms has no per-control locale (see remarks).
        //	Java: BorderLayout with hgap/vgap 2 - WinForms spacer-less docking (see remarks).
        m_statusBar = new StatusBar();
        m_northPanel = new CPanel();
        m_toolBar = new ToolStrip
        {
            //	Java: setFloatable(false) / setBorderPainted(false) / isRollover.
            GripStyle = ToolStripGripStyle.Hidden,
            CanOverflow = true,
            RenderMode = ToolStripRenderMode.System,
            //	Java's JToolBar is the NORTH component of the panel's BorderLayout, i.e. a strip across the top whose height is the
            //	height of its buttons. Filling the north panel made the strip as tall as the panel (100 px in a live window), so
            //	the buttons floated in a mostly empty band above the tabs.
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(2, 2, 2, 2),
            //	The strip is as tall as a button plus the strip padding (was a fixed 30 for the 28 px buttons).
            MinimumSize = new Size(0, AppsAction.BUTTON_SIZE.Height + 4),
        };

        //	Java (APanel.java:292-304): the content pane is a BorderLayout â€” northPanel (tool bar) NORTH, the tab panel (or the nested
        //	controller) CENTER and the status bar SOUTH; the port uses the ported BorderLayout for exactly that arrangement.
        var panelHost = new Compiere.Swing.CPanel { Dock = DockStyle.Fill, Name = "APanelLayout" };
        var panelLayout = new Compiere.Swing.Layout.BorderLayout();
        panelHost.SetLayout(panelLayout);
        Controls.Add(panelHost);
        panelLayout.Add(panelHost, m_northPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        panelLayout.Add(panelHost, m_statusBar, Compiere.Swing.Layout.BorderLayout.SOUTH);

        //	Tab pane: a nested panel shows the controller itself; a window gets Java's field `tabPanel`.
        if (isNested)
        {
            if (m_curGC is not null)
            {
                panelLayout.Add(panelHost, m_curGC, Compiere.Swing.Layout.BorderLayout.CENTER);
            }
        }
        else
        {
            //	Java: dummy.setBorder(BorderFactory.createEmptyBorder(0, 0, 0, 2)) around the pane - WinForms has no layout gap.
            //	Java field: private VTabbedPane tabPanel = new VTabbedPane(true).
            m_tabPanel = new VTabbedPane(true);
            m_curWinTab = m_tabPanel;
            panelLayout.Add(panelHost, m_tabPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        }

        //	North panel: exactly as tall as its tool bar (Java's BorderLayout.NORTH sized itself to the tool bar's preferred height).
        m_northPanel.AutoSize = true;
        m_northPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_northPanel.Controls.Add(m_toolBar);

        //	The role's personal-lock flag (Java field initialiser).
        m_isPersonalLock = MRole.GetDefault().IsPersonalLock == "Y";
    }

    /// <summary>
    /// Creates the menu bar and the tool bar and registers the window commands (Java <c>createMenu</c>).
    /// </summary>
    private void CreateMenu()
    {
        m_menuBar = new MenuStrip
        {
            Name = "APanelMenu",
            Dock = DockStyle.Top,
            //	Menu glyphs are 16 px (Java's "…16" icon set); the strip must not scale them up at high DPI or they look oversized.
            ImageScalingSize = new Size(AIcon.SmallIconSize, AIcon.SmallIconSize),
        };
        var role = MRole.GetDefault();

        //	File.
        var mFile = AEnv.GetMenu("File");
        m_menuBar.Items.Add(mFile);
        aPrintScr = AddAction("PrintScreen", mFile, Keys.PrintScreen, false);
        aScrShot = AddAction("ScreenShot", mFile, Keys.PrintScreen | Keys.Shift, false);
        aReport = AddAction("Report", mFile, Keys.F11, false);
        aPrint = AddAction("Print", mFile, Keys.F12, false);
        aPrintPreview = AddAction("PrintPreview", mFile, Keys.P | Keys.Shift | Keys.Alt, false);
        if (role.IsCanExport == "Y")
        {
            aExport = AddAction("Export", mFile, null, false);
        }

        mFile.DropDownItems.Add(new ToolStripSeparator());
        aEnd = AddAction("End", mFile, Keys.X | Keys.Alt, false);
        aLogout = AddAction("Logout", mFile, Keys.L | Keys.Shift | Keys.Alt, false);
        aExit = AddAction("Exit", mFile, Keys.X | Keys.Shift | Keys.Alt, false);

        //	Edit.
        var mEdit = AEnv.GetMenu("Edit");
        m_menuBar.Items.Add(mEdit);
        aNew = AddAction("New", mEdit, Keys.F2, false);
        SaveAction = AddAction("Save", mEdit, Keys.F4, false);
        mEdit.DropDownItems.Add(new ToolStripSeparator());
        aCopy = AddAction("Copy", mEdit, Keys.F2 | Keys.Shift, false);
        aDelete = AddAction("Delete", mEdit, Keys.F3, false);
        aDeleteSelection = AddAction("DeleteSelection", mEdit, Keys.D | Keys.Control, false);
        IgnoreAction = AddAction("Ignore", mEdit, Keys.Escape, false);
        aRefresh = AddAction("Refresh", mEdit, Keys.F5, false);
        mEdit.DropDownItems.Add(new ToolStripSeparator());
        aFind = AddAction("Find", mEdit, Keys.F6, true);	//	toggle
        if (m_isPersonalLock)
        {
            LockAction = AddAction("Lock", mEdit, null, true);	//	toggle
        }

        //	View.
        var mView = AEnv.GetMenu("View");
        m_menuBar.Items.Add(mView);
        if (role.IsAllow_Info_Product())
        {
            aProduct = AddAction("InfoProduct", mView, Keys.I | Keys.Alt, false);
        }

        if (role.IsAllow_Info_BPartner())
        {
            aBPartner = AddAction("InfoBPartner", mView, Keys.I | Keys.Shift | Keys.Alt, false);
        }

        if (role.IsShowAcct == "Y" && role.IsAllow_Info_Account())
        {
            aAccount = AddAction("InfoAccount", mView, Keys.I | Keys.Alt | Keys.Control, false);
        }

        if (role.IsAllow_Info_Schedule())
        {
            _ = AEnv.AddMenuItem("InfoSchedule", null, null, mView, command => ActionPerformed(command, null));
        }

        //	FR [ 1966328 ].
        if (role.IsAllow_Info_MRP())
        {
            _ = AEnv.AddMenuItem("InfoMRP", "Info", null, mView, command => ActionPerformed(command, null));
        }

        if (role.IsAllow_Info_CRP())
        {
            _ = AEnv.AddMenuItem("InfoCRP", "Info", null, mView, command => ActionPerformed(command, null));
        }

        mView.DropDownItems.Add(new ToolStripSeparator());
        if (role.IsAllow_Info_Order())
        {
            _ = AEnv.AddMenuItem("InfoOrder", "Info", null, mView, command => ActionPerformed(command, null));
        }

        if (role.IsAllow_Info_Invoice())
        {
            _ = AEnv.AddMenuItem("InfoInvoice", "Info", null, mView, command => ActionPerformed(command, null));
        }

        if (role.IsAllow_Info_InOut())
        {
            _ = AEnv.AddMenuItem("InfoInOut", "Info", null, mView, command => ActionPerformed(command, null));
        }

        if (role.IsAllow_Info_Payment())
        {
            _ = AEnv.AddMenuItem("InfoPayment", "Info", null, mView, command => ActionPerformed(command, null));
        }

        if (role.IsAllow_Info_CashJournal())
        {
            _ = AEnv.AddMenuItem("InfoCashLine", "Info", null, mView, command => ActionPerformed(command, null));
        }

        if (role.IsAllow_Info_Resource())
        {
            _ = AEnv.AddMenuItem("InfoAssignment", "Info", null, mView, command => ActionPerformed(command, null));
        }

        if (role.IsAllow_Info_Asset())
        {
            _ = AEnv.AddMenuItem("InfoAsset", "Info", null, mView, command => ActionPerformed(command, null));
        }

        mView.DropDownItems.Add(new ToolStripSeparator());
        aAttachment = AddAction("Attachment", mView, Keys.F7, true);	//	toggle
        aChat = AddAction("Chat", mView, null, true);	//	toggle
        aHistory = AddAction("History", mView, Keys.F9, true);	//	toggle
        mView.DropDownItems.Add(new ToolStripSeparator());
        aMulti = AddAction("Multi", mView, Keys.F8, true);	//	toggle

        //	Go.
        var mGo = AEnv.GetMenu("Go");
        m_menuBar.Items.Add(mGo);
        aFirst = AddAction("First", mGo, Keys.PageUp | Keys.Alt, false);
        aPrevious = AddAction("Previous", mGo, Keys.Up | Keys.Alt, false);
        aNext = AddAction("Next", mGo, Keys.Down | Keys.Alt, false);
        aLast = AddAction("Last", mGo, Keys.PageDown | Keys.Alt, false);
        mGo.DropDownItems.Add(new ToolStripSeparator());
        aParent = AddAction("Parent", mGo, Keys.Left | Keys.Alt, false);
        aDetail = AddAction("Detail", mGo, Keys.Right | Keys.Alt, false);
        mGo.DropDownItems.Add(new ToolStripSeparator());
        aZoomAcross = AddAction("ZoomAcross", mGo, null, false);
        aRequest = AddAction("Request", mGo, null, false);
        //	Should be evaluated by window instead of table.
        aProcess = AProcessAction.CreateAppsAction(this);
        aArchive = AddAction("Archive", mGo, null, false);
        aHome = AddAction("Home", mGo, null, false);

        //	Tools.
        var mTools = AEnv.GetMenu("Tools");
        m_menuBar.Items.Add(mTools);
        aCalculator = AddAction("Calculator", mTools, null, false);
        aCalendar = AddAction("Calendar", mTools, null, false);
        aEditor = AddAction("Editor", mTools, null, false);
        var user = MUser.Get(ctx);
        if (user.IsAdministrator())
        {
            aScript = AddAction("Script", mTools, null, false);
        }

        if (Env.GetContext(ctx, "#SysAdmin") == "Y")	//	set in DB.loginDB
        {
            aWinSize = AddAction("WinSize", mTools, null, false);
        }

        if (AEnv.IsWorkflowProcess())
        {
            aWorkflow = AddAction("WorkFlow", mTools, null, false);
        }

        if (role.IsShowPreference())
        {
            mTools.DropDownItems.Add(new ToolStripSeparator());
            aPreference = AddAction("Preference", mTools, null, false);
        }

        //	Window: see the type remarks for the WindowMenu substitution.
        m_WindowMenu = new CMenuItem(Msg.GetMsg(ctx, "Window"));
        m_WindowMenu.Name = "WindowMenu";
        m_menuBar.Items.Add(m_WindowMenu);
        aShowAllWindow = AddAction("ShowAllWindow", m_WindowMenu, Keys.W | Keys.Control, false);

        //	Help.
        var mHelp = AEnv.GetMenu("Help");
        m_menuBar.Items.Add(mHelp);
        aHelp = AddAction("Help", mHelp, Keys.F1, false);
        aOnline = AddAction("Online", mHelp, null, false);
        aMailSupport = AddAction("EMailSupport", mHelp, null, false);
        aAbout = AddAction("About", mHelp, null, false);

        //	ToolBar.
        AddToolBarButton(IgnoreAction);	//	ESC
        AddToolBarSeparator();
        AddToolBarButton(aHelp);	//	F1
        AddToolBarButton(aNew);
        AddToolBarButton(aCopy);
        AddToolBarButton(aDelete);
        AddToolBarButton(aDeleteSelection);
        AddToolBarButton(SaveAction);
        AddToolBarSeparator();
        AddToolBarButton(aRefresh);	//	F5
        AddToolBarButton(aFind);
        AddToolBarButton(aAttachment);
        AddToolBarButton(aChat);
        AddToolBarButton(aMulti);
        AddToolBarSeparator();
        //	FR [ 1757088 ].
        if (m_curGC is null || (m_curGC is not null && !m_curGC.IsDetailGrid()))
        {
            AddToolBarButton(aHistory);	//	F9
            AddToolBarButton(aHome);	//	F10 is the Windows Menu key
            AddToolBarButton(aParent);
            AddToolBarButton(aDetail);
            AddToolBarSeparator();
        }

        AddToolBarButton(aFirst);
        AddToolBarButton(aPrevious);
        AddToolBarButton(aNext);
        AddToolBarButton(aLast);
        AddToolBarSeparator();
        AddToolBarButton(aReport);
        AddToolBarButton(aArchive);
        AddToolBarButton(aPrintPreview);
        AddToolBarButton(aPrint);

        //	FR [ 1757088 ].
        if (m_curGC is null || (m_curGC is not null && !m_curGC.IsDetailGrid()))
        {
            AddToolBarSeparator();
            if (m_isPersonalLock)
            {
                AddToolBarButton(LockAction);
            }

            AddToolBarButton(aZoomAcross);
            if (aWorkflow is not null)
            {
                AddToolBarButton(aWorkflow);
            }

            AddToolBarButton(aRequest);
            AddToolBarButton(aProcess);
            if (role.IsAllow_Info_Product())
            {
                AddToolBarButton(aProduct);
            }

            AddToolBarSeparator();
            AddToolBarButton(aEnd);
        }

        //	Java: if (CLogMgt.isLevelAll()) Util.printActionInputMap(this) - not ported, see the type remarks.
        if (CLogMgt.GetLevel() == LogLevel.All)
        {
            Log.Config("Action input map dump is not ported (see APanel remarks)");
        }
    }

    /// <summary>
    /// Adds a (toggle) action to the tool bar and the menu (Java <c>addAction</c>): the menu item created by the action
    /// is added to <paramref name="menu"/> and the action delegates to <see cref="ActionPerformed"/>.
    /// </summary>
    /// <param name="actionName">the action command.</param>
    /// <param name="menu">the menu, or <see langword="null"/>.</param>
    /// <param name="accelerator">the accelerator, or <see langword="null"/>.</param>
    /// <param name="toggle">whether the action is a toggle.</param>
    /// <returns>the action.</returns>
    private AppsAction AddAction(string actionName, CMenuItem? menu, Keys? accelerator, bool toggle)
    {
        var action = new AppsAction(actionName, accelerator, toggle);
        if (menu is not null)
        {
            if (action.GetMenuItem() is { } menuItem)
            {
                menu.DropDownItems.Add(menuItem);
            }
        }

        action.SetDelegate(ActionPerformed);

        //	Key strokes: Java puts them into the window InputMap/ActionMap; the port matches the accelerator in
        //	ProcessCmdKey (see the type remarks), so nothing has to be registered here.
        return action;
    }

    /// <summary>Adds an action's button to the tool bar (the port of Java <c>toolBar.add(action.getButton())</c>).</summary>
    /// <param name="action">the action, or <see langword="null"/>.</param>
    private void AddToolBarButton(AppsAction? action)
    {
        if (action?.GetButton() is not { } button)
        {
            return;
        }

        //	Java: m_button.setSize(BUTTON_SIZE) inside a fixed-height JToolBar — the host item is sized explicitly, otherwise the
        //	ToolStrip sizes the item from the control's preferred size (a 24 px icon + insets inflates it to 60x50).
        m_toolBar.Items.Add(new ToolStripControlHost(button)
        {
            Margin = Padding.Empty,
            AutoSize = false,
            ToolTipText = action.ToolTipText,
        });
    }

    /// <summary>Adds a tool-bar separator (Java <c>toolBar.addSeparator()</c>).</summary>
    private void AddToolBarSeparator() => m_toolBar.Items.Add(new ToolStripSeparator());

    /// <summary>The menu bar of the panel (Java <c>getMenuBar</c>), installed by the frame as its main menu.</summary>
    /// <returns>the menu bar.</returns>
    public MenuStrip? GetMenuStrip() => m_menuBar;

    /// <summary>Whether this is a nested panel (Java <c>isNested()</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsNested() => isNested;

    /// <summary>The window number of the panel (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_curWindowNo != 0 ? m_curWindowNo : m_windowNo;

    /// <summary>The <c>AD_Window_ID</c> loaded (port-only accessor read by the frame).</summary>
    /// <returns>the window id.</returns>
    public int GetAD_Window_ID() => m_AD_Window_ID;

    /// <summary>The load error, or <see langword="null"/> (Java <c>getLoadError</c>).</summary>
    /// <returns>the error text.</returns>
    public string? GetLoadError() => m_loadError;

    /// <summary>
    /// The dictionary window name (port-only accessor).
    /// </summary>
    /// <remarks>
    /// <see cref="GetTitle"/> returns the <b>record header</b> (<c>Env.getHeader</c>: "Business Partner  C&amp;W â€¦"), which Java put in the
    /// frame title. A tab label needs the window name instead â€” the iDempiere tab strip shows "Business Partner" â€” so the private
    /// <c>m_windowName</c> Java already kept for <see cref="GetTitle"/> is exposed.
    /// </remarks>
    /// <returns>the window name, or <c>""</c> before the window was loaded.</returns>
    public string GetWindowName() => m_windowName;

    /// <summary>The window title (Java <c>getTitle</c>).</summary>
    /// <returns>the title.</returns>
    public string GetTitle()
    {
        if (m_windowCount > 1)
        {
            var sb = new StringBuilder();
            _ = sb.Append(m_windowName).Append("  ")
                .Append(Env.GetContext(ctx, "#AD_User_Name")).Append(" (")
                .Append(Env.GetContext(ctx, "#AD_Role_Name")).Append(") @ ")
                .Append(Env.GetContext(ctx, "#AD_Client_Name")).Append('.')
                .Append(Env.GetContext(ctx, "#AD_Org_Name")).Append(" [")
                .Append(Env.GetContext(ctx, "#DB_UID")).Append(']');
            return sb.ToString();
        }

        return Env.GetHeader(ctx, GetWindowNo());
    }

    /// <summary>The window icon (Java <c>getImage</c>, which returns the workbench's window image).</summary>
    /// <returns>the icon.</returns>
    public Icon GetImage() => EnvImages.WindowIcon();

    /// <summary>The current tab (Java <c>getCurrentTab</c>).</summary>
    /// <returns>the tab, or <see langword="null"/>.</returns>
    public GridTab? GetCurrentTab() => currentTab;

    /// <summary>The number of tabs of the window (Java <c>noOfTabs</c>).</summary>
    /// <returns>the tab count.</returns>
    public int NoOfTabs() => m_curWinTab?.TabPages.Count ?? (currentTab is not null ? 1 : 0);

    /// <summary>The selected tab index (Java <c>getSelectedTabIndex</c>).</summary>
    /// <returns>the index.</returns>
    public int GetSelectedTabIndex() => m_curWinTab?.SelectedIndex ?? 0;

    /// <summary>Selects a tab through the pane's own logic (Java <c>setSelectedTabIndex</c>).</summary>
    /// <param name="index">the index.</param>
    public void SetSelectedTabIndex(int index) => m_curWinTab?.SetSelectedIndex(index);

    /// <summary>The title of the selected tab, without the HTML markup Java adds (Java <c>getSelectedTabName</c>).</summary>
    /// <returns>the name.</returns>
    public string GetSelectedTabName()
    {
        string title;
        if (m_curWinTab is { } pane && pane.TabPages.Count > 0 && pane.SelectedIndex >= 0)
        {
            title = pane.TabPages[pane.SelectedIndex].Text;
        }
        else
        {
            title = currentTab?.GetName() ?? "";
        }

        var start = title.IndexOf("<html>", StringComparison.Ordinal);
        if (start != -1)
        {
            title = title[(start + 6)..];
            var end = title.IndexOf('<');
            if (end != -1)
            {
                title = title[..end];
            }
        }

        return title;
    }

    /// <summary>Sets the status line text (Java <c>setStatusLine(text, false)</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetStatusLine(string? text) => SetStatusLine(text, false);

    /// <summary>Sets the status line text (Java <c>setStatusLine</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="error">whether the text reports an error.</param>
    public void SetStatusLine(string? text, bool error)
    {
        Log.Fine(text ?? "");
        m_statusBar.SetStatusLine(text, error);
    }

    /// <summary>
    /// Dynamic panel initialisation - either a single window or a workbench (Java <c>initPanel</c>). Java rejects a
    /// workbench (<c>AD_Workbench_ID != 0</c>) with "Workbench Not implemented yet"; the port does the same.
    /// </summary>
    /// <param name="AD_Workbench_ID">workbench id (must be 0).</param>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <param name="query">the zoom query (<see cref="MQuery"/>), or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the panel is initialised.</returns>
    public bool InitPanel(int AD_Workbench_ID, int AD_Window_ID, object? query)
    {
        var mquery = query as MQuery;
        Log.Info("WB=" + AD_Workbench_ID + ", Win=" + AD_Window_ID + ", Query=" + mquery);
        //	Stage timing for the window-open path: a window that takes tens of seconds has to be attributable to one stage in the log.
        var initStarted = Environment.TickCount64;
        Name = "APanel" + AD_Window_ID;
        try
        {
            //	Single window only: Java's workbench branch always fails.
            if (AD_Workbench_ID != 0)
            {
                Log.Warning("Workbench Not implemented yet [" + this + "]");
                m_loadError = "Workbench Not implemented yet";
                return false;
            }

            //	Get/set WindowNo and the auto-commit/auto-new flags of the window.
            m_curWindowNo = m_windowNo;
            m_windowCount = 1;
            SetAutoCommit(ctx, m_curWindowNo, IsAutoCommit(ctx));
            var autoNew = IsAutoNew(ctx);
            SetAutoNew(ctx, m_curWindowNo, autoNew);

            //	Init model.
            var wVO = AEnv.GetMWindowVO(m_curWindowNo, AD_Window_ID, 0);
            if (wVO is null)
            {
                Log.Warning("AccessTableNoView for [" + this + "]");
                m_loadError = "AccessTableNoView";
                return false;
            }

            m_mainWindow = new GridWindow(wVO, true);
            m_AD_Window_ID = AD_Window_ID;
            m_windowName = m_mainWindow.GetName();
            m_windowDescription = m_mainWindow.GetDescription();

            //	Set SO/AutoNew for the window.
            Env.SetContext(ctx, m_curWindowNo, "IsSOTrx", m_mainWindow.IsSOTrx() ? "Y" : "N");
            if (!autoNew && m_mainWindow.IsTransaction())
            {
                SetAutoNew(ctx, m_curWindowNo, true);
            }

            m_onlyCurrentRows = m_mainWindow.IsTransaction();	//	default = only current
            if (m_windowSize is null)
            {
                //	Java: mainWindow.getWindowSize(); the ported GridWindow has no window size (see remarks).
                m_windowSize = null;
            }

            //	Window init: the single workbench window (Java: window = tabPanel; window.setWorkbench(false)).
            if (m_tabPanel is null)
            {
                m_tabPanel = new VTabbedPane(true) { Dock = DockStyle.Fill };
                Controls.Add(m_tabPanel);
                m_tabPanel.BringToFront();
            }

            m_tabPanel.SetWorkbench(false);
            m_curWinTab = m_tabPanel;

            var goSingleRow = mquery is not null;	//	Zoom Query
            MQuery? detailQuery = null;
            var tabSize = m_mainWindow.GetTabCount();
            for (var tab = 0; tab < tabSize; tab++)
            {
                var included = false;
                //	MTab.
                if (tab == 0)
                {
                    m_mainWindow.InitTab(0);
                }

                var gTab = m_mainWindow.GetTab(tab);
                if (gTab is null)
                {
                    continue;
                }

                Env.SetContext(ctx, m_curWindowNo, tab, GridTab.CTX_TabLevel,
                    gTab.GetTabLevel().ToString(CultureInfo.InvariantCulture));

                //	Query the first tab.
                if (tab == 0)
                {
                    //	Initial user query for the single workbench tab (the port always has one window).
                    var zoomValue = mquery?.GetZoomValue();
                    if (mquery is not null && mquery.GetZoomTableName() is not null
                        && mquery.GetZoomColumnName() is not null
                        && zoomValue is int zoomId && zoomId > 0)
                    {
                        if (!string.Equals(mquery.GetZoomTableName(), gTab.GetTableName(), StringComparison.OrdinalIgnoreCase))
                        {
                            detailQuery = mquery;
                            mquery = new MQuery();
                            mquery.AddRestriction("1=2");
                        }
                    }

                    isCancel = false;
                    Log.Info("InitPanel: initialQuery start at " + (Environment.TickCount64 - initStarted) + "ms");
                    mquery = InitialQuery(mquery, gTab);
                    Log.Info("InitPanel: initialQuery done at " + (Environment.TickCount64 - initStarted) + "ms"
                             + " query=" + (mquery is null ? "<null>" : mquery.GetWhereClause()));
                    if (isCancel)
                    {
                        return false;	//	Cancel opening window
                    }

                    if (mquery is not null && mquery.GetRecordCount() <= 1)
                    {
                        goSingleRow = true;
                    }

                    //	Set the initial query on the first tab.
                    if (mquery is not null)
                    {
                        m_onlyCurrentRows = false;	//	Query might involve history
                        gTab.SetQuery(mquery);
                    }

                    currentTab = gTab;
               }	//	query on first tab

                Control? tabElement = null;
                //	GridController.
                if (gTab.IsSortTab())
                {
                    var st = new VSortTab(m_curWindowNo, gTab.GetAD_Table_ID(),
                        gTab.GetAD_ColumnSortOrder_ID(), gTab.GetAD_ColumnSortYesNo_ID(), gTab.GetParent_Column_ID());
                    st.SetTabLevel(gTab.GetTabLevel());
                    tabElement = st;
                }
                else	//	normal tab
                {
                    var gc = new GridController();
                    var cc = ColorUtil.GetColor(ctx, m_mainWindow.GetColorId());
                    if (cc is not null)
                    {
                        gc.SetBackgroundColor(cc);	//	set colour on window level
                    }

                    var gridStarted = Environment.TickCount64;
                    _ = gc.InitGrid(gTab, false, m_curWindowNo, this, m_mainWindow, tab != 0);
                    Log.Config("InitPanel: InitGrid tab " + tab + " (" + gTab.GetName() + ") took " + (Environment.TickCount64 - gridStarted) + "ms");
                    gc.AddDataStatusListener(this);
                    //	Java: gc.addActionListener? No: Java passed `this` (APanel) as the ActionListener of the grid's
                    //	buttons; the ported GridController exposes the hook as ActionListener.
                    gc.ActionListener = ActionPerformed;
                    gc.RegisterESCAction(IgnoreAction);	//	register Escape key
                    //	Set first tab.
                    if (tab == 0)
                    {
                        m_curGC = gc;
                    }

                    tabElement = gc;
                    //	If we have a zoom query, switch to single row.
                    if (tab == 0 && goSingleRow)
                    {
                        gc.SwitchSingleRow();
                    }

                    //	FR [ 1757088 ].
                    foreach (var field in gc.GetMTab()?.GetFields() ?? [])
                    {
                        var includedTabId = field?.GetIncluded_Tab_ID() ?? 0;
                        if (includedTabId != 0)
                        {
                            m_includedMap[includedTabId] = gc;
                        }
                    }

                    //	Is this tab included?
                    if (m_includedMap.Count > 0
                        && m_includedMap.TryGetValue(gTab.GetAD_Tab_ID(), out var parent))
                    {
                        //	FR [ 1757088 ].
                        gc.RemoveDataStatusListener(this);
                        var synchronizer = new GridSynchronizer(m_mainWindow, parent, gc);
                        if (ReferenceEquals(parent, m_curGC))
                        {
                            synchronizer.ActivateChild();
                        }

                        included = parent.IncludeTab(gc, this, synchronizer);
                    }

                    InitSwitchLineAction();
                }	//	normal tab

                if (!included)	//	Add to the tabbed pane
                {
                    var tabName = new StringBuilder("<html>");
                    if (gTab.IsReadOnly())
                    {
                        _ = tabName.Append("<i>");
                    }

                    var tabLabel = gTab.GetName() ?? "";
                    var pos = tabLabel.IndexOf(' ');
                    if (pos == -1)
                    {
                        _ = tabName.Append(tabLabel).Append("<br>&nbsp;");
                    }
                    else
                    {
                        _ = tabName.Append(tabLabel[..pos]).Append("<br>").Append(tabLabel[(pos + 1)..]);
                    }

                    if (gTab.IsReadOnly())
                    {
                        _ = tabName.Append("</i>");
                    }

                    _ = tabName.Append("</html>");
                    //	Add tab - sets ALT-<number> and Shift-ALT-<x>.
                    AddWindowTab(tabName.ToString(), gTab, tabElement);
                }
                Log.Config("InitPanel: tab " + tab + " built at " + (Environment.TickCount64 - initStarted) + "ms");
            }	//	Tab loop

            //	Single workbench window tab tooltip.
            new ToolTip().SetToolTip(m_tabPanel, m_windowDescription ?? "");
            //	Used for Env.getHeader.
            Env.SetContext(ctx, m_curWindowNo, "WindowName", m_windowName);

            //	stateChanged (<->) triggered: Java's change listener fired while the tabs were added; the port applies the
            //	initial state with one explicit call after the pane is complete.
            m_tabPanel.SelectedIndexChanged += OnTabSelectedIndexChanged;
            currentTabIndex = -1;
            if (m_tabPanel.TabPages.Count > 0)
            {
                m_tabPanel.SelectedIndex = 0;
            }

            StateChanged();

            //	stateChanged (<->) triggered.
            m_toolBar.Name = GetTitle();
            currentTab?.GetTableModel().SetChanged(false);
            //	Set detail button.
            SetActionEnabled(aDetail, m_curWinTab is not null && m_curWinTab.TabPages.Count - 1 != 0);

            //	Enable/disable tabs dynamically (Java: ((VTabbedPane)m_curWinTab).evaluate(null)).
            m_tabPanel.Evaluate(null);

            //	Size: Java set the preferred size from the workbench window size; the ported GridWindow has no size and
            //	the frame docks the panel, so only a size the caller supplied is applied (never in the port today).
            if (m_windowSize is { } windowSize)
            {
                MinimumSize = windowSize;
            }

            if (detailQuery is not null && ZoomToDetailTab(detailQuery))
            {
                return true;
            }

            Log.Info("fini - " + Size);
            _ = m_tabPanel.Focus();
            return true;
        }
        catch (Exception exception)
        {
            m_loadError = exception.Message;
            SetStatusLine(m_loadError, true);
            Log.Log(LogLevel.Severe, "initPanel", exception);
            return false;
        }
    }

    /// <summary>
    /// Adds one tab to the pane and registers its element so the Java structure survives the ported pane's lazy page
    /// building (see the type remarks): the name/key and the element are recorded, then the pane's <c>addTab</c> is used.
    /// </summary>
    /// <param name="tabName">the tab name (with Java's HTML markup).</param>
    /// <param name="gTab">the model tab.</param>
    /// <param name="tabElement">the tab element (a <see cref="GridController"/> or a <see cref="VSortTab"/>).</param>
    private void AddWindowTab(string tabName, GridTab gTab, Control? tabElement)
    {
        if (m_tabPanel is null)
        {
            return;
        }

        if (tabElement is not null)
        {
            m_tabElements[tabName] = tabElement;
            m_tabElementByTab[gTab] = tabElement;
        }

        m_tabPanel.AddTab(tabName, gTab, tabElement);
        EnsureTabElement(tabName);
    }

    /// <summary>
    /// Re-attaches the element registered for a tab to its page when the ported pane replaced the page content with its
    /// own lazily built table/panel (see the type remarks).
    /// </summary>
    /// <param name="tabName">the tab name.</param>
    private void EnsureTabElement(string tabName)
    {
        if (m_tabPanel is null || !m_tabElements.TryGetValue(tabName, out var element))
        {
            return;
        }

        TabPage? page = null;
        foreach (TabPage candidate in m_tabPanel.TabPages)
        {
            if (string.Equals(candidate.Name, tabName, StringComparison.Ordinal))
            {
                page = candidate;
                break;
            }
        }

        if (page is null || page.Controls.Contains(element))
        {
            return;
        }

        page.Controls.Clear();
        element.Dock = DockStyle.Fill;
        page.Controls.Add(element);
    }

    /// <summary>Re-attaches the element of the selected tab (port-only, see <see cref="EnsureTabElement"/>).</summary>
    private void EnsureSelectedTabElement()
    {
        if (m_curWinTab is null || m_curWinTab.TabPages.Count == 0 || m_curWinTab.SelectedIndex < 0)
        {
            return;
        }

        EnsureTabElement(m_curWinTab.TabPages[m_curWinTab.SelectedIndex].Name);
    }

    /// <summary>
    /// The element of the selected tab (Java <c>m_curWinTab.getSelectedComponent()</c>): the controller/sort tab the panel
    /// registered for the tab, falling back to the page's first control.
    /// </summary>
    /// <returns>the control, or <see langword="null"/>.</returns>
    private Control? GetSelectedPaneComponent()
    {
        if (m_curWinTab is null || m_curWinTab.TabPages.Count == 0 || m_curWinTab.SelectedIndex < 0)
        {
            return null;
        }

        //	Java m_curWinTab.getSelectedComponent(): the element added for the SELECTED tab. Resolving it through currentTab
        //	would hand back the tab being left (currentTab is still the old one when StateChanged starts), so the new tab's
        //	controller would never be activated and its query never run (child tab stayed empty).
        if (m_mainWindow?.GetTab(m_curWinTab.SelectedIndex) is { } selectedModelTab
            && m_tabElementByTab.TryGetValue(selectedModelTab, out var selectedElement))
        {
            return selectedElement;
        }

        if (currentTab is not null && m_tabElementByTab.TryGetValue(currentTab, out var element))
        {
            return element;
        }

        var page = m_curWinTab.TabPages[m_curWinTab.SelectedIndex];
        return page.Controls.Count > 0 ? page.Controls[0] : null;
    }

    /// <summary>The controller of a tab by its model index (Java <c>tabPanel.getComponentAt(index)</c>).</summary>
    /// <param name="index">the model tab index.</param>
    /// <returns>the controller, or <see langword="null"/>.</returns>
    private GridController? GetGridControllerAt(int index)
    {
        if (m_mainWindow?.GetTab(index) is { } gTab
            && m_tabElementByTab.TryGetValue(gTab, out var element)
            && element is GridController controller)
        {
            return controller;
        }

        return null;
    }

    /// <summary>
    /// The initial query of a tab (Java <c>initialQuery</c>): keeps a zoom query, otherwise asks the user when the row
    /// count exceeds the role's query limits.
    /// </summary>
    /// <param name="query">the zoom query, or <see langword="null"/>.</param>
    /// <param name="mTab">the tab.</param>
    /// <returns>the query to use, or <see langword="null"/>.</returns>
    private MQuery? InitialQuery(MQuery? query, GridTab mTab)
    {
        var iqStarted = Environment.TickCount64;
        var role = MRole.GetDefault(ctx, false);
        Log.Info("InitialQuery: role at " + (Environment.TickCount64 - iqStarted) + "ms");
        //	We have a (zoom) query.
        if (query is not null && query.IsActive() && !role.IsQueryMax(query.GetRecordCount()))
        {
            return query;
        }

        //
        var where = new StringBuilder(ParseContext(ctx, m_curWindowNo, mTab.GetWhereExtended()));
        //	Query automatically if high volume and no query.
        var require = mTab.IsHighVolume();
        Log.Info("InitialQuery: highVolume=" + require + " onlyCurrent=" + m_onlyCurrentRows + " at " + (Environment.TickCount64 - iqStarted) + "ms");
        if (!require && !m_onlyCurrentRows)	//	No trx window
        {
            //	Where extended already appended above, check for variables.
            if (query is not null)
            {
                var wh2 = query.GetWhereClause();
                if (wh2.Length > 0)
                {
                    if (where.Length > 0)
                    {
                        _ = where.Append(" AND ");
                    }

                    _ = where.Append(wh2);
                }
            }

            //
            var sql = new StringBuilder("SELECT COUNT(*) FROM ").Append(mTab.GetTableName());
            if (where.Length > 0)
            {
                _ = sql.Append(" WHERE ").Append(where);
            }

            //	Does not consider security.
            Log.Info("InitialQuery: count sql start at " + (Environment.TickCount64 - iqStarted) + "ms [" + sql + "]");
            var no = DB.GetSQLValue(null, sql.ToString());
            Log.Info("InitialQuery: count=" + no + " at " + (Environment.TickCount64 - iqStarted) + "ms");
            //
            require = MRole.GetDefault().IsQueryRequire(no);
            Log.Info("InitialQuery: require=" + require + " at " + (Environment.TickCount64 - iqStarted) + "ms");
        }

        //	Show query.
        if (require)
        {
            var findFields = mTab.GetFields();
            Log.Info("InitialQuery: opening Find dialog at " + (Environment.TickCount64 - iqStarted) + "ms");
            var find = new Compiere.Apps.Search.Find(FindForm(), m_curWindowNo, mTab.GetName(),
                mTab.GetAD_Tab_ID(), mTab.GetAD_Table_ID(), mTab.GetTableName() ?? "",
                where.ToString(), findFields, 10);	//	no query below 10
            query = find.GetQuery();
            isCancel = query is null;	//	Goodwill
            find.Dispose();
        }

        return query;
    }

    /// <summary>
    /// Zooms to the detail tab of a query (Java <c>zoomToDetailTab</c>): looks for the tab whose table is the query's
    /// zoom table and delegates to <see cref="DoZoomToDetail"/>.
    /// </summary>
    /// <param name="query">the zoom query.</param>
    /// <returns><see langword="true"/> when the record was found.</returns>
    private bool ZoomToDetailTab(MQuery? query)
    {
        if (query is not null && query.GetZoomTableName() is not null && query.GetZoomColumnName() is not null)
        {
            var gTab = m_mainWindow?.GetTab(0);
            if (m_mainWindow is not null && gTab is not null
                && !string.Equals(query.GetZoomTableName(), gTab.GetTableName(), StringComparison.OrdinalIgnoreCase))
            {
                var tabSize = m_mainWindow.GetTabCount();
                for (var tab = 0; tab < tabSize; tab++)
                {
                    gTab = m_mainWindow.GetTab(tab);
                    if (gTab is null || gTab.IsSortTab())
                    {
                        continue;
                    }

                    if (string.Equals(gTab.GetTableName(), query.GetZoomTableName(), StringComparison.OrdinalIgnoreCase))
                    {
                        if (DoZoomToDetail(gTab, query, tab))
                        {
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Selects the detail tab and moves to the zoomed record, querying the parent tabs on the way (Java
    /// <c>doZoomToDetail</c>).
    /// </summary>
    /// <param name="gTab">the target tab.</param>
    /// <param name="query">the zoom query.</param>
    /// <param name="tabIndex">the target tab index.</param>
    /// <returns><see langword="true"/> when the record was found and shown.</returns>
    private bool DoZoomToDetail(GridTab gTab, MQuery query, int tabIndex)
    {
        foreach (var field in gTab.GetFields())
        {
            if (field is null
                || !string.Equals(field.GetColumnName(), query.GetZoomColumnName(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            m_mainWindow?.InitTab(tabIndex);
            var parentId = DB.GetSQLValue(null,
                "SELECT " + gTab.GetLinkColumnName() + " FROM " + gTab.GetTableName() + " WHERE " + query.GetWhereClause());
            if (parentId > 0)
            {
                var parentMap = new SortedDictionary<int, object?[]>();
                var index = tabIndex;
                var oldpid = parentId;
                var ancestorTab = gTab;
                while (index > 0)
                {
                    index--;
                    var pTab = m_mainWindow?.GetTab(index);
                    if (pTab is null)
                    {
                        break;
                    }

                    if (pTab.GetTabLevel() < ancestorTab.GetTabLevel())
                    {
                        m_mainWindow?.InitTab(index);
                        if (index > 0)
                        {
                            var linkColumnName = pTab.GetLinkColumnName();
                            if (linkColumnName is not null && linkColumnName.Trim().Length > 0)
                            {
                                var pid = DB.GetSQLValue(null,
                                    "SELECT " + linkColumnName + " FROM " + pTab.GetTableName() + " WHERE "
                                    + ancestorTab.GetLinkColumnName() + " = ?", oldpid);
                                if (pid > 0)
                                {
                                    parentMap[index] = [ancestorTab.GetLinkColumnName(), oldpid];
                                    oldpid = pid;
                                    ancestorTab = pTab;
                                }
                                else
                                {
                                    parentMap.Clear();
                                    break;
                                }
                            }
                        }
                        else
                        {
                            parentMap[index] = [ancestorTab.GetLinkColumnName(), oldpid];
                        }
                    }
                }

                foreach (var entry in parentMap)
                {
                    var pTab = m_mainWindow?.GetTab(entry.Key);
                    if (pTab is null)
                    {
                        continue;
                    }

                    var value = entry.Value;
                    var pquery = new MQuery(pTab.GetAD_Table_ID());
                    pquery.AddRestriction((string)value[0]!, "=", value[1]);
                    pTab.SetQuery(pquery);
                    var parentController = GetGridControllerAt(entry.Key);
                    parentController?.Activate();
                    parentController?.Query(false, 0, 0);
                }

                var targetQuery = new MQuery(gTab.GetAD_Table_ID());
                targetQuery.AddRestriction(gTab.GetLinkColumnName(), "=", parentId);
                gTab.SetQuery(targetQuery);
                GridController? targetController = null;
                if (!m_includedMap.TryGetValue(gTab.GetAD_Tab_ID(), out var includingParent))
                {
                    var target = m_tabPanel?.FindTabindex(gTab) ?? tabIndex;
                    targetController = GetGridControllerAt(target);
                }
                else
                {
                    targetController = includingParent.FindChild(gTab);
                }

                targetController?.Activate();
                targetController?.Query(false, 0, 0);

                var count = gTab.GetRowCount();
                var zoomValue = query.GetZoomValue();
                for (var i = 0; i < count; i++)
                {
                    var id = gTab.GetKeyID(i);
                    if (zoomValue is int intValue && id == intValue)
                    {
                        if (!m_includedMap.TryGetValue(gTab.GetAD_Tab_ID(), out var parentController)
                            && m_tabPanel is not null)
                        {
                            var target = m_tabPanel.FindTabindex(gTab);
                            if (target >= 0)
                            {
                                m_tabPanel.SetSelectedIndex(target);
                            }
                        }
                        else if (parentController?.GetMTab() is { } parentTab && m_tabPanel is not null)
                        {
                            var pindex = m_tabPanel.FindTabindex(parentTab);
                            if (pindex >= 0)
                            {
                                m_tabPanel.SetSelectedIndex(pindex);
                            }
                        }

                        _ = gTab.Navigate(i);
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>The workbench window count (Java <c>m_mWorkBench.getWindowCount()</c>); 1 for an initialised window.</summary>
    /// <returns>the count.</returns>
    private int GetWindowCount() => m_windowCount;

    /// <summary>The workbench name (Java <c>m_mWorkBench.getName()</c>).</summary>
    /// <returns>the name.</returns>
    private string GetWorkbenchName() => m_windowName;

    /// <summary>The window index of the workbench (Java <c>getWindowIndex</c>).</summary>
    /// <returns>the index.</returns>
    private int GetWindowIndex()
    {
        //	Only one window.
        if (GetWindowCount() == 1)
        {
            return 0;
        }

        //	Workbench.
        return m_tabPanel?.SelectedIndex ?? 0;
    }

    /// <summary>Whether the panel shows the first tab (Java <c>isFirstTab</c>).</summary>
    /// <returns>the flag.</returns>
    private bool IsFirstTab() => m_curWinTab?.SelectedIndex is null or 0;

    /// <summary>Whether the UI is locked (Java <c>isUILocked</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsUILocked() => m_isLocked;

    /// <summary>Locks the user interface before a process runs (Java <c>lockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi) => SetBusy(true, false);

    /// <summary>Unlocks the user interface after a process finished (Java <c>unlockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        if (pi is null)
        {
            SetBusy(false, true);
            return;
        }

        var notPrint = pi.GetAD_Process_ID() != (currentTab?.GetAD_Process_ID() ?? 0)
            && !pi.IsReportingProcess();
        //
        SetBusy(false, notPrint);
        //	Process result.
        if (notPrint && currentTab is not null)	//	refresh if not print
        {
            //	Refresh data.
            currentTab.DataRefresh();
            //	Timeout.
            if (pi.IsTimeout())	//	set temporarily to R/O
            {
                Env.SetContext(ctx, m_curWindowNo, "Processed", "Y");
            }

            DynamicDisplay(0);
            //	Update the status line.
            SetStatusLine(pi.GetSummary(), pi.IsError());
            if (pi.IsError())
            {
                Error(GetWindowNo(), this, null, pi.GetSummary());
            }
            else
            {
                //	Get log info.
                ProcessInfoUtil.SetLogFromDB(pi);
                var logInfo = pi.GetLogInfo();
                if (logInfo.Length > 0)
                {
                    InfoDialog(GetWindowNo(), this, Env.GetHeader(ctx, m_curWindowNo),
                        pi.GetTitle() + Environment.NewLine + logInfo);
                }
            }
        }
        else
        {
            //	Update the status line.
            SetStatusLine(pi.GetSummary(), pi.IsError());
            if (pi.IsError())
            {
                Error(GetWindowNo(), this, null, pi.GetSummary());
            }
        }
    }

    /// <summary>Executes the process asynchronously (Java <c>executeASync</c>; the Java body only logs).</summary>
    /// <param name="pi">the process info.</param>
    public void ExecuteASync(ProcessInfo pi) => Log.Config("-");

    /// <summary>
    /// Data status listener: a row changed (Java <c>dataStatusChanged</c>). Updates the status bar, the confirmation
    /// dialogs and the enabled/pressed state of every action.
    /// </summary>
    /// <param name="e">the event.</param>
    public void DataStatusChanged(DataStatusEvent e)
    {
        if (m_disposing || e is null)
        {
            return;
        }

        //	The ported tab pane runs the first query of a page on a worker thread (its port-only loading behaviour), so a
        //	status event can arrive off the UI thread; Java always received it on the event thread. Marshal it, because the
        //	handler updates the status bar and the actions.
        if (InvokeRequired)
        {
            if (IsHandleCreated && !IsDisposed)
            {
                BeginInvoke(new Action<DataStatusEvent>(DataStatusChanged), e);
            }

            return;
        }

        Log.Info(e.GetMessage() + " [source=" + e.Source + " total=" + e.GetTotalRows() + " cur=" + e.GetCurrentRow() + " tab=" + currentTabIndex + "]");
        var dbInfo = e.GetMessage();
        if (currentTab is not null && currentTab.IsQueryActive())
        {
            dbInfo = "[ " + dbInfo + " ]";
        }

        m_statusBar.SetStatusDB(dbInfo, e);
        if (!isNested)
        {
            //	Java: m_window.setTitle(getTitle()). An application window hosted as a document of the main menu has no
            //	AWindow, so the document title is updated instead.
            if (m_window is not null)
            {
                m_window.Text = GetTitle();
            }
            else if (Parent is TabPage hostPage)
            {
                hostPage.Text = GetTitle();
            }
        }

        //	Set message / info.
        if (e.GetAD_Message() is not null || e.GetInfo() is not null)
        {
            var sb = new StringBuilder();
            var msg = e.GetMessage();
            if (msg is not null && msg.Length > 0)
            {
                _ = sb.Append(Msg.GetMsg(ctx, e.GetAD_Message()));
            }

            var info = e.GetInfo();
            if (info is not null && info.Length > 0)
            {
                if (sb.Length > 0 && !sb.ToString().Trim().EndsWith(':'))
                {
                    _ = sb.Append(": ");
                }

                _ = sb.Append(info);
            }

            if (sb.Length > 0)
            {
                var pos = sb.ToString().IndexOf('\n');
                if (pos != -1)	//	replace CR/NL
                {
                    _ = sb.Replace("\n", " - ", pos, 1);
                }

                SetStatusLine(sb.ToString(), e.IsError());
            }
        }

        //	Confirm error.
        if (e.IsError() && !e.IsConfirmed())
        {
            Error(GetWindowNo(), this, e.GetAD_Message(), e.GetInfo());
            e.SetConfirmed(true);	//	show just once
            m_errorDisplayed = true;
        }
        //	Confirm warning.
        else if (e.IsWarning() && !e.IsConfirmed())
        {
            Warn(GetWindowNo(), this, e.GetAD_Message(), e.GetInfo());
            e.SetConfirmed(true);	//	show just once
        }

        //	Update navigation.
        var firstRow = e.IsFirstRow();
        SetActionEnabled(aFirst, !firstRow);
        SetActionEnabled(aPrevious, !firstRow);
        var lastRow = e.IsLastRow();
        SetActionEnabled(aNext, !lastRow);
        SetActionEnabled(aLast, !lastRow);

        //	Update change.
        var changed = e.IsChanged() || e.IsInserting();
        var changedColumn = e.GetChangedColumn();
        var inserting = e.IsInserting();

        if (e.GetAD_Message() == "Saved")
        {
            changed = false;
        }

        var readOnly = currentTab?.IsReadOnly() ?? false;
        var insertRecord = !readOnly;
        if (insertRecord)
        {
            insertRecord = currentTab?.IsInsertRecord() ?? false;
        }

        SetActionEnabled(aNew, ((inserting && changedColumn > 0) || !inserting) && insertRecord);
        SetActionEnabled(aCopy, !changed && insertRecord);
        SetActionEnabled(aRefresh, !changed);
        SetActionEnabled(aDelete, !changed && !readOnly);
        SetActionEnabled(aDeleteSelection, !changed && !readOnly);
        //
        if (readOnly && (currentTab?.IsAlwaysUpdateField() ?? false))
        {
            readOnly = false;
        }

        SetActionEnabled(IgnoreAction, changed && !readOnly);
        //	Add to recent items.
        if (changed && !readOnly && !IsActionEnabled(SaveAction))
        {
            AddToRecentItems();
        }

        SetActionEnabled(SaveAction, changed && !readOnly);
        //
        //	No rows.
        if (e.GetTotalRows() == 0 && insertRecord)
        {
            SetActionEnabled(aNew, true);
            SetActionEnabled(aDelete, false);
            SetActionEnabled(aDeleteSelection, false);
        }

        //	Single/multi.
        aMulti.SetPressed(!IsSingleRow());

        //	History (on first tab only).
        if (IsFirstTab())
        {
            aHistory.SetPressed(!(currentTab?.IsOnlyCurrentRows() ?? false));
        }

        //	Transaction info: Java called currentTab.getTrxInfo(); the SPIN ContextInfo helper is not ported (remarks).
        //	Reload field.
        if (GetSelectedPaneComponent() is GridController gridController)
        {
            gridController.ReloadFieldTrxInfo();
        }

        //	Check attachment.
        var canHaveAttachment = currentTab?.CanHaveAttachment() ?? false;	//	not single _ID column
        if (canHaveAttachment && e.IsLoading() && (currentTab?.GetCurrentRow() ?? 0) > e.GetLoadedRows())
        {
            canHaveAttachment = false;
        }

        if (canHaveAttachment && (currentTab?.GetRecord_ID() ?? -1) == -1)	//	No key
        {
            canHaveAttachment = false;
        }

        if (canHaveAttachment && currentTab is not null)
        {
            SetActionEnabled(aAttachment, true);
            aAttachment.SetPressed(currentTab.HasAttachment());
            SetActionEnabled(aChat, true);
            aChat.SetPressed(currentTab.HasChat());
        }
        else
        {
            SetActionEnabled(aAttachment, false);
            SetActionEnabled(aChat, false);
        }

        //	Lock indicator.
        if (m_isPersonalLock)
        {
            LockAction?.SetPressed(currentTab?.IsLocked() ?? false);
        }

        //	Enable/disable the tabs dynamically by their display logic (Java: ((VTabbedPane)m_curWinTab).evaluate(e)).
        m_tabPanel?.Evaluate(e);
    }

    /// <summary>
    /// Change listener: the selected tab changed (Java <c>stateChanged</c>). Saves or ignores the old tab, then
    /// initialises, queries and displays the new one and updates the navigation actions.
    /// </summary>
    public void StateChanged()
    {
        if (m_curWinTab is null)
        {
            return;
        }

        //	author: Matteo Carminati - the Java code dispatches a FOCUS_LOST to the frame's focus owner here; WinForms
        //	raises Leave/Validated on its own, so no synthetic focus event is needed.
        if (m_disposing)
        {
            return;
        }

        Log.Info("Tab=" + m_curWinTab.SelectedIndex);
        SetBusy(true, true);

        //	Java: VTabbedPane tp = (VTabbedPane)e.getSource(); the workbench tab change needs a workbench, which the port
        //	never builds (see initPanel), so only the window tab change is carried.
        var tpIndex = m_curWinTab.SelectedIndex;
        //	Detect no tab change.
        if (tpIndex == currentTabIndex)
        {
            SetBusy(false, true);
            return;
        }

        var back = tpIndex < currentTabIndex;
        var isAPanelTab = false;

        //	Save the old tab.
        if (m_curGC is not null)
        {
            StopEditor(true);
            //	Has anything changed?
            if (currentTab is not null && currentTab.NeedSave(true, false))
            {
                //	Do we have a real change?
                if (currentTab.NeedSave(true, true))
                {
                    //	Automatic save.
                    if (IsAutoCommit(ctx))
                    {
                        if (!currentTab.DataSave(true))
                        {	//	there is a problem, so we go back
                            ShowLastError();
                            m_curWinTab.SelectedIndex = currentTabIndex;
                            SetBusy(false, true);
                            return;
                        }
                    }
                    //	Explicitly ask when changing tabs.
                    else if (Ask(GetWindowNo(), this, "SaveChanges?", currentTab.GetCommitWarning()))
                    {	//	yes we want to save
                        if (!currentTab.DataSave(true))
                        {	//	there is a problem, so we go back
                            ShowLastError();
                            m_curWinTab.SelectedIndex = currentTabIndex;
                            SetBusy(false, true);
                            return;
                        }
                    }
                    else	//	Don't save
                    {
                        var newRecord = currentTab.GetTableModel().GetNewRow();	//	VOSS COM
                        if (newRecord == -1)
                        {
                            currentTab.DataIgnore();
                        }
                        else
                        {
                            m_curWinTab.SelectedIndex = currentTabIndex;
                            SetBusy(false, true);
                            return;
                        }
                    }
                }
                else	//	new record, but nothing changed
                {
                    currentTab.DataIgnore();
                }
            }
        }

        if (currentAPanelTab is not null)
        {
            currentAPanelTab.SaveData();
            currentAPanelTab.UnregisterPanel();
            currentAPanelTab = null;
        }

        //	New tab.
        currentTabIndex = tpIndex;
        if (!isAPanelTab)
        {
            //	Java: if (!isAPanelTab) { m_curGC = gc; initSwitchLineAction(); }
            m_curGC = GetSelectedPaneComponent() as GridController;
            InitSwitchLineAction();
        }

        if (GetSelectedPaneComponent() is APanelTab apanelTab)
        {
            isAPanelTab = true;
            currentAPanelTab = apanelTab;
        }

        //	Sort tab handling.
        if (isAPanelTab && currentAPanelTab is not null)
        {
            currentAPanelTab.RegisterAPanel(this);
            currentAPanelTab.LoadData();
            //	Consider that an APanelTab (e.g. VSortTab) is not navigable - teo_sarca [ 1705444 ].
            SetActionEnabled(aFirst, false);
            SetActionEnabled(aPrevious, false);
            SetActionEnabled(aNext, false);
            SetActionEnabled(aLast, false);
        }
        else	//	Cur tab setting
        {
            //	The ported pane may have rebuilt the page; put the Java tab element back before using it.
            EnsureSelectedTabElement();
            if (m_curWinTab.GetSelectedTab() is { } selectedTab)
            {
                currentTab = selectedTab;
            }

            if (currentTab is not null && m_mainWindow is not null)
            {
                var gwTabIndex = m_mainWindow.GetTabIndex(currentTab);
                if (gwTabIndex >= 0 && !m_mainWindow.IsTabInitialized(gwTabIndex))
                {
                    m_mainWindow.InitTab(gwTabIndex);
                }

                m_curGC?.Activate();
                currentTab = m_curGC?.GetMTab() ?? currentTab;

                //	Refresh only the current row when the tab is current.
                if (back && currentTab.IsCurrent())
                {
                    currentTab.DataRefresh();
                }
                else	//	Requery and auto-size
                {
                    var role = MRole.GetDefault();
                    QueryCurrentTab(m_onlyCurrentRows, m_onlyCurrentDays, role.MaxQueryRecords);
                }

                //	Set the initial record.
                if (currentTab.GetRowCount() == 0)
                {
                    //	Automatically create a new record, if none and the tab is not R/O.
                    if (!currentTab.IsReadOnly()
                        && (IsAutoNew(ctx) || currentTab.IsQueryNewRecord()))
                    {
                        Log.Config("No record - New - AutoNew=" + IsAutoNew(ctx)
                            + " - QueryNew=" + currentTab.IsQueryNewRecord());
                        _ = currentTab.DataNew(false);
                    }
                    else	//	No records found
                    {
                        SetActionEnabled(SaveAction, false);
                        SetActionEnabled(aDelete, false);
                        SetActionEnabled(aDeleteSelection, false);
                    }

                    currentTab.NavigateCurrent();	//	updates counter
                    DynamicDisplay(0);
                }
            }
        }

        //	Update <-> navigation.
        SetActionEnabled(aDetail, currentTabIndex != m_curWinTab.TabPages.Count - 1);
        SetActionEnabled(aParent, currentTabIndex != 0 && m_curWinTab.TabPages.Count > 1);

        //	History (on first tab only).
        if (m_mainWindow?.IsTransaction() ?? false)
        {
            SetActionEnabled(aHistory, IsFirstTab());
        }
        else
        {
            aHistory.SetPressed(false);
            SetActionEnabled(aHistory, false);
        }

        //	Document print.
        SetActionEnabled(aPrint, currentTab?.IsPrinted() ?? false);
        SetActionEnabled(aPrintPreview, currentTab?.IsPrinted() ?? false);
        //	Query.
        aFind.SetPressed(currentTab?.IsQueryActive() ?? false);

        //	Order tab.
        if (isAPanelTab)
        {
            aMulti.SetPressed(false);
            SetActionEnabled(aMulti, false);
            SetActionEnabled(aNew, false);
            SetActionEnabled(aCopy, false);
            SetActionEnabled(aReport, false);
            SetActionEnabled(aPrint, false);
            SetActionEnabled(aPrintPreview, false);
            SetActionEnabled(aArchive, false);
            SetActionEnabled(aWorkflow, false);
            SetActionEnabled(aRequest, false);
            SetActionEnabled(aProcess, false);
            SetActionEnabled(aProduct, false);
            SetActionEnabled(aZoomAcross, false);
            SetActionEnabled(aDelete, false);
            SetActionEnabled(aDeleteSelection, false);
            SetActionEnabled(aFind, false);
            SetActionEnabled(aRefresh, false);
            SetActionEnabled(aAttachment, false);
            SetActionEnabled(aChat, false);
            SetActionEnabled(aHistory, false);
        }
        else	//	Grid tab
        {
            SetActionEnabled(aMulti, true);
            aMulti.SetPressed(!IsSingleRow());
            SetActionEnabled(aFind, true);
            SetActionEnabled(aRefresh, true);
            SetActionEnabled(aAttachment, true);
            SetActionEnabled(aChat, true);
            //
            SetActionEnabled(aReport, true);
            SetActionEnabled(aArchive, true);
            SetActionEnabled(aWorkflow, true);
            SetActionEnabled(aRequest, true);
            SetActionEnabled(aProcess, true);
            SetActionEnabled(aProduct, true);
            SetActionEnabled(aZoomAcross, true);
        }

        //
        _ = m_curWinTab.Focus();
        SetBusy(false, true);
        Log.Config("fini");
    }

    /// <summary>The tab-selection handler that forwards to <see cref="StateChanged"/>.</summary>
    /// <param name="sender">the tab pane.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTabSelectedIndexChanged(object? sender, EventArgs e) => StateChanged();

    /// <summary>
    /// Indicates/clears busy (Java <c>setBusy</c>): locks the UI, sets the wait cursor on the panel and the frame and
    /// tells the frame about the busy state.
    /// </summary>
    /// <param name="busy">the busy state.</param>
    /// <param name="focus">whether to give the focus back to the grid when clearing.</param>
    private void SetBusy(bool busy, bool focus)
    {
        m_isLocked = busy;
        //
        var frame = FindForm();
        if (frame is null)	//	during init
        {
            return;
        }

        if (frame is AWindow window)
        {
            window.SetBusy(busy);
        }

        var cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        Cursor = cursor;
        frame.Cursor = cursor;
        if (!busy && focus)
        {
            m_curGC?.Focus();
        }
    }

    /// <summary>
    /// Adds the current record to the recent items of the user (Java <c>addToRecentItems</c>).
    /// </summary>
    private void AddToRecentItems()
    {
        if (currentTab is null || currentTab.GetRecord_ID() <= 0)
        {
            return;
        }

        if (currentTabIndex == 0)
        {
            MRecentItem.AddWindowChange(ctx, currentTab.GetAD_Table_ID(),
                currentTab.GetRecord_ID(), currentTab.GetAD_Window_ID(),
                currentTab.GetAD_Tab_ID());
        }
        else if (m_mainWindow is not null)
        {
            //	When a detail record is modified add the header to recent items.
            var mainTab = m_mainWindow.GetTab(0);
            if (mainTab is not null)
            {
                MRecentItem.AddWindowChange(ctx, mainTab.GetAD_Table_ID(),
                    mainTab.GetRecord_ID(), mainTab.GetAD_Window_ID(),
                    mainTab.GetAD_Tab_ID());
            }
        }
    }

    /// <summary>The string representation (Java <c>toString</c>).</summary>
    /// <returns>the text.</returns>
    public override string ToString()
    {
        var s = "APanel[curWindowNo=" + m_curWindowNo;
        if (m_windowCount > 0)
        {
            s += ",WB=" + GetWorkbenchName();
        }

        return s + "]";
    }

    /// <summary>
    /// Simple action class for the re-sort of table lines (switch line number). Delegates
    /// <c>actionPerformed</c> to <see cref="APanel"/>. Port of the Java nested class <c>SwitchAction</c>.
    /// </summary>
    /// <remarks>
    /// Java extends <c>AbstractAction</c> and stores its name, tooltip, accelerator and action command in the Swing
    /// action value map; the port keeps the same values as properties and forwards to
    /// <see cref="ActionPerformed(string, Control?)"/>, because <see cref="APanel"/> is not an
    /// <c>ActionListener</c> in the port (the delegate idiom documented on <see cref="AppsAction"/> is used instead).
    /// </remarks>
    public sealed class SwitchAction
    {
        /// <summary>The owning panel (Java <c>al</c>).</summary>
        private readonly APanel m_panel;

        /// <summary>The action name (Java <c>name</c>).</summary>
        private readonly string m_name;

        /// <summary>Creates the action (Java <c>SwitchAction(String, KeyStroke, ActionListener)</c>).</summary>
        /// <param name="name">the action name.</param>
        /// <param name="accelerator">the accelerator, or <see langword="null"/>.</param>
        /// <param name="panel">the owning panel (Java's <c>ActionListener</c>).</param>
        public SwitchAction(string name, Keys? accelerator, APanel panel)
        {
            m_name = name;
            Accelerator = accelerator;
            m_panel = panel;
        }

        /// <summary>The accelerator key (Java <c>Action.ACCELERATOR_KEY</c>).</summary>
        public Keys? Accelerator { get; }

        /// <summary>The action name (Java <c>Action.NAME</c>).</summary>
        /// <returns>the name.</returns>
        public string GetName() => m_name;

        /// <summary>Performs the action (Java <c>actionPerformed</c>): delegates to the panel.</summary>
        /// <param name="actionCommand">the action command.</param>
        /// <param name="source">the source control.</param>
        public void ActionPerformed(string actionCommand, Control? source) => m_panel.ActionPerformed(actionCommand, source);
    }

    /// <summary>
    /// Removes the default key-stroke action of the up/down keys and adds the switch-line actions (Java
    /// <c>initSwitchLineAction</c>). Java manipulated the Swing <c>InputMap</c>/<c>ActionMap</c> of the table and of the
    /// panel; the port creates the same actions and matches their accelerators in
    /// <see cref="ProcessCmdKey(ref Message, Keys)"/>, because a WinForms control has no input/action map.
    /// </summary>
    private void InitSwitchLineAction()
    {
        aSwitchLinesDownAction = new SwitchAction("switchLinesDown", Keys.Down | Keys.Shift, this);
        aSwitchLinesUpAction = new SwitchAction("switchLinesUp", Keys.Up | Keys.Shift, this);
    }

    /// <summary>
    /// Dispatches the window command keys (the port of the Swing <c>InputMap</c>/<c>ActionMap</c> registrations of
    /// <see cref="AddAction"/> and <see cref="InitSwitchLineAction"/>): an accelerator of any action, or Shift+Up/Down
    /// for the switch-line actions, performs that action.
    /// </summary>
    /// <param name="msg">the Windows message (passed through).</param>
    /// <param name="keyData">the key and modifiers.</param>
    /// <returns><see langword="true"/> when the key performed an action.</returns>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (aSwitchLinesUpAction is not null && keyData == aSwitchLinesUpAction.Accelerator)
        {
            ActionPerformed(aSwitchLinesUpAction.GetName(), null);
            return true;
        }

        if (aSwitchLinesDownAction is not null && keyData == aSwitchLinesDownAction.Accelerator)
        {
            ActionPerformed(aSwitchLinesDownAction.GetName(), null);
            return true;
        }

        foreach (var action in GetActions())
        {
            if (action.Accelerator == keyData)
            {
                ActionPerformed(action.GetName(), action.GetButton());
                return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>All the actions of the panel, in Java declaration order (port-only helper for the key dispatch).</summary>
    /// <returns>the actions.</returns>
    private IEnumerable<AppsAction> GetActions()
    {
        yield return IgnoreAction;
        yield return SaveAction;
        yield return aPrevious;
        yield return aNext;
        yield return aParent;
        yield return aDetail;
        yield return aFirst;
        yield return aLast;
        yield return aNew;
        yield return aCopy;
        yield return aDelete;
        yield return aPrint;
        yield return aPrintPreview;
        yield return aRefresh;
        yield return aHistory;
        yield return aAttachment;
        yield return aChat;
        yield return aMulti;
        yield return aFind;
        yield return aZoomAcross;
        yield return aRequest;
        yield return aProcess;
        yield return aArchive;
        yield return aReport;
        yield return aEnd;
        yield return aHome;
        yield return aHelp;
        yield return aLogout;
        yield return aCalculator;
        yield return aCalendar;
        yield return aEditor;
        yield return aOnline;
        yield return aMailSupport;
        yield return aAbout;
        yield return aPrintScr;
        yield return aScrShot;
        yield return aExit;
        yield return aDeleteSelection;
        yield return aShowAllWindow;

        //	Optional actions.
        foreach (var optional in new[]
                 {
                     LockAction, aExport, aWorkflow, aWinSize, aProduct, aAccount, aBPartner, aPreference, aScript,
                 })
        {
            if (optional is not null)
            {
                yield return optional;
            }
        }
    }
}