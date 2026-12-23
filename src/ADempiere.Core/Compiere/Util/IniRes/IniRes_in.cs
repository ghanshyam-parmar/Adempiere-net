namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_in</c>.
/// </summary>
public static class IniRes_in
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Persetujuan Lisensi",
        ["Do_you_accept"] = "Apakah anda menerima persetujuan lisensi ini ?",
        ["No"] = "Tidak",
        ["Yes_I_Understand"] = "Ya, Saya Mengerti dan Menerima sepenuhnya",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Lisensi telah ditolak atau habis masa berlakunya",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}