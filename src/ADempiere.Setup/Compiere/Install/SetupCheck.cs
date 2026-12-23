using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Compiere.Db.Core;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Port-only installation checks for the setup tool, run by the build gate as
/// <c>ADempiere.Setup.exe --check --template &lt;AdempiereEnvTemplate.properties&gt;</c>.
/// </summary>
/// <remarks>
/// <para>
/// Java has no counterpart: the installer was verified by hand. The checks here are the ones the port can execute
/// hermetically (no server, no database, no mail host) and they cover exactly the parts a wrong port would break:
/// </para>
/// <list type="number">
/// <item><b>Resource bundles</b> — the base bundle carries Java's 80 keys, every translated bundle resolves, and no
/// bundle introduces a key the Java sources do not have.</item>
/// <item><b>Environment template parity</b> — every key in the port's <c>AdempiereEnvTemplate.properties</c> (the .NET
/// replacement for <c>install/Adempiere/AdempiereEnvTemplate.properties</c>: no <c>JAVA_*</c>, plus .NET/Kestrel keys) is a
/// key the ported <see cref="ConfigurationData"/> knows (its public constants), so the wizard can produce the file the
/// runtime expects.</item>
/// <item><b>Properties round-trip</b> — <see cref="Properties.Store"/>/<see cref="Properties.Load"/> preserve Java's
/// escapes (backslash, newline, <c>#</c>, <c>:</c>, <c>=</c>, unicode), which is what makes the file interoperable with
/// the Java tooling.</item>
/// <item><b>Ini interoperability</b> — the ported <see cref="Ini"/> reads the file the setup writes.</item>
/// <item><b>Port probe</b> — <see cref="ConfigurationData.TestServerPort"/> reports a listening port as used and a closed
/// one as free (the primitive every <c>Config.test()</c> relies on).</item>
/// <item><b>Keystore</b> — <see cref="KeyStoreMgt"/> creates a self-signed PFX and reads it back (the port's documented
/// replacement for Java's JKS/keytool path).</item>
/// <item><b>Oracle provider</b> — the bundled <c>Oracle.ManagedDataAccess.Core</c> factory resolves
/// (<see cref="DB_Oracle.GetDriver"/>), creates an <c>OracleConnection</c> that accepts the setup's connection string, and
/// the dialect's data source is available (no server is contacted).</item>
/// <item><b>Config classes</b> — the four <see cref="Config"/> subclasses (Oracle, PostgreSQL and the .NET/ASP.NET
/// retarget) construct and initialise without a UI. Java also has <c>ConfigMySQL</c>/<c>ConfigMariaDB</c>; MySQL/MariaDB
/// were dropped at the user's request.</item>
/// </list>
/// <para>
/// Each check writes one line to <c>setup-check.log</c> next to the executable (a win-exe has no console) and to the
/// CLogger; the gate greps <c>setup-check: OK</c>. Exit code 0 only when every check passed.
/// </para>
/// </remarks>
public static class SetupCheck
{
    /// <summary>Result file written next to the executable (port-only, for the gate).</summary>
    public const string ResultFile = "setup-check.log";

    /// <summary>Scratch directory for the checks (next to the executable: always writable for the running user).</summary>
    private const string ScratchDirectoryName = "setup-check-tmp";

    private static string s_scratch = AppContext.BaseDirectory;

    /// <summary>Runs every check; returns the process exit code (0 = all passed).</summary>
    /// <param name="args">the command line; <c>--template &lt;path&gt;</c> selects the Java environment template.</param>
    public static int Run(string[] args)
    {
        var log = CLogger.GetCLogger(typeof(SetupCheck));
        var sb = new StringBuilder();
        var failures = new List<string>();

        void Line(bool ok, string text)
        {
            var line = (ok ? "setup-check: OK  " : "setup-check: FAIL ") + text;
            sb.AppendLine(line);
            log.Info(line);
            if (!ok)
            {
                failures.Add(text);
            }
        }

        //	Per-process directory: two setup instances (a gate run and a developer's probe) must not share the PFX file.
        s_scratch = Path.Combine(AppContext.BaseDirectory, ScratchDirectoryName + "-" + Environment.ProcessId);
        Directory.CreateDirectory(s_scratch);

        void Safe(string name, Action<Action<bool, string>> check)
        {
            try
            {
                check(Line);
            }
            catch (Exception ex)
            {
                Line(false, name + ": exception " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        var template = FindTemplate(args);
        Safe("resources", CheckResources);
        Safe("template", l => CheckTemplate(template, l));
        Safe("properties", CheckPropertiesRoundTrip);
        Safe("ini", CheckIniInterop);
        Safe("port", CheckPortProbe);
        Safe("keystore", CheckKeyStore);
        Safe("oracle", CheckOracleProvider);
        Safe("configs", CheckConfigClasses);

        var final = failures.Count == 0
            ? "setup-check: OK (resources, template, properties, ini, port, keystore, oracle, configs)"
            : "setup-check: FAILED - " + string.Join("; ", failures);
        sb.AppendLine(final);
        log.Info(final);

        try
        {
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, ResultFile), sb.ToString(), new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            log.Warning("Cannot write " + ResultFile + ": " + ex.Message);
        }

        try
        {
            Directory.Delete(s_scratch, true);
        }
        catch (IOException)
        {
            //	Scratch directory: leaving it behind is harmless.
        }

        return failures.Count == 0 ? 0 : 1;
    }

    private static string? FindTemplate(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], "--template", StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        //	Fallback: the port's own .NET template ships next to the executable and lives in the project folder.
        var nextToExe = Path.Combine(AppContext.BaseDirectory, "AdempiereEnvTemplate.properties");
        if (File.Exists(nextToExe))
        {
            return nextToExe;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "AdempiereEnvTemplate.properties");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return null;
    }

    private static void CheckResources(Action<bool, string> line)
    {
        var baseBundle = new SetupRes();
        var baseKeys = baseBundle.Keys.ToList();
        //	Java had 80 keys; the .NET port adds DotNetRoot/DotNetRootInfo/DotNetVersion/ErrorDotNetRoot/AppsDir/
        //	AppsDirInfo/ErrorAppsDir/HttpPort/HttpPortInfo/SslPort/SslPortInfo (11) to the base bundle.
        line(baseKeys.Count == 91, $"resources: base keys={baseKeys.Count} (Java 80 + 11 .NET keys)");

        var known = baseKeys.ToHashSet(StringComparer.Ordinal);
        //	Keys only some Java translations carry (verified against the Java sources by the port).
        known.UnionWith(["RMIoverHTTP", "RMIoverHTTPInfo", "DatabaseRestricted", "DatabaseRestrictedInfo"]);
        //	Java defect preserved by the port: SetupRes_ar's last entry uses the translated text as its key instead of
        //	"EnvironmentSaved" (see that file's remarks), so the Arabic literal is a legitimate key.
        known.Add("\u0627\u0644\u0645\u062d\u064a\u0637 \u0645\u062d\u0641\u0648\u0638");

        var bundles = new Dictionary<string, object?[][]>(StringComparer.Ordinal)
        {
            ["ar"] = SetupRes_ar.Contents, ["ca"] = SetupRes_ca.Contents, ["da"] = SetupRes_da.Contents,
            ["de"] = SetupRes_de.Contents, ["el"] = SetupRes_el.Contents, ["es"] = SetupRes_es.Contents,
            ["fa"] = SetupRes_fa.Contents, ["fr"] = SetupRes_fr.Contents, ["hr"] = SetupRes_hr.Contents,
            ["hu"] = SetupRes_hu.Contents, ["in"] = SetupRes_in.Contents, ["it"] = SetupRes_it.Contents,
            ["ja"] = SetupRes_ja.Contents, ["my"] = SetupRes_my.Contents, ["no"] = SetupRes_no.Contents,
            ["pl"] = SetupRes_pl.Contents, ["ro"] = SetupRes_ro.Contents, ["ru"] = SetupRes_ru.Contents,
            ["sl"] = SetupRes_sl.Contents, ["sr"] = SetupRes_sr.Contents, ["sv"] = SetupRes_sv.Contents,
            ["vi"] = SetupRes_vi.Contents, ["zh"] = SetupRes_zh.Contents, ["zh_CN"] = SetupRes_zh_CN.Contents,
        };

        var unknown = new List<string>();
        var empty = new List<string>();
        foreach (var (language, contents) in bundles)
        {
            foreach (var entry in contents)
            {
                if (entry is not [string key, string value])
                {
                    unknown.Add(language + ":malformed");
                    continue;
                }

                if (!known.Contains(key))
                {
                    unknown.Add(language + ":" + key);
                }

                if (value.Length == 0)
                {
                    empty.Add(language + ":" + key);
                }
            }
        }

        line(unknown.Count == 0, $"resources: 24 bundles, unknown keys={unknown.Count}" + Suffix(unknown));
        line(empty.Count == 0, $"resources: empty values={empty.Count}" + Suffix(empty));
    }

    private static void CheckTemplate(string? template, Action<bool, string> line)
    {
        if (template is null || !File.Exists(template))
        {
            line(false, "template: not found (pass --template <AdempiereEnvTemplate.properties>)");
            return;
        }

        var properties = new Properties();
        properties.Load(template);

        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in typeof(ConfigurationData).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.IsLiteral && field.FieldType == typeof(string) && field.GetRawConstantValue() is string value
                && (value.StartsWith("ADEMPIERE_", StringComparison.Ordinal)
                    || value is "DOTNET_ROOT" or "ASPNETCORE_URLS"))
            {
                known.Add(value);
            }
        }

        var missing = properties.Keys.Where(key => !known.Contains(key)).ToList();
        line(missing.Count == 0, $"template: {properties.Count} keys, unknown={missing.Count}" + Suffix(missing));

        //	The values must also survive a store/load cycle unchanged.
        var copy = new Properties();
        using (var writer = new StringWriter())
        {
            properties.Store(writer, null);
            using var reader = new StringReader(writer.ToString());
            copy.Load(reader);
        }

        var changed = properties.Keys.Where(key => properties.Get(key) != copy.Get(key)).ToList();
        line(changed.Count == 0, $"template: store/load stable, changed={changed.Count}" + Suffix(changed));
    }

    private static void CheckPropertiesRoundTrip(Action<bool, string> line)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ADEMPIERE_HOME"] = @"C:\opt\Adempiere",
            ["ADEMPIERE_JAVA_OPTIONS"] = "-Dfile.encoding=UTF-8 -Djdk.jar.maxSignatureFileSize\\=20000000",
            ["ADEMPIERE_CERT_ORG"] = "Müller & Söhne: 100% #1 !ok",
            ["ADEMPIERE_MULTI"] = "line1\nline2\ttabbed",
            ["ADEMPIERE_KEY:WITH=SEPARATORS"] = "value=with:separators",
            ["ADEMPIERE_UNICODE"] = "日本語 – Ελληνικά – عربى",
        };

        var properties = new Properties();
        foreach (var (key, value) in values)
        {
            properties.SetProperty(key, value);
        }

        var file = Path.Combine(s_scratch, "AdempiereEnv.properties");
        try
        {
            //	Same path ConfigurationData.save()/load() uses: ISO-8859-1 with non-ASCII escaped, i.e. Java's
            //	store(OutputStream)/load(InputStream) pair, so the file stays interoperable with the Java tooling.
            using (var writer = new StreamWriter(file, false, Encoding.Latin1))
            {
                properties.Store(writer, "setup check", escapeUnicode: true);
            }

            var loaded = new Properties();
            loaded.Load(file);
            var wrong = values.Keys.Where(key => values[key] != loaded.GetProperty(key)).ToList();
            line(wrong.Count == 0, $"properties: round-trip keys={values.Count}, wrong={wrong.Count}" + Suffix(wrong));
        }
        finally
        {
            try
            {
                File.Delete(file);
            }
            catch (IOException)
            {
                //	Temporary file: leaving it behind is harmless.
            }
        }
    }

    private static void CheckIniInterop(Action<bool, string> line)
    {
        var file = Path.Combine(s_scratch, "AdempiereEnv-ini.properties");
        try
        {
            using (var writer = new StreamWriter(file, false, new UTF8Encoding(false)))
            {
                writer.WriteLine("ADEMPIERE_HOME=C:\\opt\\Adempiere");
                writer.WriteLine("ADEMPIERE_DB_TYPE=PostgreSQL");
                writer.WriteLine("ADEMPIERE_DB_PORT=5432");
                writer.WriteLine("ADEMPIERE_DB_USER=adempiere");
                writer.WriteLine("ADEMPIERE_DB_PASSWORD=adempiere");
                writer.WriteLine("ADEMPIERE_MAIL_UPDATED=Y");
            }

            var saved = Ini.SuppressSave;
            Ini.SuppressSave = true;
            try
            {
                var loaded = Ini.LoadProperties(file);
                var ok = loaded
                    && Ini.GetProperty("ADEMPIERE_DB_PORT") == "5432"
                    && Ini.GetProperty("ADEMPIERE_DB_USER") == "adempiere"
                    && Ini.IsPropertyBool("ADEMPIERE_MAIL_UPDATED");
                line(ok, $"ini: ADEMPIERE_DB_PORT={Ini.GetProperty("ADEMPIERE_DB_PORT")}, user={Ini.GetProperty("ADEMPIERE_DB_USER")}, loaded={loaded}");
            }
            finally
            {
                Ini.SuppressSave = saved;
            }
        }
        finally
        {
            try
            {
                File.Delete(file);
            }
            catch (IOException)
            {
                //	Temporary file: leaving it behind is harmless.
            }
        }
    }

    private static void CheckPortProbe(Action<bool, string> line)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var data = new ConfigurationData(null);
        var used = data.TestServerPort(port);
        listener.Stop();
        var free = data.TestServerPort(port);
        line(used && free, $"port: {port} used={used}, free-after-stop={free}");
    }

    private static void CheckKeyStore(Action<bool, string> line)
    {
        var dir = Path.Combine(s_scratch, "keystore");
        Directory.CreateDirectory(dir);
        var fileName = Path.Combine(dir, KeyStoreMgt.KEYSTORE_NAME);
        var password = "myPassword".ToCharArray();
        try
        {
            var mgt = new KeyStoreMgt(fileName, password);
            mgt.SetCommonName("setup-check.local");
            mgt.SetOrganization("ADempiere");
            mgt.SetOrganizationUnit("Setup");
            mgt.SetLocation("Town");
            mgt.SetState("CA");
            mgt.SetCountry("US");

            var error = mgt.Verify(null);
            var certificate = mgt.GetKeyStore();
            var subject = certificate?.Subject ?? string.Empty;
            var ok = error is null && certificate is not null && certificate.HasPrivateKey
                && subject.Contains("CN=setup-check.local", StringComparison.Ordinal);
            line(ok, $"keystore: verify={(error ?? "ok")}, subject={subject}, privateKey={certificate?.HasPrivateKey}");
        }
        finally
        {
            try
            {
                Directory.Delete(dir, true);
            }
            catch (IOException)
            {
                //	Temporary directory: leaving it behind is harmless.
            }
        }
    }

    /// <summary>
    /// Verifies that the bundled Oracle provider is usable: the factory resolves, it creates an Oracle connection, the
    /// connection accepts the setup's connection string, and the dialect offers a data source. No server is contacted, so
    /// the check is hermetic (removing the package or the registration makes it fail).
    /// </summary>
    private static void CheckOracleProvider(Action<bool, string> line)
    {
        var db = new DB_Oracle();
        var factory = db.GetDriver();
        using var connection = factory.CreateConnection()
            ?? throw new InvalidOperationException("Oracle factory cannot create a connection");
        connection.ConnectionString = "Data Source=localhost:1521/XE;User Id=system;Password=x";

        var cconn = CConnection.Get(Database.DB_ORACLE, "localhost", 1521, "XE", "system", "x");
        var dataSource = db.GetDataSource(cconn);

        var factoryName = factory.GetType().FullName ?? string.Empty;
        var connectionName = connection.GetType().FullName ?? string.Empty;
        var ok = factoryName == "Oracle.ManagedDataAccess.Client.OracleClientFactory"
                 && connectionName == "Oracle.ManagedDataAccess.Client.OracleConnection"
                 && dataSource is not null;
        line(ok, "oracle: factory=" + factory.GetType().Name + ", connection=" + connection.GetType().Name
                 + ", dataSource=" + dataSource?.GetType().Name);
    }

    private static void CheckConfigClasses(Action<bool, string> line)
    {
        var data = new ConfigurationData(null);
        //	The .NET port replaces Java's three JVM checks with ConfigVMDotNet and its five J2EE container checks with
        //	ConfigAspNet (Kestrel); with MySQL/MariaDB dropped at the user's request, Java's twelve Config classes
        //	become four here.
        Config[] configs =
        [
            new ConfigPostgreSQL(data), new ConfigOracle(data, false), new ConfigVMDotNet(data), new ConfigAspNet(data),
        ];

        var names = new List<string>();
        foreach (var config in configs)
        {
            config.Init();
            names.Add(config.GetType().Name);
        }

        line(configs.Length == 4 && names.Count == 4, "configs: " + string.Join(",", names) + " (.NET/ASP.NET)");
    }

    private static string Suffix(IReadOnlyCollection<string> items) => items.Count == 0 ? string.Empty : " [" + string.Join(",", items) + "]";
}
