namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_ja</c>.
/// </summary>
public static class IniRes_ja
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "ライセンス",
        ["Do_you_accept"] = "このライセンスに同意しますか？",
        ["No"] = "いいえ",
        ["Yes_I_Understand"] = "はい",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "ライセンスに同意しませんでした",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}