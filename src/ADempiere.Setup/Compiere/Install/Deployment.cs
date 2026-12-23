using System.Diagnostics;
using System.Globalization;
using System.Text;
using Compiere.Util;
//	The ADempiere port has a Compiere.Process namespace (Java org.compiere.process); inside Compiere.Install the simple
//	name `Process` therefore resolves to that namespace instead of System.Diagnostics.Process. The alias is the same
//	workaround the client port documents for Compiere.Apps.Form (CS0118).
using DiagnosticProcess = System.Diagnostics.Process;

namespace Compiere.Install;

/// <summary>
/// Native replacement for the deployment step the Java setup wizard ran at the end of <c>ConfigurationData.save()</c> and in
/// <c>SilentSetup</c>: validate/create <c>ADEMPIERE_HOME</c>, verify (or write) the two runtime files the setup produces,
/// verify the published ASP.NET app folder and log the command that starts the self-hosted Kestrel server, and - only when
/// the environment file explicitly enables it - import the PostgreSQL dump with <c>psql</c>.
/// </summary>
/// <remarks>
/// <para><b>Why this is not Java any more.</b> The user decided that this build needs no Java and no J2EE application
/// server: the server side is ASP.NET (Kestrel, self-hosted). Java's setup wizard ended by running an Ant build target that
/// copied the server tree into <c>ADEMPIERE_HOME</c>, deployed the server application into a Java application server,
/// rewrote the <c>RUN_*</c> scripts and imported the database dump. Ant is a Java build tool with no .NET counterpart, and
/// this build has no Java runtime and no application server to deploy into, so the deployment step is reproduced natively
/// for the parts the .NET build can actually perform.</para>
/// <para><b>What the native step does.</b></para>
/// <list type="number">
/// <item>validate <c>ADEMPIERE_HOME</c> and create it when it does not exist (the wizard must not stop at a missing
/// directory that it can create);</item>
/// <item>verify the two files the setup writes - <c>AdempiereEnv.properties</c> (by <see cref="ConfigurationData.Save"/>)
/// and <c>Adempiere.properties</c> (by <c>Ini.SaveProperties</c>) - and write a missing <c>AdempiereEnv.properties</c> from
/// the in-memory environment, or a missing <c>Adempiere.properties</c> through <see cref="Ini"/>. That is the "copy the
/// runtime files" part of the Java target, expressed with the .NET configuration files;</item>
/// <item>verify the published ASP.NET app folder (<see cref="ConfigurationData.ADEMPIERE_APPS_PATH"/>) contains the server
/// assembly, then log the command that starts Kestrel -
/// <c>dotnet &lt;appFolder&gt;\&lt;ServerAssembly&gt;.dll</c> - together with the <c>ASPNETCORE_URLS</c> and
/// <c>DOTNET_ROOT</c> values the server reads. There is no application server to install or deploy into: the ASP.NET host
/// is a plain <c>dotnet</c> process;</item>
/// <item>import the database dump with <c>psql</c> <b>only</b> when <c>AdempiereEnv.properties</c> contains
/// <c>ADEMPIERE_DB_IMPORT=Y</c> <b>and</b> a dump file exists (<c>ADEMPIERE_DB_DUMP</c> path, else
/// <c>adempiere_pg.dmp</c>, else <c>Adempiere_pg.dmp</c> next to it). This keeps Java's opt-in semantics and the
/// no-destructive-default guarantee: a dump is never imported unless the environment file explicitly asks for it.</item>
/// </list>
/// <para><b>Documented deviations.</b> The Java deployment (application-server configuration, server-application
/// deployment, <c>RUN_*</c> script rewriting) is dropped because this build has no Java application server; what remains is
/// the native .NET equivalent - the home and configuration files, the published ASP.NET app, and the Kestrel start command.
/// The database import uses the <c>psql</c> command line instead of the Java build's in-process Ant task, so an existing
/// PostgreSQL client installation is required for that optional step.</para>
/// </remarks>
public static class Deployment
{
    /// <summary>Property key that enables the database import (port-only switch, read from
    /// <c>AdempiereEnv.properties</c>).</summary>
    public const string ADEMPIERE_DB_IMPORT = "ADEMPIERE_DB_IMPORT";

    /// <summary>Property key that names the dump file to import (relative paths are resolved against
    /// <c>ADEMPIERE_HOME</c>).</summary>
    public const string ADEMPIERE_DB_DUMP = "ADEMPIERE_DB_DUMP";

    /// <summary>Default dump file names searched below <c>ADEMPIERE_HOME</c> (Java's build imported one of these).</summary>
    private static readonly string[] DefaultDumpNames = ["adempiere_pg.dmp", "Adempiere_pg.dmp"];

    /// <summary>Logger (Java used <c>CLogger.get()</c> around the Ant call).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(Deployment));

    /// <summary>
    /// Performs the native .NET deployment step: validates/creates the ADempiere home, verifies or writes the runtime
    /// configuration files, verifies the published ASP.NET app folder and logs the Kestrel start command, and optionally
    /// imports the database dump.
    /// </summary>
    /// <param name="data">the configuration data of the run (environment properties and the .NET/ASP.NET settings).</param>
    /// <param name="adempiereHome">the ADempiere home directory.</param>
    /// <returns><see langword="true"/> when the home exists, both runtime files and the published ASP.NET app are present
    /// and (when it was enabled) the dump import succeeded; <see langword="false"/> when a required step failed - the
    /// reason is logged.</returns>
    public static bool Run(ConfigurationData data, string adempiereHome)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (string.IsNullOrWhiteSpace(adempiereHome))
        {
            log.Severe("Deployment: no ADEMPIERE_HOME - nothing to deploy");
            return false;
        }

        string home;
        try
        {
            home = Path.GetFullPath(adempiereHome);
        }
        catch (Exception e)
        {
            log.Severe("Deployment: invalid ADEMPIERE_HOME=" + adempiereHome + " - " + e.Message);
            return false;
        }

        //	1. Validate / create ADEMPIERE_HOME.
        if (!Directory.Exists(home))
        {
            try
            {
                Directory.CreateDirectory(home);
                log.Info("Deployment: created ADEMPIERE_HOME=" + home);
            }
            catch (Exception e)
            {
                log.Severe("Deployment: cannot create ADEMPIERE_HOME=" + home + " - " + e.Message);
                return false;
            }
        }
        else
        {
            log.Info("Deployment: ADEMPIERE_HOME=" + home);
        }

        //	2. The two runtime configuration files the setup produces (Java's build rewrote the RUN_* scripts here; the
        //	.NET host reads its configuration from these two files, so they must exist).
        var envFile = Path.Combine(home, ConfigurationData.ADEMPIERE_ENV_FILE);
        var propertyFile = Path.Combine(home, Ini.ADEMPIERE_PROPERTY_FILE);
        var envPresent = EnsureEnvironmentFile(envFile, data);
        var propertyPresent = EnsurePropertyFile(propertyFile, home);

        //	3. Published ASP.NET app folder (self-hosted Kestrel - there is no container to deploy into).
        var appsServerDir = data.GetAppsServerDir();
        var appPresent = EnsureAppsServerFolder(appsServerDir);
        if (appPresent)
        {
            log.Info("Deployment: start the self-hosted ASP.NET server with: " + GetKestrelStartCommand(appsServerDir)
                     + " (ASPNETCORE_URLS=" + data.GetAppsServerUrls()
                     + ", DOTNET_ROOT=" + (data.GetDotNetRoot() ?? "?") + ")");
        }

        //	4. Optional database import - opt-in only.
        var importOk = ImportDatabase(home, envFile, data);

        var deployed = envPresent && propertyPresent && appPresent && importOk;
        if (deployed)
        {
            log.Info("Deployment: OK - " + envFile + ", " + propertyFile + ", ASP.NET app " + appsServerDir
                     + " (database type " + (data.GetDatabaseType() ?? "?") + ")");
        }
        else
        {
            log.Warning("Deployment: NOT deployed - envFile=" + envPresent
                        + ", propertyFile=" + propertyPresent + ", ASP.NET app=" + appPresent
                        + ", database import=" + importOk);
        }

        return deployed;
    }

    /// <summary>
    /// Verifies <c>AdempiereEnv.properties</c>; when it is missing it is written from the in-memory environment properties
    /// with the same Java properties format <see cref="ConfigurationData.Save"/> uses. This is the .NET replacement for the
    /// "copy the runtime files" part of the Java deployment target.
    /// </summary>
    /// <param name="envFile">the environment properties file.</param>
    /// <param name="data">the configuration data that carries the in-memory environment properties.</param>
    /// <returns><see langword="true"/> when the file exists after this step.</returns>
    private static bool EnsureEnvironmentFile(string envFile, ConfigurationData data)
    {
        if (File.Exists(envFile))
        {
            log.Info("Deployment: environment file present - " + envFile);
            return true;
        }

        var properties = data.GetProperties();
        if (properties.Count == 0)
        {
            log.Warning("Deployment: environment file missing and no in-memory environment - " + envFile
                        + " (run the setup Load/Save step first)");
            return false;
        }

        try
        {
            using var stream = new StreamWriter(envFile, append: false, Encoding.Latin1);
            //	Same Java store(OutputStream) variant ConfigurationData.Save uses, so the file is byte-compatible.
            properties.Store(stream, ConfigurationData.ADEMPIERE_ENV_FILE, escapeUnicode: true);
            stream.Flush();
            log.Info("Deployment: wrote environment file " + envFile);
            return true;
        }
        catch (Exception e)
        {
            log.Severe("Deployment: cannot write " + envFile + " - " + e.Message);
            return false;
        }
    }

    /// <summary>
    /// Verifies <c>Adempiere.properties</c> (the merged Ini properties); when it is missing it is written through
    /// <see cref="Ini"/>, whose save path is the port of Java's <c>Ini.saveProperties</c>.
    /// </summary>
    /// <param name="propertyFile">the Ini properties file.</param>
    /// <param name="home">the ADempiere home (for the Ini save path).</param>
    /// <returns><see langword="true"/> when the file exists after this step.</returns>
    private static bool EnsurePropertyFile(string propertyFile, string home)
    {
        if (File.Exists(propertyFile))
        {
            log.Info("Deployment: runtime file present - " + propertyFile);
            return true;
        }

        try
        {
            Ini.SetAdempiereHome(home);
            Ini.SaveProperties(tryUserHome: false);
            if (File.Exists(propertyFile))
            {
                log.Info("Deployment: wrote runtime file " + propertyFile);
                return true;
            }
        }
        catch (Exception e)
        {
            log.Warning("Deployment: cannot write " + propertyFile + " - " + e.Message);
        }

        log.Warning("Deployment: runtime file missing - " + propertyFile
                    + " (write it with the setup Save step first) - ADEMPIERE_HOME=" + home);
        return false;
    }

    /// <summary>
    /// Verifies the published ASP.NET app folder: it must exist and contain the server assembly Kestrel is started with
    /// (<see cref="ConfigurationData.FindAppsServerAssembly"/>). There is no application server installation to probe - the
    /// .NET app is self-hosted.
    /// </summary>
    /// <param name="appsServerDir">the published ASP.NET app folder (<c>ADEMPIERE_APPS_PATH</c>).</param>
    /// <returns><see langword="true"/> when the folder and the server assembly are present.</returns>
    private static bool EnsureAppsServerFolder(string? appsServerDir)
    {
        if (string.IsNullOrWhiteSpace(appsServerDir))
        {
            log.Warning("Deployment: ADEMPIERE_APPS_PATH is not set - no ASP.NET app folder to verify"
                        + " (publish the server app and run the setup Save step)");
            return false;
        }

        if (!Directory.Exists(appsServerDir))
        {
            log.Warning("Deployment: ASP.NET app folder not found - " + appsServerDir
                        + " (publish the server app into it)");
            return false;
        }

        var assembly = ConfigurationData.FindAppsServerAssembly(appsServerDir);
        if (assembly is null)
        {
            log.Warning("Deployment: ASP.NET app folder " + appsServerDir + " has no server assembly ("
                        + string.Join(", ", ConfigurationData.AppsServerAssemblyNames)
                        + ", or the assembly named by a *.deps.json file)");
            return false;
        }

        log.Info("Deployment: ASP.NET app present - " + assembly);
        return true;
    }

    /// <summary>
    /// Builds the command line that starts the self-hosted ASP.NET server: <c>dotnet &lt;appFolder&gt;\&lt;name&gt;.dll</c>,
    /// where <c>&lt;name&gt;</c> is the published server assembly (or <see cref="ConfigurationData.DefaultAppsServerAssembly"/>
    /// when the folder could not be inspected).
    /// </summary>
    /// <param name="appsServerDir">the published ASP.NET app folder.</param>
    /// <returns>the Kestrel start command.</returns>
    private static string GetKestrelStartCommand(string? appsServerDir)
    {
        var appDirectory = string.IsNullOrWhiteSpace(appsServerDir)
            ? Environment.CurrentDirectory
            : appsServerDir;

        var assembly = ConfigurationData.FindAppsServerAssembly(appDirectory);
        var assemblyName = assembly is null
            ? ConfigurationData.DefaultAppsServerAssembly
            : Path.GetFileName(assembly);

        return "dotnet \"" + Path.Combine(appDirectory, assemblyName) + "\"";
    }

    /// <summary>
    /// Imports the PostgreSQL dump when - and only when - the environment file explicitly enables it and a dump file
    /// exists. Every skipped reason is logged.
    /// </summary>
    /// <param name="home">the ADempiere home.</param>
    /// <param name="envFile">the environment properties file.</param>
    /// <param name="data">the configuration data (fallback property source when the file cannot be read).</param>
    /// <returns><see langword="true"/> when the import was skipped or succeeded; <see langword="false"/> when it was
    /// enabled and failed.</returns>
    private static bool ImportDatabase(string home, string envFile, ConfigurationData data)
    {
        var properties = new Properties();
        if (File.Exists(envFile))
        {
            try
            {
                properties.Load(envFile);
            }
            catch (Exception e)
            {
                log.Warning("Deployment: cannot read " + envFile + " for the database import - " + e.Message);
            }
        }
        else
        {
            //	Fall back to the in-memory environment properties (silent setup loaded them already).
            properties.PutAll(data.GetProperties());
        }

        var importFlag = properties.GetProperty(ADEMPIERE_DB_IMPORT)?.Trim();
        if (!string.Equals(importFlag, "Y", StringComparison.OrdinalIgnoreCase))
        {
            log.Info("Deployment: database import skipped - ADEMPIERE_DB_IMPORT="
                     + (importFlag ?? "(not set)") + " (set it to Y in " + ConfigurationData.ADEMPIERE_ENV_FILE
                     + " to import a dump)");
            return true;
        }

        var dumpFile = FindDumpFile(home, properties);
        if (dumpFile is null)
        {
            log.Warning("Deployment: database import skipped - ADEMPIERE_DB_IMPORT=Y but no dump file found ("
                        + ADEMPIERE_DB_DUMP + ", adempiere_pg.dmp, Adempiere_pg.dmp below " + home + ")");
            return true;
        }

        var dbServer = properties.GetProperty(ConfigurationData.ADEMPIERE_DB_SERVER)
                       ?? data.GetDatabaseServer() ?? string.Empty;
        var dbPort = properties.GetProperty(ConfigurationData.ADEMPIERE_DB_PORT)
                     ?? data.GetDatabasePort().ToString(CultureInfo.InvariantCulture);
        var dbName = properties.GetProperty(ConfigurationData.ADEMPIERE_DB_NAME)
                     ?? data.GetDatabaseName() ?? string.Empty;
        var dbUser = properties.GetProperty(ConfigurationData.ADEMPIERE_DB_USER)
                     ?? data.GetDatabaseUser() ?? string.Empty;
        var dbPassword = properties.GetProperty(ConfigurationData.ADEMPIERE_DB_PASSWORD)
                         ?? data.GetDatabasePassword();

        var arguments = new List<string>
        {
            "-h", dbServer,
            "-p", dbPort,
            "-U", dbUser,
            "-d", dbName,
            "-v", "ON_ERROR_STOP=1",
            "-f", dumpFile,
        };

        log.Info("Deployment: importing database dump " + dumpFile + " into " + dbUser + "@" + dbServer + ":"
                 + dbPort + "/" + dbName);

        DiagnosticProcess? process = null;
        try
        {
            var startInfo = new ProcessStartInfo("psql")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = home,
            };
            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            //	psql reads the password from PGPASSWORD; keep it out of the command line and out of the log.
            startInfo.Environment["PGPASSWORD"] = dbPassword;

            process = DiagnosticProcess.Start(startInfo);
            if (process is null)
            {
                log.Severe("Deployment: cannot start psql (no process created)");
                return false;
            }

            var standardOutput = process.StandardOutput.ReadToEnd();
            var standardError = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (!string.IsNullOrWhiteSpace(standardOutput))
            {
                log.Info("Deployment: psql: " + standardOutput.Trim());
            }

            if (process.ExitCode != 0)
            {
                log.Severe("Deployment: psql exited with " + process.ExitCode + " - " + standardError.Trim());
                return false;
            }

            log.Info("Deployment: database import OK");
            return true;
        }
        catch (Exception e)
        {
            log.Severe("Deployment: database import failed - " + e.Message
                       + " (is the PostgreSQL client 'psql' installed?)");
            return false;
        }
        finally
        {
            process?.Dispose();
        }
    }

    /// <summary>
    /// Resolves the dump file: the <c>ADEMPIERE_DB_DUMP</c> property when set, otherwise the default names below the
    /// ADempiere home.
    /// </summary>
    /// <param name="home">the ADempiere home.</param>
    /// <param name="properties">the environment properties.</param>
    /// <returns>the dump file path, or <see langword="null"/> when none exists.</returns>
    private static string? FindDumpFile(string home, Properties properties)
    {
        var configured = properties.GetProperty(ADEMPIERE_DB_DUMP);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var path = Path.IsPathRooted(configured) ? configured : Path.Combine(home, configured);
            if (File.Exists(path))
            {
                return Path.GetFullPath(path);
            }

            log.Warning("Deployment: " + ADEMPIERE_DB_DUMP + "=" + configured + " does not exist - "
                        + "falling back to the default dump names");
        }

        foreach (var name in DefaultDumpNames)
        {
            var path = Path.Combine(home, name);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }
}
