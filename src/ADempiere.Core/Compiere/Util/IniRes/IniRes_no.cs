namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_no</c>.
/// </summary>
public static class IniRes_no
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Lisense Avtale",
        ["Do_you_accept"] = "Aksepterer du lisense avtalen ?",
        ["No"] = "Nei",
        ["Yes_I_Understand"] = "Ja, Jeg Forst�r og Aksepterer",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Lisensen avist eller utg�tt",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}