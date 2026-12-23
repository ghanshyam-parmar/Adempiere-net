namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_es</c>.
/// </summary>
public static class IniRes_es
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Acuerdo de Licencia",
        ["Do_you_accept"] = "Acepta la Licencia?",
        ["No"] = "No",
        ["Yes_I_Understand"] = "Sí, entiendo y acepto",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licencia rechazada o caducada",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}