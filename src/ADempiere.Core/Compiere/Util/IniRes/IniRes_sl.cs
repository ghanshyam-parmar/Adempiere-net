namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_sl</c>.
/// </summary>
public static class IniRes_sl
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Sporazum o licenci",
        ["Do_you_accept"] = "Ali se strinjate z licenco",
        ["No"] = "Ne",
        ["Yes_I_Understand"] = "Ja, licenco razumem in se z njo strinjam",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licenca je zavržena ali potekla",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}