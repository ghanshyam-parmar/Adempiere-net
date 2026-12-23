namespace Compiere.Plaf;

/// <summary>
/// Look-and-feel resource bundle (Polish). Port of <c>org.compiere.plaf.PlafRes_pl</c>.
/// </summary>
/// <remarks>
/// Translation bundle for the look-and-feel texts: it carries only the translated <c>Contents</c> matrix. Java supplies
/// that matrix through <c>ListResourceBundle.getContents()</c>; the port substitutes the
/// <see cref="PlafRes.GetContents()"/> override, so the base constructor and <c>GetString(key)</c> resolve within this
/// language.
/// </remarks>
public static class PlafRes_pl
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["BackColType", "Typ koloru tła"],
        ["BackColType_Flat", "Płaski"],
        ["BackColType_Gradient", "Stopniowany"],
        ["BackColType_Lines", "Linie"],
        ["BackColType_Texture", "Tekstura"],
        //
        ["LookAndFeelEditor", "Edytor Wyglądu"],
        ["LookAndFeel", "Wygląd"],
        ["Theme", "Temat"],
        ["EditAdempiereTheme", "Edytuj Temat Compiera"],
        ["SetDefault", "Domyślne Tło"],
        ["SetDefaultColor", "Domyślny Kolor"],
        ["Example", "Przykład"],
        ["Reset", "Resetuj"],
        ["OK", "OK"],
        ["Cancel", "Anuluj"],
        //
        ["AdempiereThemeEditor", "Edytor Tematu Compiera"],
        ["MetalColors", "Kolory Metalowe"],
        ["AdempiereColors", "Kolory Compiera"],
        ["AdempiereFonts", "Czcionki Compiera"],
        ["Primary1Info", "Tekst Etykiety"],
        ["Primary1", "Podstawowy 1"],
        ["Primary2Info", "Linia Fokusu, Wybrany CheckBox"],
        ["Primary2", "Podstawowy 2"],
        ["Primary3Info", "Wybrany Wiersz Tabeli, Wybrany Tekst, Tło Podpowiedzi"],
        ["Primary3", "Podstawowy 3"],
        ["Secondary1Info", "Linie Obramowania"],
        ["Secondary1", "Drugorzędny 1"],
        ["Secondary2Info", "Nieaktywne Zakładki, Naciśnięte Pola, Nieaktywna Ramka + Tekst"],
        ["Secondary2", "Drugorzędny 2"],
        ["Secondary3Info", "Tło"],
        ["Secondary3", "Drugorzędny 3"],
        //
        ["ControlFontInfo", "Czcionka Kontrolki"],
        ["ControlFont", "Czcionka Etykiety"],
        ["SystemFontInfo", "Podpowiedzi, Gałęzie drzewa"],
        ["SystemFont", "Czcionka Systemowa"],
        ["UserFontInfo", "Dane wprowadzone przez Użytkownika"],
        ["UserFont", "Czcionka Pola"],
        ["SmallFont", "Mała Czcionka"],
        ["WindowTitleFont", "Czcionka Tytułu"],
        ["MenuFont", "Czcionka Menu"],
        //
        ["MandatoryInfo", "Obowiązkowe Tło Pola"],
        ["Mandatory", "Obowiązkowe"],
        ["ErrorInfo", "Błąd Tła Pola"],
        ["Error", "Błąd"],
        ["InfoInfo", "Informacja Tła Pola"],
        ["Info", "Informacja"],
        ["WhiteInfo", "Linie"],
        ["White", "Biały"],
        ["BlackInfo", "Linie, Tekst"],
        ["Black", "Czarny"],
        ["InactiveInfo", "Nieaktywne Tło Pola"],
        ["Inactive", "Nieaktywny"],
        ["TextOKInfo", "OK Pierwszoplanowy Tekst"],
        ["TextOK", "Tekst - OK"],
        ["TextIssueInfo", "Błąd Pierwszoplanowego Tekstu"],
        ["TextIssue", "Tekst - Błąd"],
        //
        ["FontChooser", "Wybór Czcionki"],
        ["Fonts", "Czcionki"],
        ["Plain", "Gładki"],
        ["Italic", "Kursywa"],
        ["Bold", "Pogrubiony"],
        ["BoldItalic", "Pogrubiony i Kursywa"],
        ["Name", "Nazwa"],
        ["Size", "Rozmiar"],
        ["Style", "Styl"],
        ["TestString", "To jest tylko test!"],
        ["FontString", "Czcionka"],
        //
        ["AdempiereColorEditor", "Edytor Koloru Compiera"],
        ["AdempiereType", "Typ Koloru"],
        ["GradientUpperColor", "Górny Kolor Stopniowania"],
        ["GradientLowerColor", "Dolny Kolor Stopniowania"],
        ["GradientStart", "Początek Stopniowania"],
        ["GradientDistance", "Odstęp Stopniowania"],
        ["TextureURL", "Tekstura URL"],
        ["TextureAlpha", "Tekstura Alpha"],
        ["TextureTaintColor", "Kolor tła Tekstury"],
        ["LineColor", "Kolor Linii"],
        ["LineBackColor", "Kolor Tła"],
        ["LineWidth", "Grubość Linii"],
        ["LineDistance", "Odstęp Linii"],
        ["FlatColor", "Kolor Płaski"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
