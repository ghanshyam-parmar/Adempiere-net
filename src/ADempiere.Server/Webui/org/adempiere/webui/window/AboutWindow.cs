using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.theme;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.component;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.AboutWindow</c> (Java 533 lines): the About window with the About / Credits /
/// Info / Errors tabs. Java builds a ZK <c>Tabbox</c> holding the four tab panels, the Errors tab's log table and the
/// Download / EMail buttons, and an OK button that detaches the window.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Text</c> and <c>Pre</c> (zhtml) are substituted by <see cref="Label"/> inside a
/// <see cref="Panel"/>; ZK's <c>Image</c> is the private nested <see cref="Image"/> stand-in (keeps the src).</item>
/// <item>Java's <c>Listbox.setItemRenderer(model)</c>/<c>setModel(model)</c> have no ZK list model in the port:
/// <see cref="updateLogTable"/> renders the rows as <see cref="ListItem"/> labels of <see cref="logTable"/>
/// (columns joined with " | ", Message/Trace truncated to 200 characters) and keeps the <see cref="SimpleListModel"/>
/// in <see cref="logModel"/>.</item>
/// <item>Java's <c>Filedownload.save(AMedia)</c> is not ported: <see cref="downloadLog"/> produces the same
/// <c>trace.log</c> text in <see cref="LastDownloadName"/> / <see cref="LastDownloadContent"/> for the download
/// layer.</item>
/// <item>Java's <c>CLogMgt.getInfo(null).toString()</c> is the ported <see cref="CLogMgt.GetInfo"/> (same layout for
/// the parts the port has); the Info tab's text is exposed both as <see cref="infoText"/> and as the line list
/// <see cref="info"/> used by the Razor About dialog.</item>
/// <item>Java's <c>CardLayout</c>-like tab selection is kept in the <see cref="Tabbox"/>; the Razor dialog reads the
/// tab contents through the public lists <see cref="links"/>, <see cref="sponsors"/>, <see cref="contributors"/>,
/// <see cref="info"/>, <see cref="errors"/>.</item>
/// </list>
/// </remarks>
public class AboutWindow : Component.Window
{
    /// <summary>Logger (Java <c>log</c>; used by the trace helpers).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(AboutWindow));

    /// <summary>The window title (Java setTitle(ThemeManager.getBrowserTitle())).</summary>
    public string title { get; private set; } = string.Empty;

    /// <summary>The window width (Java setWidth("500px")).</summary>
    public string width { get; private set; } = "500px";

    /// <summary>The window height (Java setHeight("490px")).</summary>
    public string height { get; private set; } = "490px";

    /// <summary>Java <c>Adempiere.getSubtitle()</c> shown in the About tab.</summary>
    public string subtitle { get; private set; } = string.Empty;

    /// <summary>Java <c>Adempiere.getVersion()</c> shown in the About tab.</summary>
    public string version { get; private set; } = string.Empty;

    /// <summary>The About tab links (Java ToolBarButton setLabel/setHref/setTarget("_blank")).</summary>
    public List<(string label, string href)> links { get; } = [];

    /// <summary>The Credits tab: initial Zk Web Client credit (Java createCredit).</summary>
    public string creditNote { get; private set; } = "Contributed the initial Zk Web Client code.";

    /// <summary>The Credits tab sponsor links (Java createCredit, "Sponsors" section).</summary>
    public List<(string label, string href)> sponsors { get; } = [];

    /// <summary>The Credits tab contributor links (Java createCredit, "Contributors" section).</summary>
    public List<(string label, string href)> contributors { get; } = [];

    /// <summary>The Info tab lines (Java createInfo: CLogMgt.getInfo(null).toString()).</summary>
    public List<string> info { get; } = [];

    /// <summary>The Info tab full text (Java <c>CLogMgt.getInfo(null).toString()</c>).</summary>
    public string infoText { get; private set; } = string.Empty;

    /// <summary>The Errors tab lines (Java updateLogTable, for the Razor dialog).</summary>
    public List<string> errors { get; } = [];

    /// <summary>Java <c>bErrorsOnly</c>: only mode-errors rows are shown.</summary>
    public Checkbox bErrorsOnly { get; private set; } = new();

    /// <summary>Java <c>logTable</c>: the Errors tab table.</summary>
    public Listbox logTable { get; private set; } = new();

    /// <summary>Java <c>tabbox</c>.</summary>
    public Tabbox tabbox { get; private set; } = new();

    /// <summary>Java <c>tabPanels</c>.</summary>
    public Tabpanels tabPanels { get; private set; } = new();

    /// <summary>Java <c>btnDownload</c>.</summary>
    public Button btnDownload { get; private set; } = new();

    /// <summary>Java <c>btnErrorEmail</c>.</summary>
    public Button btnErrorEmail { get; private set; } = new();

    /// <summary>Java <c>tabLog</c>: the Errors tab (its label is updated with the row count).</summary>
    public Tab tabLog { get; private set; } = new();

    /// <summary>Java <c>btnOk</c>: closes the window.</summary>
    public Button btnOk { get; private set; } = new();

    /// <summary>The list model of the Errors tab (Java <c>SimpleListModel</c> field local to updateLogTable).</summary>
    public SimpleListModel? logModel { get; private set; }

    /// <summary>The rows shown in the Errors tab (Java <c>CLogErrorBuffer.getLogData</c>).</summary>
    public IList<IList<object?>> logData { get; private set; } = [];

    /// <summary>The last downloaded log file name (port-only, Java <c>AMedia("trace.log", ...)</c>).</summary>
    public string LastDownloadName { get; private set; } = string.Empty;

    /// <summary>The last downloaded log text (port-only; Java hands it to <c>Filedownload.save</c>).</summary>
    public string LastDownloadContent { get; private set; } = string.Empty;

    /// <summary>Java <c>AboutWindow()</c>: shadow = false; init().</summary>
    public AboutWindow()
    {
        shadow = false;
        init();
    }

    /// <summary>Java <c>init()</c>: title/width/height and the four tab contents.</summary>
    private void init()
    {
        setWidth("500px");
        setHeight("490px");
        setPosition("center");
        title = ThemeManager.getBrowserTitle();
        setTitle(title);
        setClosable(true);
        setSizable(true);
        width = "500px";
        height = "490px";

        addEventListener("onSize", this);

        var layout = new Vbox();
        layout.setWidth("100%");
        appendChild(layout);

        tabbox = new Tabbox();
        tabbox.setWidth("480px");
        tabbox.setHeight("420px");
        layout.appendChild(tabbox);
        var tabs = new Tabs();
        tabbox.appendChild(tabs);
        tabPanels = new Tabpanels();
        tabPanels.setWidth("480px");
        tabbox.appendChild(tabPanels);

        //  About.
        var tab = new Tab();
        tab.setLabel(Msg.GetMsg(Env.GetCtx(), "About"));
        tabs.appendChild(tab);
        tabPanels.appendChild(createAbout());

        //  Credit.
        tab = new Tab();
        tab.setLabel(Msg.GetMsg(Env.GetCtx(), "Credits"));
        tabs.appendChild(tab);
        tabPanels.appendChild(createCredit());

        //  Info.
        tab = new Tab();
        tab.setLabel(Msg.GetMsg(Env.GetCtx(), "Info"));
        tabs.appendChild(tab);
        tabPanels.appendChild(createInfo());

        //  Trace.
        tab = new Tab();
        tab.setLabel("Errors");
        tabLog = tab;
        tabs.appendChild(tab);
        tabPanels.appendChild(createTrace());

        var hbox = new Hbox();
        layout.appendChild(hbox);
        hbox.setPack("end");
        hbox.setWidth("100%");
        btnOk = new Button();
        btnOk.setImage("/images/Ok16.png");
        btnOk.addEventListener("onClick", this);
        hbox.appendChild(btnOk);

        setBorder("normal");
    }

    /// <summary>Java <c>createTrace()</c>: the Errors tab (filter checkbox, download/email buttons, log table).</summary>
    private Tabpanel createTrace()
    {
        var tabPanel = new Tabpanel();
        var vbox = new Vbox();
        vbox.setWidth("100%");
        vbox.setHeight("100%");
        tabPanel.appendChild(vbox);

        var hbox = new Hbox();
        bErrorsOnly = new Checkbox();
        bErrorsOnly.setLabel(Msg.GetMsg(Env.GetCtx(), "ErrorsOnly"));
        //  Default only show errors.
        bErrorsOnly.setChecked(true);
        bErrorsOnly.addActionListener(this);
        hbox.appendChild(bErrorsOnly);
        btnDownload = new Button(Msg.GetMsg(Env.GetCtx(), "SaveFile"));
        btnDownload.addEventListener("onClick", this);
        hbox.appendChild(btnDownload);
        btnErrorEmail = new Button(Msg.GetMsg(Env.GetCtx(), "SendEMail"));
        btnErrorEmail.addEventListener("onClick", this);
        hbox.appendChild(btnErrorEmail);
        vbox.appendChild(hbox);

        var columnNames = CLogErrorBuffer.Get(true)!.GetColumnNames(Env.GetCtx());
        logTable = new Listbox();
        var listHead = new ListHead();
        logTable.appendChild(listHead);
        listHead.setSizable(true);
        foreach (var obj in columnNames)
        {
            var header = new ListHeader(obj);
            header.setWidth("100px");
            listHead.appendChild(header);
        }

        vbox.appendChild(logTable);
        logTable.setWidth("480px");
        logTable.setHeight("310px");
        logTable.setVflex(false);

        updateLogTable();

        return tabPanel;
    }

    /// <summary>Java <c>updateLogTable()</c>: refreshes the log rows and the tab label with the row count.</summary>
    public void updateLogTable()
    {
        var buffer = CLogErrorBuffer.Get(true);
        logData = buffer?.GetLogData(bErrorsOnly.isChecked()) ?? [];

        //  Java: SimpleListModel model = new SimpleListModel(data); model.setMaxLength(new int[]{0,0,0,200,0,200});
        //  logTable.setItemRenderer(model); logTable.setModel(model).
        var rendered = new List<object?>();
        logTable.Items.Clear();
        errors.Clear();
        foreach (var row in logData)
        {
            var cells = new List<string>();
            for (var i = 0; i < row.Count; i++)
            {
                var text = row[i]?.ToString() ?? string.Empty;
                if ((i == 3 || i == 5) && text.Length > 200)
                {
                    text = text[..200] + "...";
                }

                cells.Add(text);
            }

            var line = string.Join(" | ", cells);
            logTable.appendItem(line, line);
            errors.Add(line);
            foreach (var cell in cells)
            {
                rendered.Add(cell);
            }
        }

        logModel = new SimpleListModel(rendered);
        logModel.setMaxLength([0, 0, 0, 200, 0, 200]);

        if (bErrorsOnly.isSelected())
        {
            tabLog.setLabel(Msg.GetMsg(Env.GetCtx(), "Errors") + " (" + logData.Count + ")");
        }
        else
        {
            tabLog.setLabel(Msg.GetMsg(Env.GetCtx(), "TraceInfo") + " (" + logData.Count + ")");
        }
    }

    /// <summary>Java <c>createInfo()</c>: the Info tab with the <c>CLogMgt.getInfo</c> text.</summary>
    private Tabpanel createInfo()
    {
        var tabPanel = new Tabpanel();
        var div = new Panel();
        div.setHeight("100%");
        div.setStyle("overflow: auto;");
        tabPanel.appendChild(div);
        //  Java: Pre pre / Text text = new Text(CLogMgt.getInfo(null).toString()).
        infoText = CLogMgt.GetInfo().ToString();
        info.Clear();
        info.AddRange(infoText.Split('\n'));
        var pre = new Label(infoText);
        div.appendChild(pre);

        return tabPanel;
    }

    /// <summary>Java <c>createCredit()</c>: the Credits tab (Posterita credit, Sponsors and Contributors links).</summary>
    private Tabpanel createCredit()
    {
        var tabPanel = new Tabpanel();
        var vbox = new Vbox();
        vbox.setWidth("100%");
        tabPanel.appendChild(vbox);

        var hbox = new Hbox();
        vbox.appendChild(hbox);
        var link = new ToolBarButton();
        link.setImage("images/Posterita.jpg");
        hbox.appendChild(link);
        link.setHref("http://www.posterita.org");
        link.setTarget("_blank");
        var label = new Label("Contributed the initial Zk Web Client code.");
        creditNote = label.getValue() ?? creditNote;
        hbox.appendChild(label);

        var separator = new Separator();
        vbox.appendChild(separator);

        var div = new Panel();
        div.setWidth("100%");
        vbox.appendChild(div);
        var caption = new Label("Sponsors");
        caption.setStyle("font-weight: bold;");
        div.appendChild(caption);
        separator = new Separator();
        separator.setBar(true);
        div.appendChild(separator);
        var content = new Vbox();
        content.setWidth("100%");
        div.appendChild(content);
        AddLinkAndRecord(content, "e-Evolution", "http://www.e-evolution.com/", sponsors);
        AddLinkAndRecord(content, "ERPCyA", "http://www.erpcya.com/", sponsors);
        AddLinkAndRecord(content, "Westfalia IT", "http://www.westfalia-it.com", sponsors);
        AddLinkAndRecord(content, "Openup Solutions", "http://www.openupsolutions.com/", sponsors);
        AddLinkAndRecord(content, "Adaxa", "http://www.adaxa.com/", sponsors);
        AddLinkAndRecord(content, "Walkingtree ", "http://www.walkingtree.in", sponsors);
        AddLinkAndRecord(content, "Sysnova", "http://www.sysnova.com/", sponsors);
        AddLinkAndRecord(content, "Idalica", "http://www.idalica.com/", sponsors);

        separator = new Separator();
        vbox.appendChild(separator);

        div = new Panel();
        div.setWidth("100%");
        vbox.appendChild(div);
        caption = new Label("Contributors");
        caption.setStyle("font-weight: bold;");
        div.appendChild(caption);
        separator = new Separator();
        separator.setBar(true);
        div.appendChild(separator);
        content = new Vbox();
        content.setWidth("100%");
        div.appendChild(content);
        AddLinkAndRecord(content, "Víctor Pérez", "https://github.com/e-Evolution", contributors);
        AddLinkAndRecord(content, "Yamel Senih", "https://github.com/yamelsenih", contributors);
        AddLinkAndRecord(content, "Mario Calderon", "https://github.com/marcalwestf", contributors);
        AddLinkAndRecord(content, "Michael McKay", "https://github.com/mckayERP", contributors);
        AddLinkAndRecord(content, "Susanne Calderon", "https://github.com/SusanneCalderon", contributors);
        AddLinkAndRecord(content, "Raul Muñoz", "https://github.com/Raul-mz", contributors);
        AddLinkAndRecord(content, "Eduardo López", "https://www.linkedin.com/in/eduardo-lopez-vessena-9076951b/", contributors);
        AddLinkAndRecord(content, "Nicolás López", "https://www.linkedin.com/in/nicolas-lopez-94338148/", contributors);
        AddLinkAndRecord(content, "Raúl Capecce", "https://github.com/rcapecce", contributors);
        AddLinkAndRecord(content, "Eugen", "https://github.com/homebeaver", contributors);
        AddLinkAndRecord(content, "Ilya Tsaturov", "https://www.ptsecurity.com", contributors);
        AddLinkAndRecord(content, "Carlos Parada", "https://github.com/carlosaparadam", contributors);
        AddLinkAndRecord(content, "Paul Bowden", "http://wiki.adempiere.net/User:Phib", contributors);
        AddLinkAndRecord(content, "Ashley G Ramdass", "http://wiki.adempiere.net/User:Agramdass", contributors);
        AddLinkAndRecord(content, "Low Heng Sin", "http://wiki.adempiere.net/User:Hengsin", contributors);
        AddLinkAndRecord(content, "Carlos Ruiz", "http://wiki.adempiere.net/User:CarlosRuiz", contributors);
        AddLinkAndRecord(content, "Teo Sarca", "http://wiki.adempiere.net/User:Teo_sarca", contributors);
        AddLinkAndRecord(content, "Trifon Trifonov", "http://wiki.adempiere.net/User:Trifonnt", contributors);

        return tabPanel;
    }

    /// <summary>Creates a <c>ToolBarButton</c> link (label, href, target "_blank") and appends it.</summary>
    private void AddLink(Component.HtmlBasedComponent parent, string label, string href)
    {
        var link = new ToolBarButton();
        link.setLabel(label);
        link.setHref(href);
        link.setTarget("_blank");
        parent.appendChild(link);
    }

    /// <summary>Java <c>createAbout()</c>: the About tab (logo, subtitle, version and project links).</summary>
    private Tabpanel createAbout()
    {
        var tabPanel = new Tabpanel();

        var vbox = new Vbox();
        vbox.setWidth("100%");
        vbox.setHeight("100%");
        vbox.setAlign("center");
        vbox.setPack("center");
        tabPanel.appendChild(vbox);

        var image = new Image(ThemeManager.getSmallLogo());
        vbox.appendChild(image);

        subtitle = Compiere.Adempiere.GetSubtitle();
        version = Compiere.Adempiere.GetVersion();

        vbox.appendChild(new Label(subtitle));
        var separator = new Separator();
        vbox.appendChild(separator);

        vbox.appendChild(new Label(version));

        separator = new Separator();
        vbox.appendChild(separator);
        AddLinkAndRecord(vbox, "Github Project Site", "http://github.com/adempiere", links);

        separator = new Separator();
        vbox.appendChild(separator);
        AddLinkAndRecord(vbox, "ADempiere.io", "http://www.adempiere.io", links);

        separator = new Separator();
        vbox.appendChild(separator);
        AddLinkAndRecord(vbox, "ADempiere.net", "http://www.adempiere.net", links);

        separator = new Separator();
        vbox.appendChild(separator);
        AddLinkAndRecord(vbox, "ADempiere Wiki", "http://wiki.adempiere.net", links);

        separator = new Separator();
        vbox.appendChild(separator);
        AddLinkAndRecord(vbox, "ADempiere Documentation", "http://docs.adempiere.io/", links);

        return tabPanel;
    }

    /// <summary>Adds a link to the About tab and records it in the public label/href list (for the Razor dialog).
    /// </summary>
    private void AddLinkAndRecord(Component.HtmlBasedComponent parent, string label, string href,
        List<(string label, string href)> list)
    {
        AddLink(parent, label, href);
        list.Add((label, href));
    }

    /// <summary>Java <c>onEvent(Event)</c>: Errors-only check, Download, EMail, resize and OK (detach).</summary>
    public void onEvent(object? e)
    {
        var evt = e as org.adempiere.webui.@event.ZkEvent;
        var target = evt?.getTarget() ?? e;
        if (ReferenceEquals(target, bErrorsOnly))
        {
            updateLogTable();
        }
        else if (ReferenceEquals(target, btnDownload))
        {
            downloadLog();
        }
        else if (ReferenceEquals(target, btnErrorEmail))
        {
            cmd_errorEMail();
        }
        else if (e is org.adempiere.webui.@event.SizeEvent sizeEvent)
        {
            doResize(sizeEvent);
        }
        else if (evt?.getName() == "onClick")
        {
            //  Java: else if (Events.ON_CLICK.equals(event.getName())) this.detach();
            detach();
        }
    }

    /// <summary>Java <c>doResize(SizeEvent)</c>: resizes the tabbox / tab panels / log table with the window size.
    /// </summary>
    private void doResize(org.adempiere.webui.@event.SizeEvent evt)
    {
        var width = ParsePx(evt.getWidth());
        var height = ParsePx(evt.getHeight());

        tabbox.setWidth((width - 20) + "px");
        tabbox.setHeight((height - 70) + "px");
        tabPanels.setWidth((width - 20) + "px");
        logTable.setHeight((height - 140) + "px");
        logTable.setWidth((width - 30) + "px");
    }

    /// <summary>Parses a "123px" ZK size string to its integer value (Java substring + parseInt).</summary>
    private static int ParsePx(string? value)
    {
        if (value is null)
        {
            return 0;
        }

        return int.TryParse(value.TrimEnd('p', 'x'), System.Globalization.NumberStyles.Integer,
            System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
    }

    /// <summary>Java <c>downloadLog()</c>: gives the error info to the download layer (Java: AMedia "trace.log"
    /// "text/plain" + Filedownload.save).</summary>
    private void downloadLog()
    {
        var text = CLogErrorBuffer.Get(true)!.GetErrorInfo(Env.GetCtx(), bErrorsOnly.isChecked());
        LastDownloadName = "trace.log";
        LastDownloadContent = text;
    }

    /// <summary>Java <c>cmd_errorEMail()</c>: opens the EMail dialog with the trace info.</summary>
    private void cmd_errorEMail()
    {
        _ = new WEMailDialog(this, "EMail Trace", MUser.Get(Env.GetCtx()), "", "Adempiere Trace Info",
            CLogErrorBuffer.Get(true)!.GetErrorInfo(Env.GetCtx(), bErrorsOnly.isSelected()), null);
    }

    /// <summary>Java ZK <c>Image</c> stand-in: keeps the image source.</summary>
    private sealed class Image : Component.HtmlBasedComponent
    {
        /// <summary>Java <c>Image(String src)</c>.</summary>
        public Image(string? src)
        {
            Src = src;
        }

        /// <summary>The image source (Java <c>getSrc()</c>).</summary>
        public string? Src { get; private set; }
    }
}
