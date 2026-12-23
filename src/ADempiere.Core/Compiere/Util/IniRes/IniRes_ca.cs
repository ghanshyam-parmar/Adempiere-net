namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_ca</c>.
/// </summary>
public static class IniRes_ca
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Acord de Llicència",
        ["Do_you_accept"] = "Accepteu la Llicència ?",
        ["No"] = "No",
        ["Yes_I_Understand"] = "Si, l'entenc i l'accepto",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Llicència rebutjada o caducada",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}