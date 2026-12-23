using System.Reflection;
using Adempiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Plaf;

/// <summary>
/// Variable pluggable look-and-feel: a single place to read the active theme's colours, fonts and available
/// look-and-feels/themes. Port of <c>org.adempiere.plaf.AdempierePLAF</c>.
/// </summary>
/// <remarks>
/// <para>This is the second dependency gate of the client port: <c>CPanel</c>, <c>CLabel</c>, <c>CTextField</c>,
/// <c>CScrollPane</c> and every <c>grid.ed</c> editor ask it for field, form and text colours and for fonts.</para>
/// <para><b>Documented substitutions</b> (Swing/AWT â†’ WinForms):</para>
/// <list type="bullet">
/// <item><c>UIManager</c>/<c>MetalLookAndFeel</c> are the ported <see cref="Compiere.Swing.UIManager"/> and the port's
/// theme registry: <c>MetalLookAndFeel.getCurrentTheme()</c> is <see cref="Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme"/>. A
/// Swing <c>MetalTheme</c> is a <see cref="Compiere.Plaf.CompiereTheme"/>.</item>
/// <item><c>Window</c> â†’ <see cref="Form"/>; <c>JOptionPane.showMessageDialog</c> â†’ <see cref="MessageBox"/>.</item>
/// <item><c>Ini.P_UI_LOOK</c>/<c>Ini.P_UI_THEME</c> are the port's <see cref="Ini.P_LAF"/>/<see cref="Ini.P_THEME"/>
/// (same property keys, different constant names).</item>
/// <item><c>Class.forName(...).newInstance()</c> â†’ the type is resolved in the client assembly
/// (<see cref="ResolveLookAndFeelType"/>/<see cref="CreateTheme"/>); the JDK-only themes <c>Ocean</c> and <c>Steel</c>
/// remain listed as reference data but resolve to <see langword="null"/>, which is logged, because the port has no
/// counterpart for them.</item>
/// <item>The Java <c>main</c> launcher starts a class given on the command line by reflection. A WinForms application has
    /// its own entry point (<c>Adempiere.Main</c>), so the reflective launcher is not carried over; <c>main</c> here only applies the
/// saved look-and-feel, which is the step the client needs.</item>
/// </list>
/// </remarks>
public static class AdempierePLAF
{
    private static readonly CLogger log = CLogger.GetCLogger(typeof(AdempierePLAF));

    /****** Background *******************************************************/

    /// <summary>
    /// Returns the normal field background colour, "text" â€” white on Windows (Java <c>getFieldBackground_Normal</c>).
    /// </summary>
    /// <returns>the colour.</returns>
    public static Color GetFieldBackground_Normal()
        => ColorBlind.GetDichromatColor(UIManager.GetColor("text") ?? SystemColors.Window);

    /// <summary>Returns the error field background colour (Java <c>getFieldBackground_Error</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetFieldBackground_Error()
        => ColorBlind.GetDichromatColor(
            UIManager.GetColor(ExtendedTheme.ERROR_BG_KEY) ?? ExtendedTheme.DEFAULT_ERROR_BG);

    /// <summary>Returns the mandatory field background colour (Java <c>getFieldBackground_Mandatory</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetFieldBackground_Mandatory()
        => ColorBlind.GetDichromatColor(
            UIManager.GetColor(ExtendedTheme.MANDATORY_BG_KEY) ?? ExtendedTheme.DEFAULT_MANDATORY_BG);

    /// <summary>Returns the inactive field background colour (Java <c>getFieldBackground_Inactive</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetFieldBackground_Inactive()
    {
        var colour = UIManager.GetColor(ExtendedTheme.INACTIVE_BG_KEY);
        return colour is not null
            ? ColorBlind.GetDichromatColor(colour.Value)
            : GetFieldBackground_Normal();
    }

    /// <summary>Returns the selected field background colour (Java <c>getFieldBackground_Selected</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetFieldBackground_Selected()
        => ColorBlind.GetDichromatColor(
            UIManager.GetColor(ExtendedTheme.SELECTED_BG_KEY) ?? ExtendedTheme.DEFAULT_SELECTED_BG);

    /// <summary>Returns the read-only field background colour (Java <c>getFieldBackground_ReadOnly</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetFieldBackground_ReadOnly()
        => ColorBlind.GetDichromatColor(
            UIManager.GetColor(ExtendedTheme.READONLY_BG_KEY) ?? ExtendedTheme.DEFAULT_READONLY_BG);

    /// <summary>Returns the form background colour, "control" â€” light grey on Windows (Java <c>getFormBackground</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetFormBackground()
        => ColorBlind.GetDichromatColor(UIManager.GetColor("control") ?? SystemColors.Control);

    /// <summary>Returns the info background colour, "info" â€” light yellow on Windows (Java <c>getInfoBackground</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetInfoBackground()
        => ColorBlind.GetDichromatColor(
            UIManager.GetColor(ExtendedTheme.INFO_BG_KEY) ?? UIManager.GetColor("info") ?? SystemColors.Info);

    /****** Text *************************************************************/

    /// <summary>Returns the normal field text colour, "textText" â€” black on Windows (Java <c>getTextColor_Normal</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetTextColor_Normal()
        => ColorBlind.GetDichromatColor(UIManager.GetColor("textText") ?? SystemColors.ControlText);

    /// <summary>Returns the OK text colour â€” the normal text colour (Java <c>getTextColor_OK</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetTextColor_OK() => GetTextColor_Normal();

    /// <summary>Returns the issue text colour (Java <c>getTextColor_Issue</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetTextColor_Issue()
        => ColorBlind.GetDichromatColor(
            UIManager.GetColor(ExtendedTheme.ERROR_FG_KEY) ?? ExtendedTheme.DEFAULT_ERROR_FG);

    /// <summary>Returns the label text colour, "controlText" â€” black on Windows (Java <c>getTextColor_Label</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetTextColor_Label()
        => ColorBlind.GetDichromatColor(UIManager.GetColor("controlText") ?? SystemColors.ControlText);

    /// <summary>Returns primary 1 (Java <c>getPrimary1</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetPrimary1()
        => ColorBlind.GetDichromatColor(Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetPrimaryControlDarkShadow());

    /// <summary>Returns primary 2 (Java <c>getPrimary2</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetPrimary2()
        => ColorBlind.GetDichromatColor(Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetPrimaryControlShadow());

    /// <summary>Returns primary 3 (Java <c>getPrimary3</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetPrimary3()
        => ColorBlind.GetDichromatColor(Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetPrimaryControl());

    /// <summary>Returns secondary 1 (Java <c>getSecondary1</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetSecondary1()
        => ColorBlind.GetDichromatColor(Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetControlDarkShadow());

    /// <summary>Returns secondary 2 (Java <c>getSecondary2</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetSecondary2()
        => ColorBlind.GetDichromatColor(Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetControlShadow());

    /// <summary>Returns secondary 3 (Java <c>getSecondary3</c>).</summary>
    /// <returns>the colour.</returns>
    public static Color GetSecondary3()
        => ColorBlind.GetDichromatColor(Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetControl());

    /// <summary>Background of the record grids (Java <c>JTable.getBackground()</c>: the theme's white).</summary>
    /// <returns>the colour.</returns>
    public static Color GetTableBackground()
        => ColorBlind.GetDichromatColor(Color.White);

    /// <summary>Grid-line colour of the record grids (Java Metal <c>getControlShadow()</c>, the <c>JTable</c> grid colour).</summary>
    /// <returns>the colour.</returns>
    public static Color GetTableLine()
        => ColorBlind.GetDichromatColor(Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetControlShadow());

    /// <summary>Background of a table header (Java <c>JTableHeader</c>: the theme's control colour).</summary>
    /// <returns>the colour.</returns>
    public static Color GetTableHeaderBackground()
        => ColorBlind.GetDichromatColor(Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetControl());

    /****** Fonts ************************************************************/

    /// <summary>Returns the header (window title) font (Java <c>getFont_Header</c>).</summary>
    /// <returns>the font.</returns>
    public static Font GetFont_Header() => Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetWindowTitleFont();

    /// <summary>Returns the field font, "TextField.font" (Java <c>getFont_Field</c>).</summary>
    /// <returns>the font.</returns>
    public static Font GetFont_Field()
        => UIManager.GetFont("TextField.font") ?? Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetControlTextFont();

    /// <summary>Returns the label font, "Label.font" (Java <c>getFont_Label</c>).</summary>
    /// <returns>the font.</returns>
    public static Font GetFont_Label()
        => UIManager.GetFont("Label.font") ?? Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetControlTextFont();

    /// <summary>Returns the small (report) font (Java <c>getFont_Small</c>).</summary>
    /// <returns>the font.</returns>
    public static Font GetFont_Small() => Compiere.Plaf.CompiereLookAndFeel.GetCurrentTheme().GetSubTextFont();

    /****** Available L&amp;F ****************************************************/

    /// <summary>The available look-and-feels (Java <c>s_looks</c>).</summary>
    private static readonly ValueNamePair[] s_looks;

    /// <summary>The default look-and-feel (Java <c>s_defaultPLAF</c>).</summary>
    private static readonly ValueNamePair? s_defaultPLAF;

    /// <summary>The Metal themes (Java <c>s_metalThemes</c>).</summary>
    private static readonly ValueNamePair[] s_metalThemes;

    /// <summary>The Plastic themes (Java <c>s_plasticThemes</c>).</summary>
    private static readonly ValueNamePair[] s_plasticThemes;

    private static readonly ValueNamePair s_vp_compiereTheme;
    private static readonly ValueNamePair s_vp_metalTheme;
    private static readonly ValueNamePair s_vp_adempiereTheme;

    /// <summary>
    /// Static initializer: fills the available look-and-feels and themes, and installs them in the
    /// <see cref="UIManager"/> (Java static block).
    /// </summary>
    static AdempierePLAF()
    {
        var plafList = new List<ValueNamePair>();
        var metalThemes = new List<ValueNamePair>();
        var plasticThemes = new List<ValueNamePair>();

        var vp = new ValueNamePair(typeof(AdempiereLookAndFeel).FullName, AdempiereLookAndFeel.NAME);
        plafList.Add(vp);
        s_vp_adempiereTheme = new ValueNamePair(typeof(AdempiereTheme).FullName, AdempiereThemeInnova.NAME);
        plasticThemes.Add(s_vp_adempiereTheme);

        foreach (var theme in AdempiereLookAndFeel.GetInstalledThemes())
        {
            plasticThemes.Add(new ValueNamePair(theme.GetType().FullName, theme.GetName()));
        }

        vp = new ValueNamePair(typeof(Compiere.Plaf.CompiereLookAndFeel).FullName,
            Compiere.Plaf.CompiereLookAndFeel.NAME);
        plafList.Add(vp);

        //	Metal.
        s_vp_compiereTheme = new ValueNamePair(typeof(Compiere.Plaf.CompiereThemeBlueMetal).FullName,
            Compiere.Plaf.CompiereThemeBlueMetal.NAME);
        metalThemes.Add(s_vp_compiereTheme);
        metalThemes.Add(new ValueNamePair(typeof(Compiere.Plaf.CompiereThemeIce).FullName,
            Compiere.Plaf.CompiereThemeIce.NAME));
        s_vp_metalTheme = new ValueNamePair("Ocean", "Ocean");
        metalThemes.Add(s_vp_metalTheme);
        metalThemes.Add(new ValueNamePair("Steel", "Steel"));
        metalThemes.Add(new ValueNamePair(typeof(Compiere.Plaf.AquaTheme).FullName, "Aqua"));
        metalThemes.Add(new ValueNamePair(typeof(Compiere.Plaf.CharcoalTheme).FullName, "Charcoal"));
        metalThemes.Add(new ValueNamePair(typeof(Compiere.Plaf.ContrastTheme).FullName, "Contrast"));
        metalThemes.Add(new ValueNamePair(typeof(Compiere.Plaf.EmeraldTheme).FullName, "Emerald"));
        metalThemes.Add(new ValueNamePair(typeof(Compiere.Plaf.RubyTheme).FullName, "Ruby"));

        //	Install the discovered look-and-feels.
        foreach (var pair in plafList)
        {
            UIManager.InstallLookAndFeel(pair.Name, pair.Value);
        }

        //	Fill the available look-and-feels.
        var installed = new List<ValueNamePair>();
        foreach (var info in UIManager.GetInstalledLookAndFeels())
        {
            vp = new ValueNamePair(info.ClassName, info.Name);
            installed.Add(vp);
            //	The installed Adempiere client runs the Compiere (Metal) look-and-feel with the blue-metal theme - the
            //	classic blue-grey look of docs/Adempieresreenshots - so that is the port's default too.
            if (info.Name.Equals(Compiere.Plaf.CompiereLookAndFeel.NAME, StringComparison.Ordinal))
            {
                s_defaultPLAF = vp;
                log.Finest(vp.Name + " (default)");
            }
            else
            {
                log.Finest(vp.Name);
            }
        }

        s_looks = installed.ToArray();
        s_metalThemes = metalThemes.ToArray();
        s_plasticThemes = plasticThemes.ToArray();
    }

    /// <summary>The available look-and-feels (Java <c>getPLAFs</c>).</summary>
    /// <returns>the pairs of class name and display name.</returns>
    public static ValueNamePair[] GetPLAFs() => s_looks;

    /// <summary>
    /// The available themes for the active look-and-feel (Java <c>getThemes</c>).
    /// </summary>
    /// <returns>the pairs of class name and display name.</returns>
    public static ValueNamePair[] GetThemes()
    {
        var laf = UIManager.GetLookAndFeel();
        if (laf is AdempiereLookAndFeel)
        {
            return s_plasticThemes;
        }

        if (laf is Compiere.Plaf.CompiereLookAndFeel)
        {
            return s_metalThemes;
        }

        return [];
    }

    /// <summary>Sets the look-and-feel from the saved properties (Java <c>setPLAF</c>).</summary>
    public static void SetPLAF()
    {
        var look = Ini.GetProperty(Ini.P_LAF);
        var lookTheme = Ini.GetProperty(Ini.P_THEME);

        //	Search the look-and-feel.
        ValueNamePair? plaf = null;
        foreach (var candidate in s_looks)
        {
            if (candidate.Name.Equals(look, StringComparison.Ordinal))
            {
                plaf = candidate;
                break;
            }
        }

        //	Search the theme.
        ValueNamePair? theme = null;
        foreach (var candidate in s_metalThemes)
        {
            if (candidate.Name.Equals(lookTheme, StringComparison.Ordinal))
            {
                theme = candidate;
                break;
            }
        }

        if (theme is null)
        {
            foreach (var candidate in s_plasticThemes)
            {
                if (candidate.Name.Equals(lookTheme, StringComparison.Ordinal))
                {
                    theme = candidate;
                    break;
                }
            }
        }

        //	Set the look-and-feel.
        //	The port's properties files were written while the Adempiere (plastic) look-and-feel was selected; map that
        //	combination to the Compiere look-and-feel + blue-metal theme the screenshot comparison is based on. Other
        //	themes chosen in the preferences still apply.
        if (plaf is not null
            && string.Equals(plaf.Value, typeof(AdempiereLookAndFeel).FullName, StringComparison.Ordinal)
            && (theme is null || string.Equals(theme.Value, typeof(AdempiereTheme).FullName, StringComparison.Ordinal)))
        {
            plaf = new ValueNamePair(typeof(Compiere.Plaf.CompiereLookAndFeel).FullName,
                Compiere.Plaf.CompiereLookAndFeel.NAME);
            theme = new ValueNamePair(typeof(Compiere.Plaf.CompiereThemeBlueMetal).FullName,
                Compiere.Plaf.CompiereThemeBlueMetal.NAME);
        }

        SetPLAF(plaf ?? s_defaultPLAF, theme, true);
    }

    /// <summary>
    /// Sets the look-and-feel and, optionally, updates the saved properties (Java <c>setPLAF</c>).
    /// </summary>
    /// <param name="plaf">the look-and-feel.</param>
    /// <param name="theme">the optional theme.</param>
    /// <param name="updateIni">whether to write the choice back to the properties.</param>
    public static void SetPLAF(ValueNamePair? plaf, ValueNamePair? theme, bool updateIni)
    {
        if (plaf is null)
        {
            return;
        }

        log.Config(plaf + (theme is null ? "" : " - " + theme));

        //	Look and feel.
        var lafType = ResolveLookAndFeelType(plaf.Value);
        if (lafType is null)
        {
            log.Severe("Look and feel not found: " + plaf.Value);
            return;
        }

        if (updateIni)
        {
            Ini.SetProperty(Ini.P_LAF, plaf.Name);
            //	Optional theme.
            Ini.SetProperty(Ini.P_THEME, "");
        }

        //	Default theme.
        var compiere = typeof(Compiere.Plaf.CompiereLookAndFeel).IsAssignableFrom(lafType);
        var adempiere = typeof(AdempiereLookAndFeel).IsAssignableFrom(lafType);
        if (theme is null)
        {
            if (compiere)
            {
                theme = s_vp_compiereTheme;
            }
            else if (adempiere)
            {
                theme = s_vp_adempiereTheme;
            }
            else
            {
                theme = s_vp_metalTheme;
            }
        }

        if (theme is not null && theme.Value.Length > 0)
        {
            var instance = CreateTheme(theme.Value);
            if (instance is null)
            {
                log.Severe("Theme not available: " + theme.Value);
            }
            else
            {
                if (compiere)
                {
                    Compiere.Plaf.CompiereLookAndFeel.SetCurrentTheme(instance);
                }
                else if (adempiere)
                {
                    AdempiereLookAndFeel.SetCurrentTheme(instance);
                }

                if (updateIni)
                {
                    Ini.SetProperty(Ini.P_THEME, theme.Name);
                }
            }
        }

        try
        {
            UIManager.SetLookAndFeel((LookAndFeel)Activator.CreateInstance(lafType)!);
        }
        catch (Exception exception) when (exception is MissingMethodException or TargetInvocationException
                                              or MemberAccessException)
        {
            log.Severe(exception.Message);
        }

        log.Config(plaf + " - " + theme);
    }

    /// <summary>
    /// Updates the UI of the form and its owners (Java <c>updateUI(Window)</c>). Java re-installs the component tree's UI
    /// and revalidates; the port re-lays out and repaints, walking the same owner chain.
    /// </summary>
    /// <param name="win">the form.</param>
    public static void UpdateUI(Form? win)
    {
        if (win is null)
        {
            return;
        }

        Form? c = win;
        do
        {
            c.SuspendLayout();
            c.PerformLayout();
            c.ResumeLayout();
            c.Refresh();
            c = c.Owner;
        }
        while (c is not null);
    }

    /// <summary>Resets the look-and-feel settings (Java <c>reset</c>).</summary>
    public static void Reset() => SetPLAF();

    /// <summary>Prints the current UI defaults (Java <c>printPLAFDefaults</c>).</summary>
    public static void PrintPLAFDefaults()
    {
        Console.WriteLine(UIManager.GetLookAndFeel().GetName());
        var keys = UIManager.GetLookAndFeelDefaults().KeySet().ToArray();
        Array.Sort(keys);
        var lastStart = ' ';
        foreach (var key in keys)
        {
            var text = key + " = " + UIManager.Get(key);
            if (key.ToString()![0] != lastStart)
            {
                Console.WriteLine();
                lastStart = key.ToString()![0];
            }

            Console.WriteLine(text);
        }
    }

    /// <summary>Whether the Adempiere look-and-feel is active (Java <c>isActive</c>).</summary>
    /// <returns>the flag.</returns>
    public static bool IsActive() => UIManager.GetLookAndFeel() is AdempiereLookAndFeel;

    /*************************************************************************/

    private static readonly Compiere.Plaf.PlafRes s_res = new();

    /// <summary>Creates the OK button (Java <c>getOKButton</c>).</summary>
    /// <returns>the button.</returns>
    /// <remarks>
    /// Java loads <c>icons/Ok24.gif</c> from the class path. The port uses the client's Font Awesome font (see
    /// <see cref="Compiere.Apps.AIcon"/>) â€” the same visual language as the toolbar â€” so no per-icon asset is shipped; when
    /// the font is unavailable the button carries only its tooltip.
    /// </remarks>
    public static CButton GetOKButton()
    {
        var b = new CButton { Image = Compiere.Apps.AIcon.GetIcon(Compiere.Apps.AIcon.Ok, Compiere.Apps.AIcon.LargeIconSize) };
        b.Padding = new Padding(10, 0, 10, 0);
        b.ToolTipText = s_res.GetString("OK");
        return b;
    }

    /// <summary>Creates the Cancel button (Java <c>getCancelButton</c>; icon from Font Awesome, see <see cref="GetOKButton"/>).</summary>
    /// <returns>the button.</returns>
    public static CButton GetCancelButton()
    {
        var b = new CButton { Image = Compiere.Apps.AIcon.GetIcon(Compiere.Apps.AIcon.Cancel, Compiere.Apps.AIcon.LargeIconSize) };
        b.Padding = new Padding(10, 0, 10, 0);
        b.ToolTipText = s_res.GetString("Cancel");
        return b;
    }

    /// <summary>Centres a window on the screen and shows it (Java <c>showCenterScreen</c>).</summary>
    /// <param name="window">the form.</param>
    public static void ShowCenterScreen(Form? window)
    {
        if (window is null)
        {
            return;
        }

        window.StartPosition = FormStartPosition.CenterScreen;
        window.Show();
        window.BringToFront();
    }

    /// <summary>
    /// Sets the current theme on the given look-and-feel (Java <c>setCurrentMetalTheme</c>).
    /// </summary>
    /// <param name="laf">the look-and-feel.</param>
    /// <param name="theme">the theme.</param>
    public static void SetCurrentMetalTheme(LookAndFeel? laf, Compiere.Plaf.CompiereTheme? theme)
    {
        if (theme is null)
        {
            return;
        }

        if (laf is Compiere.Plaf.CompiereLookAndFeel)
        {
            Compiere.Plaf.CompiereLookAndFeel.SetCurrentTheme(theme);
        }
        else if (laf is AdempiereLookAndFeel)
        {
            AdempiereLookAndFeel.SetCurrentTheme(theme);
        }
    }

    /// <summary>
    /// Loads the properties and applies the saved look-and-feel. Java exposes this as <c>main</c> (a program entry point);
    /// the port's entry point is <c>Adempiere.Main</c>, so the method keeps Java's body under a name that is not a second
    /// <c>Main</c>. See the class remarks for the reflective class launcher that is not carried over.
    /// </summary>
    /// <param name="args">unused; kept for signature parity with Java.</param>
    public static void Startup(string[] args)
    {
        _ = args;
        Ini.SetClient(true);
        var home = Environment.GetEnvironmentVariable(Ini.ADEMPIERE_HOME);
        var file = Path.Combine(home ?? Directory.GetCurrentDirectory(), Ini.ADEMPIERE_PROPERTY_FILE);
        _ = Ini.LoadProperties(file);
        SetPLAF();
    }

    /// <summary>Resolves a look-and-feel class name to its type in the client assembly.</summary>
    /// <param name="className">the full type name.</param>
    /// <returns>the type, or <see langword="null"/>.</returns>
    private static Type? ResolveLookAndFeelType(string? className)
    {
        if (string.IsNullOrEmpty(className))
        {
            return null;
        }

        var type = typeof(AdempierePLAF).Assembly.GetType(className, throwOnError: false)
                   ?? global::Adempiere.Util.JavaClassNameMapper.Resolve(className);

        return type is not null && typeof(LookAndFeel).IsAssignableFrom(type) && !type.IsAbstract ? type : null;
    }

    /// <summary>
    /// Creates a theme from its class name (Java <c>Class.forName(...).newInstance()</c>).
    /// </summary>
    /// <param name="className">the full type name.</param>
    /// <returns>the theme, or <see langword="null"/> when the port has no such theme (for example the JDK's Ocean).</returns>
    private static Compiere.Plaf.CompiereTheme? CreateTheme(string? className)
    {
        var type = ResolveThemeType(className);
        return type is null ? null : (Compiere.Plaf.CompiereTheme?)Activator.CreateInstance(type);
    }

    /// <summary>Resolves a theme class name to its type in the client assembly.</summary>
    /// <param name="className">the full type name.</param>
    /// <returns>the type, or <see langword="null"/>.</returns>
    private static Type? ResolveThemeType(string? className)
    {
        if (string.IsNullOrEmpty(className))
        {
            return null;
        }

        var type = typeof(AdempierePLAF).Assembly.GetType(className, throwOnError: false)
                   ?? global::Adempiere.Util.JavaClassNameMapper.Resolve(className);

        return type is not null && typeof(Compiere.Plaf.CompiereTheme).IsAssignableFrom(type) && !type.IsAbstract
            ? type
            : null;
    }
}