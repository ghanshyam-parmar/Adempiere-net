namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_vi</c>.
/// </summary>
public static class IniRes_vi
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Giấy ph�p sử dụng",
        ["Do_you_accept"] = "Bạn c� chấp nhận giấy ph�p n�y kh�ng?",
        ["No"] = "Kh�ng",
        ["Yes_I_Understand"] = "V�ng, t�i hiểu v� chấp nhận giấp ph�p n�y",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Giấy ph�p bị khước từ hoặc hết hạn",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}