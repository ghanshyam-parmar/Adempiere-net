namespace Adempiere.Plaf;

/// <summary>
/// The default Adempiere "Innova" theme. Port of <c>org.adempiere.plaf.AdempiereThemeInnova</c>.
/// </summary>
/// <remarks>
/// Java's subclass overwrites the colour/font defaults of <see cref="AdempiereTheme"/> and registers itself as the active
/// theme; the port keeps exactly that.
/// </remarks>
public class AdempiereThemeInnova : AdempiereTheme
{
    /// <summary>Theme name (Java <c>NAME</c>).</summary>
    public new const string NAME = "Adempiere Theme";

    /// <summary>Creates the theme and makes it the active one (Java constructor).</summary>
    public AdempiereThemeInnova()
    {
        SetDefault();
        s_theme = this;
        s_name = NAME;
    }

    /// <summary>Sets the default colours and fonts (Java <c>setDefault</c>).</summary>
    protected override void SetDefault()
    {
        //	Blue 103,152,203.
        primary0 = Color.FromArgb(103, 152, 203);
        //	Blue 101,138,187.
        primary1 = Color.FromArgb(101, 138, 187);
        //	Blue 103,152,203.
        primary2 = Color.FromArgb(103, 152, 203);
        //	Blue 233,238,245.
        primary3 = Color.FromArgb(233, 238, 245);

        //	Gray 190,179,153.
        secondary1 = Color.FromArgb(190, 179, 153);
        //	Gray 246,239,224.
        secondary2 = Color.FromArgb(246, 239, 224);
        //	Warm background 251,248,241.
        secondary3 = Color.FromArgb(251, 248, 241);

        //	Black.
        black = Color.Black;
        //	White.
        white = Color.White;

        //	Background for mandatory fields.
        mandatory = Color.FromArgb(233, 238, 245);	//	blueish
        //	Background for fields in error.
        error = Color.FromArgb(220, 241, 203);		//	green
        //	Background for inactive fields.
        inactive = Color.FromArgb(241, 239, 222);
        //	Background for info fields.
        info = Color.FromArgb(251, 248, 251);		//	somewhat white

        //	Foreground text OK.
        txt_ok = Color.FromArgb(0, 153, 255);		//	blue
        //	Foreground text error.
        txt_error = Color.FromArgb(255, 0, 51);		//	red

        //	Control font.
        controlFont = null;
        _ = _GetControlTextFont();
        //	System font.
        systemFont = null;
        _ = _GetSystemTextFont();
        //	User font.
        userFont = null;
        _ = _GetUserTextFont();
        //	Small font.
        smallFont = null;
        _ = _GetSubTextFont();
        //	Window title font.
        windowFont = null;
        _ = _GetWindowTitleFont();
        //	Menu font.
        menuFont = null;
        _ = _GetMenuTextFont();
    }
}
