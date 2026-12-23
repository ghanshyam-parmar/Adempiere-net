using System.Globalization;
using System.Net;
using Compiere.Db.Core;

namespace Compiere.Install;

/// <summary>
/// PostgreSQL configuration.
/// Port of <c>org.compiere.install.ConfigPostgreSQL</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.net.InetAddress.getByName(server)</c> → <see cref="Dns.GetHostEntry(string)"/>; the resolved
/// <see cref="IPHostEntry"/> carries the name that Java obtains with <c>InetAddress.getHostName()</c>, exactly where the
/// Java code stores it in <c>ADEMPIERE_DB_SERVER</c>.</item>
/// <item><c>org.compiere.db.DB_PostgreSQL</c> → <see cref="DB_PostgreSQL"/>; its <c>getDriverConnection(url, uid, pwd)</c>
/// returns a <see cref="System.Data.Common.DbConnection"/> (Npgsql) instead of a <c>java.sql.Connection</c>.</item>
/// <item><c>String.valueOf(int)</c> → <see cref="int.ToString(IFormatProvider)"/> with
/// <see cref="CultureInfo.InvariantCulture"/> (Java's <c>String.valueOf</c> is culture independent).</item>
/// <item>The TCP probes behind <c>ConfigurationData.testPort(InetAddress, int, boolean)</c> and
/// <c>testServerPort(int)</c> are ported with <see cref="System.Net.Sockets.TcpClient"/> and
/// <see cref="System.Net.Sockets.TcpListener"/> with a short timeout instead of <c>java.net.Socket</c> and
/// <c>java.net.ServerSocket</c> (see <c>ConfigurationData.cs</c>).</item>
/// </list>
/// </remarks>
public class ConfigPostgreSQL : Config
{
    /// <summary>Discovered databases (Java <c>p_discovered</c>).</summary>
    private string[]? p_discovered;

    /// <summary>PostgreSQL database info (Java <c>p_db</c>).</summary>
    private readonly DB_PostgreSQL p_db = new();

    /// <summary>Creates the PostgreSQL configuration (Java <c>ConfigPostgreSQL(ConfigurationData)</c>).</summary>
    /// <param name="data">the configuration data.</param>
    public ConfigPostgreSQL(ConfigurationData data)
        : base(data)
    {
    }

    /// <summary>Sets the default PostgreSQL port (Java <c>init</c>).</summary>
    public override void Init()
    {
        p_data.SetDatabasePort(DB_PostgreSQL.DEFAULT_PORT.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Discovers databases. PostgreSQL has no TNS-style discovery, so the Java method only caches an empty array
    /// (Java <c>discoverDatabases</c>).
    /// </summary>
    /// <param name="selected">the selected database (unused, as in Java).</param>
    /// <returns>the discovered databases.</returns>
    public override string[] DiscoverDatabases(string? selected)
    {
        _ = selected; // Java ignores the parameter in this class.
        if (p_discovered is not null)
        {
            return p_discovered;
        }

        p_discovered = [];
        return p_discovered;
    }

    /// <summary>Tests the database settings (Java <c>test</c>).</summary>
    /// <returns><see langword="null"/> when everything passed, otherwise the error message.</returns>
    public override string? Test()
    {
        ConfigurationPanel? panel = GetPanel();

        //	Database Server
        string? server = p_data.GetDatabaseServer();
        var pass = server is not null && server.Length > 0;
        // vpj-cd e-evolution && server.toLowerCase().indexOf("localhost") == -1
        // vpj-cd e-evolution && !server.equals("127.0.0.1");
        var error = "Not correct: DB Server = " + server;
        IPHostEntry? databaseServer = null;
        try
        {
            if (pass)
            {
                databaseServer = Dns.GetHostEntry(server!);
            }
        }
        catch (Exception e)
        {
            error += " - " + e.Message;
            pass = false;
        }

        if (panel is not null)
        {
            SignalOK(panel.okDatabaseServer, "ErrorDatabaseServer", pass, true, error);
        }

        log.Info("OK: Database Server = " + databaseServer);
        //	Java dereferences the (possibly null) address here as well: a failed lookup ends in an NPE.
        SetProperty(ConfigurationData.ADEMPIERE_DB_SERVER, databaseServer!.HostName);
        SetProperty(ConfigurationData.ADEMPIERE_DB_TYPE, p_data.GetDatabaseType()!);
        SetProperty(ConfigurationData.ADEMPIERE_DB_PATH, p_data.GetDatabaseType()!);

        //	Database Port
        var databasePort = p_data.GetDatabasePort();
        pass = p_data.TestPort(databaseServer!.AddressList[0], databasePort, true);
        error = "DB Server Port = " + databasePort;
        if (panel is not null)
        {
            SignalOK(panel.okDatabaseServer, "ErrorDatabasePort", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        log.Info("OK: Database Port = " + databasePort);
        SetProperty(ConfigurationData.ADEMPIERE_DB_PORT, databasePort.ToString(CultureInfo.InvariantCulture));

        //	JDBC Database Info
        string? databaseName = p_data.GetDatabaseName(); //	Service Name
        string? systemPassword = p_data.GetDatabaseSystemPassword();

        //	URL (derived)
        var urlSystem = p_db.GetConnectionURL(databaseServer!.HostName, databasePort,
            p_db.GetSystemDatabase(databaseName!), p_db.GetSystemUser());
        pass = TestJDBC(urlSystem, p_db.GetSystemUser(), systemPassword!);
        error = "Error connecting: " + urlSystem
            + " - " + p_db.GetSystemUser() + "/" + systemPassword;
        if (panel is not null)
        {
            SignalOK(panel.okDatabaseSystem, "ErrorJDBC", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        log.Info("OK: System Connection = " + urlSystem);
        SetProperty(ConfigurationData.ADEMPIERE_DB_SYSTEM, systemPassword!);

        //	Database User Info
        string? databaseUser = p_data.GetDatabaseUser(); //	UID
        string? databasePassword = p_data.GetDatabasePassword(); //	PWD
        pass = databasePassword is not null && databasePassword.Length > 0;
        error = "Invalid Database User Password";
        if (panel is not null)
        {
            SignalOK(panel.okDatabaseUser, "ErrorJDBC", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        //
        var url = p_db.GetConnectionURL(databaseServer!.HostName, databasePort,
            databaseName!, databaseUser!);
        //	Ignore result as it might not be imported
        pass = TestJDBC(url, databaseUser!, databasePassword!);
        error = "Database imported? Cannot connect to User: " + databaseUser + "/" + databasePassword;
        if (panel is not null)
        {
            SignalOK(panel.okDatabaseUser, "ErrorJDBC", pass, false, error);
        }

        if (pass)
        {
            log.Info("OK: Database User = " + databaseUser);
        }
        else
        {
            log.Warning(error);
        }

        SetProperty(ConfigurationData.ADEMPIERE_DB_URL, url);
        SetProperty(ConfigurationData.ADEMPIERE_DB_NAME, databaseName!);
        SetProperty(ConfigurationData.ADEMPIERE_DB_USER, databaseUser!);
        SetProperty(ConfigurationData.ADEMPIERE_DB_PASSWORD, databasePassword!);

        return null;
    }

    /// <summary>Tests a JDBC connection to the server (Java <c>testJDBC</c>).</summary>
    /// <param name="url">the connection string.</param>
    /// <param name="uid">the user id.</param>
    /// <param name="pwd">the password.</param>
    /// <returns><see langword="true"/> when the connection could be opened.</returns>
    private bool TestJDBC(string url, string uid, string pwd)
    {
        try
        {
            using var conn = p_db.GetDriverConnection(url, uid, pwd);
        }
        catch (Exception e)
        {
            log.Severe(e.ToString());
            return false;
        }

        return true;
    }
}
