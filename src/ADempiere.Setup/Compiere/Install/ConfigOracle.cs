using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using Compiere.Db.Core;

namespace Compiere.Install;

/// <summary>
/// Oracle configuration.
/// Port of <c>org.compiere.install.ConfigOracle</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.net.InetAddress.getByName(server)</c> → <see cref="Dns.GetHostEntry(string)"/>; the resolved
/// <see cref="IPHostEntry"/> supplies the name that Java obtains with <c>InetAddress.getHostName()</c>, exactly where the
/// Java code stores it in <c>ADEMPIERE_DB_SERVER</c>. The port probe itself uses the <see cref="IPAddress"/> overload of
/// <c>ConfigurationData.testPort</c>, which is the ported <see cref="System.Net.Sockets.TcpClient"/> probe.</item>
/// <item><c>java.io.File</c>/<c>File.separator</c> → <see cref="FileInfo"/>/<see cref="Path.DirectorySeparatorChar"/>;
/// <c>FileReader</c> → <see cref="StreamReader"/> (closed on exit; Java leaked it); <c>Throwable.printStackTrace()</c> →
/// <see cref="Console.Error"/>.</item>
/// <item><c>System.getenv("ORACLE_HOME")</c> → <see cref="Environment.GetEnvironmentVariable(string)"/>;
/// <c>System.getProperty("java.library.path")</c> → the <c>PATH</c> environment variable (the native-library search path
/// on this platform).</item>
/// <item><c>Pattern.compile("$", MULTILINE).split(...)</c> → a newline split of the same text, so <c>tnsnames.ora</c> is
/// parsed line by line exactly as in Java; <c>Character.isLetter</c> → <see cref="char.IsLetter(char)"/> and
/// <c>String.toUpperCase/toLowerCase</c> → the invariant-culture variants.</item>
/// <item><c>oracle.jdbc.OracleDriver</c> + <c>DriverManager</c> → the <see cref="DB_Oracle"/> provider factory
/// (<c>Oracle.ManagedDataAccess.Core</c>, registered by <see cref="DB_Oracle.GetDriver"/>) and its
/// <c>getDriverConnection(url, uid, pwd)</c>, which returns a <see cref="DbConnection"/> instead of a
/// <c>java.sql.Connection</c>. <see cref="Test"/> therefore performs Java's real connection tests; a provider/driver
/// failure takes the same <see langword="false"/> path as Java's <c>UnsatisfiedLinkError</c> branch.</item>
/// <item>The JDBC thin URL Java builds (<c>jdbc:oracle:thin:@//host:port/service</c>) is converted to the provider's
/// <c>Data Source</c> value (EZ Connect <c>host:port/service</c>) by <see cref="ToOracleDataSource"/> before the
/// connection is opened — the ADO.NET connection string carries the same information as the JDBC URL.</item>
/// <item><c>Runtime.getRuntime().exec(sqlplus)</c> → <see cref="ProcessStartInfo"/> with an
/// <see cref="ProcessStartInfo.ArgumentList"/> (Java's single-string <c>exec</c> splits on white space; no shell is
/// involved on either side).</item>
/// <item><c>System.getProperty("TestOCI", "N")</c> → the <c>TestOCI</c> environment variable, defaulting to <c>"N"</c>;
/// <c>Thread.yield()</c>/<c>Thread.sleep(200)</c> + <c>Process.exitValue()</c> → <see cref="Process.WaitForExit()"/> +
/// <see cref="Process.ExitCode"/>.</item>
/// <item><c>java.sql.Connection m_con</c> → <see cref="DbConnection"/>; Java drops it without closing it when <c>test</c>
/// returns, the port disposes it first.</item>
/// </list>
/// </remarks>
public class ConfigOracle : Config
{
    /// <summary>Oracle driver (Java <c>s_oracleDriver</c>).</summary>
    private static DbProviderFactory? s_oracleDriver;

    /// <summary>Discovered TNS names (Java <c>p_discovered</c>).</summary>
    private string[]? p_discovered;

    /// <summary>Discovered database names (Java <c>p_dbname</c>).</summary>
    private string[]? p_dbname;

    /// <summary>Last connection (Java <c>m_con</c>).</summary>
    private DbConnection? m_con;

    /// <summary>Express Edition (Java <c>m_XE</c>).</summary>
    private readonly bool m_XE;

    /// <summary>Creates the Oracle configuration (Java <c>ConfigOracle(ConfigurationData, boolean)</c>).</summary>
    /// <param name="data">the configuration.</param>
    /// <param name="XE">whether this is the express edition.</param>
    public ConfigOracle(ConfigurationData data, bool XE)
        : base(data)
    {
        m_XE = XE;
    }

    /// <summary>Sets the default port and requires a system password (Java <c>init</c>).</summary>
    public override void Init()
    {
        p_data.SetDatabasePort(DB_Oracle.DEFAULT_PORT.ToString(CultureInfo.InvariantCulture));
        //
        p_data.SetDatabaseSystemPassword(true);
    }

    /// <summary>Discovers the TNS names and service names (Java <c>discoverDatabases</c>).</summary>
    /// <param name="selected">the selected database.</param>
    /// <returns>the service names; never <see langword="null"/>.</returns>
    public override string[] DiscoverDatabases(string? selected)
    {
        if (p_discovered is not null)
        {
            return p_discovered;
        }

        //
        var list = new List<string>();
        var dblist = new List<string>();
        //	default value to lowercase or null
        var def = selected;
        if (def is not null && def.Trim().Length == 0)
        {
            def = null;
        }

        if (def is not null)
        {
            list.Add(def.ToLowerInvariant());
            dblist.Add(def.ToLowerInvariant());
        }

        if (m_XE)
        {
            const string serviceName = "xe";
            if (!list.Contains(serviceName))
            {
                list.Add(serviceName);
                dblist.Add(serviceName);
            }
        }

        var path = Environment.GetEnvironmentVariable("ORACLE_HOME");
        if (path is null)
        {
            //	Search for Oracle Info — Java walks the native-library search path.
            path = Environment.GetEnvironmentVariable("PATH");
            var entries = path!.Split(Path.PathSeparator);
            foreach (var rawEntry in entries)
            {
                var entry = rawEntry.ToLowerInvariant();
                if (entry.Contains("ora", StringComparison.Ordinal) && entry.EndsWith("bin", StringComparison.Ordinal))
                {
                    var sb = GetTNS_File(rawEntry.Substring(0, rawEntry.Length - 4));
                    var tnsnames = GetTNS_Names(sb, true);
                    var dbNames = GetTNS_Names(sb, false);
                    //	fallback to tnsnames
                    if (dbNames is null)
                    {
                        dbNames = tnsnames;
                    }

                    if (tnsnames is not null)
                    {
                        for (var i = 0; i < tnsnames.Length; i++)
                        {
                            var tns = tnsnames[i]; //	 is lower case
                            //	check bound, fallback to tnsname
                            var db = i < dbNames!.Length ? dbNames[i] : tns;
                            if (!tns.Equals(def))
                            {
                                list.Add(tns);
                                dblist.Add(db);
                            }
                            else
                            {
                                dblist.RemoveAt(0);
                                dblist.Insert(0, db);
                            }
                        }

                        break;
                    }
                }
            } //	for all path entries
        }
        else
        {
            var sb = GetTNS_File(path);
            var tnsnames = GetTNS_Names(sb, true);
            var dbNames = GetTNS_Names(sb, false);
            //	fallback to tnsnames
            if (dbNames is null)
            {
                dbNames = tnsnames;
            }

            if (tnsnames is not null)
            {
                for (var i = 0; i < tnsnames.Length; i++)
                {
                    var tns = tnsnames[i]; //	 is lower case
                    //	check bound, fallback to tnsname
                    var db = i < dbNames!.Length ? dbNames[i] : tns;
                    if (!tns.Equals(def))
                    {
                        list.Add(tns);
                        dblist.Add(db);
                    }
                    else
                    {
                        dblist.RemoveAt(0);
                        dblist.Insert(0, db);
                    }
                }
            }
        }

        p_discovered = list.ToArray();
        p_dbname = dblist.ToArray();
        return p_discovered;
    }

    /// <summary>Maps a native (TNS) connection name to the real database name (Java <c>getDatabaseName</c>).</summary>
    /// <param name="nativeConnectionName">the TNS name.</param>
    /// <returns>the database name, or the native name when it was not discovered.</returns>
    public override string? GetDatabaseName(string? nativeConnectionName)
    {
        var idx = -1;
        if (p_discovered is null)
        {
            return nativeConnectionName;
        }

        for (var i = 0; i < p_discovered.Length; i++)
        {
            if (p_discovered[i].Equals(nativeConnectionName))
            {
                idx = i;
                break;
            }
        }

        if (idx >= 0
            && p_dbname is not null
            && idx < p_dbname.Length)
        {
            return p_dbname[idx];
        }

        return nativeConnectionName;
    }

    /// <summary>Reads <c>tnsnames.ora</c> into a string buffer (Java <c>getTNS_File</c>).</summary>
    /// <param name="oraHome">the Oracle home.</param>
    /// <returns>the file content, or <see langword="null"/>.</returns>
    private StringBuilder? GetTNS_File(string oraHome)
    {
        var tnsnames = oraHome + Path.DirectorySeparatorChar
            + "network" + Path.DirectorySeparatorChar
            + "admin" + Path.DirectorySeparatorChar
            + "tnsnames.ora";
        var tnsfile = new FileInfo(tnsnames);
        if (!tnsfile.Exists)
        {
            return null;
        }

        log.Fine(tnsnames);
        var sb = new StringBuilder();
        try
        {
            using var fr = new StreamReader(tnsfile.FullName);
            int c;
            while ((c = fr.Read()) != -1)
            {
                sb.Append((char)c);
            }
        }
        catch (IOException ex)
        {
            log.Warning("Error Reading " + tnsnames);
            Console.Error.WriteLine(ex);
            return null;
        }

        if (sb.Length == 0)
        {
            return null;
        }

        return sb;
    }

    /// <summary>
    /// Extracts the TNS names or the service names from the <c>tnsnames.ora</c> content (Java <c>getTNS_Names</c>).
    /// </summary>
    /// <param name="tnsnames">the content of <c>tnsnames.ora</c>.</param>
    /// <param name="tns"><see langword="true"/> for the TNS names, <see langword="false"/> for the service names.</param>
    /// <returns>the entries, or <see langword="null"/> when there are none.</returns>
    private string[]? GetTNS_Names(StringBuilder? tnsnames, bool tns)
    {
        if (tnsnames is null)
        {
            return null;
        }

        var list = new List<string>();
        //	Java splits with Pattern.compile("$", MULTILINE): the result is the list of lines.
        var text = tnsnames.ToString().Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            log.Finest(i + ": " + line);
            if (tns) //	get TNS Name
            {
                if (line.Length > 0
                    && char.IsLetter(line[0]) //	no # (
                    && line.IndexOf('=') != -1
                    && line.IndexOf("EXTPROC_", StringComparison.Ordinal) == -1
                    && line.IndexOf("_HTTP", StringComparison.Ordinal) == -1)
                {
                    var entry = line.Substring(0, line.IndexOf('=')).Trim().ToLowerInvariant();
                    log.Fine(entry);
                    list.Add(entry);
                }
            }
            else //	search service names
            {
                if (line.Length > 0
                    && line.ToUpperInvariant().IndexOf("SERVICE_NAME", StringComparison.Ordinal) != -1)
                {
                    var entry = line.Substring(line.IndexOf('=') + 1).Trim().ToLowerInvariant();
                    var index = entry.IndexOf(')');
                    if (index != 0)
                    {
                        entry = entry.Substring(0, index).Trim();
                    }

                    log.Fine(entry);
                    list.Add(entry);
                }
            }
        }

        //	Convert to Array
        if (list.Count == 0)
        {
            return null;
        }

        return list.ToArray();
    }

    /// <summary>Tests the database settings (Java <c>test</c>).</summary>
    /// <returns><see langword="null"/> when everything passed, otherwise the error message.</returns>
    public override string? Test()
    {
        ConfigurationPanel? panel = GetPanel();

        //	Database Server
        string? server = p_data.GetDatabaseServer();
        var pass = server is not null && server.Length > 0;
        //	&& server.toLowerCase().indexOf("localhost") == -1
        //	&& !server.equals("127.0.0.1");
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
        var databaseName = p_data.GetDatabaseName(); //	Service Name
        var systemPassword = p_data.GetDatabaseSystemPassword();
        pass = systemPassword is not null && systemPassword.Length > 0;
        error = "No Database System Password entered";
        if (panel is not null)
        {
            SignalOK(panel.okDatabaseSystem, "ErrorJDBC", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        //
        //	URL (derived)	jdbc:oracle:thin:@//prod1:1521/prod1
        var url = "jdbc:oracle:thin:@//" + databaseServer!.HostName
            + ":" + databasePort
            + "/" + databaseName;

        pass = TestJDBC(url, "system", systemPassword!);
        error = "Error connecting: " + url
            + " - as system/" + systemPassword;
        if (panel is not null)
        {
            SignalOK(panel.okDatabaseSystem, "ErrorJDBC", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        log.Info("OK: Connection = " + url);
        SetProperty(ConfigurationData.ADEMPIERE_DB_URL, url);
        log.Info("OK: Database System User " + databaseName);
        SetProperty(ConfigurationData.ADEMPIERE_DB_NAME, databaseName!);
        SetProperty(ConfigurationData.ADEMPIERE_DB_SYSTEM, systemPassword!);

        //	Database User Info
        var databaseUser = p_data.GetDatabaseUser(); //	UID
        var databasePassword = p_data.GetDatabasePassword(); //	PWD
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

        //	Ignore result as it might not be imported
        pass = TestJDBC(url, databaseUser!, databasePassword!);
        error = "Cannot connect to User: " + databaseUser + "/" + databasePassword
            + " - Database may not be imported yet (OK on initial run).";
        if (panel is not null)
        {
            SignalOK(panel.okDatabaseUser, "ErrorJDBC", pass, false, error);
        }

        if (pass)
        {
            log.Info("OK: Database User = " + databaseUser);
            if (m_con is not null)
            {
                SetProperty(ConfigurationData.ADEMPIERE_WEBSTORES, GetWebStores(m_con));
            }
        }
        else
        {
            log.Warning(error);
        }

        SetProperty(ConfigurationData.ADEMPIERE_DB_USER, databaseUser!);
        SetProperty(ConfigurationData.ADEMPIERE_DB_PASSWORD, databasePassword!);

        //	TNS Name Info via sqlplus
        var sqlplus = "sqlplus system/" + systemPassword + "@"
            + "//" + databaseServer!.HostName
            + ":" + databasePort
            + "/" + databaseName
            + " @utils/Oracle/Test.sql";
        log.Config(sqlplus);
        pass = TestSQL(sqlplus);
        error = "Error connecting via: " + sqlplus;
        if (panel is not null)
        {
            SignalOK(panel.okDatabaseSQL, "ErrorTNS", pass, true, error);
        }

        if (pass)
        {
            log.Info("OK: Database SQL Connection");
        }

        //	OCI Test
        if ((Environment.GetEnvironmentVariable("TestOCI") ?? "N") == "Y")
        {
            url = "jdbc:oracle:oci8:@" + databaseName;
            pass = TestJDBC(url, "system", systemPassword!);
            if (pass)
            {
                log.Info("OK: Connection = " + url);
            }
            else
            {
                log.Warning("Cannot connect via Net8: " + url);
            }
        }

        log.Info("OCI Test Skipped");

        //
        m_con?.Dispose();
        m_con = null;
        return null;
    }

    /// <summary>Whether an Oracle ADO.NET provider can be resolved in this build.</summary>
    /// <returns><see langword="true"/> when a provider is available.</returns>
    /// <summary>
    /// Converts Java's thin-driver JDBC URL into the provider's <c>Data Source</c> value (EZ Connect form).
    /// </summary>
    /// <remarks>
    /// Java passes <c>jdbc:oracle:thin:@//prod1:1521/prod1</c> (or <c>jdbc:oracle:thin:@prod1</c> for a bequeath/TNS
    /// connection) to <c>DriverManager</c>. <c>Oracle.ManagedDataAccess</c> takes the same information as
    /// <c>Data Source=prod1:1521/prod1</c> (or <c>Data Source=prod1</c>), so only the URL scheme/prefix is removed.
    /// </remarks>
    /// <param name="url">the JDBC thin URL.</param>
    /// <returns>the ADO.NET data-source value.</returns>
    private static string ToOracleDataSource(string url)
    {
        const string thinPrefix = "jdbc:oracle:thin:@";
        var dataSource = url.StartsWith(thinPrefix, StringComparison.OrdinalIgnoreCase)
            ? url[thinPrefix.Length..]
            : url;
        return dataSource.StartsWith("//", StringComparison.Ordinal)
            ? dataSource[2..]
            : dataSource;
    }

    /// <summary>Tests a JDBC connection to the server (Java <c>testJDBC</c>).</summary>
    /// <param name="url">the connection string.</param>
    /// <param name="uid">the user id.</param>
    /// <param name="pwd">the password.</param>
    /// <returns><see langword="true"/> if OK.</returns>
    private bool TestJDBC(string url, string uid, string pwd)
    {
        log.Fine("Url=" + url + ", UID=" + uid);
        try
        {
            var db = new DB_Oracle();
            s_oracleDriver ??= db.GetDriver();
            m_con = db.GetDriverConnection(ToOracleDataSource(url), uid, pwd);
        }
        catch (DllNotFoundException ule)
        {
            log.Warning("Check [ORACLE_HOME]/jdbc/Readme.txt for (OCI) driver setup");
            log.Warning(ule.ToString());
        }
        catch (Exception e)
        {
            log.Warning(e.ToString());
            return false;
        }

        return true;
    }

    /// <summary>Tests the TNS connection through sqlplus (Java <c>testSQL</c>).</summary>
    /// <param name="sqlplus">the sqlplus command line.</param>
    /// <returns><see langword="true"/> if OK.</returns>
    private bool TestSQL(string sqlplus)
    {
        var sbOut = new StringBuilder();
        var sbErr = new StringBuilder();
        var result = -1;
        try
        {
            //	Java Runtime.exec(String) splits the command line on white space; ArgumentList passes the same tokens.
            var tokens = sqlplus.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var startInfo = new ProcessStartInfo(tokens[0])
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            for (var i = 1; i < tokens.Length; i++)
            {
                startInfo.ArgumentList.Add(tokens[i]);
            }

            using var p = System.Diagnostics.Process.Start(startInfo)!;
            var stdout = p.StandardOutput;
            int c;
            while ((c = stdout.Read()) != -1)
            {
                sbOut.Append((char)c);
                Console.Out.Write((char)c);
            }

            sbErr.Append(p.StandardError.ReadToEnd());
            //	Get result: Java polled exitValue() after Thread.yield()/sleep(200) — WaitForExit is the .NET equivalent.
            p.WaitForExit();
            result = p.ExitCode;
        }
        catch (Exception ex)
        {
            log.Warning(ex.ToString());
        }

        log.Finer(sbOut.ToString());
        if (sbErr.Length > 0)
        {
            log.Warning(sbErr.ToString());
        }

        return result == 0;
    }
}
