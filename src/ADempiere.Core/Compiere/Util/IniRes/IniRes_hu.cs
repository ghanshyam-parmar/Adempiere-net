namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_hu</c>.
/// </summary>
public static class IniRes_hu
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Licensz szerződés",
        ["Do_you_accept"] = "Elfogadja a licensz feltételeit?",
        ["No"] = "Nem",
        ["Yes_I_Understand"] = "Igen, Megértettem és Elfogadom",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licensz elutasítva, vagy lejárt",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}