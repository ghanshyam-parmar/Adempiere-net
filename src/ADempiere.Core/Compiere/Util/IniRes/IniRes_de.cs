namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_de</c>.
/// </summary>
public static class IniRes_de
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Lizenzvereinbarung",
        ["Do_you_accept"] = "Akzeptieren Sie die Lizenzvereinbarung?",
        ["No"] = "Nein",
        ["Yes_I_Understand"] = "Ja, ich verstehe und akzeptiere",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Lizenz abgelehnt oder abgelaufen",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}