namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_el).
/// Port of <c>org.compiere.db.DBRes_el</c>.
/// </summary>
public class DBRes_el : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere - Σύνδεση" },
        { "Name", "Όνομα" },
        { "AppsHost", "Διακομιστής Εφαρμογής" },
        { "AppsPort", "Πόρτα Εφαρμογής" },
        { "TestApps", "Δοκιμή Διακομιστή Εφαρμογής" },
        { "DBHost", "Διακομιστής Βάσης Δεδομένων" },
        { "DBPort", "Πόρτα Βάσης Δεδομένων" },
        { "DBName", "Όνομα Βάσης Δεδομένων" },
        { "DBUidPwd", "Χρήστης/Κωδικός Βάσης Δεδομένων" },
        { "ViaFirewall", "Μέσω Τείχους Προστασίας" },
        { "FWHost", "Διακομιστής Τείχους Προστασίας" },
        { "FWPort", "Πόρτα Τείχους Προστασίας" },
        { "TestConnection", "Δοκιμή Βάσης Δεδομένων" },
        { "Type", "Τύπος Βάσης Δεδομένων" },
        { "BequeathConnection", "Bequeath Σύνδεση" },
        { "Overwrite", "Επικάλυψη" },
        { "ConnectionProfile", "Σύνδεση" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Σφάλμα Σύνδεσης" },
        { "ServerNotActive", "Ανενεργός Διακομιστής" },
    };
}