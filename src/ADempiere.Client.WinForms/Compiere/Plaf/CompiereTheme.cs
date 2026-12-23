using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Plaf;

/// <summary>
/// Application theme: the colours and fonts the client uses. Port of <c>org.compiere.plaf.CompiereTheme</c>.
/// </summary>
/// <remarks>
/// <para>Java's <c>CompiereTheme</c> extends the Swing <c>MetalTheme</c> and is installed as the look-and-feel, so every
/// Swing component draws itself with these colours. The port keeps the class â€” same name, same namespace, same fields and
/// getters â€” as the <b>theme data source</b>: the WinForms controls take their <c>BackColor</c>/<c>ForeColor</c>/<c>Font</c>
/// from it, but they keep the **default control rendering**. No owner-draw, no custom paint, no control subclass.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalTheme</c>/<c>ColorUIResource</c>/<c>FontUIResource</c> have no counterpart: the theme exposes
/// <see cref="Color"/> and <see cref="Font"/> values directly.</item>
/// <item>Java wraps every getter in <c>ColorBlind.getDichromatColorUIResource(...)</c>, which recolours for colour-blind
/// users through large dichromat matrices. <see cref="Compiere.Swing.ColorBlind"/> is ported, so the getters apply the
/// same conversion (a no-op while the simulation mode is <c>NORMAL</c>).</item>
/// <item>The getters are <c>virtual</c> and <see cref="SetDefault"/> is overridable, because Java's <c>MetalTheme</c>
/// getters are virtual and every theme subclass overrides them.</item>
/// <item><c>Font.getFont("swing.plaf.metal.*Font")</c> reads the Swing UI defaults; the port resolves the font from
/// <see cref="FONT_DEFAULT"/> and <see cref="FONT_SIZE"/> (what Java falls back to when the property is absent).</item>
/// </list>
/// </remarks>
public class CompiereTheme
{
    /// <summary>
    /// Default font family â€” the Windows system font family (<see cref="(SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont)"/>; user request: use the system font,
    /// documented deviation from Java's logical <c>Dialog</c>).
    /// </summary>
    public static readonly string FONT_DEFAULT = (SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont).FontFamily.Name;

    /// <summary>
    /// Default font size â€” the Windows system font size (<see cref="(SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont)"/>; user request, documented deviation from
    /// Java's <c>FONT_SIZE</c> 12).
    /// </summary>
    public static readonly int FONT_SIZE = (int)Math.Round((SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont).SizeInPoints);

    /// <summary>Logger (Java <c>CompiereTheme.log</c>).</summary>
    protected static readonly CLogger Log = CLogger.GetCLogger(typeof(CompiereTheme));

    /// <summary>Theme name (Java <c>s_name</c>).</summary>
    protected static string s_name = "Compiere Theme";

    /// <summary>Active theme (Java <c>s_theme</c>), the blue-metal variant.</summary>
    protected static CompiereTheme s_theme = new CompiereThemeBlueMetal();

    /// <summary>Blue 51,51,102 (Java <c>primary0</c>).</summary>
    protected static Color primary0 = Color.FromArgb(51, 51, 102);

    /// <summary>Blue 102,102,153 (Java <c>primary1</c>).</summary>
    protected static Color primary1 = Color.FromArgb(102, 102, 153);

    /// <summary>Blue 153,153,204 (Java <c>primary2</c>).</summary>
    protected static Color primary2 = Color.FromArgb(153, 153, 204);

    /// <summary>Blue 204,204,255 (Java <c>primary3</c>).</summary>
    protected static Color primary3 = Color.FromArgb(204, 204, 255);

    /// <summary>Black (Java <c>secondary0</c>, an instance field in Java).</summary>
    protected readonly Color secondary0 = Color.FromArgb(0, 0, 0);

    /// <summary>Gray 102,102,102 (Java <c>secondary1</c>).</summary>
    protected static Color secondary1 = Color.FromArgb(102, 102, 102);

    /// <summary>Gray 153,153,153 (Java <c>secondary2</c>).</summary>
    protected static Color secondary2 = Color.FromArgb(153, 153, 153);

    /// <summary>BlueGray background (Java <c>secondary3</c>).</summary>
    protected static Color secondary3 = Color.FromArgb(205, 215, 231);

    /// <summary>White (Java <c>secondary4</c>, an instance field in Java).</summary>
    protected readonly Color secondary4 = Color.FromArgb(255, 255, 255);

    /// <summary>Black (Java <c>black</c>).</summary>
    protected static Color black = Color.Black;

    /// <summary>White (Java <c>white</c>).</summary>
    protected static Color white = Color.White;

    /// <summary>Background of mandatory fields (Java <c>mandatory</c>).</summary>
    protected static Color mandatory = Color.FromArgb(224, 224, 255);

    /// <summary>Background of fields in error (Java <c>error</c>).</summary>
    protected static Color error = Color.FromArgb(255, 204, 204);

    /// <summary>Background of inactive fields (Java <c>inactive</c>).</summary>
    protected static Color inactive = Color.FromArgb(234, 234, 234);

    /// <summary>Background of info fields (Java <c>info</c>).</summary>
    protected static Color info = Color.FromArgb(253, 237, 207);

    /// <summary>Foreground of OK text (Java <c>txt_ok</c>).</summary>
    protected static Color txt_ok = Color.FromArgb(51, 51, 102);

    /// <summary>Foreground of error text (Java <c>txt_error</c>).</summary>
    protected static Color txt_error = Color.FromArgb(204, 0, 0);

    /// <summary>Control font (Java <c>controlFont</c>).</summary>
    protected static Font? controlFont;

    /// <summary>System font (Java <c>systemFont</c>).</summary>
    protected static Font? systemFont;

    /// <summary>User font (Java <c>userFont</c>).</summary>
    protected static Font? userFont;

    /// <summary>Small font (Java <c>smallFont</c>).</summary>
    protected static Font? smallFont;

    /// <summary>Window title font (Java <c>windowFont</c>).</summary>
    protected static Font? windowFont;

    /// <summary>Menu font (Java <c>menuFont</c>).</summary>
    protected static Font? menuFont;

    /// <summary>Creates the theme (Java no-op constructor).</summary>
    public CompiereTheme()
    {
    }

    /// <summary>The theme name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public virtual string GetName() => s_name;

    /// <summary>The theme name (Java <c>toString</c>).</summary>
    /// <returns>the name.</returns>
    public override string ToString() => s_name;

    /// <summary>Sets the default colours (Java <c>setDefault</c>; empty in the base class).</summary>
    protected virtual void SetDefault()
    {
    }

    /// <summary>Whether the theme is the active one (convenience for the client).</summary>
    /// <returns>the active theme.</returns>
    public static CompiereTheme GetTheme() => s_theme;

    /// <summary>Primary 1 â€” blue (Java <c>getPrimary1</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetPrimary1() => ColorBlind.GetDichromatColor(primary1);

    /// <summary>Primary 2 (Java <c>getPrimary2</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetPrimary2() => ColorBlind.GetDichromatColor(primary2);

    /// <summary>Primary 3 (Java <c>getPrimary3</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetPrimary3() => ColorBlind.GetDichromatColor(primary3);

    /// <summary>Secondary 0 (Java <c>getSecondary0</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetSecondary0() => ColorBlind.GetDichromatColor(secondary0);

    /// <summary>Secondary 1 (Java <c>getSecondary1</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetSecondary1() => ColorBlind.GetDichromatColor(secondary1);

    /// <summary>Secondary 2 (Java <c>getSecondary2</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetSecondary2() => ColorBlind.GetDichromatColor(secondary2);

    /// <summary>Secondary 3 (window background, Java <c>getSecondary3</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetSecondary3() => ColorBlind.GetDichromatColor(secondary3);

    /// <summary>Secondary 4 (Java <c>getSecondary4</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetSecondary4() => ColorBlind.GetDichromatColor(secondary4);

    /// <summary>Black (Java <c>getBlack</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetBlack() => ColorBlind.GetDichromatColor(black);

    /// <summary>White (Java <c>getWhite</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetWhite() => ColorBlind.GetDichromatColor(white);

    /// <summary>Mandatory-field background (the Java field <c>mandatory</c>; MetalTheme exposes no getter).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetMandatory() => mandatory;

    /// <summary>Error-field background (the Java field <c>error</c>; MetalTheme exposes no getter).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetError() => error;

    /// <summary>Inactive-field background (the Java field <c>inactive</c>; MetalTheme exposes no getter).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetInactive() => inactive;

    /// <summary>Info-field background (the Java field <c>info</c>; MetalTheme exposes no getter).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetInfo() => info;

    /// <summary>OK text colour (Java <c>txt_ok</c>, exposed by <c>MetalTheme.getUserTextColor</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetTextOk() => txt_ok;

    /// <summary>Error text colour (the Java field <c>txt_error</c>; MetalTheme exposes no getter).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetTextError() => txt_error;

    /**********************************************************************
     *  The remaining <c>MetalTheme</c> accessors, so callers written against the JDK API (for example
     *  <c>AdempierePLAF.getPrimary1()</c>) keep working. The mappings are MetalTheme's own.
     **********************************************************************/

    /// <summary>Primary control dark shadow â€” primary 1 in Metal (Java <c>getPrimaryControlDarkShadow</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetPrimaryControlDarkShadow() => ColorBlind.GetDichromatColor(primary1);

    /// <summary>Primary control shadow â€” primary 2 in Metal (Java <c>getPrimaryControlShadow</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetPrimaryControlShadow() => ColorBlind.GetDichromatColor(primary2);

    /// <summary>Primary control â€” primary 3 in Metal (Java <c>getPrimaryControl</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetPrimaryControl() => ColorBlind.GetDichromatColor(primary3);

    /// <summary>Primary control highlight (Java <c>getPrimaryControlHighlight</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetPrimaryControlHighlight() => ColorBlind.GetDichromatColor(secondary2);

    /// <summary>Control colour â€” secondary 3 (Java <c>getControl</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetControl() => ColorBlind.GetDichromatColor(secondary3);

    /// <summary>Control shadow â€” secondary 2 (Java <c>getControlShadow</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetControlShadow() => ColorBlind.GetDichromatColor(secondary2);

    /// <summary>Control dark shadow â€” secondary 1 (Java <c>getControlDarkShadow</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetControlDarkShadow() => ColorBlind.GetDichromatColor(secondary1);

    /// <summary>Control highlight (Java <c>getControlHighlight</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetControlHighlight() => ColorBlind.GetDichromatColor(secondary2);

    /// <summary>User text colour â€” the OK text colour (Java <c>getUserTextColor</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetUserTextColor() => ColorBlind.GetDichromatColor(txt_ok);

    /// <summary>Window background â€” secondary 3 (Java <c>getWindowBackground</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetWindowBackground() => ColorBlind.GetDichromatColor(secondary3);

    /// <summary>Menu text colour â€” black (Java <c>getMenuTextColor</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetMenuTextColor() => ColorBlind.GetDichromatColor(black);

    /// <summary>Focus colour (Java <c>getFocusColor</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetFocusColor() => ColorBlind.GetDichromatColor(secondary2);

    /// <summary>Text highlight colour (Java <c>getTextHighlightColor</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetTextHighlightColor() => ColorBlind.GetDichromatColor(primary2);

    /// <summary>Highlighted text colour (Java <c>getHighlightedTextColor</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetHighlightedTextColor() => ColorBlind.GetDichromatColor(white);

    /// <summary>Selected-menu background (Java <c>getMenuSelectedBackground</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetMenuSelectedBackground() => ColorBlind.GetDichromatColor(primary2);

    /// <summary>Selected-menu foreground (Java <c>getMenuSelectedForeground</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetMenuSelectedForeground() => ColorBlind.GetDichromatColor(black);

    /// <summary>Menu-item background (Java <c>getMenuItemBackground</c>).</summary>
    /// <returns>the colour.</returns>
    public virtual Color GetMenuItemBackground() => ColorBlind.GetDichromatColor(secondary3);

    /// <summary>Control font (Java <c>_getControlTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font GetControlTextFontValue() => controlFont ??= CreateFont(FONT_DEFAULT, FONT_SIZE,
        FontStyle.Regular);

    /// <summary>Control font.</summary>
    /// <returns>the font.</returns>
    public virtual Font GetControlTextFont() => GetControlTextFontValue();

    /// <summary>System font (Java <c>_getSystemTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font GetSystemTextFontValue() => systemFont ??= CreateFont(FONT_DEFAULT, FONT_SIZE,
        FontStyle.Regular);

    /// <summary>System font.</summary>
    /// <returns>the font.</returns>
    public virtual Font GetSystemTextFont() => GetSystemTextFontValue();

    /// <summary>User font (Java <c>_getUserTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font GetUserTextFontValue() => userFont ??= CreateFont(FONT_DEFAULT, FONT_SIZE,
        FontStyle.Regular);

    /// <summary>User font.</summary>
    /// <returns>the font.</returns>
    public virtual Font GetUserTextFont() => GetUserTextFontValue();

    /// <summary>Menu font (Java <c>_getMenuTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font GetMenuTextFontValue() => menuFont ??= CreateFont(FONT_DEFAULT, FONT_SIZE,
        FontStyle.Regular);

    /// <summary>Menu font.</summary>
    /// <returns>the font.</returns>
    public virtual Font GetMenuTextFont() => GetMenuTextFontValue();

    /// <summary>Window title font (Java <c>_getWindowTitleFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font GetWindowTitleFontValue() => windowFont ??= CreateFont(FONT_DEFAULT, FONT_SIZE + 2,
        FontStyle.Bold);

    /// <summary>Window title font.</summary>
    /// <returns>the font.</returns>
    public virtual Font GetWindowTitleFont() => GetWindowTitleFontValue();

    /// <summary>Small font (Java <c>_getSubTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font GetSubTextFontValue() => smallFont ??= CreateFont(FONT_DEFAULT, FONT_SIZE - 2,
        FontStyle.Regular);

    /// <summary>Small font.</summary>
    /// <returns>the font.</returns>
    public virtual Font GetSubTextFont() => GetSubTextFontValue();

    /// <summary>
    /// Publishes the field-state colours under their extended-theme keys (Java <c>addCustomEntriesToTable</c>). The values
    /// are the raw fields, not the dichromat-converted getters, exactly as in Java.
    /// </summary>
    /// <param name="table">the UI-property table.</param>
    public virtual void AddCustomEntriesToTable(UIDefaults table)
    {
        ArgumentNullException.ThrowIfNull(table);

        table.PutDefaults(
            ExtendedTheme.ERROR_BG_KEY, error,
            ExtendedTheme.ERROR_FG_KEY, txt_error,
            ExtendedTheme.INACTIVE_BG_KEY, inactive,
            ExtendedTheme.INFO_BG_KEY, info,
            ExtendedTheme.MANDATORY_BG_KEY, mandatory);
    }

    /// <summary>
    /// Creates a font with the given family/size/style, falling back to the default UI font when the family is missing
    /// (Java's <c>catch</c> around <c>Font.getFont</c> did the same).
    /// </summary>
    /// <param name="family">font family.</param>
    /// <param name="size">size in points.</param>
    /// <param name="style">style.</param>
    /// <returns>the font.</returns>
    private static Font CreateFont(string family, int size, FontStyle style)
    {
        try
        {
            var font = new Font(family, size, style);
            return font.Name.Equals(family, StringComparison.OrdinalIgnoreCase)
                ? font
                : new Font((SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont).FontFamily, size, style);
        }
        catch (Exception exception)
        {
            Log.Fine(exception.Message);
            return new Font((SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont).FontFamily, size, style);
        }
    }
}
