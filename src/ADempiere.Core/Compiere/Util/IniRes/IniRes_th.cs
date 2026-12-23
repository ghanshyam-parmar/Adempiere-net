namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_th</c>.
/// </summary>
public static class IniRes_th
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "ข้อตกลงทางลิขสิทธิ์",
        ["Do_you_accept"] = "ท่านได้ยอมรับลิขสิทธิ์หรือไม่",
        ["No"] = "ไม่ยอมรับ",
        ["Yes_I_Understand"] = "ยอมรับ, ข้าพเจ้ามีความเข้าใจและยอมรับตามข้อตกลงทางลิขสิทธิ์นี้",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "ลิขสิทธิ์",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}