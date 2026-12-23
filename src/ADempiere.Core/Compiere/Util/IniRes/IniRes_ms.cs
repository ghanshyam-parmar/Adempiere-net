namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_ms</c>.
/// </summary>
public static class IniRes_ms
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Persetujuan Lesen",
        ["Do_you_accept"] = "Apakah anda bersetuju?",
        ["No"] = "Tidak",
        ["Yes_I_Understand"] = "Ya, Saya memahami",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Lesen tidak diterima",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}