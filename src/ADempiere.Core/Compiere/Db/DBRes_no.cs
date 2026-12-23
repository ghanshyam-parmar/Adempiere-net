namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_no).
/// Port of <c>org.compiere.db.DBRes_no</c>.
/// </summary>
public class DBRes_no : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Adempiere Forbindelse" },
        { "Name", "Navn" },
        { "AppsHost", "Applikasjon  Maskine" },
        { "AppsPort", "Applikasjon  Port" },
        { "TestApps", "Test Applikasjon " },
        { "DBHost", "Database Maskin" },
        { "DBPort", "Database Port" },
        { "DBName", "Database Navn" },
        { "DBUidPwd", "Bruker /Passord" },
        { "ViaFirewall", "Gjennom Brannmur" },
        { "FWHost", "Brannmur Maskin" },
        { "FWPort", "Brannmur Port" },
        { "TestConnection", "Test Database" },
        { "Type", "Database Type" },
        { "BequeathConnection", "Bequeath Forbindelse" },
        { "Overwrite", "Overskriv" },
        { "ConnectionProfile", "Connection" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Feil ved Oppkobling" },
        { "ServerNotActive", "Server Ikke Aktivert" },
    };
}