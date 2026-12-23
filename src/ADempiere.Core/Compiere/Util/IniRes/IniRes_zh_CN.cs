namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_zh_CN</c>.
/// </summary>
public static class IniRes_zh_CN
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "最终用户许可协议",
        ["Do_you_accept"] = "您同意此协议吗？",
        ["No"] = "不",
        ["Yes_I_Understand"] = "是，我同意并且接受",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "权限被拒绝或已过期",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}