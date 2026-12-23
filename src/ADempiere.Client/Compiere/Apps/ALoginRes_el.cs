namespace Compiere.Apps;

/// <summary>
/// Login resource bundle (Greek). Port of <c>org.compiere.apps.ALoginRes_el</c>.
/// </summary>
/// <remarks>
/// Carries only the translated <c>contents</c> matrix; Java supplied it through <c>ListResourceBundle.getContents()</c>.
/// The static <see cref="GetContents"/> accessor is the port's counterpart, so <c>ALogin.LoadResourceBundle</c> can build
/// the <c>ALoginRes</c> lookup from it.
/// </remarks>
public static class ALoginRes_el
{
    /// <summary>Translation content (Java <c>contents</c>).</summary>
    public static readonly object?[][] Contents =
    [
        ["Connection", "Σύνδεση"],
        ["Defaults", "Επιλογές"],
        ["Login", "ADempiere - Είσοδος"],
        ["File", "Αρχείο"],
        ["Exit", "Έξοδος"],
        ["Help", "Βοήθεια"],
        ["About", "Σχετικά"],
        ["Host", "Διακομιστής"],
        ["Database", "Βάση Δεδομένων"],
        ["User", "Χρήστης"],
        ["EnterUser", "Καταχωρήστε το Όνομα του Χρήστη"],
        ["Password", "Κωδικός"],
        ["EnterPassword", "Καταχωρήστε τον Κωδικό Πρόσβασης"],
        ["Language", "Γλώσσα"],
        ["SelectLanguage", "Επιλέξτε την Γλώσσα"],
        ["Role", "Ρόλος"],
        ["Client", "Εταιρία"],
        ["Organization", "Τμήμα"],
        ["Date", "Ημερομηνία"],
        ["Warehouse", "Αποθήκη"],
        ["Printer", "Εκτυπωτής"],
        ["Connected", "Συνδέθηκε"],
        ["NotConnected", "Χωρίς Σύνδεση"],
        ["DatabaseNotFound", "Δεν βρέθηκε Βάση Δεδομένων"],
        ["UserPwdError", "Σφάλμα στο Όνομα Χρήστη / Κωδικό Πρόσβασης"],
        ["RoleNotFound", "Δεν βρέθηκε ο Ρόλος"],
        ["Authorized", "Εξουσιοδοτήθηκε"],
        ["Ok", "Ok"],
        ["Cancel", "Ακύρωση"],
        ["VersionConflict", "Λανθασμένη Έκδοση:"],
        ["VersionInfo", "Διακομιστής <> Υπολογιστής"],
        ["PleaseUpgrade", "Παρακαλώ να αναβαθμίσετε…"],
    ];

    /// <summary>Returns the translation content (Java <c>getContents()</c>).</summary>
    /// <returns>the key/value matrix.</returns>
    public static object?[][] GetContents() => Contents;
}
