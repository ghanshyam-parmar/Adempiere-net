using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.apps.graph;
using org.adempiere.webui.dashboard;
using org.adempiere.webui.@event;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.util;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.desktop;

/// <summary>
/// Port of <c>org.adempiere.webui.desktop.NavBarDesktop</c> (Java 519 lines): the navigation-bar desktop. It builds the
/// border layout (HeaderPanel on North, a 300px collapsible Navigation West region with an <see cref="Component.Accordion"/>
/// holding the Application Menu, Favourites (drag-and-drop target), Activities and Views, and the tabbed window area on
/// Center), creates the Home tab from <c>PA_DASHBOARDCONTENT</c> (excluding the activities/favourites/views ZUL entries)
/// with its portal (HTML content, window menu links, goal graphs) and starts the <see cref="DashboardRunnable"/>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Portallayout</c>/<c>Portalchildren</c>/<c>Panel</c>/<c>Panelchildren</c>/<c>Html</c> are the private
/// nested stand-ins below (the same shapes as the DefaultDesktop port).</item>
/// <item><c>Executions.createComponents</c> for the FAVOURITES_PATH / ACTIVITIES_PATH / VIEWS_PATH ZUL files creates the
/// ported <see cref="DPFavourites"/>, <see cref="DPActivities"/> and <see cref="DPViews"/> panels directly; other
/// <c>ZulFilePath</c> values cannot be interpreted (no ZUL parser) and are logged and skipped.</item>
/// <item>The PAPanel stylesheet is embedded verbatim (<see cref="PAPANEL_CSS"/>) and wrapped in a <c>style</c> element
/// as in the DefaultDesktop port (the Java NavBar code appends the CSS text without the style tags).</item>
/// <item>No ZK <c>Desktop</c> exists in the port: the server-push enable checks and the <c>AuScript</c> of
/// <c>autoHideMenu</c> are not sent (<see cref="autoHideMenuRequested"/> records the request).</item>
/// <item>The West onOpen listener and the drag-and-drop of favourites are nested listeners / the <c>onEvent</c> branches
/// (the port has no ZK event bus).</item>
/// </list>
/// </remarks>
public class NavBarDesktop : TabbedDesktop, MenuListener, IServerPushCallback
{
    private const long serialVersionUID = 4721048271543882164L;

    /// <summary>Java <c>FAVOURITES_PATH</c>.</summary>
    private const string FAVOURITES_PATH = "/zul/favourites.zul";

    /// <summary>Java <c>ACTIVITIES_PATH</c>.</summary>
    private const string ACTIVITIES_PATH = "/zul/activities.zul";

    /// <summary>Java <c>VIEWS_PATH</c>.</summary>
    private const string VIEWS_PATH = "/zul/views.zul";

    /// <summary>Logger (Java uses the DefaultDesktop logger).</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(DefaultDesktop));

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

    /// <summary>Java <c>windowArea</c>.</summary>
    private Component.Center? windowArea;

    /// <summary>Java <c>layout</c>.</summary>
    private Component.Borderlayout? layout;

    /// <summary>Java <c>dashboardRunnable</c>.</summary>
    private DashboardRunnable? dashboardRunnable;

    /// <summary>Java <c>portalLayout</c>.</summary>
    private Portallayout? portalLayout;

    /// <summary>Java <c>navigationPanel</c>.</summary>
    private Component.Accordion? navigationPanel;

    /// <summary>Java <c>leftRegion</c>.</summary>
    private Component.West? leftRegion;

    /// <summary>Java <c>favPanel</c>.</summary>
    private DPFavourites? favPanel;

    /// <summary>Java <c>noOfNotice</c>.</summary>
    private int noOfNotice;

    /// <summary>Java <c>noOfRequest</c>.</summary>
    private int noOfRequest;

    /// <summary>Java <c>noOfWorkflow</c>.</summary>
    private int noOfWorkflow;

    /// <summary>Whether the last <c>autoHideMenu</c> asked to auto-hide the collapsed menu (port-only; Java sends an
    /// <c>AuScript</c>).</summary>
    public bool autoHideMenuRequested { get; private set; }

    /// <summary>Java ctor.</summary>
    public NavBarDesktop()
    {
    }

    /// <summary>Java <c>doCreatePart(Component parent)</c>.</summary>
    protected override object? doCreatePart(object? parent)
    {
        var pnlSide = new SidePanel();
        var pnlHead = new HeaderPanel();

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

        dashboardRunnable = new DashboardRunnable(layout.getDesktop(), this);

        var n = new Component.North();
        n.setSplittable(true);
        n.setCollapsible(false);
        layout.appendChild(n);
        n.appendChild(pnlHead);

        leftRegion = new Component.West();
        layout.appendChild(leftRegion);
        leftRegion.setWidth("300px");
        leftRegion.setCollapsible(true);
        leftRegion.setSplittable(true);
        leftRegion.setTitle("Navigation");
        leftRegion.setFlex(true);
        leftRegion.addEventListener("onOpen", new WestOpenListener(this));
        var pref = SessionManager.getUserPreference() ?? new UserPreference();
        var menuCollapsed = pref.isPropertyBool(UserPreference.P_MENU_COLLAPSED);
        leftRegion.setOpen(!menuCollapsed);
        navigationPanel = new Component.Accordion();
        leftRegion.appendChild(navigationPanel);

        navigationPanel.setWidth("100%");
        navigationPanel.setHeight("100%");
        navigationPanel.add(pnlSide, "Application Menu");

        var div = new Component.Div();
        //  Java: favPanel = (DPFavourites) Executions.createComponents(FAVOURITES_PATH, div, null);
        favPanel = new DPFavourites();
        div.appendChild(favPanel);
        navigationPanel.add(div, "Favourites");

        //  Setup drag and drop for favourites.
        var header = navigationPanel.getHeader(1);
        header.setDroppable(DPFavourites.FAVOURITE_DROPPABLE);
        header.addEventListener("onDrop", this);

        div = new Component.Div();
        //  Java: Component component = Executions.createComponents(ACTIVITIES_PATH, div, null);
        DashboardPanel activities = new DPActivities();
        div.appendChild(activities);
        dashboardRunnable.add(activities);
        navigationPanel.add(div, "Activities");

        div = new Component.Div();
        //  Java: Executions.createComponents(VIEWS_PATH, div, null);
        div.appendChild(new DPViews());
        navigationPanel.add(div, Msg.GetMsg(Env.GetCtx(), "View").Replace("&", ""));

        navigationPanel.setSelectedIndex(0);

        windowArea = new Component.Center();
        layout.appendChild(windowArea);
        windowArea.setFlex(true);

        windowContainer?.createPart(windowArea);

        createHomeTab();

        return layout;
    }

    /// <summary>Java <c>createHomeTab()</c>: the Home tab with the dashboard portal read from
    /// <c>PA_DASHBOARDCONTENT</c>.</summary>
    private void createHomeTab()
    {
        var homeTab = new Component.Tabpanel();
        windowContainer?.addWindow(homeTab, Msg.GetMsg(Env.GetCtx(), "Home").Replace("&", ""), false);

        portalLayout = new Portallayout();
        portalLayout.setWidth("100%");
        portalLayout.setHeight("100%");
        portalLayout.setStyle("position: absolute; overflow: auto");
        homeTab.appendChild(portalLayout);

        //  Dashboard content.
        Portalchildren? portalchildren = null;
        var currentColumnNo = 0;

        var sql = "SELECT COUNT(DISTINCT COLUMNNO) FROM PA_DASHBOARDCONTENT"
            + " WHERE (AD_CLIENT_ID=0 OR AD_CLIENT_ID=?) AND ISACTIVE='Y'";
        var noOfCols = DB.GetSQLValue(null, sql, Env.GetAD_Client_ID(Env.GetCtx()));
        var width = noOfCols <= 0 ? 100 : 100 / noOfCols;

        sql = "SELECT x.*, m.AD_MENU_ID FROM PA_DASHBOARDCONTENT x"
            + " LEFT OUTER JOIN AD_MENU m ON x.AD_WINDOW_ID=m.AD_WINDOW_ID"
            + " WHERE (x.AD_CLIENT_ID=0 OR x.AD_CLIENT_ID=?) AND x.ISACTIVE='Y'"
            + " AND x.zulfilepath not in (?, ?, ?)"
            + " ORDER BY x.COLUMNNO, x.AD_CLIENT_ID, x.LINE ";
        try
        {
            var parameters = new object?[]
            {
                Env.GetAD_Client_ID(Env.GetCtx()), ACTIVITIES_PATH, FAVOURITES_PATH, VIEWS_PATH,
            };
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                var columnNo = GetInt(rs, X_PA_DashboardContent.COLUMNNAME_ColumnNo);
                if (portalchildren is null || currentColumnNo != columnNo)
                {
                    portalchildren = new Portalchildren();
                    portalLayout.appendChild(portalchildren);
                    portalchildren.setWidth(width + "%");
                    portalchildren.setStyle("padding: 5px");
                    currentColumnNo = columnNo;
                }

                var panel = new ZkPanel();
                panel.setStyle("margin-bottom:10px");
                panel.setTitle(GetString(rs, X_PA_DashboardContent.COLUMNNAME_Name));

                var description = GetString(rs, X_PA_DashboardContent.COLUMNNAME_Description);
                if (description is not null)
                {
                    panel.setTooltiptext(description);
                }

                var collapsible = GetString(rs, X_PA_DashboardContent.COLUMNNAME_IsCollapsible);
                panel.setCollapsible(collapsible == "Y");
                panel.setBorder("normal");
                portalchildren.appendChild(panel);
                var content = new Panelchildren();
                panel.appendChild(content);
                var panelEmpty = true;

                //  HTML content.
                var htmlContent = GetString(rs, X_PA_DashboardContent.COLUMNNAME_HTML);
                if (htmlContent is not null)
                {
                    var result = new StringBuilder("<html><head>");
                    //  Java reads the PAPanel.css classpath resource into the head (the port embeds its text and wraps
                    //  it in a style element as DefaultDesktop does).
                    result.Append("<style type=\"text/css\">").Append(PAPANEL_CSS).Append("</style>");
                    result.Append("</head><body><div class=\"content\">\n");
                    result.Append(stripHtml(htmlContent, false) + "<br>\n");
                    result.Append("</div>\n</body>\n</html>\n</html>");

                    var html = new Html(result.ToString());
                    content.appendChild(html);
                    panelEmpty = false;
                }

                //  Window.
                var adWindowId = GetInt(rs, X_PA_DashboardContent.COLUMNNAME_AD_Window_ID);
                if (adWindowId > 0)
                {
                    var adMenuId = GetInt(rs, X_AD_Menu.COLUMNNAME_AD_Menu_ID);
                    var btn = new Component.ToolBarButton(adMenuId.ToString(CultureInfo.InvariantCulture));
                    var menu = new MMenu(Env.GetCtx(), adMenuId, null);
                    btn.setLabel(menu.Name);
                    btn.addEventListener("onClick", this);
                    content.appendChild(btn);
                    panelEmpty = false;
                }

                //  Goal.
                var paGoalId = GetInt(rs, X_PA_DashboardContent.COLUMNNAME_PA_Goal_ID);
                if (paGoalId > 0)
                {
                    var goalDisplay = GetString(rs, X_PA_DashboardContent.COLUMNNAME_GoalDisplay);
                    var goal = new MGoal(Env.GetCtx(), paGoalId, null);
                    var graph = new WGraph(goal, 55, false, true,
                        !GOALDISPLAY_Chart.Equals(goalDisplay), GOALDISPLAY_Chart.Equals(goalDisplay));
                    content.appendChild(graph);
                    panelEmpty = false;
                }

                //  ZUL file url.
                var url = GetString(rs, X_PA_DashboardContent.COLUMNNAME_ZulFilePath);
                if (url is not null)
                {
                    //  Java: Component component = Executions.createComponents(url, content, null) and, for a
                    //  DashboardPanel with children, content.appendChild + dashboardRunnable.add; any other component
                    //  is appended. The port has no ZUL interpreter (the known activities/views/favourites ZUL entries
                    //  are excluded by the query above).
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

    /// <summary>Java <c>onEvent(Event event)</c>: the window/menu link click and the favourites drag-and-drop.</summary>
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
                    menuId = int.Parse(btn.getName() ?? "0", CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    //  Java catches and leaves menuId 0.
                }

                if (menuId > 0)
                {
                    onMenuSelected(menuId);
                }
            }
        }
        else if (eventName == "onDrop")
        {
            if (evt is DropEvent de && de.getDragged() is Component.Treerow treerow)
            {
                var treeitem = treerow.getParent();
                if (treeitem is not null)
                {
                    favPanel?.addItem(treeitem);
                }
            }
        }
    }

    /// <summary>Java <c>onServerPush(ServerPushTemplate template)</c>: reads the activity counts and calls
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
            //  Java: portalLayout.getDesktop().enableServerPush(false); portalLayout = null; - no ZK Desktop.
            portalLayout = null;
        }
    }

    /// <summary>Java <c>updateUI()</c>: refreshes the Activities accordion label/tooltip with the counts.</summary>
    public void updateUI()
    {
        var total = noOfNotice + noOfRequest + noOfWorkflow;
        navigationPanel?.setLabel(2, "Activities (" + total + ")");
        navigationPanel?.setTooltiptext(2, Msg.Translate(Env.GetCtx(), "AD_Note_ID") + " : " + noOfNotice
            + ", " + Msg.Translate(Env.GetCtx(), "R_Request_ID") + " : " + noOfRequest
            + ", " + Msg.GetMsg(Env.GetCtx(), "WorkflowActivities") + " : " + noOfWorkflow);
    }

    /// <summary>Java <c>autoHideMenu()</c>: the ZK client script is not sent; the request is recorded.</summary>
    private void autoHideMenu()
    {
        if (layout?.getWest() is Component.West west && west.isCollapsible() && !west.isOpen())
        {
            autoHideMenuRequested = true;
        }
    }

    /// <summary>Java <c>openWindow(int windowId)</c>: autoHideMenu + super.openWindow.</summary>
    public override object? openWindow(int windowId)
    {
        autoHideMenu();
        return base.openWindow(windowId);
    }

    /// <summary>Java <c>openForm(int formId)</c>: autoHideMenu + super.openForm.</summary>
    public override object? openForm(int formId)
    {
        autoHideMenu();
        return base.openForm(formId);
    }

    /// <summary>Java <c>openBrowse(int AD_Browse_ID, Boolean isSOTrx)</c>: autoHideMenu + super.openBrowse.</summary>
    public override object? openBrowse(int browseId, bool? isSOTrx)
    {
        autoHideMenu();
        return base.openBrowse(browseId, isSOTrx);
    }

    /// <summary>Java <c>openProcessDialog(int processId, boolean soTrx)</c>: autoHideMenu + super.openProcessDialog.
    /// </summary>
    public override object? openProcessDialog(int processId, bool soTrx)
    {
        autoHideMenu();
        return base.openProcessDialog(processId, soTrx);
    }

    /// <summary>Java <c>openTask(int taskId)</c>: autoHideMenu + super.openTask.</summary>
    public override void openTask(int taskId)
    {
        autoHideMenu();
        base.openTask(taskId);
    }

    /// <summary>Java <c>openWorkflow(int workflowID)</c>: autoHideMenu + super.openWorkflow.</summary>
    public override void openWorkflow(int workflowId)
    {
        autoHideMenu();
        base.openWorkflow(workflowId);
    }

    /// <summary>Reads an integer column of the dashboard content row (null-safe).</summary>
    private static int GetInt(DbDataReader rs, string column)
    {
        var ordinal = rs.GetOrdinal(column);
        return rs.IsDBNull(ordinal) ? 0 : Convert.ToInt32(rs.GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a string column of the dashboard content row (null-safe).</summary>
    private static string? GetString(DbDataReader rs, string column)
    {
        var ordinal = rs.GetOrdinal(column);
        return rs.IsDBNull(ordinal) ? null : rs.GetValue(ordinal)?.ToString();
    }

    /// <summary>Java anonymous West <c>onOpen</c> event listener: stores the collapsed state in the user preference.
    /// </summary>
    private sealed class WestOpenListener
    {
        private readonly NavBarDesktop desktop;

        public WestOpenListener(NavBarDesktop desktop) => this.desktop = desktop;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(OpenEvent evt)
        {
            var pref = SessionManager.getUserPreference() ?? new UserPreference();
            pref.setProperty(UserPreference.P_MENU_COLLAPSED, !evt.isOpen());
            pref.savePreference();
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
    }
}
