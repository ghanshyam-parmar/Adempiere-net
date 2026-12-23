namespace Compiere.Plaf;

/// <summary>
/// The "Ice" blue-grey theme. Port of <c>org.compiere.plaf.CompiereThemeIce</c>.
/// </summary>
/// <remarks>
/// Java's subclass overwrites the colour/font defaults of <see cref="CompiereTheme"/> and registers itself as the active
/// theme; the port keeps exactly that. <c>ColorUIResource</c> is <see cref="Color"/>.
/// </remarks>
public class CompiereThemeIce : CompiereTheme
{
    /// <summary>Theme name (Java <c>NAME</c>).</summary>
    public const string NAME = "Compiere Ice";

    /// <summary>Creates the theme and makes it the active one (Java constructor).</summary>
    public CompiereThemeIce()
    {
        SetDefault();
        s_theme = this;
        s_name = NAME;
    }

    /// <summary>Sets the default colours and fonts (Java <c>setDefault</c>).</summary>
    protected override void SetDefault()
    {
        //	Blue 210, 226, 239.
        primary1 = Color.FromArgb(210, 226, 239);
        //	Blue 233, 240, 248.
        primary2 = Color.FromArgb(233, 240, 248);
        //	Blue 167, 198, 227.
        primary3 = Color.FromArgb(167, 198, 227);
        //	Gray 102, 102, 102.
        secondary1 = Color.FromArgb(102, 102, 102);
        //	Gray 153, 153, 153.
        secondary2 = Color.FromArgb(153, 153, 153);
        //	BlueGray 210, 226, 239 - background.
        secondary3 = Color.FromArgb(210, 226, 239);

        //	Black.
        black = Color.Black;
        //	White.
        white = Color.White;

        //	Background for mandatory fields.
        mandatory = Color.FromArgb(224, 224, 255);	//	blue-isch
        //	Background for fields in error.
        error = Color.FromArgb(255, 204, 204);		//	red-isch
        //	Background for inactive fields.
        inactive = Color.FromArgb(234, 234, 234);	//	light gray
        //	Background for info fields.
        info = Color.FromArgb(253, 237, 207);		//	light yellow

        //	Foreground text OK.
        txt_ok = Color.FromArgb(51, 51, 102);		//	dark blue
        //	Foreground text error.
        txt_error = Color.FromArgb(204, 0, 0);		//	dark red

        //	Control font.
        controlFont = null;
        _ = GetControlTextFontValue();
        //	System font.
        systemFont = null;
        _ = GetSystemTextFontValue();
        //	User font.
        userFont = null;
        _ = GetUserTextFontValue();
        //	Small font.
        smallFont = null;
        _ = GetSubTextFontValue();
        //	Window title font.
        windowFont = null;
        _ = GetWindowTitleFontValue();
        //	Menu font.
        menuFont = null;
        _ = GetMenuTextFontValue();
    }
}
