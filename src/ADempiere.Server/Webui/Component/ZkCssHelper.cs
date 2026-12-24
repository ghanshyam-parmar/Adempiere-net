using System.Drawing;

namespace Adempiere.Server.Webui.Component;

/// <summary>Substitute for the ZK <c>HtmlBasedComponent</c> style access used by ZkCssHelper.</summary>
public interface IStyleComponent
{
    /// <summary>Java <c>getStyle()</c>.</summary>
    string? GetStyle();

    /// <summary>Java <c>setStyle(String)</c>.</summary>
    void SetStyle(string? style);
}

/// <summary>Port of <c>org.adempiere.webui.component.ZkCssHelper</c> (177 J): the CSS style/colour helpers.</summary>
/// <remarks>
/// The Java methods take ZK <c>HtmlBasedComponent</c>; the port takes <see cref="IStyleComponent"/> (getStyle/setStyle). The Java
/// <c>java.awt.Color</c> is <see cref="System.Drawing.Color"/> (the Core port uses System.Drawing too). The style methods keep Java's
/// "; " append behaviour (appendStyle appends to the old style; setStyle* replaces).
/// </remarks>
public static class ZkCssHelper
{
    /// <summary>text-align:left.</summary>
    public const string STYLE_TEXT_ALIGN_LEFT = "text-align:left";

    /// <summary>text-align:right.</summary>
    public const string STYLE_TEXT_ALIGN_RIGHT = "text-align:right";

    /// <summary>text-align:center.</summary>
    public const string STYLE_TEXT_ALIGN_CENTER = "text-align:center";

    /// <summary>color:#.</summary>
    public const string STYLE_COLOR = "color:#";

    /// <summary>background-color:#.</summary>
    public const string STYLE_BACKGROUND_COLOR = "background-color:#";

    /// <summary>Java <c>createHexColorString(Color)</c>: RRGGBB uppercase hex.</summary>
    public static string CreateHexColorString(Color color)
        => color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");

    /// <summary>Java <c>appendStyle(component, style)</c>.</summary>
    public static void AppendStyle(IStyleComponent component, string style)
    {
        var oldStyle = component.GetStyle() ?? string.Empty;
        component.SetStyle(oldStyle + "; " + style);
    }

    /// <summary>Java <c>appendStyleColor(component, color)</c>.</summary>
    public static void AppendStyleColor(IStyleComponent component, Color color)
        => AppendStyle(component, STYLE_COLOR + CreateHexColorString(color));

    /// <summary>Java <c>setStyleColor(component, color)</c>.</summary>
    public static void SetStyleColor(IStyleComponent component, Color color)
        => component.SetStyle(STYLE_COLOR + CreateHexColorString(color));

    /// <summary>Java <c>appendStyleBackgroundColor(component, color)</c>.</summary>
    public static void AppendStyleBackgroundColor(IStyleComponent component, Color color)
        => AppendStyle(component, STYLE_BACKGROUND_COLOR + CreateHexColorString(color));

    /// <summary>Java <c>setStyleBackgroundColor(component, color)</c>.</summary>
    public static void SetStyleBackgroundColor(IStyleComponent component, Color color)
        => component.SetStyle(STYLE_BACKGROUND_COLOR + CreateHexColorString(color));
}
