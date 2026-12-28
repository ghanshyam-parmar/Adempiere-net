using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.apps.graph;
using org.adempiere.webui.dashboard;
using org.adempiere.webui.@event;
using org.adempiere.webui.panel;
using org.adempiere.webui.part;
using org.adempiere.webui.session;
using org.adempiere.webui.util;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.desktop;

/// <summary>
/// Port of <c>org.adempiere.webui.desktop.DefaultDesktop</c> (Java 527 lines): the default desktop. It builds the
/// border layout (HeaderPanel on North, SidePanel / MenuPanel on West and the tabbed window area on Center), creates the
/// Home tab with the <c>PA_DashboardContent</c> portal (HTML content, window/menu links, smart-browse dynamic dashboard,
/// goal graph / performance detail), registers Home as window 0 and starts the <see cref="DashboardRunnable"/>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Portallayout</c>/<c>Portalchildren</c>/<c>org.zkoss.zul.Panel</c>/<c>Panelchildren</c>/<c>Html</c> are
/// the private nested stand-ins below (children, width/height/style, panel title/open/collapsible/border, html
/// content).</item>
/// <item><c>Executions.createComponents("/zul/DynamicDashBoard.zul", content, null)</c> creates the ported
/// <see cref="DynamicDashBoard"/>; a <c>ZulFilePath</c> cannot be interpreted (no ZUL parser in the port) and is logged
/// and skipped.</item>
/// <item>Java reads the classpath resource <c>org/compiere/images/PAPanel.css</c> into the HTML content: the port
/// embeds that stylesheet text verbatim (<see cref="PAPANEL_CSS"/>).</item>
/// <item>The ZK <c>Desktop</c> (server push enable/disable, <c>layout.getDesktop()</c>) does not exist in the port:
/// <see cref="Borderlayout.getDesktop"/> is null and the server-push enable checks are no-ops.</item>
/// <item>ZK client script <c>AuScript</c> in <c>autoHideMenu</c> is not sent; the request is recorded in
/// <see cref="autoHideMenuRequested"/>.</item>
/// <item>The anonymous West onOpen listener and the goal zoom link listener are nested listener objects; the port has no
/// ZK event bus, so <see cref="onWestOpen"/> and the goal branch of <see cref="onEvent"/> expose the same bodies.
/// </item>
/// </list>
/// </remarks>
public class DefaultDesktop : TabbedDesktop, MenuListener, IServerPushCallback
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(DefaultDesktop));

    /// <summary>Java <c>dynamic_Dashboard_zulFilepath</c>.</summary>
    private const string dynamic_Dashboard_zulFilepath = "/zul/DynamicDashBoard.zul";

    /// <summary>The GoalDisplay "Chart" constant (Java <c>X_PA_DashboardContent.GOALDISPLAY_Chart</c>).</summary>
    private const string GOALDISPLAY_Chart = "C";

    /// <summary>Java classpath resource <c>org/compiere/images/PAPanel.css</c>, embedded verbatim.</summary>
    private const string PAPANEL_CSS =
        ".pa-header {\n\tbackground-color: #B5C6C6;\n}\n.pa-content {\n\twidth: 90%;\n\tmargin: 20px;\n\tbackground-color: #FFFFFF;\n}\n"
        + ".pa-hrefNode {\n\tcolor: #000000;\n\ttext-decoration: none;\n}\n.pa-dataGrid {\n\tborder-width: 1px;\n\tborder-color: #BBBBBB;\n"
        + "\tborder-style: solid;\n\tborder-collapse: collapse;\n\twidth: 90%;\n\tbackground-color: #EBF1EF;\t\n}\n.pa-dataGrid th {\n"
        + "\ttext-align:\tcenter;\n\tpadding: 2px;\n\tfont-weight: normal;\n\tfont-size: 13px;\n\tbackground-color: #C6D1CD;\n"
        + "\tborder-width: 1px;\n\tborder-color: #BBBBBB;\n\tborder-style: solid;\n}\n.pa-dataGrid td {\n\tborder-width: 1px;\n"
        + "\tborder-color: #BBBBBB;\n\tborder-style: solid;\n\tpadding: 3px;\n}\n.pa-label {\n\tbackground-color: #C6D1CD;\n}\n"
        + ".pa-tdlabel {\n\tbackground-color: #D6E1DD;\n\tpadding: 3px;\n}\n.pa-tdvalue {\n\tbackground-color: #EBF1EF;\n"
        + "\ttext-align: right;\n\tpadding: 3px;\n}\n";

    /// <summary>The center region holding the windows (Java <c>windowArea</c>).</summary>
    private Component.Center? windowArea;

    /// <summary>The desktop border layout (Java <c>layout</c>).</summary>
    private Component.Borderlayout? layout;

    /// <summary>The dashboard portal layout (Java <c>portalLayout</c>).</summary>
    private Portallayout? portalLayout;

    /// <summary>The dashboard refresh runnable (Java <c>dashboardRunnable</c>).</summary>
    private DashboardRunnable? dashboardRunnable;

    /// <summary>Java <c>noOfNotice</c>.</summary>
    private int noOfNotice;

    /// <summary>Java <c>noOfRequest</c>.</summary>
    private int noOfRequest;

    /// <summary>Java <c>noOfWorkflow</c>.</summary>
    private int noOfWorkflow;

    /// <summary>Whether the last <c>preOpenNewTab</c> asked to auto-hide the menu (port-only; Java sends an AuScript).
    /// </summary>
    public bool autoHideMenuRequested { get; private set; }

    /// <summary>Java ctor.</summary>
    public DefaultDesktop()
    {
    }

    /// <summary>Java <c>createDashboardRunnable()</c>.</summary>
    internal DashboardRunnable createDashboardRunnable() => new(layout?.getDesktop(), this);

    /// <summary>Java <c>createHeaderPanel()</c>.</summary>
    internal HeaderPanel createHeaderPanel() => new();

    /// <summary>Java <c>createSidePanel()</c>.</summary>
    internal SidePanel createSidePanel() => new();

    /// <summary>Java <c>getUserPreference()</c>: the session user preference (a new preference when the session has
    /// none, where Java would dereference null).</summary>
    internal UserPreference getUserPreference() => SessionManager.getUserPreference() ?? new UserPreference();

    /// <summary>Java <c>doCreatePart(Component parent)</c>: builds the layout and creates the Home tab.</summary>
    protected override object? doCreatePart(object? parent)
    {
        var pnlSide = createSidePanel();
        var pnlHead = createHeaderPanel();

        pnlSide.getMenuPanel()?.addMenuListener(this);

        layout = new Component.Borderlayout();
        if (parent is not null)
        {
            if (parent is Component.HtmlBasedComponent parentComponent)
            {
                parentComponent.appendChild(layout);
            }

            layout.setWidth("100%");
            layout.setHeight("100%");
            layout.setStyle("position: absolute");
        }
        else
        {
            layout.setPage(page);
        }

        dashboardRunnable = createDashboardRunnable();

        var n = new Component.North();
        n.setSplittable(true);
        n.setCollapsible(false);
        layout.appendChild(n);
        n.appendChild(pnlHead);

        var w = new Component.West();
        layout.appendChild(w);
        w.setWidth("300px");
        w.setCollapsible(true);
        w.setSplittable(true);
        w.setTitle(Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "Menu")));
        w.setFlex(true);
        w.addEventListener("onOpen", new WestOpenListener(this));
        var pref = getUserPreference();
        var menuCollapsed = pref.isPropertyBool(UserPreference.P_MENU_COLLAPSED);
        w.setOpen(!menuCollapsed);
        w.appendChild(pnlSide);

        windowArea = new Component.Center();
        layout.appendChild(windowArea);
        windowArea.setFlex(true);

        windowContainer?.createPart(windowArea);

        createHomeTab();

        return layout;
    }

    /// <summary>Java <c>createHomeTab()</c>: the Home tab with the dashboard portal.</summary>
    private void createHomeTab()
    {
        var homeTab = new Component.Tabpanel();
        windowContainer?.addWindow(homeTab, Msg.GetMsg(Env.GetCtx(), "Home").Replace("&", ""), false);

        portalLayout = createPortalLayout();
        portalLayout.setWidth("100%");
        portalLayout.setHeight("100%");
        portalLayout.setStyle("position: absolute; overflow: auto");
        homeTab.appendChild(portalLayout);

        //  Dashboard content.
        Portalchildren? portalChildren = null;
        var currentColumnNo = 0;
        var noOfColumns = 0;
        var width = 0;

        try
        {
            var counter = 0;
            string[]? size = null;
            var proportion = getSysConfigValue("ZK_DASHBOARD_COLUMN_WIDTH_PROPORTION");
            if (!Util.IsEmpty(proportion, true))
            {
                size = proportion!.Split(',');
            }

            noOfColumns = getSessionColumnCount();
            width = noOfColumns <= 0 ? 100 : 100 / noOfColumns;
            foreach (var dashboardContent in getDashboardContent())
            {
                var role = getDefaultRole();
                if (!role.GetDashboardAccess(dashboardContent.PA_DashboardContent_ID))
                {
                    continue;
                }

                var columnNo = dashboardContent.ColumnNo;
                if (portalChildren is null || currentColumnNo != columnNo)
                {
                    var columnWidth = "" + width;
                    if (size is not null && size.Length > 0 && size.Length > counter
                        && !Util.IsEmpty(size[counter], true))
                    {
                        columnWidth = size[counter];
                    }

                    portalChildren = new Portalchildren();
                    portalLayout.appendChild(portalChildren);
                    portalChildren.setWidth(columnWidth.Trim() + "%");
                    portalChildren.setStyle("padding: 5px");

                    currentColumnNo = columnNo;
                    counter++;
                }

                var panel = new ZkPanel();
                panel.setStyle("margin-bottom:10px");
                panel.setTitle(dashboardContent.Get_Translation(MDashboardContent.COLUMNNAME_Name,
                    Env.GetAD_Language(Env.GetCtx())) ?? dashboardContent.Name);

                var description = dashboardContent.Get_Translation(MDashboardContent.COLUMNNAME_Description,
                    Env.GetAD_Language(Env.GetCtx()));
                if (description is not null)
                {
                    panel.setTooltiptext(description);
                }

                panel.setCollapsible(dashboardContent.IsCollapsible == "Y");
                panel.setOpen(dashboardContent.IsOpenByDefault == "Y");
                panel.setBorder("normal");
                portalChildren.appendChild(panel);
                var content = new Panelchildren();
                panel.appendChild(content);
                var panelEmpty = true;

                //  HTML content.
                var htmlContent = dashboardContent.HTML;
                if (htmlContent is not null)
                {
                    var result = new StringBuilder("<html><head>");
                    result.Append("<style type=\"text/css\">");
                    result.Append(PAPANEL_CSS);
                    result.Append("</style>");
                    result.Append("</head><body><div class=\"content\">\n");
                    result.Append(stripHtml(htmlContent, false) + "<br>\n");
                    result.Append("</div>\n</body>\n</html>\n</html>");

                    var html = new Html(result.ToString());
                    content.appendChild(html);
                    panelEmpty = false;
                }

                //  Window.
                var windowId = dashboardContent.AD_Window_ID;
                if (windowId > 0)
                {
                    var menuId = dashboardContent.GetAD_Menu_ID();
                    var btn = new Component.ToolBarButton(menuId.ToString());
                    var menu = dashboardContent.GetAD_Menu();
                    btn.setLabel(menu?.Name);
                    btn.addEventListener("onClick", this);
                    content.appendChild(btn);
                    panelEmpty = false;
                }

                //  SmartBrowse.
                var browseId = dashboardContent.AD_Browse_ID;
                //  To handle DynamicDashboard: if the configuration is dynamic dashboard, find by IsDynamicDashboard
                //  value; if "Y" control forwards to DynamicDashBoard (in the port the ZUL creation is the ported
                //  DynamicDashBoard class); the result-set values are set to context.
                if (browseId > 0)
                {
                    try
                    {
                        Env.SetContext(Env.GetCtx(), "#AD_Browse_ID", dashboardContent.AD_Browse_ID);
                        Env.SetContext(Env.GetCtx(), "#PageSize", (int)(dashboardContent.PageSize ?? 0));
                        Env.SetContext(Env.GetCtx(), "#Zoom_Tab_ID", dashboardContent.Zoom_Tab_ID);
                        Env.SetContext(Env.GetCtx(), "#Zoom_Window_ID", dashboardContent.AD_Window_ID);
                        Env.SetContext(Env.GetCtx(), "#Zoom_Field_ID", dashboardContent.Zoom_Field_ID);
                        Env.SetContext(Env.GetCtx(), "#OnEvent", dashboardContent.onevent);
                        //  Java: Executions.createComponents(dynamic_Dashboard_zulFilepath, content, null).
                        object? component = new DynamicDashBoard();
                        if (component is DashboardPanel dashboardPanel)
                        {
                            if (dashboardPanel.Children.Count > 0)
                            {
                                content.appendChild(dashboardPanel);
                                dashboardRunnable?.add(dashboardPanel);
                                panelEmpty = false;
                            }
                        }
                        else if (component is not null)
                        {
                            content.appendChild(component);
                            panelEmpty = false;
                        }
                    }
                    catch (Exception e)
                    {
                        logger.Log(Compiere.Util.LogLevel.Warning,
                            "Failed to create components. zul=" + dynamic_Dashboard_zulFilepath, e);
                    }
                }

                //  Goal.
                var goalId = dashboardContent.PA_Goal_ID;
                if (goalId > 0)
                {
                    //  Link to open performance detail.
                    var link = new Component.ToolBarButton();
                    link.setImage("/images/Zoom16.png");
                    link.setAttribute("PA_Goal_ID", goalId);
                    link.addEventListener("onClick", new GoalZoomListener(goalId));
                    content.appendChild(link);

                    var goalDisplay = dashboardContent.GoalDisplay;
                    var goal = new MGoal(Env.GetCtx(), goalId, null);
                    var graph = new WGraph(goal, 55, false, true,
                        !GOALDISPLAY_Chart.Equals(goalDisplay),
                        GOALDISPLAY_Chart.Equals(goalDisplay));
                    content.appendChild(graph);
                    panelEmpty = false;
                }

                //  ZUL file url.
                var url = dashboardContent.ZulFilePath;
                if (url is not null)
                {
                    //  Java: Executions.createComponents(url, content, null) - the port has no ZUL interpreter.
                    logger.Log(Compiere.Util.LogLevel.Warning,
                        "Failed to create components. zul=" + url + " (ZUL interpreter not ported)");
                }

                if (panelEmpty)
                {
                    panel.detach();
                }
            }
        }
        catch (Exception e)
        {
            logger.Log(Compiere.Util.LogLevel.Warning, "Failed to create dashboard content", e);
        }

        //  Register as 0.
        registerWindow(homeTab);

        //  Java: if (!portalLayout.getDesktop().isServerPushEnabled()) portalLayout.getDesktop().enableServerPush(true)
        //  - the port has no ZK Desktop.

        dashboardRunnable?.refreshDashboard();
        dashboardRunnable?.start();
    }

    /// <summary>Java <c>createPortalLayout()</c>.</summary>
    internal Portallayout createPortalLayout() => new();

    /// <summary>Java <c>getLogger()</c>.</summary>
    internal CLogger getLogger() => logger;

    /// <summary>Java <c>getDefaultRole()</c>.</summary>
    internal MRole getDefaultRole() => MRole.GetDefault(Env.GetCtx(), false);

    /// <summary>Java <c>getDashboardContent()</c>.</summary>
    internal MDashboardContent[] getDashboardContent() => MDashboardContent.GetForSession();

    /// <summary>Java <c>getSessionColumnCount()</c>.</summary>
    internal int getSessionColumnCount() => MDashboardContent.GetForSessionColumnCount();

    /// <summary>Java <c>getSysConfigValue(String)</c>.</summary>
    internal string? getSysConfigValue(string sysConfigName)
        => MSysConfig.GetValue(sysConfigName, Env.GetAD_Client_ID(Env.GetCtx()));

    /// <summary>Java <c>onEvent(Event)</c>: the dashboard window/menu link click (and, in the port, the goal zoom link
    /// whose Java anonymous listener would otherwise never be invoked).</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var comp = evt?.getTarget() ?? eventArg;
        var eventName = evt?.getName();

        if (eventName == "onClick")
        {
            if (comp is Component.ToolBarButton btn)
            {
                var menuId = 0;
                try
                {
                    menuId = int.Parse(btn.getName() ?? "0", System.Globalization.CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    //  Java catches and leaves menuId 0.
                }

                if (menuId > 0)
                {
                    onMenuSelected(menuId);
                }
                else if (btn.getAttribute("PA_Goal_ID") is int goalId)
                {
                    //  Java online listener: MGoal goal = new MGoal(Env.getCtx(), PA_Goal_ID, null);
                    //  new WPerformanceDetail(goal);
                    var goal = new MGoal(Env.GetCtx(), goalId, null);
                    _ = new WPerformanceDetail(goal);
                }
            }
        }
    }

    /// <summary>Java West onOpen listener body: stores the collapsed state in the user preference.</summary>
    public void onWestOpen(bool open)
    {
        var pref = getUserPreference();
        pref.setProperty(UserPreference.P_MENU_COLLAPSED, !open);
        pref.savePreference();
    }

    /// <summary>Java <c>onServerPush(ServerPushTemplate)</c>: reads the activity counts and calls
    /// <c>template.execute(this)</c>.</summary>
    public override void onServerPush(ServerPushTemplate template)
    {
        noOfNotice = DPActivities.getNoticeCount();
        noOfRequest = DPActivities.getRequestCount();
        noOfWorkflow = DPActivities.getWorkflowCount();
        template.execute(this);
    }

    /// <summary>Java <c>setPage(Page page)</c>.</summary>
    public override void setPage(object? page)
    {
        if (!ReferenceEquals(this.page, page))
        {
            layout?.setPage(page);
            this.page = page;
        }

        if (dashboardRunnable is not null && dashboardRunnable.isRunning())
        {
            dashboardRunnable.interrupt();
            var tmp = dashboardRunnable;
            dashboardRunnable = new DashboardRunnable(tmp, layout?.getDesktop(), this);
            dashboardRunnable.start();
        }
    }

    /// <summary>Java <c>getComponent()</c>: the layout.</summary>
    public override object? getComponent() => layout;

    /// <summary>Java <c>logout()</c>: stops the dashboard runnable and drops the portal.</summary>
    public override void logout()
    {
        if (dashboardRunnable is not null && dashboardRunnable.isRunning())
        {
            dashboardRunnable.interrupt();
            if (portalLayout is not null)
            {
                //  Java: Desktop desktop = portalLayout.getDesktop(); if (desktop != null) { enableServerPush(false);
                //  portalLayout = null; } - no ZK Desktop in the port.
                portalLayout = null;
            }
        }
    }

    /// <summary>Java <c>updateUI()</c>: refreshes the Home tab title with the activity counts.</summary>
    public void updateUI()
    {
        var total = noOfNotice + noOfRequest + noOfWorkflow;
        var home = Msg.GetMsg(Env.GetCtx(), "Home").Replace("&", "");
        windowContainer?.setTabTitle(0, home + " (" + total + ")",
            Msg.Translate(Env.GetCtx(), "AD_Note_ID") + " : " + noOfNotice
            + ", " + Msg.Translate(Env.GetCtx(), "R_Request_ID") + " : " + noOfRequest
            + ", " + Msg.GetMsg(Env.GetCtx(), "WorkflowActivities") + " : " + noOfWorkflow);
    }

    /// <summary>Java <c>autoHideMenu()</c>: the ZK client script is not sent; the request is recorded.</summary>
    private void autoHideMenu()
    {
        var west = layout?.getWest() as Component.West;
        if (west is not null && west.isCollapsible() && !west.isOpen())
        {
            autoHideMenuRequested = true;
        }
    }

    /// <inheritdoc />
    protected override void preOpenNewTab()
    {
        autoHideMenu();
    }

    /// <summary>Java anonymous West <c>onOpen</c> event listener.</summary>
    private sealed class WestOpenListener
    {
        private readonly DefaultDesktop desktop;

        public WestOpenListener(DefaultDesktop desktop) => this.desktop = desktop;

        /// <summary>Java <c>onEvent(Event)</c>: <c>OpenEvent oe = (OpenEvent) event; ...</c>.</summary>
        public void onEvent(OpenEvent evt) => desktop.onWestOpen(evt.isOpen());
    }

    /// <summary>Java anonymous goal zoom link listener.</summary>
    private sealed class GoalZoomListener
    {
        private readonly int goalId;

        public GoalZoomListener(int goalId) => this.goalId = goalId;

        /// <summary>Java <c>onEvent(Event)</c>: <c>new WPerformanceDetail(new MGoal(ctx, PA_Goal_ID, null))</c>.</summary>
        public void onEvent(object? evt)
        {
            _ = evt;
            _ = new WPerformanceDetail(new MGoal(Env.GetCtx(), goalId, null));
        }
    }

    /// <summary>Stand-in for <c>org.zkoss.zkmax.zul.Portalchildren</c>: a dashboard column.</summary>
    internal sealed class Portalchildren : Component.Panel
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zkmax.zul.Portallayout</c>: the dashboard portal.</summary>
    internal sealed class Portallayout : Component.HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Panelchildren</c>: the body of a dashboard panel.</summary>
    internal sealed class Panelchildren : Component.HtmlBasedComponent
    {
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Html</c>: keeps the HTML content string.</summary>
    internal sealed class Html : Component.Panel
    {
        /// <summary>Java <c>Html()</c>.</summary>
        public Html()
        {
        }

        /// <summary>Java <c>Html(String)</c>.</summary>
        public Html(string? content) => Content = content;

        /// <summary>The HTML content (Java <c>getContent()</c>/<c>setContent(String)</c>).</summary>
        public string? Content { get; private set; }

        /// <summary>Java <c>setContent(String)</c>.</summary>
        public void setContent(string? content) => Content = content;

        /// <summary>Java <c>getContent()</c>.</summary>
        public string? getContent() => Content;
    }

    /// <summary>Stand-in for <c>org.zkoss.zul.Panel</c>: a collapsible dashboard panel with a title and a border.
    /// </summary>
    internal sealed class ZkPanel : Component.Panel
    {
        /// <summary>Title (Java <c>getTitle()</c>/<c>setTitle(String)</c>).</summary>
        public string? Title { get; private set; }

        /// <summary>Java <c>setTitle(String)</c>.</summary>
        public void setTitle(string? title) => Title = title;

        /// <summary>Java <c>getTitle()</c>.</summary>
        public string? getTitle() => Title;

        /// <summary>Border (Java <c>getBorder()</c>/<c>setBorder(String)</c>).</summary>
        public string? Border { get; private set; }

        /// <summary>Java <c>setBorder(String)</c>.</summary>
        public void setBorder(string? border) => Border = border;

        /// <summary>Java <c>getBorder()</c>.</summary>
        public string? getBorder() => Border;

        /// <summary>Collapsible (Java <c>isCollapsible()</c>/<c>setCollapsible(boolean)</c>).</summary>
        public bool Collapsible { get; private set; }

        /// <summary>Java <c>setCollapsible(boolean)</c>.</summary>
        public void setCollapsible(bool collapsible) => Collapsible = collapsible;

        /// <summary>Java <c>isCollapsible()</c>.</summary>
        public bool isCollapsible() => Collapsible;

        /// <summary>Open (Java <c>isOpen()</c>/<c>setOpen(boolean)</c>).</summary>
        public bool Open { get; private set; } = true;

        /// <summary>Java <c>setOpen(boolean)</c>.</summary>
        public void setOpen(bool open) => Open = open;

        /// <summary>Java <c>isOpen()</c>.</summary>
        public bool isOpen() => Open;
    }
}
