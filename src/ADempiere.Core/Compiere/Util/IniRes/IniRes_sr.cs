namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_sr</c>.
/// </summary>
public static class IniRes_sr
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Споразум о лиценци",
        ["Do_you_accept"] = "Да ли прихватате лиценцу",
        ["No"] = "Не",
        ["Yes_I_Understand"] = "Да, разумем и прихватам",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Лиценца је одбијена или истекла",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}