namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_ar</c>.
/// </summary>
public static class IniRes_ar
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "رخصة كمبير",
        ["Do_you_accept"] = "هل أنت موافق؟",
        ["No"] = "لا",
        ["Yes_I_Understand"] = "نعم، أفهم و أوافق",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "الرُّخصة مرفوضة أو منتهية",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}