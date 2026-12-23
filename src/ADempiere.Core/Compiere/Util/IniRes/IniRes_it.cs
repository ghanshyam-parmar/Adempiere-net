namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_it</c>.
/// </summary>
public static class IniRes_it
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "License Agreement",
        ["Adempiere_License"] = "Accordo di Licenza",
        ["Do_you_accept"] = "Do you accept the License ?",
        ["Do_you_accept"] = "Accettate la Licenza ?",
        ["No"] = "No",
        ["No"] = "No",
        ["Yes_I_Understand"] = "Yes, I Understand and  Accept",
        ["Yes_I_Understand"] = "Si, comprendiamo ed accettiamo",
        ["license_htm"] = "org/adempiere/license.htm",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "License rejected or expired",
        ["License_rejected"] = "Licenza rifiutata o scaduta",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}