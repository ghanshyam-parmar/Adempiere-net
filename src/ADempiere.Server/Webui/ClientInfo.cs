using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.ClientInfo</c> (35 J): the browser client info fields.</summary>
public class ClientInfo
{
    /// <summary>colorDepth.</summary>
    public int colorDepth;

    /// <summary>desktopWidth.</summary>
    public int desktopWidth;

    /// <summary>desktopHeight.</summary>
    public int desktopHeight;

    /// <summary>desktopXOffset.</summary>
    public int desktopXOffset;

    /// <summary>desktopYOffset.</summary>
    public int desktopYOffset;

    /// <summary>screenHeight.</summary>
    public int screenHeight;

    /// <summary>screenWidth.</summary>
    public int screenWidth;

    /// <summary>timeZone (Java TimeZone -> TimeZoneInfo).</summary>
    public TimeZoneInfo? timeZone;
}
