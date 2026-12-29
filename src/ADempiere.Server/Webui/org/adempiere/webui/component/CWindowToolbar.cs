using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.desktop;
using org.adempiere.webui.session;
using org.adempiere.webui.theme;
using org.zkoss.zk.ui.@event;
using KeyEvent = org.zkoss.zk.ui.@event.KeyEvent;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.CWindowToolbar</c> (Java 710 lines): the window toolbar. It builds the toolbar
/// buttons (Ignore, Help, New, Copy, Delete, DeleteSelection, Save, Refresh, Find, Attachment, Chat, Toggle,
/// HistoryRecords, ParentRecord, DetailRecord, First, Previous, Next, Last, Report, Archive, Print, Lock, ZoomAcross,
/// ActiveWorkflows, Requests, Process, ProductInfo, QuickEntry) with the theme image (16px embedded / 24px normal),
/// translated tooltips, embedded/normal style and sclass, tab index 0, click listener and disabled default, separated by
/// vertical Space separators; keeps the button map, the key maps (F1–F12, Alt/Ctrl/Shift combinations), the listeners,
/// the current/previous tab panel, the personal-lock/product-info visibility and the embedded visibility/width/alignment;
/// dispatches toolbar clicks to the ToolbarListener callbacks; handles the ctrl-key events (with the 300ms duplicate
/// filter, the Alt+X close-window shortcut and the key maps) and the enable/visible/lock state methods.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java extends the ZK toolbar (<c>FToolbar</c>) → the ported <see cref="HtmlBasedComponent"/> (width/style/
/// visible/children/parent state) plus the <c>Align/getAlign/setAlign</c> member; the ported <see cref="FToolbar"/>
/// keeps only the getName/id member and is left unused by this inheritance.</item>
/// <item><c>ToolBarButton</c>/<c>Space</c> → the ported components; <c>ITheme.TOOLBAR_FOLDER_IMAGE</c> →
/// the ported <see cref="ITheme"/> constant; <c>Msg.getMsg</c> → <see cref="Msg.GetMsg"/>; <c>LayoutUtils.addSclass</c>
/// → the ported helper (this class is an ISclassComponent through <see cref="HtmlBasedComponent"/>).</item>
/// <item><c>onEvent(Event)</c> → accepts a <see cref="ZkEvent"/>, the ported <c>org.zkoss.zk.ui.@event.Event</c>/
/// <see cref="KeyEvent"/> or the raw <see cref="ToolBarButton"/>; a click on a ToolBarButton calls
/// <see cref="doOnClick"/>, which dispatches the button's Java listener method name (<c>on</c> + button name without the
/// "btn" prefix) to every <see cref="ToolbarListener"/> through the port's dispatch switch (instead of Java reflection).
/// </item>
/// <item><c>Events.sendEvent(btn, new Event(ON_CLICK, btn))</c> in <c>sendButtonClickEvent</c> → the ported
/// <see cref="Events.sendEvent"/> recording followed by the direct click dispatch (the ZK event queue is not ported).
/// </item>
/// <item><c>SessionManager.getAppDesktop().closeWindow(windowNo)</c> for Alt+X → the ported
/// <see cref="SessionManager.getAppDesktop"/> / <see cref="IDesktop.closeWindow(int)"/>.</item>
/// <item><c>MRole.getDefault().isPersonalLock()</c>/<c>isAllow_Info_Product()</c> → the added
/// <see cref="MRole.isPersonalLock"/>/<see cref="MRole.isAllow_Info_Product"/> (the ported generated role has the
/// IsPersonalLock column; the product-info flag is read by column name and defaults to allowed when absent).</item>
/// <item>The port keeps the previous partial port's state properties (historyRecordsEnabled, navigationEnabled,
/// tabNavigationEnabled) and the enabledState map (synchronised with the actual buttons); the Java
/// <c>createButton(name, image, tooltip)</c> is private and the previous public <c>createButton(name, label)</c> is kept
/// as a wrapper.</item>
/// </list>
/// </remarks>
public class CWindowToolbar : HtmlBasedComponent
{
    private const string TOOLBAR_BUTTON_STYLE = "background-color: transparent; display:inline-block; margin-left: 1px; margin-right: 1px; width: 26px; height: 24px;";

    private const string EMBEDDED_TOOLBAR_BUTTON_STYLE = "background-color: transparent; display:inline-block; margin-left: 1px; margin-right: 1px; width: 20px; height: 18px;";

    private static readonly CLogger log = CLogger.GetCLogger(typeof(CWindowToolbar));

    /// <summary>VK_A.</summary>
    public const int VK_A = 0x41;

    /// <summary>VK_B.</summary>
    public const int VK_B = 0x42;

    /// <summary>VK_C.</summary>
    public const int VK_C = 0x43;

    /// <summary>VK_D.</summary>
    public const int VK_D = 0x44;

    /// <summary>VK_E.</summary>
    public const int VK_E = 0x45;

    /// <summary>VK_F.</summary>
    public const int VK_F = 0x46;

    /// <summary>VK_G.</summary>
    public const int VK_G = 0x47;

    /// <summary>VK_H.</summary>
    public const int VK_H = 0x48;

    /// <summary>VK_I.</summary>
    public const int VK_I = 0x49;

    /// <summary>VK_J.</summary>
    public const int VK_J = 0x4A;

    /// <summary>VK_K.</summary>
    public const int VK_K = 0x4B;

    /// <summary>VK_L.</summary>
    public const int VK_L = 0x4C;

    /// <summary>VK_M.</summary>
    public const int VK_M = 0x4D;

    /// <summary>VK_N.</summary>
    public const int VK_N = 0x4E;

    /// <summary>VK_O.</summary>
    public const int VK_O = 0x4F;

    /// <summary>VK_P.</summary>
    public const int VK_P = 0x50;

    /// <summary>VK_Q.</summary>
    public const int VK_Q = 0x51;

    /// <summary>VK_R.</summary>
    public const int VK_R = 0x52;

    /// <summary>VK_S.</summary>
    public const int VK_S = 0x53;

    /// <summary>VK_T.</summary>
    public const int VK_T = 0x54;

    /// <summary>VK_U.</summary>
    public const int VK_U = 0x55;

    /// <summary>VK_V.</summary>
    public const int VK_V = 0x56;

    /// <summary>VK_W.</summary>
    public const int VK_W = 0x57;

    /// <summary>VK_X.</summary>
    public const int VK_X = 0x58;

    /// <summary>VK_Y.</summary>
    public const int VK_Y = 0x59;

    /// <summary>VK_Z.</summary>
    public const int VK_Z = 0x5A;

    private ToolBarButton? btnIgnore;

    private ToolBarButton? btnHelp, btnNew, btnCopy, btnDelete, btnDeleteSelection, btnSave;

    private ToolBarButton? btnRefresh, btnFind, btnLock, btnAttachment;

    private ToolBarButton? btnGridToggle;

    private ToolBarButton? btnHistoryRecords, btnParentRecord, btnDetailRecord;

    private ToolBarButton? btnFirst, btnPrevious, btnNext, btnLast;

    private ToolBarButton? btnReport, btnArchive, btnPrint;

    private ToolBarButton? btnZoomAcross, btnActiveWorkflows, btnRequests, btnProductInfo;

    private ToolBarButton? btnChat;

    private ToolBarButton? btnProcess;

    private ToolBarButton? btnQuickEntry;

    private readonly Dictionary<string, ToolBarButton> buttons = new(StringComparer.Ordinal);

    private readonly List<ToolbarListener> listeners = [];

    /// <summary>The last click event source (Java <c>Event event</c>).</summary>
    private object? eventArg;

    private readonly Dictionary<int, ToolBarButton> keyMap = [];

    private readonly Dictionary<int, ToolBarButton> altKeyMap = [];

    private readonly Dictionary<int, ToolBarButton> ctrlKeyMap = [];

    private readonly Dictionary<int, ToolBarButton> shiftKeyMap = [];

    /// <summary>Java <c>boolean isPersonalLock</c> (MRole.getDefault().isPersonalLock()).</summary>
    public bool isPersonalLock { get; set; } = MRole.GetDefault().isPersonalLock();

    private readonly bool isAllowProductInfo = MRole.GetDefault().isAllow_Info_Product();

    /// <summary>The window number (Java windowNo).</summary>
    private int windowNo;

    private long prevKeyEventTime = 0;

    private KeyEvent? prevKeyEvent;

    /// <summary>Whether the toolbar is embedded (Java ctor arg).</summary>
    public bool Embedded { get; private set; }

    /// <summary>Alignment (Java ZK <c>getAlign()</c>/<c>setAlign(String)</c>).</summary>
    public string? Align { get; private set; }

    /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
    public void setAlign(string? align) => Align = align;

    /// <summary>Java ZK <c>getAlign()</c>.</summary>
    public string? getAlign() => Align;

    /// <summary>The current tab panel (Java getCurrentPanel/setCurrentPanel).</summary>
    public object? currentPanel { get; private set; }

    /// <summary>The previous tab panel (Java getPreviousPanel/setPreviousPanel).</summary>
    public object? previousPanel { get; private set; }

    /// <summary>History records enabled.</summary>
    public bool historyRecordsEnabled { get; private set; }

    /// <summary>Navigation enabled.</summary>
    public bool navigationEnabled { get; private set; }

    /// <summary>Tab navigation enabled.</summary>
    public bool tabNavigationEnabled { get; private set; }

    /// <summary>Java <c>CWindowToolbar()</c>: delegates to <c>CWindowToolbar(false)</c>.</summary>
    public CWindowToolbar() : this(false)
    {
    }

    /// <summary>Java <c>CWindowToolbar(boolean embedded)</c>: stores the embedded flag, builds the toolbar and hides it
    /// when embedded.</summary>
    public CWindowToolbar(bool embedded)
    {
        Embedded = embedded;
        init();
        if (embedded)
        {
            this.setVisible(false);
        }
    }

    /// <summary>Java private <c>init()</c>: the adwindow-toolbar sclass, every toolbar button in order with the
    /// separators, the lock/product-info/workflow/process/quick-entry initial states, the key map and the embedded/normal
    /// width/alignment/style.</summary>
    private void init()
    {
        LayoutUtils.addSclass("adwindow-toolbar", this);

        btnIgnore = createButton("Ignore", "Ignore", "Ignore");
        addSeparator();
        btnHelp = createButton("Help", "Help", "Help");
        btnNew = createButton("New", "New", "New");
        btnCopy = createButton("Copy", "Copy", "Copy");
        btnDelete = createButton("Delete", "Delete", "Delete");
        btnDeleteSelection = createButton("DeleteSelection", "DeleteSelection", "DeleteSelection");
        btnSave = createButton("Save", "Save", "Save");
        addSeparator();
        btnRefresh = createButton("Refresh", "Refresh", "Refresh");
        btnFind = createButton("Find", "Find", "Find");
        btnAttachment = createButton("Attachment", "Attachment", "Attachment");
        btnChat = createButton("Chat", "Chat", "Chat");
        btnGridToggle = createButton("Toggle", "Multi", "Multi");
        btnHistoryRecords = createButton("HistoryRecords", "HistoryX", "History");
        addSeparator();
        btnParentRecord = createButton("ParentRecord", "Parent", "Parent");
        btnDetailRecord = createButton("DetailRecord", "Detail", "Detail");
        btnFirst = createButton("First", "First", "First");
        btnPrevious = createButton("Previous", "Previous", "Previous");
        btnNext = createButton("Next", "Next", "Next");
        btnLast = createButton("Last", "Last", "Last");
        addSeparator();
        btnReport = createButton("Report", "Report", "Report");
        btnArchive = createButton("Archive", "Archive", "Archive");
        btnPrint = createButton("Print", "Print", "Print");
        addSeparator();
        btnLock = createButton("Lock", "Lock", "Lock");  //  Elaine 2008/12/04
        btnLock.setVisible(isPersonalLock);
        btnZoomAcross = createButton("ZoomAcross", "ZoomAcross", "ZoomAcross");
        btnActiveWorkflows = createButton("ActiveWorkflows", "WorkFlow", "WorkFlow");
        btnRequests = createButton("Requests", "Request", "Request");
        //  Add Process Action
        btnProcess = createButton("Process", "Process", "Process");
        btnProcess.setDisabled(false);
        //
        btnProductInfo = createButton("ProductInfo", "Product", "InfoProduct");
        btnProductInfo.setVisible(isAllowProductInfo);

        //  Help and Exit should always be enabled
        btnHelp.setDisabled(false);
        btnGridToggle.setDisabled(false);
        btnZoomAcross.setDisabled(false);

        btnActiveWorkflows.setDisabled(false);  //  Elaine 2008/07/17
        btnRequests.setDisabled(false);  //  Elaine 2008/07/22
        btnProductInfo.setDisabled(!isAllowProductInfo);  //  Elaine 2008/07/22
        btnArchive.setDisabled(false);  //  Elaine 2008/07/28
        btnLock.setDisabled(!isPersonalLock);  //  Elaine 2008/12/04

        btnQuickEntry = createButton("QuickEntry", "QuickEntry", "QuickEntry");
        btnQuickEntry.setVisible(true);
        btnQuickEntry.setDisabled(false);

        configureKeyMap();

        if (Embedded)
        {
            btnParentRecord.setVisible(false);
            btnDetailRecord.setVisible(false);
            btnActiveWorkflows.setVisible(false);
            btnHistoryRecords.setVisible(false);
            btnProductInfo.setVisible(false);
            setAlign("end");
            setWidth("100%");
            setStyle("background: transparent none; ");
        }
        else
        {
            setWidth("100%");
        }
    }

    /// <summary>Java private <c>createButton(String name, String image, String tooltip)</c>: creates the toolbar button
    /// (name "btn"+name, theme image with the embedded/normal suffix, translated tooltip, button style/sclass, tab index
    /// 0, map registration, click listener, disabled default) and appends it to the toolbar.</summary>
    private ToolBarButton createButton(string name, string image, string tooltip)
    {
        var btn = new ToolBarButton("");
        btn.setName("btn" + name);
        btn.setImage(ITheme.TOOLBAR_FOLDER_IMAGE + "/" + image + (Embedded ? "16.png" : "24.png"));
        btn.setTooltiptext(Msg.GetMsg(Env.GetCtx(), tooltip));
        if (Embedded)
        {
            btn.setStyle(EMBEDDED_TOOLBAR_BUTTON_STYLE);
            btn.setSclass("embedded-toolbar-button");
        }
        else
        {
            btn.setStyle(TOOLBAR_BUTTON_STYLE);
            btn.setSclass("toolbar-button");
        }

        buttons[name] = btn;
        this.appendChild(btn);
        //  make toolbar button last to receive focus
        btn.setTabindex(0);
        btn.addEventListener(Events.ON_CLICK, this);
        btn.setDisabled(true);

        return btn;
    }

    /// <summary>Port-compatibility wrapper for the previous partial port's <c>createButton(name, label)</c>: creates the
    /// toolbar button with the label as image/tooltip names.</summary>
    public ToolBarButton createButton(string name, string? label)
        => createButton(name, label ?? name, label ?? name);

    /// <summary>Java <c>getButton(String name)</c>: the button of the button map (null when absent).</summary>
    public ToolBarButton? getButton(string name) => buttons.TryGetValue(name, out var button) ? button : null;

    /// <summary>Java private <c>configureKeyMap()</c>: the F1–F12 keys, the Alt/Ctrl/Shift combinations and the
    /// Alt+P/Z, Ctrl+I/P/N/S/D/F, Shift+F2 shortcuts.</summary>
    private void configureKeyMap()
    {
        keyMap[KeyEvent.F1] = btnHelp!;
        keyMap[KeyEvent.F2] = btnNew!;
        keyMap[KeyEvent.F3] = btnDelete!;
        keyMap[KeyEvent.F4] = btnSave!;
        keyMap[KeyEvent.F5] = btnRefresh!;
        keyMap[KeyEvent.F6] = btnFind!;
        keyMap[KeyEvent.F7] = btnAttachment!;
        keyMap[KeyEvent.F8] = btnGridToggle!;
        keyMap[KeyEvent.F9] = btnHistoryRecords!;
        keyMap[KeyEvent.F10] = btnQuickEntry!;
        keyMap[KeyEvent.F11] = btnReport!;
        keyMap[KeyEvent.F12] = btnPrint!;

        altKeyMap[KeyEvent.LEFT] = btnParentRecord!;
        altKeyMap[KeyEvent.RIGHT] = btnDetailRecord!;
        altKeyMap[KeyEvent.UP] = btnPrevious!;
        altKeyMap[KeyEvent.DOWN] = btnNext!;
        altKeyMap[KeyEvent.PAGE_UP] = btnFirst!;
        altKeyMap[KeyEvent.PAGE_DOWN] = btnLast!;
        altKeyMap[VK_P] = btnReport!;
        altKeyMap[VK_Z] = btnIgnore!;

        ctrlKeyMap[VK_I] = btnProductInfo!;
        ctrlKeyMap[VK_P] = btnPrint!;
        ctrlKeyMap[VK_N] = btnNew!;
        ctrlKeyMap[VK_S] = btnSave!;
        ctrlKeyMap[VK_D] = btnDelete!;
        ctrlKeyMap[VK_F] = btnFind!;

        shiftKeyMap[KeyEvent.F2] = btnCopy!;
    }

    /// <summary>Java <c>setPreviousPanel</c>.</summary>
    public void setPreviousPanel(object? previousTab)
    {
        if (previousPanel == null || !ReferenceEquals(previousPanel, previousTab))
        {
            previousPanel = previousTab;
        }
    }

    /// <summary>Java <c>getPreviousPanel</c>.</summary>
    public object? getPreviousPanel() => previousPanel;

    /// <summary>Java <c>getCurrentPanel</c>.</summary>
    public object? getCurrentPanel() => currentPanel;

    /// <summary>Java <c>setCurrentPanel</c>.</summary>
    public void setCurrentPanel(object? tabPanel)
    {
        if (currentPanel == null || !ReferenceEquals(currentPanel, tabPanel))
        {
            currentPanel = tabPanel;
        }
    }

    /// <summary>Java <c>addSeparator()</c>: appends a vertical Space with 3px (embedded) or 6px spacing.</summary>
    protected void addSeparator()
    {
        var s = new Space();
        if (Embedded)
        {
            s.setSpacing("3px");
        }
        else
        {
            s.setSpacing("6px");
        }

        s.setOrient("vertical");
        this.appendChild(s);
    }

    /// <summary>Java <c>addListener(ToolbarListener)</c>.</summary>
    public void addListener(ToolbarListener toolbarListener) => listeners.Add(toolbarListener);

    /// <summary>Java <c>removeListener(ToolbarListener)</c>.</summary>
    public void removeListener(ToolbarListener toolbarListener) => listeners.Remove(toolbarListener);

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: an onClick event with a ToolBarButton target dispatches the toolbar click; an
    /// onCtrlKey KeyEvent (when the toolbar is really visible) filters duplicate events within 300ms and handles the
    /// key maps (Alt+X closes the window).
    /// </summary>
    public void onEvent(object? evt)
    {
        string? eventName = null;
        object? target = evt;
        if (evt is ZkEvent zk)
        {
            eventName = zk.getName();
            target = zk.getTarget();
        }
        else if (evt is Event e)
        {
            eventName = e.getName();
            target = e.getTarget();
        }
        else if (evt is ToolBarButton)
        {
            eventName = Events.ON_CLICK;
        }

        if (eventName == Events.ON_CLICK)
        {
            if (target is ToolBarButton)
            {
                doOnClick(evt!, target);
            }
        }
        else if (eventName == Events.ON_CTRL_KEY)
        {
            KeyEvent? keyEvent = evt as KeyEvent ?? (evt as ZkEvent)?.getData() as KeyEvent;
            if (keyEvent == null)
            {
                return;
            }

            if (isRealVisible())
            {
                //  filter same key event that is too close
                //  firefox fire key event twice when grid is visible
                var time = Environment.TickCount64;
                if (prevKeyEvent != null && prevKeyEventTime > 0 &&
                    prevKeyEvent.getKeyCode() == keyEvent.getKeyCode() &&
                    ReferenceEquals(prevKeyEvent.getTarget(), keyEvent.getTarget()) &&
                    prevKeyEvent.isAltKey() == keyEvent.isAltKey() &&
                    prevKeyEvent.isCtrlKey() == keyEvent.isCtrlKey() &&
                    prevKeyEvent.isShiftKey() == keyEvent.isShiftKey())
                {
                    if ((time - prevKeyEventTime) <= 300)
                    {
                        return;
                    }
                }

                this.onCtrlKeyEvent(keyEvent);
            }
        }
    }

    /// <summary>Java private <c>doOnClick(Event event)</c>: stores the event, takes the button name without the "btn"
    /// prefix and dispatches the <c>on&lt;Name&gt;</c> method to every toolbar listener, then clears the stored
    /// event.</summary>
    private void doOnClick(object evt, object target)
    {
        this.eventArg = evt is ZkEvent ? evt : new ZkEvent(Events.ON_CLICK, target, null);
        var cComponent = (ToolBarButton)target;
        var compName = cComponent.getName() ?? string.Empty;
        var methodName = "on" + (compName.StartsWith("btn", StringComparison.Ordinal) ? compName.Substring(3) : compName);
        foreach (var tListener in listeners.ToArray())
        {
            try
            {
                var method = tListener.GetType().GetMethod(methodName, Type.EmptyTypes);
                if (method is null)
                {
                    log.Log(Compiere.Util.LogLevel.Severe, "Could not invoke Toolbar listener method: " + methodName + "()");
                    continue;
                }

                _ = method.Invoke(tListener, null);
            }
            catch (Exception ex)
            {
                log.Log(Compiere.Util.LogLevel.Severe, "Could not invoke Toolbar listener method: " + methodName + "()", ex);
            }
        }

        this.eventArg = null;
    }

    /// <summary>Java <c>enableHistoryRecords(boolean)</c>.</summary>
    public void enableHistoryRecords(bool enabled)
    {
        historyRecordsEnabled = enabled;
        setEnabledState("HistoryRecords", enabled);
    }

    /// <summary>Java <c>enableNavigation(boolean)</c>: first/previous/next/last.</summary>
    public void enableNavigation(bool enabled)
    {
        navigationEnabled = enabled;
        setEnabledState("First", enabled);
        setEnabledState("Previous", enabled);
        setEnabledState("Next", enabled);
        setEnabledState("Last", enabled);
    }

    /// <summary>Java <c>enableTabNavigation(boolean)</c>: parent + detail.</summary>
    public void enableTabNavigation(bool enabled)
    {
        tabNavigationEnabled = enabled;
        enableTabNavigation(enabled, enabled);
    }

    /// <summary>Java <c>enableTabNavigation(boolean enableParent, boolean enableDetail)</c>.</summary>
    public void enableTabNavigation(bool enableParent, bool enableDetail)
    {
        setEnabledState("ParentRecord", enableParent);
        setEnabledState("DetailRecord", enableDetail);
    }

    /// <summary>Java <c>enableFirstNavigation(boolean)</c>: first + previous.</summary>
    public void enableFirstNavigation(bool enabled)
    {
        setEnabledState("First", enabled);
        setEnabledState("Previous", enabled);
    }

    /// <summary>Java <c>enableLastNavigation(boolean)</c>: last + next.</summary>
    public void enableLastNavigation(bool enabled)
    {
        setEnabledState("Last", enabled);
        setEnabledState("Next", enabled);
    }

    /// <summary>Java <c>enabledNew(boolean)</c>.</summary>
    public void enabledNew(bool enabled) => setEnabledState("New", enabled);

    /// <summary>Java <c>enableRefresh(boolean)</c>.</summary>
    public void enableRefresh(bool enabled) => setEnabledState("Refresh", enabled);

    /// <summary>Java <c>enableSave(boolean)</c>.</summary>
    public void enableSave(bool enabled) => setEnabledState("Save", enabled);

    /// <summary>Java <c>isSaveEnable()</c>: !btnSave.isDisabled().</summary>
    public bool isSaveEnable() => !(getButton("Save")?.isDisabled() ?? false);

    /// <summary>Java <c>enableDelete(boolean)</c>.</summary>
    public void enableDelete(bool enabled) => setEnabledState("Delete", enabled);

    /// <summary>Java <c>enableDeleteSelection(boolean)</c>.</summary>
    public void enableDeleteSelection(bool enabled) => setEnabledState("DeleteSelection", enabled);

    /// <summary>Java <c>enableChanges(boolean)</c>: new + copy.</summary>
    public void enableChanges(bool enabled)
    {
        setEnabledState("New", enabled);
        setEnabledState("Copy", enabled);
    }

    /// <summary>Java <c>enableIgnore(boolean)</c>.</summary>
    public void enableIgnore(bool enabled) => setEnabledState("Ignore", enabled);

    /// <summary>Java <c>enableNew(boolean)</c>.</summary>
    public void enableNew(bool enabled) => setEnabledState("New", enabled);

    /// <summary>Java <c>enableAttachment(boolean)</c>.</summary>
    public void enableAttachment(bool enabled) => setEnabledState("Attachment", enabled);

    /// <summary>Java <c>enableChat(boolean)</c>.</summary>
    public void enableChat(bool enabled) => setEnabledState("Chat", enabled);

    /// <summary>Java <c>enablePrint(boolean)</c>.</summary>
    public void enablePrint(bool enabled) => setEnabledState("Print", enabled);

    /// <summary>Java <c>enableReport(boolean)</c>.</summary>
    public void enableReport(bool enabled) => setEnabledState("Report", enabled);

    /// <summary>Java <c>enableCopy(boolean)</c>.</summary>
    public void enableCopy(bool enabled) => setEnabledState("Copy", enabled);

    /// <summary>Java <c>enableFind(boolean)</c>.</summary>
    public void enableFind(bool enabled) => setEnabledState("Find", enabled);

    /// <summary>Java <c>enableGridToggle(boolean)</c>.</summary>
    public void enableGridToggle(bool enabled) => setEnabledState("Toggle", enabled);

    /// <summary>Java <c>enableWorkflows(boolean)</c>.</summary>
    public void enableWorkflows(bool enabled) => setEnabledState("ActiveWorkflows", enabled);

    /// <summary>Java <c>enableRequests(boolean)</c>.</summary>
    public void enableRequests(bool enabled) => setEnabledState("Requests", enabled);

    /// <summary>Java <c>enableProductInfo(boolean)</c>.</summary>
    public void enableProductInfo(bool enabled) => setEnabledState("ProductInfo", enabled);

    /// <summary>Java <c>enableZoomAcross(boolean)</c>.</summary>
    public void enableZoomAcross(bool enabled) => setEnabledState("ZoomAcross", enabled);

    /// <summary>Java <c>enableProcess(boolean)</c>.</summary>
    public void enableProcess(bool enabled) => setEnabledState("Process", enabled);

    /// <summary>Java <c>enableArchive(boolean)</c>.</summary>
    public void enableArchive(bool enabled) => setEnabledState("Archive", enabled);

    /// <summary>Java <c>enableQuickEntry(boolean)</c>.</summary>
    public void enableQuickEntry(bool enabled) => setEnabledState("QuickEntry", enabled);

    /// <summary>Java <c>enableHelp(boolean)</c>.</summary>
    public void enableHelp(bool enabled) => setEnabledState("Help", enabled);

    /// <summary>The Java button enabled state (setDisabled(!enabled) on the Java ToolBarButton).</summary>
    private readonly Dictionary<string, bool> enabledState = new(StringComparer.Ordinal);

    /// <summary>Whether a toolbar action button is enabled (defaults to true).</summary>
    public bool isButtonEnabled(string name)
        => !enabledState.TryGetValue(name, out var disabled) || !disabled;

    /// <summary>Applies the Java <c>setDisabled(!enabled)</c> of one toolbar button (and the ported state map).</summary>
    private void setEnabledState(string name, bool enabled)
    {
        enabledState[name] = !enabled;
        getButton(name)?.setDisabled(!enabled);
    }

    /// <summary>Java <c>getEvent()</c>.</summary>
    public object? getEvent() => eventArg;

    /// <summary>Java <c>lock(boolean locked)</c>: toggles the lock button pressed state and image.</summary>
    public void @lock(bool locked)
    {
        if (getButton("Lock") is ToolBarButton button)
        {
            button.setPressed(locked);
            var imgURL = ITheme.TOOLBAR_FOLDER_IMAGE + "/" + (button.isPressed() ? "LockX" : "Lock")
                + (Embedded ? "16.png" : "24.png");
            button.setImage(imgURL);
        }
    }

    /// <summary>Java private <c>onCtrlKeyEvent(KeyEvent keyEvent)</c>: Alt+X (with windowNo &gt; 0) closes the window,
    /// otherwise the modifier-specific key map (Alt / Ctrl / Shift / plain) selects the button and
    /// <see cref="sendButtonClickEvent"/> fires it.</summary>
    private void onCtrlKeyEvent(KeyEvent keyEvent)
    {
        ToolBarButton? btn = null;
        //  &lt;Alt&gt;
        if (keyEvent.isAltKey() && !keyEvent.isCtrlKey() && !keyEvent.isShiftKey())
        {
            if (keyEvent.getKeyCode() == VK_X)
            {
                if (windowNo > 0)
                {
                    prevKeyEventTime = Environment.TickCount64;
                    prevKeyEvent = keyEvent;
                    keyEvent.stopPropagation();
                    if (SessionManager.getAppDesktop() is IDesktop desktop)
                    {
                        _ = desktop.closeWindow(windowNo);
                    }
                }
            }
            else
            {
                altKeyMap.TryGetValue(keyEvent.getKeyCode(), out btn);
            }
        }
        //  &lt;Ctrl&gt;
        else if (!keyEvent.isAltKey() && keyEvent.isCtrlKey() && !keyEvent.isShiftKey())
        {
            ctrlKeyMap.TryGetValue(keyEvent.getKeyCode(), out btn);
        }
        //  &lt;Shift&gt;
        else if (!keyEvent.isAltKey() && !keyEvent.isCtrlKey() && keyEvent.isShiftKey())
        {
            shiftKeyMap.TryGetValue(keyEvent.getKeyCode(), out btn);
        }
        //  Normal eg &lt;F2&gt;
        else if (!keyEvent.isAltKey() && !keyEvent.isCtrlKey() && !keyEvent.isShiftKey())
        {
            keyMap.TryGetValue(keyEvent.getKeyCode(), out btn);
        }

        sendButtonClickEvent(keyEvent, btn);
    }

    /// <summary>Java private <c>isRealVisible()</c>: the toolbar and all its parent components are visible.</summary>
    private bool isRealVisible()
    {
        if (!isVisible())
        {
            return false;
        }

        var parent = getParent();
        while (parent != null)
        {
            if (parent is HtmlBasedComponent htmlParent)
            {
                if (!htmlParent.isVisible())
                {
                    return false;
                }

                parent = htmlParent.getParent();
            }
            else if (parent is Window windowParent)
            {
                if (!windowParent.isVisible())
                {
                    return false;
                }

                parent = windowParent.getParent();
            }
            else
            {
                break;
            }
        }

        return true;
    }

    /// <summary>
    /// Java <c>sendButtonClickEvent(KeyEvent keyEvent, ToolBarButton btn)</c>: records the last key event, stops its
    /// propagation and, for an enabled visible button, sends the click event (recorded through
    /// <see cref="Events.sendEvent"/> and dispatched directly to the toolbar click handling).
    /// </summary>
    public void sendButtonClickEvent(object? keyEvent, ToolBarButton? btn)
    {
        if (btn != null)
        {
            prevKeyEventTime = Environment.TickCount64;
            prevKeyEvent = keyEvent as KeyEvent;
            (keyEvent as KeyEvent)?.stopPropagation();
            if (!btn.isDisabled() && btn.isVisible())
            {
                var evt = new Event(Events.ON_CLICK, btn);
                Events.sendEvent(btn, evt);
                onEvent(evt);
            }
        }
    }

    /// <summary>Java <c>setVisibleAll(boolean visible)</c>.</summary>
    public void setVisibleAll(bool visible)
    {
        foreach (var btn in buttons.Values)
        {
            btn.setVisible(visible);
        }
    }

    /// <summary>Java <c>setVisible(String buttonName, boolean visible)</c>.</summary>
    public void setVisible(string? buttonName, bool visible)
    {
        if (buttonName is not null && buttons.TryGetValue(buttonName, out var btn))
        {
            btn.setVisible(visible);
        }
    }

    /// <summary>Java <c>setWindowNo(int windowNo)</c>.</summary>
    public void setWindowNo(int windowNo) => this.windowNo = windowNo;
}
