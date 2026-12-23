namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_zh</c>.
/// </summary>
public static class IniRes_zh
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "版權宣告",
        ["Do_you_accept"] = "您同意這個宣告嗎?",
        ["No"] = "不",
        ["Yes_I_Understand"] = "是的, 我同意並且接受",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "授權被拒絕或已過期",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}