using System.Globalization;
using Compiere.Plaf;

namespace Compiere.Swing;

/// <summary>
/// Serialisation helpers for theme colours and fonts, plus the UI-property keys a theme is stored under. Port of
/// <c>org.compiere.swing.ThemeUtils</c>.
/// </summary>
/// <remarks>
/// <para>Java stores a colour as <c>[r=102,g=102,b=153,a=255]</c> and a font as
/// <c>javax.swing.plaf.FontUIResource[family=…,name=…,style=…,size=…]</c>; those strings are written into the client's
/// properties file, so the port reproduces both formats byte for byte. A properties file written by the Java client
/// therefore parses here and vice versa.</para>
/// <para><b>Documented substitutions:</b> <c>ColorUIResource</c>/<c>FontUIResource</c> are <see cref="Color"/>/<see
/// cref="Font"/>; <c>java.util.Properties</c> is <see cref="IDictionary{TKey,TValue}"/> of string to nullable string;
/// <c>MetalTheme</c> is <see cref="CompiereTheme"/> (the port's theme type). The font style names keep Java's
/// <c>plain/bold/italic/bolditalic</c> spelling.</para>
/// </remarks>
public static class ThemeUtils
{
    private static readonly Compiere.Util.CLogger Log = Compiere.Util.CLogger.GetCLogger(typeof(ThemeUtils));

    /// <summary>
    /// Formats a colour the way the client persists it (Java <c>getColorAsString</c>). <see langword="null"/> formats as
    /// the system control colour, as Java did.
    /// </summary>
    /// <param name="c">the colour.</param>
    /// <returns><c>[r=102,g=102,b=153,a=255]</c>.</returns>
    public static string GetColorAsString(Color? c)
    {
        c ??= SystemColors.Control;
        return "[r=" + c.Value.R
                   + ",g=" + c.Value.G
                   + ",b=" + c.Value.B
                   + ",a=" + c.Value.A
                   + "]";
    }

    /// <summary>
    /// Parses a colour written by <see cref="GetColorAsString"/> (Java <c>parseColor</c>). Both the 3-component and the
    /// 4-component form are accepted.
    /// </summary>
    /// <param name="information">the text.</param>
    /// <param name="stdColor">the colour to return when parsing fails.</param>
    /// <returns>the colour.</returns>
    public static Color? ParseColor(string? information, Color? stdColor)
    {
        if (information is null || information.Trim().Length == 0)
        {
            return stdColor;
        }

        try
        {
            var red = int.Parse(
                information[(information.IndexOf("r=", StringComparison.Ordinal) + 2)..information.IndexOf(",g=", StringComparison.Ordinal)],
                CultureInfo.InvariantCulture);
            var green = int.Parse(
                information[(information.IndexOf("g=", StringComparison.Ordinal) + 2)..information.IndexOf(",b=", StringComparison.Ordinal)],
                CultureInfo.InvariantCulture);
            int blue;
            var alpha = 255;
            if (information.IndexOf("a=", StringComparison.Ordinal) == -1)
            {
                blue = int.Parse(
                    information[(information.IndexOf("b=", StringComparison.Ordinal) + 2)..information.IndexOf(']')],
                    CultureInfo.InvariantCulture);
            }
            else
            {
                blue = int.Parse(
                    information[(information.IndexOf("b=", StringComparison.Ordinal) + 2)..information.IndexOf(",a=", StringComparison.Ordinal)],
                    CultureInfo.InvariantCulture);
                alpha = int.Parse(
                    information[(information.IndexOf("a=", StringComparison.Ordinal) + 2)..information.IndexOf(']')],
                    CultureInfo.InvariantCulture);
            }

            return Color.FromArgb(alpha, red, green, blue);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or OverflowException)
        {
            Log.Config(information + " - cannot parse: " + exception);
        }

        return stdColor;
    }

    /// <summary>
    /// Parses a font written as <c>…[family=dialog.bold,name=Dialog,style=bold,size=12]</c> (Java <c>parseFont</c>).
    /// </summary>
    /// <param name="information">the text.</param>
    /// <param name="stdFont">the font to return when parsing fails.</param>
    /// <returns>the font.</returns>
    public static Font? ParseFont(string? information, Font? stdFont)
    {
        if (information is null || information.Trim().Length == 0)
        {
            return stdFont;
        }

        try
        {
            var name = information[
                (information.IndexOf("name=", StringComparison.Ordinal) + 5)..information.IndexOf(",style=", StringComparison.Ordinal)];
            var styleName = information[
                (information.IndexOf("style=", StringComparison.Ordinal) + 6)..information.IndexOf(",size=", StringComparison.Ordinal)];
            var style = styleName switch
            {
                "bold" => FontStyle.Bold,
                "italic" => FontStyle.Italic,
                "bolditalic" => FontStyle.Bold | FontStyle.Italic,
                _ => FontStyle.Regular,
            };
            var size = int.Parse(
                information[(information.IndexOf(",size=", StringComparison.Ordinal) + 6)..information.LastIndexOf(']')],
                CultureInfo.InvariantCulture);

            return new Font(name, size, style);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or OverflowException)
        {
            Log.Config(information + " - cannot parse: " + exception);
        }

        return stdFont;
    }

    /// <summary>Key of the primary 1 colour (Java <c>P_Primary1</c>).</summary>
    public const string P_PRIMARY1 = "#ColorPrimary1";

    /// <summary>Key of the primary 2 colour (Java <c>P_Primary2</c>).</summary>
    public const string P_PRIMARY2 = "#ColorPrimary2";

    /// <summary>Key of the primary 3 colour (Java <c>P_Primary3</c>).</summary>
    public const string P_PRIMARY3 = "#ColorPrimary3";

    /// <summary>Key of the secondary 1 colour (Java <c>P_Secondary1</c>).</summary>
    public const string P_SECONDARY1 = "#ColorSecondary1";

    /// <summary>Key of the secondary 2 colour (Java <c>P_Secondary2</c>).</summary>
    public const string P_SECONDARY2 = "#ColorSecondary2";

    /// <summary>Key of the secondary 3 colour (Java <c>P_Secondary3</c>).</summary>
    public const string P_SECONDARY3 = "#ColorSecondary3";

    /// <summary>Key of the black colour (Java <c>P_Black</c>).</summary>
    public const string P_BLACK = "#ColorBlack";

    /// <summary>Key of the white colour (Java <c>P_White</c>).</summary>
    public const string P_WHITE = "#ColorWhite";

    /// <summary>Key of the error background (Java <c>P_Error</c>).</summary>
    public const string P_ERROR = "#ColorError";

    /// <summary>Key of the info background (Java <c>P_Info</c>).</summary>
    public const string P_INFO = "#ColorInfo";

    /// <summary>Key of the mandatory background (Java <c>P_Mandatory</c>).</summary>
    public const string P_MANDATORY = "#ColorMandatory";

    /// <summary>Key of the inactive background (Java <c>P_Inactive</c>).</summary>
    public const string P_INACTIVE = "#ColorInactive";

    /// <summary>Key of the OK text colour (Java <c>P_Txt_OK</c>).</summary>
    public const string P_TXT_OK = "#ColorTextOK";

    /// <summary>Key of the error text colour (Java <c>P_Txt_Error</c>).</summary>
    public const string P_TXT_ERROR = "#ColorTextError";

    /// <summary>Key of the control font (Java <c>P_Control</c>).</summary>
    public const string P_CONTROL = "#FontControl";

    /// <summary>Key of the system font (Java <c>P_System</c>).</summary>
    public const string P_SYSTEM = "#FontSystem";

    /// <summary>Key of the user font (Java <c>P_User</c>).</summary>
    public const string P_USER = "#FontUser";

    /// <summary>Key of the small font (Java <c>P_Small</c>).</summary>
    public const string P_SMALL = "#FontSmall";

    /// <summary>Key of the window title font (Java <c>P_Window</c>).</summary>
    public const string P_WINDOW = "#FontWindow";

    /// <summary>Key of the menu font (Java <c>P_Menu</c>).</summary>
    public const string P_MENU = "#FontMenu";

    /// <summary>
    /// Stores the theme's colours and fonts in the properties (Java <c>save(Properties, MetalTheme)</c>). A theme that also
    /// implements <see cref="ExtendedTheme"/> publishes its field-state colours; otherwise the defaults are used.
    /// </summary>
    /// <param name="properties">the property map.</param>
    /// <param name="theme">the theme.</param>
    public static void Save(IDictionary<string, string?> properties, CompiereTheme theme)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(theme);

        Log.Config(CompiereColor.GetDefaultBackground().ToString());
        //
        properties[P_PRIMARY1] = GetColorAsString(theme.GetPrimary1());
        properties[P_PRIMARY2] = GetColorAsString(theme.GetPrimary2());
        properties[P_PRIMARY3] = GetColorAsString(theme.GetPrimary3());
        properties[P_SECONDARY1] = GetColorAsString(theme.GetSecondary1());
        properties[P_SECONDARY2] = GetColorAsString(theme.GetSecondary2());
        properties[P_SECONDARY3] = GetColorAsString(theme.GetSecondary3());
        properties[P_TXT_OK] = GetColorAsString(theme.GetTextOk());

        if (theme is ExtendedTheme extended)
        {
            properties[P_ERROR] = GetColorAsString(extended.GetErrorBackground());
            properties[P_TXT_ERROR] = GetColorAsString(extended.GetErrorForeground());
            properties[P_MANDATORY] = GetColorAsString(extended.GetMandatoryBackground());
            properties[P_INACTIVE] = GetColorAsString(extended.GetInactiveBackground());
            properties[P_WHITE] = GetColorAsString(extended.GetWhite());
            properties[P_BLACK] = GetColorAsString(extended.GetBlack());
            properties[P_INFO] = GetColorAsString(extended.GetInfoBackground());
        }
        else
        {
            properties[P_WHITE] = GetColorAsString(Color.White);
            properties[P_BLACK] = GetColorAsString(Color.Black);
            properties[P_ERROR] = GetColorAsString(ExtendedTheme.DEFAULT_ERROR_BG);
            properties[P_TXT_ERROR] = GetColorAsString(ExtendedTheme.DEFAULT_ERROR_FG);
            properties[P_MANDATORY] = GetColorAsString(ExtendedTheme.DEFAULT_MANDATORY_BG);
            properties[P_INACTIVE] = GetColorAsString(ExtendedTheme.DEFAULT_INACTIVE_BG);
            properties[P_INFO] = GetColorAsString(theme.GetPrimary3());
        }

        //
        properties[P_CONTROL] = GetFontAsString(theme.GetControlTextFont());
        properties[P_SYSTEM] = GetFontAsString(theme.GetSystemTextFont());
        properties[P_USER] = GetFontAsString(theme.GetUserTextFont());
        properties[P_SMALL] = GetFontAsString(theme.GetSubTextFont());
        properties[P_WINDOW] = GetFontAsString(theme.GetWindowTitleFont());
        properties[P_MENU] = GetFontAsString(theme.GetMenuTextFont());
    }

    /// <summary>
    /// Reads the theme's colours and fonts back from the properties (Java <c>load(Properties, ExtendedTheme)</c>) and
    /// pushes them into the theme.
    /// </summary>
    /// <param name="properties">the property map.</param>
    /// <param name="theme">the theme.</param>
    public static void Load(IDictionary<string, string?> properties, ExtendedTheme theme)
    {
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(theme);

        var propertyMap = new Dictionary<object, object?>
        {
            [P_PRIMARY1] = ParseColor(Get(properties, P_PRIMARY1), null),
            [P_PRIMARY2] = ParseColor(Get(properties, P_PRIMARY2), null),
            [P_PRIMARY3] = ParseColor(Get(properties, P_PRIMARY3), null),
            [P_SECONDARY1] = ParseColor(Get(properties, P_SECONDARY1), null),
            [P_SECONDARY2] = ParseColor(Get(properties, P_SECONDARY2), null),
            [P_SECONDARY3] = ParseColor(Get(properties, P_SECONDARY3), null),
            [P_ERROR] = ParseColor(Get(properties, P_ERROR), null),
            [P_INFO] = ParseColor(Get(properties, P_INFO), null),
            [P_MANDATORY] = ParseColor(Get(properties, P_MANDATORY), null),
            [P_INACTIVE] = ParseColor(Get(properties, P_INACTIVE), null),
            [P_WHITE] = ParseColor(Get(properties, P_WHITE), null),
            [P_BLACK] = ParseColor(Get(properties, P_BLACK), null),
            [P_TXT_OK] = ParseColor(Get(properties, P_TXT_OK), null),
            [P_TXT_ERROR] = ParseColor(Get(properties, P_TXT_ERROR), null),
            //
            [P_CONTROL] = ParseFont(Get(properties, P_CONTROL), null),
            [P_SYSTEM] = ParseFont(Get(properties, P_SYSTEM), null),
            [P_USER] = ParseFont(Get(properties, P_USER), null),
            [P_SMALL] = ParseFont(Get(properties, P_SMALL), null),
            [P_WINDOW] = ParseFont(Get(properties, P_WINDOW), null),
            [P_MENU] = ParseFont(Get(properties, P_MENU), null),
        };
        //
        theme.SetUIProperties(propertyMap);
    }

    /// <summary>
    /// Formats a font in the Java <c>FontUIResource</c> text form the parser and the properties file use.
    /// </summary>
    /// <param name="font">the font.</param>
    /// <returns>the text.</returns>
    private static string GetFontAsString(Font font)
    {
        var style = font.Style switch
        {
            FontStyle.Bold => "bold",
            FontStyle.Italic => "italic",
            FontStyle.Bold | FontStyle.Italic => "bolditalic",
            _ => "plain",
        };

        return "[family=" + font.FontFamily.Name.ToLowerInvariant()
                   + ",name=" + font.Name
                   + ",style=" + style
                   + ",size=" + font.SizeInPoints.ToString("0", CultureInfo.InvariantCulture)
                   + "]";
    }

    private static string? Get(IDictionary<string, string?> properties, string key)
        => properties.TryGetValue(key, out var value) ? value : null;
}
