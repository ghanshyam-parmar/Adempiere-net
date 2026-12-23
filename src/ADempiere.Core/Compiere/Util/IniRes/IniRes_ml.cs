namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_ml</c>.
/// </summary>
public static class IniRes_ml
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "License Agreement",
        ["Do_you_accept"] = "Do you accept the License ?",
        ["No"] = "No",
        ["Yes_I_Understand"] = "Yes, I Understand and  Accept",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "License rejected or expired",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}