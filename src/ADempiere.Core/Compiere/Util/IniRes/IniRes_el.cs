namespace Compiere.Util.IniRes;

/// <summary>
/// Localised INI/setup strings.
/// Port of <c>org.compiere.util.IniRes_el</c>.
/// </summary>
public static class IniRes_el
{
    private static readonly Dictionary<string, string> Contents = new()
    {
        ["Adempiere_License"] = "Συμφωνία Άδειας Χρήσης",
        ["Do_you_accept"] = "Αποδέχεστε την Άδεια Χρήσης ?",
        ["No"] = "Όχι",
        ["Yes_I_Understand"] = "Ναι, την κατάλαβα και την Αποδέχομαι",
        ["license_htm"] = "org/adempiere/license.htm",
        ["License_rejected"] = "Η Άδεια Χρήσης απορρίφθηκε ή έληξε",
    };

    /// <summary>The resource contents.</summary>
    public static IReadOnlyDictionary<string, string> GetContents() => Contents;
}