namespace Compiere.Swing;

/// <summary>
/// Theme extension contract: the extra field colours a theme can expose and the UI-property keys they are published
/// under. Port of <c>org.compiere.swing.ExtendedTheme</c>.
/// </summary>
/// <remarks>
/// <para>Java declares this as an interface implemented by the look-and-feel/theme classes. The port keeps the same
/// members: the colour getters, <see cref="SetUIProperties"/>, and the <c>DEFAULT_*</c> values and key names. A Swing
/// <c>ColorUIResource</c> is a <see cref="Color"/>.</para>
/// <para>The <c>DEFAULT_*</c> values are static interface properties (Java static fields) so callers can read them without
/// an instance, exactly like <c>ExtendedTheme.DEFAULT_ERROR_BG</c>; the interface's instance getters are implemented by
/// the themes that carry matching fields.</para>
/// </remarks>
public interface ExtendedTheme
{
    /// <summary>White (Java <c>getWhite</c>).</summary>
    /// <returns>the colour.</returns>
    Color GetWhite();

    /// <summary>Black (Java <c>getBlack</c>).</summary>
    /// <returns>the colour.</returns>
    Color GetBlack();

    /// <summary>Error text foreground (Java <c>getErrorForeground</c>).</summary>
    /// <returns>the colour.</returns>
    Color GetErrorForeground();

    /// <summary>Error field background (Java <c>getErrorBackground</c>).</summary>
    /// <returns>the colour.</returns>
    Color GetErrorBackground();

    /// <summary>Inactive field background (Java <c>getInactiveBackground</c>).</summary>
    /// <returns>the colour.</returns>
    Color GetInactiveBackground();

    /// <summary>Mandatory field background (Java <c>getMandatoryBackground</c>).</summary>
    /// <returns>the colour.</returns>
    Color GetMandatoryBackground();

    /// <summary>Info field background (Java <c>getInfoBackground</c>).</summary>
    /// <returns>the colour.</returns>
    Color GetInfoBackground();

    /// <summary>Publishes the theme colours into the UI-property map (Java <c>setUIProperties(Map)</c>).</summary>
    /// <param name="propertyMap">the property map.</param>
    void SetUIProperties(IDictionary<object, object?> propertyMap);

    /// <summary>Default background of mandatory fields (Java <c>DEFAULT_MANDATORY_BG</c>).</summary>
    static Color DEFAULT_MANDATORY_BG => Color.FromArgb(224, 224, 255);	//	blue-isch

    /// <summary>Default background of fields in error (Java <c>DEFAULT_ERROR_BG</c>).</summary>
    static Color DEFAULT_ERROR_BG => Color.FromArgb(255, 204, 204);		//	red-isch

    /// <summary>Default foreground of error text (Java <c>DEFAULT_ERROR_FG</c>).</summary>
    static Color DEFAULT_ERROR_FG => Color.FromArgb(204, 0, 0);			//	dark red

    /// <summary>Default background of inactive fields (Java <c>DEFAULT_INACTIVE_BG</c>).</summary>
    static Color DEFAULT_INACTIVE_BG => Color.FromArgb(234, 234, 234);	//	light gray

    /// <summary>Default background of info fields (Java <c>DEFAULT_INFO_BG</c>).</summary>
    static Color DEFAULT_INFO_BG => Color.FromArgb(253, 237, 207);		//	light yellow

    /// <summary>Default background of selected fields (Java <c>DEFAULT_SELECTED_BG</c>).</summary>
    static Color DEFAULT_SELECTED_BG => Color.FromArgb(240, 248, 255);	//	light gray

    /// <summary>Default background of read-only fields (Java <c>DEFAULT_READONLY_BG</c>).</summary>
    static Color DEFAULT_READONLY_BG => Color.FromArgb(255, 245, 238);	//	light yellow

    /// <summary>UI-property key of the error background (Java <c>ERROR_BG_KEY</c>).</summary>
    const string ERROR_BG_KEY = "TextField.errorBackground";

    /// <summary>UI-property key of the error foreground (Java <c>ERROR_FG_KEY</c>).</summary>
    const string ERROR_FG_KEY = "TextField.errorForeground";

    /// <summary>UI-property key of the mandatory background (Java <c>MANDATORY_BG_KEY</c>).</summary>
    const string MANDATORY_BG_KEY = "TextField.mandatoryBackground";

    /// <summary>UI-property key of the inactive background (Java <c>INACTIVE_BG_KEY</c>).</summary>
    const string INACTIVE_BG_KEY = "TextField.inactiveBackground";

    /// <summary>UI-property key of the info background (Java <c>INFO_BG_KEY</c>).</summary>
    const string INFO_BG_KEY = "Info.background";

    /// <summary>UI-property key of the selected background (Java <c>SELECTED_BG_KEY</c>).</summary>
    const string SELECTED_BG_KEY = "TextField.selectedBackground";

    /// <summary>UI-property key of the read-only background (Java <c>READONLY_BG_KEY</c>).</summary>
    const string READONLY_BG_KEY = "TextField.readonlyBackground";
}
