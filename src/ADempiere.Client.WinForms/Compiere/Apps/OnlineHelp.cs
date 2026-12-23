using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Online help browser: loads an HTML help page asynchronously, follows hyperlinks and reports load errors, plus the static
/// registry of the online help pages by <c>AD_Window_ID</c>. Port of <c>org.compiere.apps.OnlineHelp</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JEditorPane</c> → the ported <see cref="CTextPane"/> (a rich text box). <b>The ported pane has no HTML renderer</b>:
/// there is no <c>HTMLEditorKit</c>/<c>HTMLDocument</c> in the port, so a loaded page is shown as <b>plain text</b> produced by
/// <see cref="HtmlToText"/> (tags removed, the basic entities decoded). Links are not rendered as links; the rich text box
/// detects the URLs it shows (<see cref="RichTextBox.DetectUrls"/>) and reports a click through
/// <see cref="HyperlinkUpdate"/>. Layout, styles, images, frames and anchors are therefore not reproduced — this is the
/// documented gap of this class (the <c>Help</c> window inherits it).</item>
/// <item><c>setContentType("text/html")</c> → <see cref="CTextPane.SetContentType"/> (the ported pane stores the content type;
/// it has no parser to switch). <c>setEditable(false)</c> → <see cref="CTextPane.SetEditable"/>;
/// <c>setCaretPosition(0)</c> → <see cref="CTextPane.SetCaretPosition"/>.</item>
/// <item><c>HyperlinkListener</c>/<c>HyperlinkEvent</c>: the port declares the nested <see cref="HyperlinkEvent"/> (Java's
/// <c>javax.swing.event.HyperlinkEvent</c> subset: event type, description and URL) and
/// <see cref="HyperlinkUpdate(HyperlinkEvent)"/> keeps the Java body. <c>HTMLFrameHyperlinkEvent</c> and
/// <c>HTMLDocument.processHTMLFrameHyperlinkEvent</c> have no counterpart (the text pane has no frames) and are documented in
/// the method. <c>scrollToReference</c> (the <c>#anchor</c> case) has no counterpart either: the text pane cannot scroll to an
/// HTML anchor; the method reports the gap and leaves the view alone.</item>
/// <item><c>java.net.URL</c> → <see cref="Uri"/>; <c>URLConnection</c>/<c>InputStream</c>/<c>InputStreamReader</c> →
/// <see cref="HttpClient.GetStringAsync(Uri)"/>; <c>Thread</c>/<c>Runnable</c> for the asynchronous page load → a background
/// <see cref="Thread"/> as in Java, with the pane update marshalled through <see cref="Control.Invoke(Delegate)"/> (WinForms
/// controls are thread-affine).</item>
/// <item><c>Env.startBrowser(url)</c> is not declared by the ported <see cref="Env"/>; <see cref="OpenInDefaultBrowser"/> uses
/// <see cref="System.Diagnostics.Process"/> + <see cref="System.Diagnostics.ProcessStartInfo.UseShellExecute"/> — the same
/// substitution <c>AEnv.Menus.StartBrowser</c>/<c>ALogin.OpenBrowser</c> document.</item>
/// <item><c>HashMap&lt;String,String&gt;</c> → <see cref="Dictionary{TKey,TValue}"/>; the static initialiser that starts the
/// <c>Worker</c> → a static constructor.</item>
/// <item>The Java file also declares the package-private top-level class <c>Worker</c>; the port keeps it in this file as the
/// nested <see cref="Worker"/> (one file per public class, the Java helper included). Its <c>HTMLEditorKit</c>+
/// <c>HTMLDocument</c> anchor scan → an anchor regular expression over the downloaded page (the HTML parser is not ported),
/// which extracts the same <c>target="Online"</c> links; the <c>IgnoreCharsetDirective</c> property and the
/// <c>dumpTags</c> diagnostic helper have no counterpart (the regex needs neither).</item>
/// </list>
/// <para>All Java members are ported: the serial version, the three constructors, <see cref="BASE_URL"/>,
/// <see cref="OpenInDefaultBrowser"/>, <c>hyperlinkUpdate</c>, <c>setText</c>, <c>setPage</c>, <c>loadPage</c>,
/// <c>displayError</c>, <c>s_links</c>, the static initialiser and <c>isAvailable</c>; and the whole <c>Worker</c> helper.
/// </para>
/// </remarks>
public class OnlineHelp : CTextPane
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -7201158578463954623L;

    /// <summary>Base of the online help system (Java <c>BASE_URL</c>).</summary>
    protected static readonly string BASE_URL = "http://wiki.adempiere.net/OnlineLoginHelp";

    /// <summary>Online links: key = <c>AD_Window_ID</c> (as text), value = the help URL (Java <c>s_links</c>).</summary>
    private static readonly Dictionary<string, string> s_links = [];

    /// <summary>Anchor scan of the help index (substitute for the unported <c>HTMLDocument</c> tag iterator).</summary>
    private static readonly Regex s_anchorPattern = new(
        "<a\\s+[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>Reads the <c>href</c> attribute of an anchor.</summary>
    private static readonly Regex s_hrefPattern = new(
        "href\\s*=\\s*\"([^\"]*)\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>Reads the <c>target</c> attribute of an anchor.</summary>
    private static readonly Regex s_targetPattern = new(
        "target\\s*=\\s*\"([^\"]*)\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>Logger (port-only; the Java class has none).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(OnlineHelp));

    /// <summary>Java's <c>static {}</c> initialiser: start reading the available help pages.</summary>
    static OnlineHelp()
    {
        var worker = new Worker(BASE_URL, s_links);
        worker.Start();
    }

    /// <summary>Creates the help browser (Java <c>OnlineHelp()</c>).</summary>
    public OnlineHelp()
    {
        SetEditable(false);
        SetContentType("text/html");
        //	Java: addHyperlinkListener(this) — the rich text box reports a click on a detected URL.
        GetTextPane().DetectUrls = true;
        GetTextPane().LinkClicked += OnLinkClicked;
    }

    /// <summary>Creates the help browser and loads a URL (Java <c>OnlineHelp(String)</c>).</summary>
    /// <param name="url">the URL to load, or <see langword="null"/>/empty.</param>
    public OnlineHelp(string? url)
        : this()
    {
        try
        {
            if (!string.IsNullOrEmpty(url))
            {
                SetPage(new Uri(url));
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("OnlineHelp URL=" + url + " - " + ex.Message);
        }
    }

    /// <summary>Creates the help browser, optionally loading the online base page (Java <c>OnlineHelp(boolean)</c>).</summary>
    /// <param name="loadOnline">whether the online base URL is loaded.</param>
    public OnlineHelp(bool loadOnline)
        : this(loadOnline ? BASE_URL : null)
    {
    }

    /// <summary>Opens the online help in the default browser (Java <c>openInDefaultBrowser</c>).</summary>
    public static void OpenInDefaultBrowser() => StartBrowser(BASE_URL);

    /// <summary>Starts the default browser for a URL (substitute for the unported <c>Env.startBrowser</c>).</summary>
    /// <param name="url">the URL.</param>
    /// <returns><see langword="true"/> when the process was started.</returns>
    private static bool StartBrowser(string url)
    {
        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url)
            {
                UseShellExecute = true,
            });
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning("startBrowser: " + ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Handles a hyperlink event (Java <c>hyperlinkUpdate</c>).
    /// </summary>
    /// <param name="e">the event.</param>
    public void HyperlinkUpdate(HyperlinkEvent e)
    {
        if (e.EventType != HyperlinkEvent.EventType_ACTIVATED)
        {
            return;
        }

        Cursor = Cursors.WaitCursor;
        //
        if (e.Url is null)
        {
            //	Java: scrollToReference(e.getDescription().substring(1)) — an HTML anchor. The ported text pane has no HTML
            //	document and therefore no anchors: the reference is ignored (documented gap).
            Log.Fine("Anchor " + e.Description + " ignored: the ported text pane has no HTML anchors");
        }
        else
        {
            try
            {
                SetPage(e.Url);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Help.hyperlinkUpdate - " + ex.Message);
                DisplayError("Error", e.Url, ex);
            }
        }

        Cursor = Cursors.Default;
    }

    /// <summary>Handles a click on a URL the pane detected (raises <see cref="HyperlinkUpdate"/>).</summary>
    /// <param name="sender">the text box.</param>
    /// <param name="e">the link event.</param>
    private void OnLinkClicked(object? sender, LinkClickedEventArgs e)
    {
        _ = sender;
        if (Uri.TryCreate(e.LinkText, UriKind.Absolute, out var uri))
        {
            HyperlinkUpdate(new HyperlinkEvent(HyperlinkEvent.EventType_ACTIVATED, e.LinkText, uri));
        }
    }

    /// <summary>
    /// Sets the text (Java <c>setText</c>).
    /// </summary>
    /// <param name="text">the text.</param>
    public new void SetText(string? text)
    {
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetInfoBackground();
        base.SetText(text);
        SetCaretPosition(0);	//	scroll to top
    }

    /// <summary>
    /// Loads a page asynchronously (Java <c>setPage(URL)</c>).
    /// </summary>
    /// <param name="url">the URL.</param>
    public void SetPage(Uri url)
    {
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();
        var thread = new Thread(() => LoadPage(url)) { IsBackground = true, Name = "OnlineHelpLoader" };
        thread.Start();
    }

    /// <summary>
    /// Loads a page in the background (Java <c>loadPage</c>).
    /// </summary>
    /// <param name="url">the URL.</param>
    private void LoadPage(Uri url)
    {
        try
        {
            var html = Download(url);
            ShowText(HtmlToText(html));
        }
        catch (Exception ex)
        {
            DisplayError("Error: URL not found", url, ex);
        }
    }

    /// <summary>Downloads a page as text (substitute for <c>super.setPage(URL)</c>).</summary>
    /// <param name="url">the URL.</param>
    /// <returns>the page content.</returns>
    private static string Download(Uri url)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        return client.GetStringAsync(url).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Displays an error message (Java <c>displayError</c>).
    /// </summary>
    /// <param name="header">the header.</param>
    /// <param name="url">the URL or other location information.</param>
    /// <param name="exception">the failure.</param>
    protected void DisplayError(string header, object? url, object? exception)
    {
        var msg = new StringBuilder("<HTML><BODY>");
        msg.Append("<H1>").Append(header).Append("</H1>")
            .Append("<H3>URL=").Append(CultureSafe(url)).Append("</H3>")
            .Append("<H3>Error=").Append(CultureSafe(exception)).Append("</H3>")
            .Append("<p>&copy;&nbsp;Adempiere &nbsp; ")
            .Append("<A HREF=\"").Append(BASE_URL).Append("\">Online Help</A></p>")
            .Append("</BODY></HTML>");
        //	Java sets the text from the loader thread; a WinForms control is thread-affine, so the port marshals it.
        ShowText(msg.ToString());
    }

    /// <summary>
    /// Is online help available (Java <c>isAvailable</c>).
    /// </summary>
    /// <returns><see langword="true"/> when at least one help page was registered.</returns>
    public static bool IsAvailable() => s_links.Count != 0;

    /// <summary>The registered online links (port-only read accessor for the private Java map <c>s_links</c>).</summary>
    /// <returns>a copy of the link map.</returns>
    public static IDictionary<string, string> GetLinks() => new Dictionary<string, string>(s_links, StringComparer.Ordinal);

    /// <summary>Shows text on the UI thread (the pane is thread-affine; Java's <c>setText</c> was called on the EDT).</summary>
    /// <param name="text">the text.</param>
    private void ShowText(string text)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            Invoke(new Action(() => ShowText(text)));
            return;
        }

        if (!IsHandleCreated)
        {
            return;
        }

        SetText(text);
    }

    /// <summary>Renders an object for the error page without depending on its type.</summary>
    /// <param name="value">the value.</param>
    /// <returns>the text.</returns>
    private static string CultureSafe(object? value) => value?.ToString() ?? string.Empty;

    /// <summary>
    /// Converts HTML to plain text (the substitute for the unported HTML renderer).
    /// </summary>
    /// <param name="html">the HTML source.</param>
    /// <returns>the readable text.</returns>
    public static string HtmlToText(string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return string.Empty;
        }

        var text = Regex.Replace(html, "<script.*?</script>", string.Empty,
            RegexOptions.IgnoreCase | RegexOptions.Singleline, TimeSpan.FromSeconds(5));
        text = Regex.Replace(text, "<style.*?</style>", string.Empty,
            RegexOptions.IgnoreCase | RegexOptions.Singleline, TimeSpan.FromSeconds(5));
        //	Block-level tags become line breaks so the text keeps the page's structure.
        text = Regex.Replace(text, "</?(p|div|br|tr|li|h[1-6]|table|ul|ol)[^>]*>", Environment.NewLine,
            RegexOptions.IgnoreCase, TimeSpan.FromSeconds(5));
        text = Regex.Replace(text, "<[^>]+>", string.Empty, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(5));
        text = WebUtility.HtmlDecode(text);
        //	Collapse the runs of blank lines the tag replacement leaves behind.
        text = Regex.Replace(text, "([ \t]*" + Regex.Escape(Environment.NewLine) + "){3,}",
            Environment.NewLine + Environment.NewLine, RegexOptions.None, TimeSpan.FromSeconds(5));
        return text.Trim();
    }

    /// <summary>
    /// The hyperlink event the class reacts to (port of the <c>javax.swing.event.HyperlinkEvent</c> subset the Java class
    /// uses: event type, description and URL).
    /// </summary>
    public sealed class HyperlinkEvent
    {
        /// <summary>The event type "link activated" (Java <c>HyperlinkEvent.EventType.ACTIVATED</c>).</summary>
        public const int EventType_ACTIVATED = 1;

        /// <summary>The event type "link entered" (Java <c>HyperlinkEvent.EventType.ENTERED</c>).</summary>
        public const int EventType_ENTERED = 2;

        /// <summary>The event type "link exited" (Java <c>HyperlinkEvent.EventType.EXITED</c>).</summary>
        public const int EventType_EXITED = 3;

        /// <summary>Creates the event (Java <c>HyperlinkEvent(Object, EventType, String, URL)</c> subclasses).</summary>
        /// <param name="eventType">the event type.</param>
        /// <param name="description">the link description (the anchor <c>#name</c> when the URL is absent).</param>
        /// <param name="url">the URL, or <see langword="null"/> for an anchor reference.</param>
        public HyperlinkEvent(int eventType, string? description, Uri? url)
        {
            EventType = eventType;
            Description = description;
            Url = url;
        }

        /// <summary>The event type (Java <c>getEventType</c>).</summary>
        public int EventType { get; }

        /// <summary>The link description (Java <c>getDescription</c>).</summary>
        public string? Description { get; }

        /// <summary>The URL, or <see langword="null"/> (Java <c>getURL</c>).</summary>
        public Uri? Url { get; }
    }

    /// <summary>
    /// Worker that reads the available online help pages (port of the package-private top-level Java class <c>Worker</c>).
    /// </summary>
    /// <remarks>
    /// Java reads the reference page with an <c>HTMLEditorKit</c>/<c>HTMLDocument</c> and iterates its <c>A</c> tags; the port
    /// scans the same anchors with a regular expression because no HTML parser is ported. The extracted
    /// <c>target="Online"</c> links have the Java format <c>/help/&lt;AD_Window_ID&gt;/index.html</c>, and the key is taken
    /// exactly as Java takes it (<c>substring(indexOf('/',1), lastIndexOf('/'))</c>).
    /// </remarks>
    private sealed class Worker
    {
        /// <summary>The URL to read (Java <c>m_urlString</c>).</summary>
        private readonly string m_urlString;

        /// <summary>The link registry to fill (Java <c>m_links</c>), or <see langword="null"/>.</summary>
        private readonly Dictionary<string, string>? m_links;

        /// <summary>Creates the worker (Java <c>Worker(String, HashMap)</c>); the thread priority is minimal in Java.</summary>
        /// <param name="urlString">the URL to read.</param>
        /// <param name="links">the registry to fill.</param>
        public Worker(string urlString, Dictionary<string, string> links)
        {
            m_urlString = urlString;
            m_links = links;
        }

        /// <summary>Starts the worker thread (Java <c>Thread.start</c> with <c>MIN_PRIORITY</c>).</summary>
        public void Start()
        {
            var thread = new Thread(Run) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "OnlineHelpWorker" };
            thread.Start();
        }

        /// <summary>Reads the available online help pages (Java <c>run</c>).</summary>
        public void Run()
        {
            if (m_links is null)
            {
                return;
            }

            Uri? url;
            try
            {
                url = new Uri(m_urlString);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("OnlineHelp.Worker.run (url) - " + ex.Message);
                return;
            }

            //	Read the reference page.
            var html = string.Empty;
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                html = client.GetStringAsync(url).GetAwaiter().GetResult();
            }
            catch (HttpRequestException ex) when (ex.StatusCode is null)
            {
                //	Java swallows ConnectException/UnknownHostException silently: an offline client is not an error.
                return;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("OnlineHelp.Worker.run (e) " + ex.Message);
                return;
            }

            //	Get the links to the help pages.
            foreach (Match anchor in s_anchorPattern.Matches(html))
            {
                var target = s_targetPattern.Match(anchor.Value);
                var href = s_hrefPattern.Match(anchor.Value);
                if (!target.Success || !href.Success
                    || !string.Equals(target.Groups[1].Value, "Online", StringComparison.Ordinal))
                {
                    continue;
                }

                //	Format: /help/<AD_Window_ID>/index.html
                var hrefString = href.Groups[1].Value;
                try
                {
                    var start = hrefString.IndexOf('/', 1);
                    var end = hrefString.LastIndexOf('/');
                    if (start < 0 || end <= start)
                    {
                        continue;
                    }

                    var adWindowId = hrefString[start..end];
                    m_links[adWindowId] = hrefString;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("OnlineHelp.Worker.run (help) - " + ex.Message);
                }
            }
        }
    }
}
