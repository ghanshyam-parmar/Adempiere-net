using System.Text;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Apps.Graph;

/// <summary>
/// HTML dashboard of the performance-analysis tab: the home page of the dashboard contents, the logo header and the
/// performance page, plus the hyperlink handling for window/zoom targets and the refresh context menu. Port of
/// <c>org.adempiere.apps.graph.HtmlDashboard</c> (455 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Absent dependency — <c>javax.swing.text.html</c>/<c>HTMLEditorKit</c>.</b> Java shows the pages in a
/// <c>JEditorPane</c> whose content type is <c>text/html</c> and registers <c>FCHtmlEditorKit</c> for that content type, so
/// Swing renders the HTML (tables, anchors, images) and raises <c>HyperlinkEvent</c>s for the links. The ported
/// <see cref="CTextPane"/> wraps a <see cref="RichTextBox"/>, which renders RTF/plain text and <b>not</b> HTML — the same
/// substitution the ported <c>MiniBrowser</c> and <c>VTextLong</c> make and document. Consequently the pages produced by
/// <see cref="CreateHtml(PageType)"/> are displayed as their <b>raw HTML text</b> (tags visible), and:</para>
/// <list type="bullet">
/// <item><description>the CSS block is not read: Java loads <c>org/compiere/images/PAPanel.css</c> from the class path and
/// inlines it; the port ships no such resource and the pane has no CSS engine, so the <c>&lt;style&gt;</c> element is
/// omitted (the markup that remains is otherwise identical);</description></item>
/// <item><description><c>HyperlinkListener</c>/<c>HyperlinkEvent</c> are replaced by
/// <see cref="HyperlinkUpdate(string?)"/> driven by <see cref="RichTextBox.LinkClicked"/> with URL auto-detection: plain
/// URLs in the raw text are clickable, the HTML <c>href</c> anchors are not (they are text, not links);</description></item>
/// <item><description><c>JEditorPane.registerEditorKitForContentType(…, FCHtmlEditorKit)</c> has no counterpart — see the
/// ported <see cref="FCHtmlEditorKit"/>, whose portable half is the <c>"res:"</c> image lookup.</description></item>
/// </list>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JEditorPane</c> → <see cref="CTextPane"/>
/// (<c>setText</c>/<c>setEditable(false)</c>/<c>setCaretPosition</c>/<c>setBackground</c> map to the ported pane's own
/// members); <c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>;
/// <c>CMenuItem</c> → the ported <see cref="CMenuItem"/>; <c>Dimension</c> → <see cref="Size"/>.</item>
/// <item>The Java <c>URL</c> type → the port keeps the URL as a <see cref="string"/> and parses its path/fragment with
/// <see cref="GetPath(string?)"/>/<see cref="GetReference(string?)"/> (the pages use the pseudo URLs
/// <c>http:///local/home</c>, <c>http:///local/logo</c>, <c>http:///local/performance</c>, <c>http:///window/node#n</c>
/// and <c>http:///window/zoom#n</c>, which <see cref="Uri"/> cannot parse because they have no host). A malformed URL is
/// reported through the logger exactly where Java caught <c>MalformedURLException</c>.</item>
/// <item><c>HyperlinkListener</c> → <see cref="HyperlinkUpdate(string?)"/>; <c>SwingUtilities.invokeLater</c> →
/// <see cref="Control.BeginInvoke(Delegate)"/>; <c>java.io.InputStreamReader</c>/<c>BufferedReader</c> are not needed
/// (the CSS read is the gap above).</item>
/// <item><c>AWindow(GraphicsConfiguration)</c> → the ported <see cref="AWindow"/> constructor (no graphics configuration);
/// <c>AEnv.addToWindowManager</c>/<c>showMaximized</c>/<c>showCenterScreen</c> → the ported <see cref="AEnv"/> members,
/// which keep Java's <c>Ini.P_OPEN_WINDOW_MAXIMIZED</c> choice.</item>
/// <item><c>AEnv.zoom(MQuery)</c> → <see cref="Zoom(MQuery?)"/>, a local behaviour-verbatim copy (the ported
/// <see cref="AEnv"/> has no query-aware zoom — the same gap the ported <c>VChart</c> and <c>Graph</c> document). Java's
/// <c>DB.isSOTrx</c> switch between <c>AD_Window_ID</c> and <c>PO_Window_ID</c> is not reproduced because the port has no
/// <c>DB.isSOTrx</c>; the <c>AD_Window_ID</c> is always used.</item>
/// <item><c>MQuery</c>/<c>MRole</c>/<c>MMeasureCalc</c>/<c>MDashboardContent</c>/<c>MAchievement</c> and the generated
/// models are the ported classes. Java's inline query ladder inside <c>goalsDetail</c> is delegated to the already-ported
/// <see cref="GraphColumn.GetMQuery"/> — the same branch order and the same two documented gaps (project/request types) —
/// so no second copy of it exists.</item>
/// <item><c>java.util.Enumeration</c> switch on <c>PAGE_TYPE</c> → the nested <see cref="PageType"/> enum (kept, because
/// Java's <c>default</c> branch logs an unknown page and the enum makes the same branches explicit).</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/>; the Java <c>PageLoader</c> nested class is ported as
/// <see cref="PageLoader"/> with the same fields and the same restore-the-cursor flow.</item>
/// </list>
/// <para><b>Java bugs reproduced:</b> the one-argument constructor <c>HtmlDashboard(String)</c> builds a second dashboard and
/// throws it away (Java line 105: <c>new HtmlDashboard(url, null, true);</c> without <c>this</c>) — reproduced. In
/// <c>goalsDetail</c> the <c>k &gt; 0</c> branch opens a <c>&lt;tr&gt;</c> after the previous row emitted its own cells;
/// the markup is generated exactly as Java generates it.</para>
/// <para><b>Null handling (normalised, reported):</b> Java would throw a <c>NullPointerException</c> for a goal without a
/// measure and for a null colour-schema description inside the home page; the port skips such a goal / renders an empty
/// string instead so that one bad dashboard row cannot blank the whole page. The zoom list is created on demand where Java
/// relied on the home page having run first. A <see langword="null"/> URL loads the home page (Java's <c>new URL(null)</c>
/// reported a malformed URL instead).</para>
/// </remarks>
public class HtmlDashboard : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 8125801717324723271L;

    /// <summary>Minimum panel size (Java <c>paneldimensionMin</c>).</summary>
    private static readonly Size PanelDimensionMin = new(80, 80);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(HtmlDashboard));

    /// <summary>The pages of the dashboard (Java <c>PAGE_TYPE</c>).</summary>
    private enum PageType
    {
        /// <summary>The home page (Java <c>PAGE_HOME</c>).</summary>
        PageHome,

        /// <summary>The performance page (Java <c>PAGE_PERFORMANCE</c>; unhandled in Java as well).</summary>
        PagePerformance,

        /// <summary>The logo header (Java <c>PAGE_LOGO</c>).</summary>
        PageLogo,
    }

    /// <summary>The HTML pane (Java <c>html</c>).</summary>
    private readonly CTextPane m_html = new();

    /// <summary>The goals of the dashboard, or <see langword="null"/> (Java <c>m_goals</c>).</summary>
    private MGoal[]? m_goals;

    /// <summary>Context menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip m_popupMenu = new();

    /// <summary>Refresh menu item (Java <c>mRefresh</c>).</summary>
    private readonly CMenuItem m_refresh = CreateRefreshItem();

    /// <summary>The last loaded URL, or <see langword="null"/> (Java <c>lastUrl</c>).</summary>
    private string? m_lastUrl;

    /// <summary>Zoom queries of the home page (Java <c>queryZoom</c>).</summary>
    private List<MQuery>? m_queryZoom;

    /// <summary>Creates a dashboard (Java <c>HtmlDashboard(String, MGoal[], boolean)</c>).</summary>
    /// <param name="url">The page URL.</param>
    /// <param name="goals">The goals shown on the home page, or <see langword="null"/>.</param>
    /// <param name="scrolling">Whether the pane scrolls in both directions.</param>
    public HtmlDashboard(string? url, MGoal[]? goals, bool scrolling)
        : base()
    {
        //	+param VTreePanel treePanel, ... (commented out in Java as well)
        Name = "test title";
        m_goals = goals;
        //	Java: JEditorPane.registerEditorKitForContentType("text/html", FCHtmlEditorKit) - no HTML kit/renderer in the
        //	port (see the type remarks).
        m_html.SetContentType("text/html");
        m_html.SetEditable(false);
        HtmlUpdate(url);
        CScrollPane scrollPane;
        if (scrolling)
        {
            scrollPane = new CScrollPane(m_html);
        }
        else
        {
            scrollPane = new CScrollPane(m_html,
                CScrollPane.VERTICAL_SCROLLBAR_NEVER, CScrollPane.HORIZONTAL_SCROLLBAR_NEVER);
        }

        Controls.Add(scrollPane);
        scrollPane.Dock = DockStyle.Fill;
        MinimumSize = PanelDimensionMin;
        MouseUp += (_, e) => MouseClicked(e);
        //	Java: html.addHyperlinkListener(this); the port uses the rich-text pane's link detection (see the remarks).
        var richTextBox = m_html.GetTextPane();
        richTextBox.DetectUrls = true;
        richTextBox.LinkClicked += (_, e) => HyperlinkUpdate(e.LinkText);
        m_refresh.Click += (_, _) => ActionPerformed(EventArgs.Empty);
        m_popupMenu.Items.Add(m_refresh);
        richTextBox.MouseUp += (_, e) => MouseClicked(e);
        //	Java: html.setBackground(getBackground()). A WinForms rich-text control cannot paint a transparent background,
        //	so the transparent (still unparented) panel colour is not forwarded (documented normalisation).
        var background = BackColor;
        if (!background.Equals(Color.Transparent))
        {
            m_html.BackColor = background;
        }
    }

    /// <summary>
    /// Creates a dashboard with a URL (Java <c>HtmlDashboard(String)</c>).
    /// </summary>
    /// <param name="url">The page URL.</param>
    /// <remarks>Java's body is <c>new HtmlDashboard(url, null, true);</c> — it builds a second dashboard and discards it,
    /// which this port reproduces (see the type remarks); the object created by this constructor therefore has no page
    /// loaded, exactly as in Java.</remarks>
    public HtmlDashboard(string? url)
    {
        _ = new HtmlDashboard(url, null, true);
    }

    /// <summary>
    /// Handles a hyperlink activation (Java <c>hyperlinkUpdate</c>).
    /// </summary>
    /// <param name="url">The activated URL, or <see langword="null"/>.</param>
    /// <remarks>Java acts only on <c>HyperlinkEvent.EventType.ACTIVATED</c>; the rich-text <see cref="RichTextBox.LinkClicked"/>
    /// event the port wires is already the activated case.</remarks>
    public void HyperlinkUpdate(string? url)
    {
        if (!string.IsNullOrEmpty(url))
        {
            HtmlUpdate(url);
        }
    }

    /// <summary>Handles a mouse click: a right click opens the context menu (Java <c>mouseClicked</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MouseClicked(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            m_popupMenu.Show(this, e.X, e.Y);
        }
    }

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseEntered</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MouseEntered(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseExited</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MouseExited(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mousePressed</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MousePressed(MouseEventArgs e) => _ = e;

    /// <summary>Empty mouse listener, as in Java (Java <c>mouseReleased</c>).</summary>
    /// <param name="e">The mouse event.</param>
    public void MouseReleased(MouseEventArgs e) => _ = e;

    /// <summary>
    /// Action listener: refreshes every goal and reloads the last page (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="e">The event (Java compared its source with the refresh item; the port calls this from that item
    /// only, so the comparison is implicit).</param>
    public void ActionPerformed(EventArgs e)
    {
        _ = e;
        if (m_goals is not null)
        {
            foreach (var goal in m_goals)
            {
                goal.UpdateGoal(true);
            }
        }

        HtmlUpdate(m_lastUrl);
        var parent = Parent;
        parent?.Invalidate();
        Invalidate();
        if (parent is not null)
        {
            parent.Refresh();
        }
        else
        {
            Refresh();
        }
    }

    /// <summary>
    /// Builds the HTML of a dashboard page (Java <c>createHTML(PAGE_TYPE)</c>).
    /// </summary>
    /// <param name="requestPage">The requested page.</param>
    /// <returns>The page markup.</returns>
    /// <remarks>The CSS block Java reads from the class path is omitted (see the type remarks); everything else is generated
    /// with Java's string concatenation, including the dashboard-content loop of the home page.</remarks>
    private string CreateHtml(PageType requestPage)
    {
        var result = "<html><head>";

        //	READ CSS - Java attached org/compiere/images/PAPanel.css from the class path; the port ships no such resource
        //	and the ported text pane has no CSS engine (documented in the type remarks).

        switch (requestPage)
        {
            case PageType.PageLogo:
                result += "</head><body class=\"header\">"
                          + "<table width=\"100%\"><tr><td>"
                          + "<img src=\"res:org/compiere/images/logo_ad.png\">"
                          + "</td><td></td><td width=\"290\">"
                          //	+ "<img src=\"res:at/freecom/apps/images/logo_fc.png\">"
                          + "</td></tr></table>"
                          + "</body></html>";
                break;
            case PageType.PageHome: //	**************************************************************
                result += //	"<link rel=\"stylesheet\" type=\"text/css\" href=\"file:///c:/standard.css\"/>"
                    "</head><body><div class=\"content\">\n";
                m_queryZoom = [];
                try
                {
                    foreach (var dashboardContent in MDashboardContent.GetForSession())
                    {
                        //	Java: Util.isEmpty(dp.getZulFilePath(), true). Fully qualified because the file's own namespace
                        //	tree contains an Adempiere.Util namespace that would otherwise hide the Compiere.Util class.
                        if (!global::Compiere.Util.Util.IsEmpty(dashboardContent.ZulFilePath, true))
                        {
                            continue;
                        }

                        //
                        var appendToHome = dashboardContent.HTML;
                        if (appendToHome is not null)
                        {
                            if (dashboardContent.Description is not null)
                            {
                                result += "<H2>" + dashboardContent.Description + "</H2>\n";
                            }

                            result += StripHtml(appendToHome, false) + "<br>\n";
                        }

                        if (dashboardContent.GetAD_Menu_ID() > 0)
                        {
                            //	fcsku 3.7.07: the AD_Window_ID is used, not the AD_Menu_ID.
                            result += "<a class=\"hrefNode\" href=\"http:///window/node#"
                                      + dashboardContent.AD_Window_ID
                                      + "\">"
                                      + dashboardContent.Description
                                      + "</a><br>\n";
                        }

                        result += "<br>\n";
                        //	result += "table id: " + rs.getInt("AD_TABLE_ID");
                        if (dashboardContent.PA_Goal_ID > 0)
                        {
                            result += GoalsDetail(dashboardContent.PA_Goal_ID);
                        }
                    }
                }
                catch (Exception exception)
                {
                    Log.Log(LogLevel.Severe, exception.Message, exception);
                }

                result += "<br><br><br>\n"
                          + "</div>\n</body>\n</html>\n";
                break;
            default: //	**************************************************************
                Log.Warning("Unknown option - " + requestPage);
                break;
        }

        return result;
    }

    /// <summary>
    /// Builds the goal detail table of the home page (Java <c>goalsDetail(int)</c>).
    /// </summary>
    /// <param name="adTableId">The id Java compares with <c>PA_Goal_ID</c> (the Java parameter keeps the name
    /// <c>AD_Table_ID</c>).</param>
    /// <returns>The table markup, or the empty string.</returns>
    private string GoalsDetail(int adTableId)   //	TODO link to goals
    {
        var output = new StringBuilder();
        if (m_goals is null)
        {
            return string.Empty;
        }

        var queryZoom = m_queryZoom ??= [];
        foreach (var goal in m_goals)
        {
            var measure = goal.GetMeasure();
            if (measure is null)
            {
                //	Java: MMeasureCalc.get(ctx, m_goals[i].getMeasure().getPA_MeasureCalc_ID()) - a null measure throws
                //	there; the port skips the goal (normalised, see the type remarks).
                Log.Fine("Goal without measure skipped - " + goal);
                continue;
            }

            //	Documented gap: Java's inline branch ladder is the ported GraphColumn.GetMQuery.
            if (adTableId != goal.PA_Goal_ID)    //	mc.getAD_Table_ID())
            {
                continue;
            }

            output.Append("<table class=\"dataGrid\"><tr>\n<th colspan=\"3\" class=\"label\"><b>")
                .Append(goal.Name).Append("</b></th></tr>\n");
            output.Append("<tr><td class=\"label\">Target</td><td colspan=\"2\" class=\"tdcontent\">")
                .Append(goal.MeasureTarget).Append("</td></tr>\n");
            output.Append("<tr><td class=\"label\">Actual</td><td colspan=\"2\" class=\"tdcontent\">")
                .Append(goal.MeasureActual).Append("</td></tr>\n");
            //	if (mc.getTableName()!=null) output += "table: " + mc.getAD_Table_ID() + "<br>\n";
            var barPanel = new Graph(goal);
            var graphColumns = barPanel.GetGraphColumnList();
            output.Append("<tr><td rowspan=\"").Append(graphColumns.Length)
                .Append("\" class=\"label\" valign=\"top\">").Append(goal.GetXAxisText()).Append("</td>\n");
            for (var k = 0; k < graphColumns.Length; k++)
            {
                var graphColumn = graphColumns[k];
                if (k > 0)
                {
                    output.Append("<tr>");
                }

                var query = graphColumn.GetMQuery(goal);
                output.Append("<td class=\"tdcontent\">").Append(graphColumn.GetLabel())
                    .Append("</td><td  class=\"tdcontent\">");
                if (query is not null)
                {
                    output.Append("<a class=\"hrefZoom\" href=\"http:///window/zoom#")
                        .Append(queryZoom.Count)
                        .Append("\">")
                        .Append(graphColumn.GetValue())
                        .Append("</a><br>\n");
                    queryZoom.Add(query);
                }
                else
                {
                    Log.Info("Nothing to zoom to - " + graphColumn);
                    output.Append(graphColumn.GetValue());
                }

                output.Append("</td></tr>");
            }

            output.Append("</tr>")
                .Append("<tr><td colspan=\"3\">")
                .Append(goal.Description)
                .Append("<br>")
                .Append(StripHtml(goal.GetColorSchema().Description, true))
                .Append("</td></tr>")
                .Append("</table>\n");
        }

        return output.ToString();
    }

    /// <summary>Strips the document tags from a fragment (Java <c>stripHtml</c>).</summary>
    /// <param name="htmlString">The fragment.</param>
    /// <param name="all">Whether the remaining markup characters are escaped as well.</param>
    /// <returns>The stripped text.</returns>
    private static string StripHtml(string? htmlString, bool all)
    {
        if (htmlString is null)
        {
            //	Java would throw a NullPointerException (normalised, see the type remarks).
            return string.Empty;
        }

        var result = htmlString
            .Replace("<html>", "")
            .Replace("</html>", "")
            .Replace("<body>", "")
            .Replace("</body>", "")
            .Replace("<head>", "")
            .Replace("</head>", "");

        if (all)
        {
            result = result
                .Replace(">", "&gt;")
                .Replace("<", "&lt;");
        }

        return result;
    }

    /// <summary>Loads a URL, reporting the parse error Java caught as <c>MalformedURLException</c>.</summary>
    /// <param name="url">The URL, or <see langword="null"/>.</param>
    private void HtmlUpdate(string? url)
    {
        try
        {
            HtmlUpdateUrl(url);
        }
        catch (Exception exception) when (exception is FormatException or UriFormatException)
        {
            Log.Warning("Malformed URL: " + exception.Message);
        }
    }

    /// <summary>Dispatches a URL to the matching page/window action (Java <c>htmlUpdate(URL)</c>).</summary>
    /// <param name="url">The URL, or <see langword="null"/>.</param>
    private void HtmlUpdateUrl(string? url)
    {
        var path = GetPath(url);
        if (url is null || path == "/local/home")
        {
            m_html.SetText(CreateHtml(PageType.PageHome));
            m_html.SetCaretPosition(0);
            m_lastUrl = url;
        }
        else if (path == "/local/logo")
        {
            m_html.SetText(CreateHtml(PageType.PageLogo));
            m_html.SetCaretPosition(0);
            m_lastUrl = url;
        }
        else if (path == "/local/performance")
        {
            m_html.SetText(CreateHtml(PageType.PagePerformance));
        }
        else if (path == "/window/node")
        {
            var adWindowId = int.Parse(GetReference(url));
            var frame = new AWindow();
            if (!frame.InitWindow(adWindowId, null))  //	MQuery.getEqualQuery(TableName + "_ID", Record_ID)
            {
                return;
            }

            AEnv.AddToWindowManager(frame);
            if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
            {
                AEnv.ShowMaximized(frame);
            }
            else
            {
                AEnv.ShowCenterScreen(frame);
            }

            m_html.Cursor = Cursors.Default;
        }
        else if (path == "/window/zoom")
        {
            var index = int.Parse(GetReference(url));
            var queryZoom = m_queryZoom;
            if (queryZoom is not null && index >= 0 && index < queryZoom.Count)
            {
                m_html.Cursor = Cursors.WaitCursor;
                Zoom(queryZoom[index]);
                m_html.Cursor = Cursors.Default;
            }
        }
        else if (url is not null)
        {
            //	Load some cursors.
            var cursor = m_html.Cursor;
            m_html.Cursor = Cursors.WaitCursor;
            var loader = new PageLoader(m_html, url, cursor);
            if (IsHandleCreated)
            {
                BeginInvoke(new Action(loader.Run));
            }
            else
            {
                loader.Run();
            }

            m_lastUrl = url;
        }
    }

    /// <summary>Gets the path of a dashboard URL (Java <c>URL.getPath()</c>).</summary>
    /// <param name="url">The URL, or <see langword="null"/>.</param>
    /// <returns>The path, for example <c>/local/home</c>.</returns>
    private static string GetPath(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return string.Empty;
        }

        var value = url;
        var fragment = value.IndexOf('#');
        if (fragment >= 0)
        {
            value = value[..fragment];
        }

        var scheme = value.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0)
        {
            value = value[(scheme + 3)..];
        }

        var slash = value.IndexOf('/');
        return slash >= 0 ? value[slash..] : string.Empty;
    }

    /// <summary>Gets the fragment of a dashboard URL (Java <c>URL.getRef()</c>).</summary>
    /// <param name="url">The URL, or <see langword="null"/>.</param>
    /// <returns>The fragment, or the empty string.</returns>
    private static string GetReference(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return string.Empty;
        }

        var fragment = url.IndexOf('#');
        return fragment >= 0 ? url[(fragment + 1)..] : string.Empty;
    }

    /// <summary>
    /// Loads the text of a URL — the substitute for <c>JEditorPane.setPage(URL)</c> (there is no HTML renderer, see the type
    /// remarks).
    /// </summary>
    /// <param name="url">The URL.</param>
    /// <returns>The raw text of the resource.</returns>
    private static string LoadText(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.IsFile)
        {
            return File.ReadAllText(uri.LocalPath);
        }

        using var client = new System.Net.Http.HttpClient();
        return client.GetStringAsync(url).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Zoom to a query — the local port of Java's <c>AEnv.zoom(MQuery)</c> (the ported <see cref="AEnv"/> has no query-aware
    /// zoom).
    /// </summary>
    /// <param name="query">The query.</param>
    /// <remarks>Java reads <c>AD_Table.AD_Window_ID</c>/<c>PO_Window_ID</c> for the query's table name, switches to the
    /// <c>PO_Window_ID</c> when the document is not an SO transaction (<c>DB.isSOTrx</c>, not ported) and opens
    /// <c>AWindow</c> with the query. The port keeps everything but that switch (see the type remarks).</remarks>
    private static void Zoom(MQuery? query)
    {
        var tableName = query?.GetTableName();
        if (string.IsNullOrEmpty(tableName))
        {
            return;
        }

        var adWindowId = DB.GetSQLValue(null, "SELECT AD_Window_ID FROM AD_Table WHERE TableName=?", tableName);
        //	Java: AEnv.zoom(MQuery) also reads PO_Window_ID and DB.isSOTrx; neither is available in the port.
        if (adWindowId == 0)
        {
            return; //	Nothing to zoom to
        }

        Log.Config(query + " (AD_Window_ID=" + adWindowId + ")");
        var frame = new AWindow();
        if (!frame.InitWindow(adWindowId, query))
        {
            return;
        }

        AEnv.AddToWindowManager(frame);
        if (Ini.IsPropertyBool(Ini.P_OPEN_WINDOW_MAXIMIZED))
        {
            AEnv.ShowMaximized(frame);
        }
        else
        {
            AEnv.ShowCenterScreen(frame);
        }
    }

    /// <summary>Creates the refresh menu item (Java's field initialiser).</summary>
    /// <returns>The menu item.</returns>
    private static CMenuItem CreateRefreshItem()
    {
        var text = Msg.GetMsg(Env.GetCtx(), "Refresh");
        var icon = AIcon.GetIcon(AIcon.Refresh);
        //	Java: new CMenuItem(Msg.getMsg(...), Env.getImageIcon("Refresh16.gif")); the port ships no GIF icons.
        return icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
    }

    /// <summary>
    /// Asynchronous page loader (Java nested class <c>PageLoader</c>).
    /// </summary>
    /// <remarks>Java loaded the URL with <c>html.setPage(url)</c> on the event thread and restored the cursor in a second
    /// pass (<c>url = null; SwingUtilities.invokeLater(this)</c>). The port loads the raw text (there is no HTML renderer),
    /// restores the previous text on failure and keeps the same two-pass cursor restoration.</remarks>
    private sealed class PageLoader
    {
        /// <summary>The pane to load into (Java <c>html</c>).</summary>
        private readonly CTextPane m_html;

        /// <summary>The URL to load, or <see langword="null"/> on the restore pass (Java <c>url</c>).</summary>
        private string? m_url;

        /// <summary>The cursor to restore (Java <c>cursor</c>).</summary>
        private readonly Cursor m_cursor;

        /// <summary>Creates a loader (Java <c>PageLoader(JEditorPane, URL, Cursor)</c>).</summary>
        /// <param name="html">The pane.</param>
        /// <param name="url">The URL.</param>
        /// <param name="cursor">The cursor to restore.</param>
        public PageLoader(CTextPane html, string url, Cursor cursor)
        {
            m_html = html;
            m_url = url;
            m_cursor = cursor;
        }

        /// <summary>Loads the page and restores the cursor (Java <c>run</c>).</summary>
        public void Run()
        {
            if (m_url is null)
            {
                //	Restore the original cursor.
                m_html.Cursor = m_cursor;
                //	Java: the parent is repainted after the deferred validation.
                m_html.Parent?.Refresh();
                return;
            }

            try
            {
                m_html.SetText(LoadText(m_url));
            }
            catch (Exception exception)
            {
                //	Java restored the previous document on IOException; the pane keeps its text here (same effect).
                Log.Warning("Page load failed - " + m_url + ": " + exception.Message);
            }
            finally
            {
                //	Schedule the cursor restore after the paint, exactly as Java does.
                m_url = null;
                if (!m_html.IsDisposed && m_html.IsHandleCreated)
                {
                    m_html.BeginInvoke(new Action(Run));
                }
                else
                {
                    Run();
                }
            }
        }
    }
}
