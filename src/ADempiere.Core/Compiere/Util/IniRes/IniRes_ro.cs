namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_ro</c>.
/// </summary>
public static class IniRes_ro
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Licenţiere",
        ["Do_you_accept"] = "Acceptaţi termenii de licenţiere?",
        ["No"] = "Nu",
        ["Yes_I_Understand"] = "Da, înţeleg şi accept",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Licenţa a fost respinsă sau a expirat",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}