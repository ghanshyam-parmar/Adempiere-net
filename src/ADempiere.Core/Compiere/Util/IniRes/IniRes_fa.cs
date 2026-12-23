namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_fa</c>.
/// </summary>
public static class IniRes_fa
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "قبول مجوز نرم افزار",
        ["Do_you_accept"] = "آيا مجوز نرم افزار را قبول داريد؟",
        ["No"] = "خير",
        ["Yes_I_Understand"] = "بله من مجوز را فهميده و قبول دارم",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "مجوز مورد قبول واقع نشد يا منقضی شده",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}