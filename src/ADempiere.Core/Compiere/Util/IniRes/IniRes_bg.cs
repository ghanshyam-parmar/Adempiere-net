namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_bg</c>.
/// </summary>
public static class IniRes_bg
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Лицензно споразумение",
        ["Do_you_accept"] = "Съгласни ли сте с лицензното споразумение ?",
        ["No"] = "Не",
        ["Yes_I_Understand"] = "Да, рабирам го и го приемам",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Лиценза е отказан или свършил",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}