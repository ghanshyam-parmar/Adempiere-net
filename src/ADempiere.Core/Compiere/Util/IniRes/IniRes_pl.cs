namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_pl</c>.
/// </summary>
public static class IniRes_pl
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Akceptacja Licencji",
        ["Do_you_accept"] = "Czy akceptujesz licencję ?",
        ["No"] = "Nie",
        ["Yes_I_Understand"] = "Tak, Rozumiem i akceptuję",
        ["license_htm"] = "../license.htm",
        ["License_rejected"] = "Licencja anulowana lub wygasła",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}