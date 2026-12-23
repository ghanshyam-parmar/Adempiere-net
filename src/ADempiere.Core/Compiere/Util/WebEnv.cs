namespace Compiere.Util;

/// <summary>
/// Web Environment and debugging.
/// Partial port of <c>org.compiere.util.WebEnv</c>.
/// </summary>
/// <remarks>
/// Ported: the public constants and the members that do not touch the servlet API or the ECS HTML builder —
/// <see cref="GetBaseDirectory"/>, <see cref="GetImageDirectory"/>, <see cref="GetStoreDirectory"/>,
/// <see cref="GetLogoURL"/>, <see cref="GetStylesheetURL"/>, <see cref="GetCellContent(object)"/> and
/// <see cref="GetCellContent(int)"/>.
/// <para>
/// Omitted members (documented gaps, not stubs):
/// <list type="bullet">
/// <item><c>initWeb(ServletConfig)</c> and <c>initWeb(ServletContext)</c>: they read the servlet name, the context name
/// and the init parameters from <c>javax.servlet.ServletConfig</c>/<c>ServletContext</c> (absent and deliberately not
/// invented), copy them with <c>System.setProperty</c>, call the unported <c>Adempiere.startup(false)</c>, and send the
/// "server started" notification through the unported <c>DefaultNotifier</c>/<c>QueueLoader</c> of <c>org.spin.queue</c>.
/// The static <c>CLogger log</c> and the <c>s_initOK</c> flag existed only for these two methods and are dropped with
/// them (no unused members).</item>
/// <item><c>getLogo()</c>: returns an <c>org.adempiere.legacy.apache.ecs.xhtml.img</c> element (no ECS counterpart);
/// <see cref="GetLogoURL"/> still yields the URL it wraps.</item>
/// <item><c>dump(ServletConfig)</c>, <c>dump(ServletContext)</c>, <c>dump(HttpSession)</c>,
/// <c>dump(HttpServletRequest)</c>: they only log servlet container objects (<c>getServletName()</c>,
/// <c>getAttributeNames()</c>, <c>getHeaderNames()</c>, <c>getCookies()</c>, <c>getLocales()</c>, ...); without
/// <c>javax.servlet</c> there is nothing faithful to iterate.</item>
/// <item><c>addFooter(HttpServletRequest, HttpServletResponse, HttpServlet, body)</c> and
/// <c>getServletInfo(...)</c>: they build an ECS HTML <c>body</c>/<c>table</c> of servlet/request diagnostics; both the
/// servlet types and the ECS builder are absent.</item>
/// </list>
/// </para>
/// </remarks>
public static class WebEnv
{
    /// <summary>Add HTML Debug Info.</summary>
    public static bool DEBUG = true;

    /// <summary>
    /// Base Directory links <b>http://localhost:8080/adempiere</b> to the physical
    /// <i>%adempiere_HOME%/tomcat/webroot/adempiere</i> directory.
    /// </summary>
    public const string DIR_BASE = "/adempiere";      //  /adempiere

    /// <summary>Image Sub-Directory under BASE.</summary>
    private const string DIR_IMAGE = "images";         //  /adempiere/images

    /// <summary>Stylesheet Name.</summary>
    private const string STYLE_STD = "/css/standard.css";   //  /adempiere/standard.css

    /// <summary>Small Logo.</summary>
    private const string LOGO = "LogoSmall.gif";  //  /adempiere/LogoSmall.gif

    /// <summary>Store Sub-Directory under BASE.</summary>
    private const string DIR_STORE = "store";          //  /adempiere/store

    /// <summary>Frame name for Commands - WCmd.</summary>
    public const string TARGET_CMD = "WCmd";

    /// <summary>Frame name for Menu - WMenu.</summary>
    public const string TARGET_MENU = "WMenu";

    /// <summary>Frame name for Apps Window - WWindow.</summary>
    public const string TARGET_WINDOW = "WWindow";

    /// <summary>Frame name for Apps PopUp - WPopUp.</summary>
    public const string TARGET_POPUP = "WPopUp";

    /// <summary>Character Set (iso-8859-1 - utf-8).</summary>
    public const string CHARSET = "UTF-8";     //  Default: UNKNOWN

    /// <summary>Encoding (ISO-8859-1 - UTF-8).</summary>
    public const string ENCODING = "UTF-8";

    /// <summary>Cookie Name.</summary>
    public const string COOKIE_INFO = "adempiereInfo";

    /// <summary>Timeout - 15 Minutes.</summary>
    public const int TIMEOUT = 15 * 60;

    /// <summary>Not Braking Space.</summary>
    public static string NBSP = "&nbsp;";

    /// <summary>
    /// Get Base Directory entry.
    /// <br/>
    /// /adempiere/
    /// </summary>
    /// <param name="entry">File entry or path.</param>
    /// <returns>Url to entry in base directory.</returns>
    public static string GetBaseDirectory(string entry)
    {
        var sb = new System.Text.StringBuilder(DIR_BASE);
        if (!entry.StartsWith('/'))
        {
            sb.Append('/');
        }

        sb.Append(entry);
        return sb.ToString();
    }   //  getBaseDirectory

    /// <summary>
    /// Get Image Directory entry.
    /// <br/>
    /// /adempiere/images
    /// </summary>
    /// <param name="entry">File entry or path.</param>
    /// <returns>Url to entry in image directory.</returns>
    public static string GetImageDirectory(string entry)
    {
        var sb = new System.Text.StringBuilder(DIR_BASE);
        sb.Append('/').Append(DIR_IMAGE);
        if (!entry.StartsWith('/'))
        {
            sb.Append('/');
        }

        sb.Append(entry);
        return sb.ToString();
    }   //  getImageDirectory

    /// <summary>
    /// Get Store Directory entry.
    /// <br/>
    /// /adempiere/store
    /// </summary>
    /// <param name="entry">File entry or path.</param>
    /// <returns>Url to entry in store directory.</returns>
    public static string GetStoreDirectory(string entry)
    {
        var sb = new System.Text.StringBuilder(DIR_BASE);
        sb.Append('/').Append(DIR_STORE);
        if (!entry.StartsWith('/'))
        {
            sb.Append('/');
        }

        sb.Append(entry);
        return sb.ToString();
    }   //  getStoreDirectory

    /// <summary>
    /// Get Logo Path.
    /// <para>
    /// /adempiere/LogoSmall.gif
    /// </para>
    /// </summary>
    /// <returns>Url to logo.</returns>
    public static string GetLogoURL()
    {
        return GetBaseDirectory(LOGO);
    }   //  getLogoPath

    /// <summary>
    /// Get Stylesheet Path.
    /// <para>
    /// /adempiere/standard.css
    /// </para>
    /// </summary>
    /// <returns>Url of Stylesheet.</returns>
    public static string GetStylesheetURL()
    {
        return GetBaseDirectory(STYLE_STD);
    }   //  getStylesheetURL

    /// <summary>
    /// Get Cell Content.
    /// </summary>
    /// <param name="content">Optional content.</param>
    /// <returns>String content or non breaking space.</returns>
    public static string GetCellContent(object? content)
    {
        if (content is null)
        {
            return NBSP;
        }

        var str = content.ToString() ?? "";
        if (str.Length == 0)
        {
            return NBSP;
        }

        return str;
    }	//	getCellContent

    /// <summary>
    /// Get Cell Content.
    /// </summary>
    /// <param name="content">Optional content.</param>
    /// <returns>String content.</returns>
    public static string GetCellContent(int content)
    {
        return content.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }	//	getCellContent
}   //  WEnv
