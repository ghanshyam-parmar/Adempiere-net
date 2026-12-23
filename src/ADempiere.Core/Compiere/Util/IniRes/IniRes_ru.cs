namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_ru</c>.
/// </summary>
public static class IniRes_ru
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Лицензионное соглашение",
        ["Do_you_accept"] = "Вы принимаете лицензионное соглашение?",
        ["No"] = "Нет",
        ["Yes_I_Understand"] = "Да, Я принимаю",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Лицензия не принята или истек срок использования",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}