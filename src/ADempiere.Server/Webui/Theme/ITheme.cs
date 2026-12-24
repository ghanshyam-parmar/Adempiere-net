namespace Adempiere.Server.Webui.Theme;

/// <summary>
/// Port of org.adempiere.webui.theme.ITheme (80 J): theme keys, CSS class names and resource URLs.
/// </summary>
public static class ITheme
{
    /// <summary>theme key in MSysConfig.</summary>
    public const string ZK_THEME = "ZK_THEME";

    /// <summary>default theme.</summary>
    public const string ZK_THEME_DEFAULT = "default";

    /// <summary>theme resource url prefix.</summary>
    public const string THEME_PATH_PREFIX = "/theme/";

    //	css for login window and box
    /// <summary>login-window.</summary>
    public const string LOGIN_WINDOW_CLASS = "login-window";

    /// <summary>login-box-header.</summary>
    public const string LOGIN_BOX_HEADER_CLASS = "login-box-header";

    /// <summary>login-box-header-txt.</summary>
    public const string LOGIN_BOX_HEADER_TXT_CLASS = "login-box-header-txt";

    /// <summary>login-box-header-logo.</summary>
    public const string LOGIN_BOX_HEADER_LOGO_CLASS = "login-box-header-logo";

    /// <summary>login-box-body.</summary>
    public const string LOGIN_BOX_BODY_CLASS = "login-box-body";

    /// <summary>login-box-footer.</summary>
    public const string LOGIN_BOX_FOOTER_CLASS = "login-box-footer";

    /// <summary>login-box-footer-pnl.</summary>
    public const string LOGIN_BOX_FOOTER_PANEL_CLASS = "login-box-footer-pnl";

    //	css for login control
    /// <summary>login-btn.</summary>
    public const string LOGIN_BUTTON_CLASS = "login-btn";

    /// <summary>login-label.</summary>
    public const string LOGIN_LABEL_CLASS = "login-label";

    /// <summary>login-field.</summary>
    public const string LOGIN_FIELD_CLASS = "login-field";

    /// <summary>login-error.</summary>
    public const string LOGIN_ERROR_CLASS = "login-error";

    //	optional top, bottom, left, right content for the login page
    /// <summary>login-north-panel.</summary>
    public const string LOGIN_NORTH_PANEL_CLASS = "login-north-panel";

    /// <summary>login-south-panel.</summary>
    public const string LOGIN_SOUTH_PANEL_CLASS = "login-south-panel";

    /// <summary>login-west-panel.</summary>
    public const string LOGIN_WEST_PANEL_CLASS = "login-west-panel";

    /// <summary>login-east-panel.</summary>
    public const string LOGIN_EAST_PANEL_CLASS = "login-east-panel";

    /// <summary>/login-top.zul.</summary>
    public const string LOGIN_TOP_PANEL_ZUL = "/login-top.zul";

    /// <summary>/login-bottom.zul.</summary>
    public const string LOGIN_BOTTOM_PANEL_ZUL = "/login-bottom.zul";

    /// <summary>/login-left.zul.</summary>
    public const string LOGIN_LEFT_PANEL_ZUL = "/login-left.zul";

    /// <summary>/login-right.zul.</summary>
    public const string LOGIN_RIGHT_PANEL_ZUL = "/login-right.zul";

    //	logo
    /// <summary>/images/login-logo.png.</summary>
    public const string LOGIN_LOGO_IMAGE = "/images/login-logo.png";

    /// <summary>/images/header-logo.png.</summary>
    public const string HEADER_LOGO_IMAGE = "/images/header-logo.png";

    /// <summary>/images/icon.png.</summary>
    public const string BROWSER_ICON_IMAGE = "/images/icon.png";

    //	Menu image icon
    /// <summary>menu window image.</summary>
    public const string MENU_WINDOW_IMAGE = "/images/dark/mWindow.png";

    /// <summary>menu process image.</summary>
    public const string MENU_PROCESS_IMAGE = "/images/dark/mProcess.png";

    /// <summary>menu report image.</summary>
    public const string MENU_REPORT_IMAGE = "/images/dark/mReport.png";

    /// <summary>menu workflow image.</summary>
    public const string MENU_WORKFLOW_IMAGE = "/images/dark/mWorkFlow.png";

    /// <summary>menu browser image.</summary>
    public const string MENU_BROWSER_IMAGE = "/images/dark/mBrowse.png";

    /// <summary>menu task image.</summary>
    public const string MENU_TASK_IMAGE = "/images/dark/mProcess.png";

    /// <summary>menu workbench image.</summary>
    public const string MENU_WORKBENCH_IMAGE = "/images/dark/mWindow.png";

    //	General
    /// <summary>dashboard delete image.</summary>
    public const string DASHBOARD_DELETE_IMAGE = "/images/dark/Delete16.png";

    /// <summary>dashboard refresh image.</summary>
    public const string DASHBOARD_REFRESH_IMAGE = "/images/dark/Refresh16.png";

    /// <summary>image folder (dark).</summary>
    public const string IMAGE_FOLDER_DARK = "/images/dark/";

    /// <summary>image folder.</summary>
    public const string IMAGE_FOLDER = "/images/";

    //	Toolbar
    /// <summary>toolbar folder image.</summary>
    public const string TOOLBAR_FOLDER_IMAGE = "/images/dark";

    //	stylesheet url
    /// <summary>theme stylesheet.</summary>
    public const string THEME_STYLESHEET = "/css/theme.css.dsp";

    /// <summary>theme stylesheet by browser.</summary>
    public const string THEME_STYLESHEET_BY_BROWSER = "/css/theme*.css.dsp*";
}
