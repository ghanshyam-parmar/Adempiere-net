namespace Compiere.Db;

/// <summary>
/// Connection resource strings (DBRes_sv).
/// Port of <c>org.compiere.db.DBRes_sv</c>.
/// </summary>
public class DBRes_sv : IDbRes
{
    /// <inheritdoc />
    public string[,] GetContents() => new string[,]
    {
        { "CConnectionDialog", "Anslutning till Adempiere" },
        { "Name", "Namn" },
        { "AppsHost", "Applikationsserver" },
        { "AppsPort", "Serverport" },
        { "TestApps", "Testa anslutning" },
        { "DBHost", "Databasserver" },
        { "DBPort", "Databasport" },
        { "DBName", "Databasnamn" },
        { "DBUidPwd", "Användarnamn / lösenord" },
        { "ViaFirewall", "Via brandvägg" },
        { "FWHost", "Adress brandvägg" },
        { "FWPort", "Port på brandvägg" },
        { "TestConnection", "Testa databasanslutning" },
        { "Type", "Databastyp" },
        { "BequeathConnection", "Efterlämna anslutning" },
        { "Overwrite", "Skriv över" },
        { "ConnectionProfile", "Anslutningstyp" },
        { "LAN", "LAN" },
        { "TerminalServer", "Terminal Server" },
        { "VPN", "VPN" },
        { "WAN", "WAN" },
        { "ConnectionError", "Anslutningsfel" },
        { "ServerNotActive", "Server ej aktiv" },
    };
}