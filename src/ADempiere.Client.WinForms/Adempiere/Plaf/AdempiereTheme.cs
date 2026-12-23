using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Plaf;

/// <summary>
/// The Adempiere theme: a warm grey/gold palette based on GTK2-Gilouche and the Tango icon set. Port of
/// <c>org.adempiere.plaf.AdempiereTheme</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the JGoodies <c>PlasticTheme</c>; the port derives from <see cref="CompiereTheme"/> (the port's theme
/// type) and overrides the same accessors with the same values. <c>ColorUIResource</c>/<c>FontUIResource</c> are
/// <see cref="Color"/>/<see cref="Font"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Toolkit.getDefaultToolkit().getScreenSize()</c> for the font-size step becomes
/// <see cref="SystemInformation.PrimaryMonitorSize"/>.</item>
/// <item><c>Font.getFont(uiKey, fallback)</c> becomes the port's font factory (the same fallback behaviour).</item>
/// <item><c>PlasticScrollBarUI.MAX_BUMPS_WIDTH_KEY</c> is the JGoodies key <c>ScrollBar.maxBumpsWidth</c>; the entry is
/// kept so the table is identical, although WinForms scrollbars do not read it.</item>
/// <item>As in Java, the colour getters run <c>ColorBlind.getDichromatColorUIResource</c>; the port calls the ported
/// <see cref="ColorBlind"/>.</item>
/// </list>
/// </remarks>
public class AdempiereTheme : CompiereTheme
{
    /// <summary>Theme name (Java <c>NAME</c>, initialized from <c>s_name</c>).</summary>
    public const string NAME = "Adempiere Theme";

    /// <summary>Theme name (Java <c>s_name</c>).</summary>
    protected static new string s_name = NAME;

    /// <summary>Logger (Java <c>log</c>).</summary>
    protected static new readonly CLogger Log = CLogger.GetCLogger(typeof(AdempiereTheme));

    /// <summary>Active theme (Java <c>s_theme</c>).</summary>
    protected static new AdempiereTheme? s_theme;

    /// <summary>Blue 103,152,203 (Java <c>primary0</c>).</summary>
    public static new Color primary0 = Color.FromArgb(103, 152, 203);

    /// <summary>Blue 101,138,187 (Java <c>primary1</c>).</summary>
    public static new Color primary1 = Color.FromArgb(101, 138, 187);

    /// <summary>Blue 103,152,203 (Java <c>primary2</c>).</summary>
    public static new Color primary2 = Color.FromArgb(103, 152, 203);

    /// <summary>Blue 233,238,245 (Java <c>primary3</c>).</summary>
    public static new Color primary3 = Color.FromArgb(233, 238, 245);

    /// <summary>Black (Java <c>secondary0</c>, an instance field).</summary>
    public new readonly Color secondary0 = Color.Black;

    /// <summary>Gray 190,179,153 (Java <c>secondary1</c>).</summary>
    public static new Color secondary1 = Color.FromArgb(190, 179, 153);

    /// <summary>Gray 196,189,174 (Java <c>secondary2</c>).</summary>
    public static new Color secondary2 = Color.FromArgb(196, 189, 174);

    /// <summary>Warm background 251,248,241 (Java <c>secondary3</c>).</summary>
    public static new Color secondary3 = Color.FromArgb(251, 248, 241);

    /// <summary>White (Java <c>secondary4</c>, an instance field).</summary>
    public new readonly Color secondary4 = Color.White;

    /// <summary>Black (Java <c>black</c>).</summary>
    public static new Color black = Color.Black;

    /// <summary>White (Java <c>white</c>).</summary>
    public static new Color white = Color.White;

    /// <summary>Mandatory-field background, 205,225,245 (Java <c>mandatory</c>).</summary>
    public static new Color mandatory = Color.FromArgb(205, 225, 245);

    /// <summary>Error-field background, 255,204,204 (Java <c>error</c>).</summary>
    public static new Color error = Color.FromArgb(255, 204, 204);

    /// <summary>Inactive-field background, 241,239,222 (Java <c>inactive</c>).</summary>
    public static new Color inactive = Color.FromArgb(241, 239, 222);

    /// <summary>Info-field background, 251,248,251 (Java <c>info</c>).</summary>
    public static new Color info = Color.FromArgb(251, 248, 251);

    /// <summary>OK text colour, 0,153,255 (Java <c>txt_ok</c>).</summary>
    public static new Color txt_ok = Color.FromArgb(0, 153, 255);

    /// <summary>Error text colour, 255,0,51 (Java <c>txt_error</c>).</summary>
    public static new Color txt_error = Color.FromArgb(255, 0, 51);

    /// <summary>Control font cache (Java <c>controlFont</c>).</summary>
    public static new Font? controlFont;

    /// <summary>System font cache (Java <c>systemFont</c>).</summary>
    public static new Font? systemFont;

    /// <summary>User font cache (Java <c>userFont</c>).</summary>
    public static new Font? userFont;

    /// <summary>Small font cache (Java <c>smallFont</c>).</summary>
    public static new Font? smallFont;

    /// <summary>Window-title font cache (Java <c>windowFont</c>).</summary>
    public static new Font? windowFont;

    /// <summary>Menu font cache (Java <c>menuFont</c>).</summary>
    public static new Font? menuFont;

    /// <summary>Default font family — the Windows system font family ((SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont); user request: use the system font,
    /// documented deviation from Java's logical Dialog).</summary>
    public new static readonly string FONT_DEFAULT = (SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont).FontFamily.Name;

    /// <summary>Font size, adjusted to the screen width in the static initializer (Java <c>FONT_SIZE</c>).</summary>
    public static new int FONT_SIZE = 12;

    /// <summary>Key of the JGoodies scrollbar bump width (Java <c>PlasticScrollBarUI.MAX_BUMPS_WIDTH_KEY</c>).</summary>
    private const string MaxBumpsWidthKey = "ScrollBar.maxBumpsWidth";

    static AdempiereTheme()
    {
        //	Java: set the font size based on the screen resolution. The order matters: the static block that assigns
        //	s_theme runs before the FONT_SIZE block in the Java file, but Java's theme fonts are only created on the first
        //	getter call (after class initialisation). The port builds the theme instance first as well, so the size has to
        //	be fixed BEFORE any font can be cached - otherwise every theme font keeps the 12 pt default.
        //	User request: use the Windows system font and its size ((SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont) — family and point size) instead of Java's
        //	logical "Dialog" family with the screen-resolution FONT_SIZE table. The offset fonts keep their Java +2/-2 offsets.
        FONT_SIZE = (int)Math.Round((SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont).SizeInPoints);

        s_theme = new AdempiereTheme();
    }

    /// <summary>The theme name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public override string GetName() => s_name;

    /// <summary>The theme name (Java <c>toString</c>).</summary>
    /// <returns>the name.</returns>
    public override string ToString() => GetName();

    /// <summary>Sets the defaults (Java <c>setDefault</c>; empty in this class, overridden by Innova).</summary>
    protected override void SetDefault()
    {
    }

    /// <summary>Primary 1 (Java <c>getPrimary1</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary1() => ColorBlind.GetDichromatColor(primary1);

    /// <summary>Primary 2 (Java <c>getPrimary2</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary2() => ColorBlind.GetDichromatColor(primary2);

    /// <summary>Primary 3 (Java <c>getPrimary3</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary3() => ColorBlind.GetDichromatColor(primary3);

    /// <summary>Secondary 0 (Java <c>getSecondary0</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary0() => ColorBlind.GetDichromatColor(secondary0);

    /// <summary>Secondary 1 (Java <c>getSecondary1</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary1() => ColorBlind.GetDichromatColor(secondary1);

    /// <summary>Secondary 2 (Java <c>getSecondary2</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary2() => ColorBlind.GetDichromatColor(secondary2);

    /// <summary>Secondary 3 (Java <c>getSecondary3</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary3() => ColorBlind.GetDichromatColor(secondary3);

    /// <summary>Secondary 4 (Java <c>getSecondary4</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary4() => ColorBlind.GetDichromatColor(secondary4);

    /// <summary>Black (Java <c>getBlack</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetBlack() => ColorBlind.GetDichromatColor(black);

    /// <summary>White (Java <c>getWhite</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetWhite() => ColorBlind.GetDichromatColor(white);

    /// <summary>Mandatory-field background (Java field <c>mandatory</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetMandatory() => mandatory;

    /// <summary>Error-field background (Java field <c>error</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetError() => error;

    /// <summary>Inactive-field background (Java field <c>inactive</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetInactive() => inactive;

    /// <summary>Info-field background (Java field <c>info</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetInfo() => info;

    /// <summary>OK text colour (Java field <c>txt_ok</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetTextOk() => txt_ok;

    /// <summary>Error text colour (Java field <c>txt_error</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetTextError() => txt_error;

    /// <summary>Control font (Java <c>_getControlTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font _GetControlTextFont()
        => controlFont ??= CreateFont(FONT_DEFAULT, FontStyle.Regular, FONT_SIZE);

    /// <summary>Control font (Java <c>getControlTextFont</c>).</summary>
    /// <returns>the font.</returns>
    public override Font GetControlTextFont() => _GetControlTextFont();

    /// <summary>System font (Java <c>_getSystemTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font _GetSystemTextFont()
        => systemFont ??= CreateFont(FONT_DEFAULT, FontStyle.Regular, FONT_SIZE);

    /// <summary>System font (Java <c>getSystemTextFont</c>).</summary>
    /// <returns>the font.</returns>
    public override Font GetSystemTextFont() => _GetSystemTextFont();

    /// <summary>User font (Java <c>_getUserTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font _GetUserTextFont()
        => userFont ??= CreateFont(FONT_DEFAULT, FontStyle.Regular, FONT_SIZE);

    /// <summary>User font (Java <c>getUserTextFont</c>).</summary>
    /// <returns>the font.</returns>
    public override Font GetUserTextFont() => _GetUserTextFont();

    /// <summary>Menu font (Java <c>_getMenuTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font _GetMenuTextFont()
        => menuFont ??= CreateFont(FONT_DEFAULT, FontStyle.Regular, FONT_SIZE);

    /// <summary>Menu font (Java <c>getMenuTextFont</c>).</summary>
    /// <returns>the font.</returns>
    public override Font GetMenuTextFont() => _GetMenuTextFont();

    /// <summary>Window-title font (Java <c>_getWindowTitleFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font _GetWindowTitleFont()
        => windowFont ??= CreateFont(FONT_DEFAULT, FontStyle.Bold, FONT_SIZE + 2);

    /// <summary>Window-title font (Java <c>getWindowTitleFont</c>).</summary>
    /// <returns>the font.</returns>
    public override Font GetWindowTitleFont() => _GetWindowTitleFont();

    /// <summary>Small font (Java <c>_getSubTextFont</c>).</summary>
    /// <returns>the font.</returns>
    protected static Font _GetSubTextFont()
        => smallFont ??= CreateFont(FONT_DEFAULT, FontStyle.Regular, FONT_SIZE - 2);

    /// <summary>Small font (Java <c>getSubTextFont</c>).</summary>
    /// <returns>the font.</returns>
    public override Font GetSubTextFont() => _GetSubTextFont();

    /// <summary>Formats a colour like the Java <c>getColorAsString</c> duplicate in this class.</summary>
    /// <param name="c">the colour; <see langword="null"/> formats as the system control colour.</param>
    /// <returns>the text.</returns>
    public static string GetColorAsString(Color? c) => ThemeUtils.GetColorAsString(c);

    /// <summary>Focus colour (Java <c>getFocusColor</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetFocusColor() => GetPrimary2();

    /// <summary>Primary control shadow (Java <c>getPrimaryControlShadow</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimaryControlShadow() => GetPrimary3();

    /// <summary>Primary control highlight (the Java <c>PlasticTheme</c> role; primary 2).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimaryControlHighlight() => GetPrimary2();

    /// <summary>Menu selected background (Java <c>getMenuSelectedBackground</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetMenuSelectedBackground() => GetPrimary1();

    /// <summary>Menu selected foreground (Java <c>getMenuSelectedForeground</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetMenuSelectedForeground() => GetWhite();

    /// <summary>Menu item background (Java <c>getMenuItemBackground</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetMenuItemBackground() => GetWhite();

    /// <summary>Toggle-button check colour (Java <c>getToggleButtonCheckColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color GetToggleButtonCheckColor() => Color.FromArgb(220, 241, 203);

    /// <summary>
    /// Publishes the theme's scrollbar, tab and field colours (Java <c>addCustomEntriesToTable</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    public override void AddCustomEntriesToTable(UIDefaults table)
    {
        ArgumentNullException.ThrowIfNull(table);
        base.AddCustomEntriesToTable(table);

        table.PutDefaults(
            "ScrollBar.thumbHighlight", GetPrimaryControlHighlight(),
            MaxBumpsWidthKey, 22,
            //	Java repeats the key; the last value wins.
            MaxBumpsWidthKey, 30,
            "TabbedPane.selectHighlight", Color.FromArgb(231, 218, 188),
            ExtendedTheme.ERROR_BG_KEY, error,
            ExtendedTheme.ERROR_FG_KEY, txt_error,
            ExtendedTheme.INACTIVE_BG_KEY, inactive,
            ExtendedTheme.INFO_BG_KEY, info,
            ExtendedTheme.MANDATORY_BG_KEY, mandatory);
    }

    /// <summary>
    /// Creates a font, falling back to the default UI font when the family is missing (Java's <c>try/catch</c> around
    /// <c>Font.getFont</c>).
    /// </summary>
    /// <param name="family">the family.</param>
    /// <param name="style">the style.</param>
    /// <param name="size">the size in points.</param>
    /// <returns>the font.</returns>
    private static Font CreateFont(string family, FontStyle style, int size)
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