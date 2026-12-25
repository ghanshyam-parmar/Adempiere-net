using Component = org.adempiere.webui.component;
using org.adempiere.webui.theme;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.AboutWindow</c> (533 J): the About window - the About / Credits / Info /
/// Errors tabs. The ZK Tabbox build-up is not ported; the tab data the Java window shows is exposed here.</summary>
public class AboutWindow : Component.Window
{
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

    /// <summary>The Credits tab sponsor links (Java createCredit).</summary>
    public List<(string label, string href)> sponsors { get; } = [];

    /// <summary>The Info tab lines (Java createInfo: CLogMgt.getInfo(null).toString()).</summary>
    public List<string> info { get; } = [];

    /// <summary>The Errors tab lines (Java createTrace/createLogTable).</summary>
    public List<string> errors { get; } = [];

    /// <summary>Java <c>AboutWindow()</c>: shadow = false; init().</summary>
    public AboutWindow()
    {
        shadow = false;
        init();
    }

    /// <summary>Java <c>init()</c>: title/width/height and the four tab contents.</summary>
    private void init()
    {
        title = ThemeManager.getBrowserTitle();
        subtitle = Compiere.Adempiere.GetSubtitle();
        version = Compiere.Adempiere.GetVersion();

        links.Add(("Github Project Site", "http://github.com/adempiere"));
        links.Add(("ADempiere.io", "http://www.adempiere.io"));
        links.Add(("ADempiere.net", "http://www.adempiere.net"));
        links.Add(("ADempiere Wiki", "http://wiki.adempiere.net"));
        links.Add(("ADempiere Documentation", "http://docs.adempiere.io/"));

        sponsors.Add(("e-Evolution", "http://www.e-evolution.com/"));
        sponsors.Add(("ERPCyA", "http://www.erpcya.com/"));
        sponsors.Add(("Westfalia IT", "http://www.westfalia-it.com"));
        sponsors.Add(("Openup Solutions", "http://www.openupsolutions.com/"));
        sponsors.Add(("Adaxa", "http://www.adaxa.com/"));
        sponsors.Add(("Walkingtree ", "http://www.walkingtree.in"));
        sponsors.Add(("Sysnova", "http://www.sysnova.com/"));
        sponsors.Add(("Idalica", "http://www.idalica.com/"));

        //	Java createInfo: CLogMgt.getInfo(null).toString() - the port's CLogMgt exposes the level + logger configuration
        info.Add("Client: " + Compiere.Util.Env.GetAD_Client_ID(Compiere.Util.Env.GetCtx()));
        info.Add("Log level: " + Compiere.Util.CLogMgt.GetLevel());
        info.Add("Version: " + version);
        info.Add("Subtitle: " + subtitle);

        //	Java createTrace: the current error list
        var error = Compiere.Util.CLogger.RetrieveError();
        errors.Add(error is null ? "No errors" : error.Name + ": " + error.GetID());
    }

    /// <summary>Java <c>updateLogTable()</c>: refresh the Errors tab from CLogger.</summary>
    public void updateLogTable()
    {
        errors.Clear();
        var error = Compiere.Util.CLogger.RetrieveError();
        errors.Add(error is null ? "No errors" : error.Name + ": " + error.GetID());
    }

    /// <summary>Java <c>onEvent(Event)</c> (OK button / tab events).</summary>
    public void onEvent(object? e)
    {
    }
}
