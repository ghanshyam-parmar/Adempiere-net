using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Server.Webui.Theme;

/// <summary>
/// Port of org.adempiere.webui.theme.ThemeManager (219 J): the theme key, the stylesheet/panel/icon URLs and the client logo files.
/// </summary>
/// <remarks>
/// <para><b>Substitutions.</b> Java writes the client logo through ZK's <c>Executions.getCurrent().getDesktop().getWebApp().getRealPath("")</c>;
/// here the logo is written into the Blazor static file root (<c>AppContext.BaseDirectory/wwwroot</c>), the same place the web client serves
/// <c>Logo.png</c> from.</para>
/// <para><b>Reduction.</b> In this database <c>AD_ClientInfo.LogoWeb_ID</c> is the image bytes itself (display type 32 / Image), and the
/// <c>LogoWebHeader_ID</c> column the Java small-logo branch reads does not exist in AD_ClientInfo - so the small-logo branch yields the
/// default (no image id) exactly as Java does when the column value is 0. The large logo uses <c>LogoWeb_ID</c> bytes directly instead of
/// MImage.get(imageId).getBinaryData().</para>
/// </remarks>
public static class ThemeManager
{
    //	AdempiereWebUI.APP_NAME (Java AdempiereWebUI.java: public static final String APP_NAME = "ADempiere").
    private const string APP_NAME = "ADempiere";
    private static readonly CCache<string, string> LogoCache = new("ZKLogo", 40, 0);

    private static string GetLogo(int clientId, string type, string logoFile, string defaultValue)
    {
        var clientInfo = MClientInfo.Get(Env.GetCtx(), clientId);
        var retLogoPath = defaultValue;
        byte[]? imageBytes = null;
        if (type == "ZK_LOGO_LARGE")
        {
            imageBytes = clientInfo?.LogoWeb_ID;
        }
        else if (type == "ZK_LOGO_SMALL")
        {
            //	Java: clientInfo.get_ValueAsInt("LogoWebHeader_ID") - the column does not exist in this AD_ClientInfo schema (value 0).
            imageBytes = null;
        }
        else
        {
            return retLogoPath;
        }

        if (imageBytes is null || imageBytes.Length == 0)
        {
            if (clientId > 0)
            {
                //	Return the System logo if configured.
                return GetLogo(0, type, logoFile, defaultValue);
            }

            return retLogoPath;
        }

        try
        {
            var logoFilePath = Path.Combine(AppContext.BaseDirectory, "wwwroot", logoFile);
            var directory = Path.GetDirectoryName(logoFilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(logoFilePath, imageBytes);
            retLogoPath = logoFile;
        }
        catch (Exception exception)
        {
            CLogger.GetCLogger(typeof(ThemeManager)).Log(Compiere.Util.LogLevel.Severe, "Could not write logo file, using default", exception);
        }

        return retLogoPath;
    }

    private static string? GetLogo(string type, string defaultValue)
    {
        var key = MClient.Get(Env.GetCtx()).Value;
        var logoFile = key + type + ".png";
        if (LogoCache.Get(logoFile) is null)
        {
            var loadedFile = GetLogo(Env.GetAD_Client_ID(Env.GetCtx()), type, logoFile, defaultValue);
            LogoCache.Put(logoFile, loadedFile);
        }

        return LogoCache.Get(logoFile);
    }

    /// <summary>Large login logo.</summary>
    public static string GetLargeLogo()
    {
        var theme = GetTheme();
        var def = ITheme.THEME_PATH_PREFIX + theme + ITheme.LOGIN_LOGO_IMAGE;
        return GetLogo("ZK_LOGO_LARGE", def) ?? def;
    }

    /// <summary>Small header logo.</summary>
    public static string GetSmallLogo()
    {
        var theme = GetTheme();
        var def = ITheme.THEME_PATH_PREFIX + theme + ITheme.HEADER_LOGO_IMAGE;
        var url = MSysConfig.GetValue("ZK_LOGO_SMALL", null);
        if (url is null)
        {
            url = MSysConfig.GetValue("WEBUI_LOGOURL", def);
        }

        return GetLogo("ZK_LOGO_SMALL", url ?? def) ?? def;
    }

    /// <summary>The theme key from MSysConfig (ZK_THEME).</summary>
    public static string GetTheme() => MSysConfig.GetValue(ITheme.ZK_THEME, ITheme.ZK_THEME_DEFAULT) ?? ITheme.ZK_THEME_DEFAULT;

    /// <summary>Theme stylesheet URL.</summary>
    public static string GetStyleSheet() => ITheme.THEME_PATH_PREFIX + GetTheme() + ITheme.THEME_STYLESHEET;

    /// <summary>Theme stylesheet URL by browser.</summary>
    public static string GetStyleSheetByBrowser() => ITheme.THEME_PATH_PREFIX + GetTheme() + ITheme.THEME_STYLESHEET_BY_BROWSER;

    /// <summary>Browser title.</summary>
    public static string GetBrowserTitle()
    {
        var title = MSysConfig.GetValue("ZK_BROWSER_TITLE", null, Env.GetAD_Client_ID(Env.GetCtx()));
        if (title is not null)
        {
            return title;
        }

        return MSysConfig.GetValue("ZK_BROWSER_TITLE", APP_NAME) ?? APP_NAME;
    }

    /// <summary>Login right panel URL.</summary>
    public static string GetLoginRightPanel() => ITheme.THEME_PATH_PREFIX + GetTheme() + ITheme.LOGIN_RIGHT_PANEL_ZUL;

    /// <summary>Login left panel URL.</summary>
    public static string GetLoginLeftPanel() => ITheme.THEME_PATH_PREFIX + GetTheme() + ITheme.LOGIN_LEFT_PANEL_ZUL;

    /// <summary>Login top panel URL.</summary>
    public static string GetLoginTopPanel() => ITheme.THEME_PATH_PREFIX + GetTheme() + ITheme.LOGIN_TOP_PANEL_ZUL;

    /// <summary>Login bottom panel URL.</summary>
    public static string GetLoginBottomPanel() => ITheme.THEME_PATH_PREFIX + GetTheme() + ITheme.LOGIN_BOTTOM_PANEL_ZUL;

    /// <summary>Browser icon URL.</summary>
    public static string GetBrowserIcon()
    {
        var theme = GetTheme();
        var def = ITheme.THEME_PATH_PREFIX + theme + ITheme.BROWSER_ICON_IMAGE;
        return MSysConfig.GetValue("ZK_BROWSER_ICON", def) ?? def;
    }

    /// <summary>Theme resource URL for a name.</summary>
    public static string GetThemeResource(string name) => ITheme.THEME_PATH_PREFIX + GetTheme() + "/" + name;
}

