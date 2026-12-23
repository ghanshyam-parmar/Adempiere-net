using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Silent Setup: the headless installer that reads <c>AdempiereEnv.properties</c> from the Adempiere home, tests and saves the
/// environment and then runs the deployment, without any user interface. Port of <c>org.compiere.install.SilentSetup</c>
/// (Java 78 lines).
/// </summary>
/// <remarks>
/// <para>The flow is Java's, step for step: resolve the Adempiere home, refuse to run when the environment file is missing
/// (with the verbatim usage line), load the configuration, report the failed test as a warning when it is not fatal, save the
/// environment file and finally run the deployment step. Failures of <c>load</c>/<c>save</c> end the run with the same
/// <c>return</c>s as Java.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>System.getProperty(ConfigurationData.ADEMPIERE_HOME)</c> → <see cref="Environment.GetEnvironmentVariable(string)"/>
/// for <see cref="ConfigurationData.ADEMPIERE_HOME"/> (a JVM system property has no .NET counterpart; the environment variable
/// is the ADempiere home of the port, the same substitution <c>Ini</c>/<c>StartupFiles</c> document).</item>
/// <item><c>System.getProperty("user.dir")</c> → <see cref="Environment.CurrentDirectory"/>;
/// <c>File.separator</c> → <see cref="Path.DirectorySeparatorChar"/>; <c>new File(fileName).exists()</c> →
/// <see cref="File.Exists(string)"/>.</item>
/// <item><c>System.err.println(...)</c> → <see cref="Console.Error"/> with Java's messages verbatim, including the usage line
/// and the empty lines around the configuration-test warning.</item>
/// <item><c>Ini.setShowLicenseDialog(false)</c> has no counterpart: the ported <see cref="Ini"/> has no license-dialog flag —
/// the licence is shown by <c>IniDialog</c> from the client's menu, not by the properties layer — so there is nothing for the
/// headless run to suppress (documented gap, reported with this port).</item>
/// <item><c>org.apache.tools.ant.Main</c> (<c>startAnt(new String[]{"setup"}, null, null)</c> with
/// <c>System.setProperty("ant.home", ".")</c>) has no .NET counterpart: the run is handed to
/// <see cref="Deployment.Run"/> with the loaded <see cref="ConfigurationData"/> and the Adempiere home — the replacement step
/// proposed by the install-port analysis (§5.1). Java's <c>CLogger.get().info("Starting Ant ... ")</c> message and its
/// <c>Level.SEVERE, "ant"</c> failure log are kept as they are, so the log wording does not change even though Ant is gone.
/// </item>
/// <item><c>CLogMgt</c>/<c>CLogFile</c>/<c>CLogger</c> → the ported classes; <c>CLogger.get()</c> is the <i>default</i>
/// logger in Java and therefore <c>CLogger.Get()</c> here. <see cref="Main"/> keeps Java's
/// <c>SilentSetup.main</c> logging bootstrap verbatim (see its remarks), duplicated in both mains exactly as in Java.</item>
/// <item><c>new SilentSetup()</c> performs the whole flow in the constructor, as in Java; the class has no other members.
/// </item>
/// </list>
/// </remarks>
public class SilentSetup
{
    /// <summary>Port-only explicit form of Java's <c>args[0]</c> log level (<c>--level &lt;LEVEL&gt;</c>).</summary>
    private const string LevelOption = "--level";

    /// <summary>
    /// Runs the silent setup (Java <c>SilentSetup()</c>): reads and tests <c>AdempiereEnv.properties</c>, saves the
    /// environment and starts the deployment.
    /// </summary>
    /// <remarks>
    /// Every early <c>return</c> is Java's: a missing environment file prints the usage line and stops, and a failing
    /// <c>load</c>/<c>save</c> stops the run. A failing <c>test</c> is only reported as a warning, exactly as in Java.
    /// </remarks>
    public SilentSetup()
    {
        //	Load C:\Adempiere\AdempiereEnv.properties.
        //	Java: String adempiereHome = System.getProperty(ConfigurationData.ADEMPIERE_HOME).
        var adempiereHome = Environment.GetEnvironmentVariable(ConfigurationData.ADEMPIERE_HOME);
        if (string.IsNullOrEmpty(adempiereHome))
        {
            //	Java: adempiereHome = System.getProperty("user.dir").
            adempiereHome = Environment.CurrentDirectory;
        }

        //	Java: String fileName = adempiereHome + File.separator + ConfigurationData.ADEMPIERE_ENV_FILE.
        var fileName = adempiereHome + Path.DirectorySeparatorChar + ConfigurationData.ADEMPIERE_ENV_FILE;
        //	Java: File env = new File(fileName); if (!env.exists()).
        if (!File.Exists(fileName))
        {
            Console.Error.WriteLine("Usage: Please edit AdempiereEnvTemplate.properties and save as AdempiereEnv.properties");
            return;
        }

        //	Java: Ini.setShowLicenseDialog(false) — no counterpart in the ported Ini (see the type remarks).

        var data = new ConfigurationData(null);
        if (!data.Load())
        {
            return;
        }

        if (!data.Test())
        {
            Console.Error.WriteLine("");
            Console.Error.WriteLine("Warning: One or more of the configuration test failed.");
            Console.Error.WriteLine("");
        }

        if (!data.Save())
        {
            return;
        }

        /**	Run Ant	**/
        try
        {
            CLogger.Get().Info("Starting Ant ... ");
            //	Java: System.setProperty("ant.home", "."); new Main().startAnt(new String[]{"setup"}, null, null) — Ant has no
            //	.NET counterpart, so the native deployment step replaces it. Java swallowed the deployment failure and only
            //	logged it; the port's Deployment reports its own result (discarded here, the log below keeps Java's wording).
            _ = Deployment.Run(data, adempiereHome);
        }
        catch (Exception exception)
        {
            //	Java: CLogger.get().log(Level.SEVERE, "ant", e).
            CLogger.Get().Log(LogLevel.Severe, "ant", exception);
        }
    }	//	SilentSetup

    /// <summary>
    /// Starts the silent setup (Java <c>SilentSetup.main(String[] args)</c>): the logging bootstrap and then the constructor.
    /// </summary>
    /// <param name="args">the command line.</param>
    /// <remarks>
    /// <para><b>Entry point.</b> Java's second executable enters here; the port's single executable reaches it through
    /// <see cref="Setup.Main(string[])"/> when <c>--silent</c> is present (see that method for the dispatch). The bootstrap is
    /// Java's, duplicated from <c>Setup.main</c> exactly because Java duplicates it in its two mains, so the log file handler
    /// is created by the selected main only — the dispatch happens before <see cref="Setup.Main(string[])"/> initialises
    /// logging.</para>
    /// <para><b>Logging substitutions.</b> <c>CLogMgt.initialize(true)</c> has no counterpart in the partially ported
    /// <see cref="CLogMgt"/> (no handler list, no logging-properties file); its level default is
    /// <see cref="LogLevel.Info"/>, which Java's initialiser leaves in place, so the port starts there.
    /// <c>new CLogFile(System.getProperty("user.dir"), false, false)</c> + <c>CLogMgt.addHandler(...)</c> become a
    /// <see cref="CLogFile"/> over <see cref="Environment.CurrentDirectory"/> published through the port's single
    /// <see cref="CLogMgt.Sink"/>; the sink flushes each record because .NET has no shutdown hook to flush the file on exit
    /// (Java's <c>LogManager</c> has one).</para>
    /// <para><b>Log level.</b> Java: <c>if (args.length &gt; 0) CLogMgt.setLevel(args[0]); else CLogMgt.setLevel(Level.INFO)</c>.
    /// The port accepts the same positional form (the first argument when it is not a <c>--</c> switch, so the <c>--silent</c>
    /// switch itself is never taken for one) and the explicit <c>--level &lt;LEVEL&gt;</c> form (see
    /// <see cref="Setup.Main(string[])"/>); an unknown name is logged as <c>Ignored: &lt;name&gt;</c> and keeps the current
    /// level, as Java's <c>CLogMgt.setLevel(String)</c> does. The Java "file logger at least FINE" rule is kept verbatim.</para>
    /// </remarks>
    [STAThread]
    public static void Main(string[] args)
    {
        //	Java: CLogMgt.initialize(true) — the port's partial CLogMgt starts at INFO.
        CLogMgt.SetLevel(LogLevel.Info);

        //	Java: Handler fileHandler = new CLogFile(System.getProperty("user.dir"), false, false).
        var fileHandler = new CLogFile(Environment.CurrentDirectory, false, false);

        //	Java: CLogMgt.addHandler(fileHandler) — the port has one output hook instead of a handler list. The flush
        //	replaces the JVM shutdown hook that flushed the handlers on exit, so no record is lost (the same sink the client
        //	installs in Adempiere.InstallLogFile).
        var handler = fileHandler;
        CLogMgt.Sink = record =>
        {
            handler.Publish(record);
            handler.Flush();
        };

        //	Java: Log Level — if (args.length > 0) CLogMgt.setLevel(args[0]); else CLogMgt.setLevel(Level.INFO).
        var requested = ResolveLevel(args);
        if (requested is null)
        {
            CLogMgt.SetLevel(LogLevel.Info);
        }
        else if (TryParseLevel(requested, out var level))
        {
            CLogMgt.SetLevel(level);
        }
        else
        {
            //	Java: CLogMgt.setLevel(String) logs the unknown name and keeps the current level.
            CLogger.Get().Log(LogLevel.Config, "Ignored: " + requested);
        }

        //	Java: File Logger at least FINE — if (fileHandler.getLevel().intValue() > Level.FINE.intValue()) setLevel(Level.FINE).
        if ((int)fileHandler.GetLevel() > (int)LogLevel.Fine)
        {
            fileHandler.SetLevel(LogLevel.Fine);
        }

        //	Java: new SilentSetup().
        _ = new SilentSetup();
    }

    /// <summary>
    /// Reads the log level from the command line: the explicit <c>--level &lt;LEVEL&gt;</c> form first, otherwise Java's
    /// <c>args[0]</c> (a leading <c>--</c> switch is not a level).
    /// </summary>
    /// <param name="args">the command line.</param>
    /// <returns>the level name, or <see langword="null"/> when none was given.</returns>
    private static string? ResolveLevel(string[] args)
    {
        //	Port-only explicit form: --level <LEVEL>.
        for (var i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], LevelOption, StringComparison.Ordinal))
            {
                return i + 1 < args.Length ? args[i + 1] : null;
            }
        }

        //	Java: args[0] — the --silent/--check switches are not levels.
        return args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal) ? args[0] : null;
    }

    /// <summary>
    /// Matches a level name the way Java's <c>CLogMgt.setLevel(String)</c> did: against the
    /// <c>java.util.logging.Level</c> names (<c>LEVELS</c>), case-sensitively. A numeric string is therefore <i>not</i> a level,
    /// exactly as in Java.
    /// </summary>
    /// <param name="level">the level name.</param>
    /// <param name="parsed">the parsed level when the name matches.</param>
    /// <returns><see langword="true"/> when the name is a known level.</returns>
    private static bool TryParseLevel(string level, out LogLevel parsed)
    {
        foreach (var candidate in Enum.GetValues<LogLevel>())
        {
            if (string.Equals(candidate.ToString(), level, StringComparison.Ordinal))
            {
                parsed = candidate;
                return true;
            }
        }

        parsed = LogLevel.Info;
        return false;
    }
}	//	SilentSetup
