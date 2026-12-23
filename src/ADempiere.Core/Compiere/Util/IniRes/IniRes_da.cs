namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_da</c>.
/// </summary>
public static class IniRes_da
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Licensaftale",
        ["Do_you_accept"] = "Accept�r licensbetingelser?",
        ["No"] = "Nej",
        ["Yes_I_Understand"] = "Ja, jeg accepterer",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licens afvist eller udl�bet",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}