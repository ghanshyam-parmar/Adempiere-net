namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_nl</c>.
/// </summary>
public static class IniRes_nl
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Licentieovereenkomst",
        ["Do_you_accept"] = "Accepteert u de licentieovereenkomst",
        ["No"] = "Nee",
        ["Yes_I_Understand"] = "Ja, Ik heb de licentieovereenkomst gelezen en ga hiermee accoord.",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licentieovereenkomst afgewezen of verlopen.",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}