using System.Data.Common;
using System.Reflection;
using Adempiere.As;
using Adempiere.Core.Domains.Models;
using Compiere.Interfaces;
using ServerStatus = Compiere.Interfaces.Status;
using Compiere.Util;

namespace Compiere.Db.Core;

/// <summary>
/// Connection definition (application server, database and credentials), with the ADempiere singleton accessor.
/// Port of <c>org.compiere.db.CConnection</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>javax.naming</c> (JNDI) → the in-process <see cref="InitialContext"/> registry from
/// <c>JndiSubstitutes.cs</c>; `lookup` throws <see cref="CommunicationException"/> when nothing is bound, which is Java's
/// "no application server" path.</item>
/// <item><c>javax.swing.JOptionPane</c> → the "reset configuration?" prompt becomes a logged error (no UI in this port).</item>
/// <item><c>java.lang.reflect.Proxy</c> → <see cref="DispatchProxy"/> over <see cref="EmbeddedServerProxy"/>.</item>
/// <item><c>javax.sql.DataSource</c> → <see cref="DbDataSource"/>; <c>DatabaseMetaData</c> → <see cref="DbConnection"/>
/// properties (<c>ServerVersion</c>, provider names).</item>
/// <item><c>Env.setContext(...)</c> has no port equivalent, so the provider URL is written into the context dictionary directly.</item>
/// <item><c>isMySQL()</c>/<c>isMariaDB()</c> and their default-port branches are absent: MySQL/MariaDB were dropped at the
/// user's request (Java supports them). Oracle and PostgreSQL keep Java's behaviour unchanged.</item>
/// </list>
/// </remarks>
public class CConnection : ICloneable
{
    private static CConnection? s_cc;
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CConnection));

    /// <summary>The known connection profiles (deprecated in Java as well).</summary>
        public static ValueNamePair[] CONNECTIONProfiles = [new("L", "LAN")];

    /// <summary>Profile: LAN (deprecated).</summary>
        public const string PROFILE_LAN = "L";

    /// <summary>Profile: terminal server.</summary>
    public const string PROFILE_TERMINAL = "T";

    /// <summary>Profile: VPN (deprecated).</summary>
        public const string PROFILE_VPN = "V";

    /// <summary>Profile: WAN (deprecated).</summary>
        public const string PROFILE_WAN = "W";

    private const string COMPONENT_NS = "java:comp/env";

    /// <summary>The system property that marks an embedded application server.</summary>
    public const string SERVER_EMBEDDED = "org.adempiere.server.embedded";

    private const string SECURITY_PRINCIPAL = "org.adempiere.security.principal";

    private bool useComponentNamespace = !Ini.IsClient();

    private string m_name = "Standard";
    private string m_apps_host = "MyAppsServer";
    private int m_apps_port = ASFactory.GetApplicationServer().GetDefaultNamingServicePort();
    private string m_type = "";
    private bool isSupportedUUIDFromDB;
    private string m_db_host = "MyDBServer";
    private int m_db_port;
    private string m_db_name = "MyDBName";
    private bool m_bequeath;
    private bool m_firewall;
    private string m_fw_host = "";
    private int m_fw_port;
    private string m_db_uid = "adempiere";
    private string m_db_pwd = "adempiere";
    private AdempiereDatabase? m_db;
    private Exception? m_dbException;
    private Exception? m_appsException;
    private bool m_okDB;
    private bool m_okApps;
    private readonly string?[] m_info = new string?[2];
    private string? m_version;
    private DbDataSource? m_ds;
    private Server? m_server;
    private string? m_dbInfo;
    private bool m_queryAppsServer;
    private InitialContext? m_iContext;
    private Dictionary<string, string>? m_env;

    /// <summary>The singleton connection (initialised from <c>Ini</c>).</summary>
    public static CConnection Get() => Get(null);

    /// <summary>The singleton connection, optionally seeded with an application-server host.</summary>
    public static CConnection Get(string? appsHost)
    {
        if (s_cc is null)
        {
            var attributes = Ini.GetProperty(Ini.P_CONNECTION);

            // Get from JNLP property.
            if (string.IsNullOrEmpty(attributes))
            {
                attributes = SecureEngine.Decrypt(Environment.GetEnvironmentVariable(Ini.P_CONNECTION));
            }

            if (!string.IsNullOrEmpty(attributes))
            {
                s_cc = new CConnection(null);
                s_cc.SetAttributes(attributes!);
                Log.Fine(s_cc.ToString());
                Ini.SetProperty(Ini.P_CONNECTION, s_cc.ToStringLong());
                Ini.SaveProperties(Ini.IsClient());
            }
            else
            {
                s_cc = new CConnection(appsHost);
                // Set also in ALogin and Ctrl.
                Ini.SetProperty(Ini.P_CONNECTION, s_cc.ToStringLong());
                Ini.SaveProperties(Ini.IsClient());
            }
        }

        return s_cc;
    }

    /// <summary>The singleton connection for a database type/host/port/name.</summary>
    public static CConnection Get(string? type, string dbHost, int dbPort, string dbName)
        => Get(type, dbHost, dbPort, dbName, null, null);

    /// <summary>The singleton connection for a database type/host/port/name and credentials.</summary>
    public static CConnection Get(string? type, string dbHost, int dbPort, string dbName, string? dbUid, string? dbPwd)
    {
        var cc = new CConnection(dbHost);
        cc.SetAppsHost(dbHost); // set Apps=DB
        cc.SetType(type);
        cc.SetDbHost(dbHost);
        cc.SetDbPort(dbPort);
        cc.SetDbName(dbName);
        //
        if (dbUid is not null)
        {
            cc.SetDbUid(dbUid);
        }

        if (dbPwd is not null)
        {
            cc.SetDbPwd(dbPwd);
        }

        return cc;
    }

    /// <summary>Creates a connection definition, optionally with an application-server/DB host.</summary>
    public CConnection(string? host)
    {
        if (host is not null)
        {
            m_apps_host = host;
            m_db_host = host;
        }
    }

    /// <summary>The connection name.</summary>
    public string GetName() => m_name;

    /// <summary>Sets the connection name.</summary>
    public void SetName(string? name) => m_name = name ?? "";

    /// <summary>Sets the connection name to its textual form.</summary>
    protected void SetName() => m_name = ToString();

    /// <summary>The application-server host.</summary>
    public string GetAppsHost() => m_apps_host;

    /// <summary>Sets the application-server host.</summary>
    public void SetAppsHost(string? appsHost)
    {
        m_apps_host = appsHost ?? "";
        m_name = ToString();
        m_okApps = false;
        m_queryAppsServer = false;
    }

    /// <summary>The application-server port.</summary>
    public int GetAppsPort() => m_apps_port;

    /// <summary>Sets the application-server port.</summary>
    public void SetAppsPort(int appsPort)
    {
        m_apps_port = appsPort;
        m_okApps = false;
        m_queryAppsServer = false;
    }

    /// <summary>Sets the application-server port from text.</summary>
    public void SetAppsPort(string? appsPortString)
    {
        try
        {
            if (!string.IsNullOrEmpty(appsPortString))
            {
                SetAppsPort(int.Parse(appsPortString));
            }
        }
        catch (Exception e)
        {
            Log.Severe(e.ToString());
        }
    }

    /// <summary>Whether the application server responds (cached per query, as in Java).</summary>
    public bool IsAppsServerOK(bool tryContactAgain)
    {
        //	Java isAppsServerOK looks up the Status EJB and records its date version (m_version) - the same work as queryAppsServerInfo, so
        //	the version check of the login (AEnv.getServerVersion) sees the server's DATE_VERSION.
        if (Compiere.Adempiere.Boot?.GetServerStatus is not null)
        {
            if (Ini.IsClient() && !tryContactAgain && m_queryAppsServer)
            {
                return m_okApps;
            }

            return QueryAppsServerInfo();
        }

        //	A configured remote server is "OK" when its own check succeeds (the client layer supplies the transport).
        if (Compiere.Adempiere.Boot?.IsAppsServerOK is { } isAppsServerOk)
        {
            return isAppsServerOk();
        }

        if (IsServerEmbedded())
        {
            return true;
        }

        if (Ini.IsClient() && !tryContactAgain && m_queryAppsServer)
        {
            return m_okApps;
        }

        // Speed up when jnp://MyAppsServer:1099 is set.
        if (GetAppsHost().Equals("MyAppsServer", StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning(GetAppsHost() + " ignored");
            return false;
        }

        m_queryAppsServer = true;

        // Contact it.
        try
        {
            var status = (ServerStatus?)Lookup(ServerStatus.JNDI_NAME);
            m_version = status?.GetDateVersion();
            m_okApps = true;
        }
        catch (Exception)
        {
            m_okApps = false;
            var connect = m_env is not null && m_env.TryGetValue(Context.PROVIDER_URL, out var url) ? url : null;
            if (string.IsNullOrEmpty(connect))
            {
                connect = GetAppsHost() + ":" + GetAppsPort();
            }

            //	Direct-connection mode has no JNDI registry: the lookup always fails, and Java only warns when an apps server is really\n            //	configured. Logged at Config level so a healthy client log stays free of the expected failure.\n            Log.Config(connect + "\n - " + ce + "\n - " + EnvironmentText());
        }

        return m_okApps;
    }

    /// <summary>Tests the application server, returning its exception (if any).</summary>
    public Exception? TestAppsServer()
    {
        QueryAppsServerInfo();
        return GetAppsServerException();
    }

    /// <summary>The application-server service (embedded proxy, or a bound remote implementation).</summary>
    public Server? GetServer()
    {
        //	Remote server first: the client layer installs the transport (the gRPC proxy in this port), so this class only asks the hook.
        if (Compiere.Adempiere.Boot?.GetServer is { } getServer && getServer() is { } remoteServer)
        {
            if (Ini.IsClient())
            {
                m_server = remoteServer;
            }

            return remoteServer;
        }

        // Only cache ServerHome for the client.
        if (m_server is null || !Ini.IsClient())
        {
            if (IsServerEmbedded())
            {
                m_server = CreateEmbeddedServerProxy();
                return m_server;
            }

            try
            {
                var server = (Server?)Lookup(Server.JNDI_NAME);
                if (server is not null)
                {
                    if (Ini.IsClient())
                    {
                        m_server = server;
                    }
                    else
                    {
                        return server;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, "", ex);
                m_iContext = null;
                throw new InvalidOperationException(ex.Message, ex);
            }
        }

        return m_server;
    }

    /// <summary>The application-server version.</summary>
    public string? GetServerVersion() => m_version;

    /// <summary>The database host.</summary>
    public string GetDbHost() => m_db_host;

    /// <summary>Sets the database host.</summary>
    public void SetDbHost(string? dbHost)
    {
        m_db_host = dbHost ?? "";
        m_name = ToString();
        m_okDB = false;
    }

    /// <summary>The database name.</summary>
    public string GetDbName() => m_db_name;

    /// <summary>Sets the database name.</summary>
    public void SetDbName(string? dbName)
    {
        m_db_name = dbName ?? "";
        m_name = ToString();
        m_okDB = false;
    }

    /// <summary>The database port.</summary>
    public int GetDbPort() => m_db_port;

    /// <summary>Sets the database port.</summary>
    public void SetDbPort(int dbPort)
    {
        m_db_port = dbPort;
        m_okDB = false;
    }

    /// <summary>Sets the database port from text.</summary>
    public void SetDbPort(string? dbPortString)
    {
        try
        {
            if (!string.IsNullOrEmpty(dbPortString))
            {
                SetDbPort(int.Parse(dbPortString));
            }
        }
        catch (Exception e)
        {
            Log.Severe(e.ToString());
        }
    }

    /// <summary>The database password.</summary>
    public string GetDbPwd() => m_db_pwd;

    /// <summary>Sets the database password.</summary>
    public void SetDbPwd(string? dbPwd)
    {
        m_db_pwd = dbPwd ?? "";
        m_okDB = false;
    }

    /// <summary>The database user.</summary>
    public string GetDbUid() => m_db_uid;

    /// <summary>Sets the database user.</summary>
    public void SetDbUid(string? dbUid)
    {
        m_db_uid = dbUid ?? "";
        m_name = ToString();
        m_okDB = false;
    }

    /// <summary>RMI over HTTP (always false, as in Java).</summary>
    public bool IsRMIoverHTTP() => false;

    /// <summary>Sets the connection profile (no-op beyond LAN, as in Java).</summary>
    public void SetConnectionProfile(ValueNamePair? connectionProfile)
    {
        if (connectionProfile is not null)
        {
            SetConnectionProfile(PROFILE_LAN);
        }
    }

    /// <summary>Sets the connection profile (no-op, as in Java).</summary>
    public void SetConnectionProfile(string? connectionProfile)
    {
    }

    /// <summary>The connection profile (LAN).</summary>
    public string GetConnectionProfile() => PROFILE_LAN;

    /// <summary>The display text of a connection profile.</summary>
    public string? GetConnectionProfileText(string? connectionProfile)
    {
        foreach (var profile in CONNECTIONProfiles)
        {
            if (profile.Value == connectionProfile)
            {
                return profile.Name;
            }
        }

        return CONNECTIONProfiles[0].Name;
    }

    /// <summary>The display text of the current connection profile.</summary>
    public string? GetConnectionProfileText() => GetConnectionProfileText(GetConnectionProfile());

    /// <summary>The current connection profile pair.</summary>
    public ValueNamePair GetConnectionProfilePair()
    {
        foreach (var profile in CONNECTIONProfiles)
        {
            if (profile.Value == GetConnectionProfile())
            {
                return profile;
            }
        }

        return CONNECTIONProfiles[0];
    }

    /// <summary>Whether server objects are used (always false, as in Java).</summary>
    public bool IsServerObjects() => false;

    /// <summary>Whether server processes are used (always false, as in Java).</summary>
    public bool IsServerProcess() => false;

    /// <summary>Whether this is a terminal server (always false, as in Java).</summary>
    public bool IsTerminalServer() => false;

    /// <summary>Whether the connection goes through a firewall.</summary>
    public bool IsViaFirewall() => m_firewall;

    /// <summary>Sets the firewall flag.</summary>
    public void SetViaFirewall(bool viaFirewall)
    {
        m_firewall = viaFirewall;
        m_okDB = false;
    }

    /// <summary>Sets the firewall flag from text.</summary>
    public void SetViaFirewall(string? viaFirewallString)
    {
        try
        {
            SetViaFirewall(bool.Parse(viaFirewallString ?? "false"));
        }
        catch (Exception e)
        {
            Log.Severe(e.ToString());
        }
    }

    /// <summary>The firewall host.</summary>
    public string GetFwHost() => m_fw_host;

    /// <summary>Sets the firewall host.</summary>
    public void SetFwHost(string? fwHost)
    {
        m_fw_host = fwHost ?? "";
        m_okDB = false;
    }

    /// <summary>The firewall port.</summary>
    public int GetFwPort() => m_fw_port;

    /// <summary>Sets the firewall port.</summary>
    public void SetFwPort(int fwPort)
    {
        m_fw_port = fwPort;
        m_okDB = false;
    }

    /// <summary>Sets the firewall port from text.</summary>
    public void SetFwPort(string? fwPortString)
    {
        try
        {
            if (!string.IsNullOrEmpty(fwPortString))
            {
                SetFwPort(int.Parse(fwPortString));
            }
        }
        catch (Exception e)
        {
            Log.Severe(e.ToString());
        }
    }

    /// <summary>Whether the bequeath (server-side) connection is used.</summary>
    public bool IsBequeath() => m_bequeath;

    /// <summary>Sets the bequeath flag.</summary>
    public void SetBequeath(bool bequeath)
    {
        m_bequeath = bequeath;
        m_okDB = false;
    }

    /// <summary>Sets the bequeath flag from text.</summary>
    public void SetBequeath(string? bequeathString)
    {
        try
        {
            SetBequeath(bool.Parse(bequeathString ?? "false"));
        }
        catch (Exception e)
        {
            Log.Severe(e.ToString());
        }
    }

    /// <summary>The database type.</summary>
    /// <summary>The database type (Java's <c>getType()</c>; hides <see cref="object.GetType()"/> as Java cannot).</summary>
    public new string GetType() => m_type;

    /// <summary>Sets the database type (only known names are accepted, as in Java).</summary>
    public void SetType(string? type)
    {
        foreach (var name in Database.DB_NAMES)
        {
            if (type is not null && type.Contains(name, StringComparison.Ordinal))
            {
                m_type = type;
                m_okDB = false;
                break;
            }
        }
    }

    /// <summary>Applies the default ports for the current database type.</summary>
    public void SetDatabaseDefaults()
    {
        if (IsOracle())
        {
            if (GetDbPort() != DB_Oracle.DEFAULT_PORT)
            {
                SetDbPort(DB_Oracle.DEFAULT_PORT);
            }

            SetFwPort(DB_Oracle.DEFAULT_CM_PORT);
        }
        else
        {
            SetBequeath(false);
            SetViaFirewall(false);
        }

        if (IsPostgreSQL())
        {
            if (GetDbPort() != DB_PostgreSQL.DEFAULT_PORT)
            {
                SetDbPort(DB_PostgreSQL.DEFAULT_PORT);
            }
        }
    }

    /// <summary>Whether BLOBs are supported.</summary>
    public bool SupportsBLOB() => m_db?.SupportsBLOB() ?? false;

    /// <summary>Whether the database is Oracle.</summary>
    public bool IsOracle() => m_type.Contains(Database.DB_ORACLE, StringComparison.Ordinal);

    /// <summary>Whether the database is PostgreSQL.</summary>
    public bool IsPostgreSQL() => Database.DB_POSTGRESQL.Equals(m_type);

    /// <summary>Whether the database connection was verified.</summary>
    public bool IsDatabaseOK() => m_okDB;

    /// <summary>Creates the client data source when needed.</summary>
    public bool SetDataSource()
    {
        if (m_ds is null && Ini.IsClient())
        {
            var database = GetDatabase();
            if (database is not null) // no db selected
            {
                m_ds = database.GetDataSource(this);
            }
        }

        return m_ds is not null;
    }

    /// <summary>Replaces the data source.</summary>
    public bool SetDataSource(DbDataSource? ds)
    {
        if (ds is null && m_ds is not null)
        {
            GetDatabase()?.Close();
        }

        m_ds = ds;
        return m_ds is not null;
    }

    /// <summary>The data source.</summary>
    public DbDataSource? GetDataSource() => m_ds;

    /// <summary>Whether a data source is set.</summary>
    public bool IsDataSource() => m_ds is not null;

    /// <summary>Tests the database connection, returning the failure (if any).</summary>
    public Exception? TestDatabase(bool retest)
    {
        if (!retest && m_ds is not null && m_okDB)
        {
            return null;
        }

        GetDatabase()?.Close();
        m_ds = null;
        SetDataSource();
        // The actual test.
        var conn = GetConnection(true, TransactionIsolationReadCommitted);
        if (conn is not null)
        {
            try
            {
                ReadInfo(conn);
                conn.Close();
            }
            catch (Exception e)
            {
                Log.Severe(e.ToString());
                return e;
            }
        }

        return m_dbException; // from opening
    }

    /// <summary>The read-committed isolation level token.</summary>
    public const int TransactionIsolationReadCommitted = 2;

    /// <summary>Reads database/driver information from the connection.</summary>
    public void ReadInfo(DbConnection conn)
    {
        m_info[0] = "Database=" + conn.Database + " - " + conn.ServerVersion;
        m_info[0] = m_info[0]?.Replace('\n', ' ');
        m_info[1] = "Driver  =" + conn.GetType().FullName;
        if (IsDataSource())
        {
            m_info[1] += " - via DataSource";
        }

        m_info[1] = m_info[1]?.Replace('\n', ' ');
        Log.Config(m_info[0] + " - " + m_info[1]);
    }

    /// <inheritdoc />
    public override string ToString()
        => m_apps_host + "{" + m_db_host + "-" + m_db_name + "-" + m_db_uid + "}";

    /// <summary>The connection text plus database and driver details.</summary>
    public string ToStringDetail()
    {
        var sb = new System.Text.StringBuilder(ToString());
        var conn = GetConnection(true, TransactionIsolationReadCommitted);
        if (conn is not null)
        {
            try
            {
                sb.Append("\nDatabase=" + conn.Database + " - " + conn.ServerVersion);
                sb.Append("\nDriver  =" + conn.GetType().FullName);
                if (IsDataSource())
                {
                    sb.Append(" - via DS");
                }

                conn.Close();
            }
            catch
            {
                // Java swallows this too.
            }
        }

        return sb.ToString();
    }

    /// <summary>Database version/driver info, cached.</summary>
    public string GetDBInfo()
    {
        if (m_dbInfo is not null)
        {
            return m_dbInfo;
        }

        var sb = new System.Text.StringBuilder();
        var conn = GetConnection(true, TransactionIsolationReadCommitted);
        if (conn is not null)
        {
            try
            {
                sb.Append(conn.ServerVersion).Append(';').Append(conn.GetType().FullName);
                if (IsDataSource())
                {
                    sb.Append(";DS");
                }

                conn.Close();
                m_dbInfo = sb.ToString();
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "", e);
                sb.Append(e.Message);
            }
        }

        return sb.ToString();
    }

    /// <summary>The portable connection string read back by <see cref="SetAttributes"/>.</summary>
    public string ToStringLong()
        => "CConnection[" +
           "name=" + m_name +
           ",AppsHost=" + m_apps_host +
           ",AppsPort=" + m_apps_port +
           ",type=" + m_type +
           ",DBhost=" + m_db_host +
           ",DBport=" + m_db_port +
           ",DBname=" + m_db_name +
           ",BQ=" + (m_bequeath ? "true" : "false") +
           ",FW=" + (m_firewall ? "true" : "false") +
           ",FWhost=" + m_fw_host +
           ",FWport=" + m_fw_port +
           ",UID=" + m_db_uid +
           ",PWD=" + m_db_pwd +
           "]";

    /// <summary>Parses the <see cref="ToStringLong"/> format back into this connection.</summary>
    private void SetAttributes(string attributes)
    {
        try
        {
            SetName(Slice(attributes, "name=", ",AppsHost="));
            SetAppsHost(Slice(attributes, "AppsHost=", ",AppsPort="));
            var index = attributes.IndexOf("AppsPort=", StringComparison.Ordinal);
            SetAppsPort(attributes[(index + 9)..attributes.IndexOf(',', index)]);
            //
            SetType(Slice(attributes, "type=", ",DBhost="));
            SetDbHost(Slice(attributes, "DBhost=", ",DBport="));
            SetDbPort(Slice(attributes, "DBport=", ",DBname="));
            SetDbName(Slice(attributes, "DBname=", ",BQ="));
            //
            SetBequeath(Slice(attributes, "BQ=", ",FW="));
            SetViaFirewall(Slice(attributes, "FW=", ",FWhost="));
            SetFwHost(Slice(attributes, "FWhost=", ",FWport="));
            SetFwPort(Slice(attributes, "FWport=", ",UID="));
            //
            SetDbUid(Slice(attributes, "UID=", ",PWD="));
            SetDbPwd(Slice(attributes, "PWD=", "]"));
        }
        catch (Exception e)
        {
            Log.Severe(attributes + " - " + e);
        }
    }

    private static string Slice(string text, string from, string to)
    {
        var start = text.IndexOf(from, StringComparison.Ordinal) + from.Length;
        var end = text.IndexOf(to, StringComparison.Ordinal);
        return text[start..end];
    }

    /// <inheritdoc />
    public override bool Equals(object? o)
    {
        if (o is CConnection cc)
        {
            return cc.GetAppsHost() == m_apps_host
                   && cc.GetAppsPort() == m_apps_port
                   && cc.GetDbHost() == m_db_host
                   && cc.GetDbPort() == m_db_port
                   && cc.GetDbName() == m_db_name
                   && cc.GetType() == m_type
                   && cc.GetDbUid() == m_db_uid
                   && cc.GetDbPwd() == m_db_pwd;
        }

        return false;
    }

    /// <summary>Connection info text.</summary>
    public string GetInfo()
        => (m_info[0] ?? "") + " - " + (m_info[1] ?? "")
           + "\n" + GetDatabase()
           + "\nAppsServerOK=" + IsAppsServerOK(false)
           + ", DatabaseOK=" + IsDatabaseOK();

    /// <inheritdoc />
    public override int GetHashCode() => m_name.GetHashCode(StringComparison.Ordinal);

    /// <summary>The database implementation for the current type.</summary>
    public AdempiereDatabase? GetDatabase()
    {
        // Different driver.
        if (m_db is not null && !m_type.Contains(m_db.GetName(), StringComparison.Ordinal))
        {
            m_db = null;
        }

        if (m_db is null)
        {
            try
            {
                for (var i = 0; i < Database.DB_NAMES.Length; i++)
                {
                    if (m_type.Contains(Database.DB_NAMES[i], StringComparison.Ordinal))
                    {
                        m_db = (AdempiereDatabase?)Activator.CreateInstance(Database.DB_CLASSES[i]);
                        break;
                    }
                }

                if (m_db is not null) // test class-loader ability
                {
                    _ = m_db.GetDataSource(this);
                }
            }
            catch (Exception e)
            {
                // Java shows a "reset configuration?" dialog here; the port logs instead.
                Console.Error.WriteLine("Environment Error - Check Adempiere.properties - " + e);
                Log.Severe(e.ToString());
            }
        }

        return m_db;
    }

    /// <summary>The connection string of the current database.</summary>
    public string GetConnectionURL() => GetDatabase()?.GetConnectionURL(this) ?? "";

    /// <summary>A server-pool connection.</summary>
    public DbConnection? GetServerConnection(bool autoCommit, int trxLevel)
    {
        DbConnection? conn = null;
        // Server connection.
        if (m_ds is not null)
        {
            try
            {
                conn = m_ds.CreateConnection();
                conn.Open();
                m_okDB = true;
            }
            catch (DbException ex)
            {
                m_dbException = ex;
                Log.Log(LogLevel.Severe, "", ex);
            }
        }

        _ = autoCommit;
        _ = trxLevel;
        return conn;
    }

    /// <summary>A pooled connection from the database implementation.</summary>
    public DbConnection? GetConnection(bool autoCommit, int transactionIsolation)
    {
        m_dbException = null;
        m_okDB = false;
        //
        var database = GetDatabase(); // updates m_db
        if (database is null)
        {
            m_dbException = new InvalidOperationException("No Database Connector");
            return null;
        }

        DbConnection? connection = null;
        try
        {
            try
            {
                connection = database.GetFromConnectionPool(this, autoCommit, transactionIsolation);
            }
            catch (Exception exception)
            {
                Log.Severe(exception.Message);
            }

            // Verify connection.
            if (connection is not null)
            {
                m_okDB = true;
            }
        }
        catch (DbException ex)
        {
            m_dbException = ex;
            if (connection is null)
            {
                Console.Error.WriteLine(GetConnectionURL()
                                        + ", (1) AutoCommit=" + autoCommit + ",TrxIso="
                                        + GetTransactionIsolationInfo(transactionIsolation)
                                        + " - " + ex.Message);
            }
            else
            {
                Console.Error.WriteLine(GetConnectionURL()
                                        + ", (3) AutoCommit=" + autoCommit + ", TrxIso="
                                        + GetTransactionIsolationInfo(transactionIsolation)
                                        + " - " + ex.Message);
            }
        }
        catch (Exception ex)
        {
            m_dbException = ex;
            Console.Error.WriteLine(GetConnectionURL() + " - " + ex.Message);
        }

        return connection;
    }

    /// <summary>A short-running pooled connection.</summary>
    public DbConnection? GetConnectionShortRunning(bool autoCommit, bool readOnly, int transactionIsolation)
    {
        m_dbException = null;
        m_okDB = false;
        //
        var database = GetDatabase(); // updates m_db
        if (database is null)
        {
            m_dbException = new InvalidOperationException("No Database Connector");
            return null;
        }

        DbConnection? connection = null;
        try
        {
            try
            {
                connection = database.GetFromConnectionPoolShortRunning(this, autoCommit, transactionIsolation);
            }
            catch (Exception exception)
            {
                Log.Severe(exception.Message);
            }

            // Verify connection.
            if (connection is not null)
            {
                m_okDB = true;
            }
        }
        catch (DbException ex)
        {
            m_dbException = ex;
            Console.Error.WriteLine(GetConnectionURL()
                                    + ", (1) AutoCommit=" + autoCommit + ",TrxIso="
                                    + GetTransactionIsolationInfo(transactionIsolation)
                                    + " - " + ex.Message);
        }
        catch (Exception ex)
        {
            m_dbException = ex;
            Console.Error.WriteLine(GetConnectionURL() + " - " + ex.Message);
        }

        _ = readOnly;
        return connection;
    }

    /// <summary>The last database exception.</summary>
    public Exception? GetDatabaseException() => m_dbException;

    /// <summary>The naming context (JNDI substitute).</summary>
    public InitialContext? GetInitialContext(bool useCache)
    {
        if (useCache && m_iContext is not null)
        {
            return m_iContext;
        }

        // Set environment.
        if (m_env is null || !useCache)
        {
            var sp = Env.GetCtx().TryGetValue(SECURITY_PRINCIPAL, out var value)
                ? value as SecurityPrincipal
                : null;
            m_env = GetInitialEnvironment(GetAppsHost(), GetAppsPort(), false,
                sp?.Principal, sp?.Credential);
        }

        var connect = m_env.TryGetValue(Context.PROVIDER_URL, out var url) ? url : null;
        Env.GetCtx()[Context.PROVIDER_URL] = connect;

        // Get context.
        m_iContext = null;
        try
        {
            m_iContext = new InitialContext(m_env);
        }
        catch (Exception ex)
        {
            m_okApps = false;
            m_appsException = ex;
            connect ??= m_env.TryGetValue(Context.PROVIDER_URL, out var url2) ? url2 : null;
            Log.Severe(connect + "\n - " + ex + "\n - " + EnvironmentText());
            if (CLogMgt.IsLevelFinest())
            {
                Console.Error.WriteLine(ex);
            }
        }

        return m_iContext;
    }

    private static Dictionary<string, string> GetInitialEnvironment(string appsHost, int appsPort,
        bool rmiOverHttp, string? principal, string? credential)
        => ASFactory.GetApplicationServer()
            .GetInitialContextEnvironment(appsHost, appsPort, principal, credential);

    private bool QueryAppsServerInfo()
    {
        Log.Finer(GetAppsHost());
        var start = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        m_okApps = false;
        m_queryAppsServer = true;
        m_appsException = null;

        // Speed up when jnp://MyAppsServer:1099 is set.
        if (GetAppsHost().Equals("MyAppsServer", StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning(GetAppsHost() + " ignored");
            return m_okApps; // false
        }

        //	Port-only: the application server is reached over gRPC (Java: the Status EJB through JNDI). When the client layer has a status
        //	transport configured, its answer is authoritative and the JNDI lookup is skipped; the client's own database settings are kept (the
        //	ported transport carries the Server contract only), so UpdateInfoFromServer is not called.
        if (Compiere.Adempiere.Boot?.GetServerStatus is { } getServerStatus)
        {
            try
            {
                var grpcStatus = getServerStatus();
                if (grpcStatus is not null)
                {
                    //	Java: updateInfoFromServer(Status) - the client adopts the server's database settings.
                    UpdateInfoFromServer(grpcStatus);
                    m_version = grpcStatus.GetDateVersion();
                    m_okApps = true;
                    Log.Config("Server=" + grpcStatus.GetConnectionURL() + ", Status=" + grpcStatus.GetStatus());
                    Log.Fine("Success=" + m_okApps + " - "
                             + (DateTimeOffset.Now.ToUnixTimeMilliseconds() - start) + "ms");
                    return m_okApps;
                }
            }
            catch (Exception grpcException)
            {
                //	A configured but unreachable server is reported like Java reports a failed lookup.
                m_appsException = grpcException;
                Log.Warning("application server: " + grpcException.Message);
                Log.Fine("Success=False - " + (DateTimeOffset.Now.ToUnixTimeMilliseconds() - start) + "ms");
                return m_okApps;
            }
        }

        try
        {
            var status = (ServerStatus?)Lookup(ServerStatus.JNDI_NAME);
            //
            UpdateInfoFromServer(status);
            //
            m_okApps = true;
        }
        catch (CommunicationException ce) // not a "real" error
        {
            //	The port has no JNDI/RMI provider: without ADEMPIERE_GRPC_URL there is no application server to contact. The exception keeps the
            //	original text (Java's) and adds the port's guidance, so the connection dialog is actionable.
            m_appsException = ce.Message.Contains("ADEMPIERE_GRPC_URL", StringComparison.Ordinal)
                ? ce
                : new CommunicationException(ce.Message
                    + Environment.NewLine
                    + @"No application server is configured for this client. Start the .NET server (C:\ADempiereNetServer\start-server.cmd)"
                    + " and set ADEMPIERE_GRPC_URL=http://<host>:47100 in the environment, or use a direct database connection.");
            var connect = m_env is not null && m_env.TryGetValue(Context.PROVIDER_URL, out var url) ? url : null;
            if (string.IsNullOrEmpty(connect))
            {
                connect = GetAppsHost() + ":" + GetAppsPort();
            }

            //	Direct-connection mode has no JNDI registry: the lookup always fails, and Java only warns when an apps server is really\n            //	configured. Logged at Config level so a healthy client log stays free of the expected failure.\n            Log.Config(connect + "\n - " + ce + "\n - " + EnvironmentText());
        }
        catch (Exception e)
        {
            m_appsException = e;
            var connect = m_env is not null && m_env.TryGetValue(Context.PROVIDER_URL, out var url) ? url : null;
            if (string.IsNullOrEmpty(connect))
            {
                connect = GetAppsHost() + ":" + GetAppsPort();
            }

            Log.Warning(connect + "\n - " + e + "\n - " + EnvironmentText());
        }

        Log.Fine("Success=" + m_okApps + " - "
                 + (DateTimeOffset.Now.ToUnixTimeMilliseconds() - start) + "ms");
        return m_okApps;
    }

    /// <summary>The last application-server exception.</summary>
    public Exception? GetAppsServerException() => m_appsException;

    private void UpdateInfoFromServer(ServerStatus? svr)
    {
        if (svr is null)
        {
            throw new ArgumentException("AppsServer was NULL");
        }

        SetType(svr.GetDbType());
        SetDbHost(svr.GetDbHost());
        SetDbPort(svr.GetDbPort());
        SetDbName(svr.GetDbName() ?? "");
        SetDbUid(svr.GetDbUid());
        SetDbPwd(svr.GetDbPwd());
        SetBequeath(false);
        //
        SetFwHost(svr.GetFwHost());
        SetFwPort(svr.GetFwPort());
        if (GetFwHost().Length == 0)
        {
            SetViaFirewall(false);
        }

        m_version = svr.GetDateVersion();
        Log.Config("Server=" + GetDbHost() + ", DB=" + GetDbName());
    }

    /// <summary>Converts a statement to the current dialect.</summary>
    public string ConvertStatement(string origStatement)
    {
        // Make sure we have a good database.
        if (m_db is not null && !m_db.GetName().Equals(m_type, StringComparison.Ordinal))
        {
            GetDatabase();
        }

        if (m_db is not null)
        {
            return m_db.ConvertStatement(origStatement);
        }

        throw new InvalidOperationException("CConnection.convertStatement - No Converstion Database");
    }

    /// <summary>The connection status text.</summary>
    public string GetStatus()
    {
        var sb = new System.Text.StringBuilder(ToString());
        if (m_db is not null)
        {
            sb.Append(m_db.GetStatus());
        }

        return sb.ToString();
    }

    /// <summary>The isolation-level name (Java's duplicated branch preserved: READ_COMMITTED maps to SERIALIZABLE).</summary>
    public static string GetTransactionIsolationInfo(int transactionIsolation)
    {
        switch (transactionIsolation)
        {
            case 0: // TRANSACTION_NONE
                return "NONE";
            case 1: // TRANSACTION_READ_UNCOMMITTED
                return "READ_UNCOMMITTED";
            case 2: // TRANSACTION_READ_COMMITTED
                return "READ_COMMITTED";
            case 4: // TRANSACTION_REPEATABLE_READ
                return "REPEATABLE_READ";
            // Upstream bug preserved: Java tests TRANSACTION_READ_COMMITTED a second time here, so its
            // SERIALIZABLE branch is unreachable. C# forbids the duplicate label, so the dead branch is commented out.
            // case 2: return "SERIALIZABLE";
            default:
                return "<?" + transactionIsolation + "?>";
        }
    }

    /// <summary>Whether an embedded application server is used (system property).</summary>
    public static bool IsServerEmbedded()
        => "true".Equals(Environment.GetEnvironmentVariable(SERVER_EMBEDDED), StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the database supports UUIDs.</summary>
    public bool IsSupportedUUIDFromDB() => isSupportedUUIDFromDB;

    /// <summary>Sets the UUID support flag.</summary>
    public void SetIsSupportedUUIDFromDB(bool value) => isSupportedUUIDFromDB = value;

    /// <summary>Sets the application-server principal/credential.</summary>
    public void SetAppServerCredential(string? principal, string? credential)
    {
        Env.GetCtx()[SECURITY_PRINCIPAL] = new SecurityPrincipal { Principal = principal, Credential = credential };
        m_iContext = null;
        m_env = null;
        m_server = null;
    }

    /// <summary>Clones the connection definition.</summary>
    public object Clone()
    {
        var clone = (CConnection)MemberwiseClone();
        return clone;
    }

    private object? Lookup(string jndiName)
    {
        var ctx = GetInitialContext(Ini.IsClient());
        if (ctx is null)
        {
            throw new CommunicationException("No initial context");
        }

        if (useComponentNamespace)
        {
            try
            {
                return ctx.Lookup(COMPONENT_NS + "/" + jndiName);
            }
            catch (Exception e)
            {
                Log.Warning("Component name space not available - " + e.Message);
                // Not available.
                useComponentNamespace = false;
            }
        }

        // Global JNDI lookup.
        return ctx.Lookup(jndiName);
    }

    private string EnvironmentText() => m_env is null ? "{}" : Describe(m_env);

    private static string Describe(Dictionary<string, string> env)
        => "{" + string.Join(", ", env.Select(kv => kv.Key + "=" + kv.Value)) + "}";

    private static Server CreateEmbeddedServerProxy()
    {
        var proxy = DispatchProxy.Create<Server, ServerDispatchProxy>();
        ((ServerDispatchProxy)(object)proxy).EmbeddedProxy = new EmbeddedServerProxy();
        return proxy;
    }

    /// <summary>Dispatch proxy that forwards <see cref="Server"/> calls to <see cref="EmbeddedServerProxy"/>.</summary>
    public class ServerDispatchProxy : DispatchProxy
    {
        /// <summary>The embedded proxy target.</summary>
        public EmbeddedServerProxy? EmbeddedProxy { get; set; }

        /// <inheritdoc />
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null || EmbeddedProxy is null)
            {
                throw new CommunicationException("No embedded server");
            }

            return EmbeddedProxy.Invoke(targetMethod, args);
        }
    }
}
