namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_sv</c>.
/// </summary>
public static class IniRes_sv
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Licensavtal",
        ["Do_you_accept"] = "Godkänner du licensen?",
        ["No"] = "Nej",
        ["Yes_I_Understand"] = "Ja, jag förstår och godkänner",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licens inte godkänd eller löpt ut",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}