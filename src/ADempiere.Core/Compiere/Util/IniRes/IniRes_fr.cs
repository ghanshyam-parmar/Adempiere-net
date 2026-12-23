namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_fr</c>.
/// </summary>
public static class IniRes_fr
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Licence Adempiere",
        ["Do_you_accept"] = "Accepter vous?",
        ["No"] = "Non",
        ["Yes_I_Understand"] = "Oui, je comprend et j'accepte",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "License rejet�e ou expir�e",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}