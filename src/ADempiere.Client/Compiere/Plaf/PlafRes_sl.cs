namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Slovenian). Port of <c>org.compiere.plaf.PlafRes_sl</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_sl
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Tip ozadja"],
        ["BackColType_Flat", "Barva"],
        ["BackColType_Gradient", "Preliv"],
        ["BackColType_Lines", "Črte"],
        ["BackColType_Texture", "Tekstura"],
        //
        ["LookAndFeelEditor", "Urejevalnik izgleda"],
        ["LookAndFeel", "Izgled"],
        ["Theme", "Tema"],
        ["EditAdempiereTheme", "Urejanje Adempiere teme"],
        ["SetDefault", "Privzeto ozadje"],
        ["SetDefaultColor", "Barva ozadja"],
        ["ColorBlind", "Color Deficiency"],
        ["Example", "Primer"],
        ["Reset", "Ponastavi"],
        ["OK", "V redu"],
        ["Cancel", "Prekliči"],
        //
        ["AdempiereThemeEditor", "Urejanje Adempiere teme"],
        ["MetalColors", "Barve Metal"],
        ["AdempiereColors", "Barve Adempiere"],
        ["AdempiereFonts", "Adempiere pisave"],
        ["Primary1Info", "Senčenje, Ločilo"],
        ["Primary1", "Primarna 1"],
        ["Primary2Info", "Črta s fokusom, Izbran meni"],
        ["Primary2", "Primarna 2"],
        ["Primary3Info", "Izbrana vrstice tabele, Izbran tekst, Ozadje nasvetov"],
        ["Primary3", "Primarna 3"],
        ["Secondary1Info", "Črte okvirja"],
        ["Secondary1", "Sekundarno 1"],
        ["Secondary2Info", "Neaktivni zavihki, Izbrana (pritisnjena) polja, Neaktivne meje + tekst"],
        ["Secondary2", "Sekundarno 2"],
        ["Secondary3Info", "Ozadje"],
        ["Secondary3", "Sekundarno 3"],
        //
        ["ControlFontInfo", "Pisava za kontrole"],
        ["ControlFont", "Pisava za oznake"],
        ["SystemFontInfo", "Nasveti, listi drevesa"],
        ["SystemFont", "Sistemska pisava"],
        ["UserFontInfo", "Uporabniško vnešeni podatki"],
        ["UserFont", "Pisava za polje"],
        ["SmallFont", "Majhna pisava"],
        ["WindowTitleFont", "Pisava naslovov"],
        ["MenuFont", "Pisava menija"],
        //
        ["MandatoryInfo", "Ozadje obveznega polja"],
        ["Mandatory", "Obvezno"],
        ["ErrorInfo", "Ozadje polja z napako"],
        ["Error", "Napaka"],
        ["InfoInfo", "Ozadje informacijskih polj"],
        ["Info", "Informacije"],
        ["WhiteInfo", "Črte"],
        ["White", "Belo"],
        ["BlackInfo", "Črte, tekst"],
        ["Black", "Črno"],
        ["InactiveInfo", "Ozadje neaktivnih polj"],
        ["Inactive", "Neaktivno"],
        ["TextOKInfo", "Barva pisave polja V redu"],
        ["TextOK", "Tekst - V redu"],
        ["TextIssueInfo", "Barva teksta napake"],
        ["TextIssue", "Tekst - Napaka"],
        //
        ["FontChooser", "Font Chooser"],
        ["Fonts", "Fonts"],
        ["Plain", "Plain"],
        ["Italic", "Italic"],
        ["Bold", "Bold"],
        ["BoldItalic", "Bold & Italic"],
        ["Name", "Ime"],
        ["Size", "Velikost"],
        ["Style", "Stil"],
        ["TestString", "To je samo test. The quick brown Fox is doing something. 12,3456.78 LetterLOne = l1 LetterOZero = O0"],
        ["FontString", "Font"],
        //
        ["AdempiereColorEditor", "Adempiere Color Editor"],
        ["AdempiereType", "Color Type"],
        ["GradientUpperColor", "Gradient Upper Color"],
        ["GradientLowerColor", "Gradient Lower Color"],
        ["GradientStart", "Gradient Start"],
        ["GradientDistance", "Gradient Distance"],
        ["TextureURL", "Texture URL"],
        ["TextureAlpha", "Texture Alpha"],
        ["TextureTaintColor", "Texture Taint Color"],
        ["LineColor", "Line Color"],
        ["LineBackColor", "Background Color"],
        ["LineWidth", "Line Width"],
        ["LineDistance", "Line Distance"],
        ["FlatColor", "Flat Color"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
