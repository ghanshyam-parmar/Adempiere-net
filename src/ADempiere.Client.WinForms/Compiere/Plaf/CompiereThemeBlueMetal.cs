namespace Compiere.Plaf;

/// <summary>
/// The default blue-metal colour theme. Port of <c>org.compiere.plaf.CompiereThemeBlueMetal</c>.
/// </summary>
/// <remarks>
/// Java's subclass only overwrites the colour and font defaults of <see cref="CompiereTheme"/> and registers itself as the
/// active theme; the port keeps exactly that: the same class name, the same <see cref="NAME"/>, the same colour values in
/// <see cref="SetDefault"/>, and it becomes <c>s_theme</c> on construction. The colours are used by the client to set the
/// standard WinForms <c>BackColor</c>/<c>ForeColor</c>/<c>Font</c> properties — no custom control painting.
/// </remarks>
public class CompiereThemeBlueMetal : CompiereTheme
{
    /// <summary>Theme name (Java <c>NAME</c>).</summary>
    public const string NAME = "Compiere Theme";

    /// <summary>Creates the theme and makes it the active one (Java constructor).</summary>
    public CompiereThemeBlueMetal()
    {
        SetDefault();
        s_theme = this;
        s_name = NAME;
    }

    /// <summary>Sets the default colours and fonts (Java <c>setDefault</c>).</summary>
    protected override void SetDefault()
    {
        //	Blue 102, 102, 153.
        primary1 = Color.FromArgb(102, 102, 153);
        //	Blue 153, 153, 204.
        primary2 = Color.FromArgb(153, 153, 204);
        //	Blue 204, 204, 255.
        primary3 = Color.FromArgb(204, 204, 255);
        //	Gray 102, 102, 102.
        secondary1 = Color.FromArgb(102, 102, 102);
        //	Gray 153, 153, 153.
        secondary2 = Color.FromArgb(153, 153, 153);
        //	BlueGray 205, 215, 231 - background.
        secondary3 = Color.FromArgb(205, 215, 231);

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
    }
}
