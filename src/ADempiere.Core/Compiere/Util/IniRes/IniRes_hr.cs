namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_hr</c>.
/// </summary>
public static class IniRes_hr
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Sporazum o licenci",
        ["Do_you_accept"] = "Da li prihvaćate licencu",
        ["No"] = "Ne",
        ["Yes_I_Understand"] = "Da, razumijem i prihvaćam",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licenca odbijena ili istekla",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}