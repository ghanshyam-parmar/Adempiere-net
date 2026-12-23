using System.Globalization;
using Compiere.Util;

namespace ADempiere.Client.WinForms;

/// <summary>
/// Creates the files and folders the client needs to run in the folder it was started from.
/// </summary>
/// <remarks>
/// <para><b>Why.</b> A WinExe started from Explorer or a shortcut may run with an arbitrary working directory, and the ported
/// <see cref="Ini"/>/<see cref="CLogFile"/> code derives paths from <c>ADEMPIERE_HOME</c> (the repository during development). The
/// requirement is that everything the application needs — the log folder, the log file and a copy of
/// <c>Adempiere.properties</c> — lives next to the executable, so a deployment is a folder you can copy.</para>
/// <para><b>What it does.</b> (1) creates <c>&lt;exe&gt;\log</c>; (2) if <c>&lt;exe&gt;\Adempiere.properties</c> is missing, copies the
/// first usable one it finds (<c>ADEMPIERE_HOME</c>, the user profile, the current directory, the target itself); (3) reports every
/// action through the startup log of <c>Adempiere.Main</c> (<c>Adempiere.Diagnostics.cs</c>), which is itself written to the
/// <c>&lt;exe&gt;\log\client*.log</c>.</para>
/// <para><b>What it does not do.</b> It never invents a properties file: without a source the client reports the paths it tried, and
/// startup then follows Java — the ported <c>CConnectionDialog</c> asks for a connection on a normal launch, while an unattended run
/// skips the dialog and exits at the database check. The paths stay in the log, so the failure is diagnosable.</para>
/// </remarks>
internal static class StartupFiles
{
    /// <summary>Name of the properties file (Java <c>Ini.ADEMPIERE_PROPERTY_FILE</c>).</summary>
    internal const string PropertiesFileName = "Adempiere.properties";

    /// <summary>The log directory next to the executable.</summary>
    /// <param name="baseDirectory">the startup directory.</param>
    /// <returns>the path.</returns>
    internal static string LogDirectory(string baseDirectory) => Path.Combine(baseDirectory, "log");

    /// <summary>
    /// Provisions the startup folder.
    /// </summary>
    /// <param name="baseDirectory">the application startup directory (usually <see cref="AppContext.BaseDirectory"/>).</param>
    /// <param name="report">receives one line per action.</param>
    /// <returns>the path of the properties file that is now available, or <see langword="null"/> when none could be provisioned.</returns>
    internal static string? Ensure(string baseDirectory, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(baseDirectory);
        ArgumentNullException.ThrowIfNull(report);

        //	The log folder first: every later step may log.
        var logDirectory = LogDirectory(baseDirectory);
        try
        {
            if (!Directory.Exists(logDirectory))
            {
                _ = Directory.CreateDirectory(logDirectory);
                report("startup: created log directory " + logDirectory);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            report("startup: cannot create the log directory " + logDirectory + ": " + exception.Message);
        }

        //	The properties file next to the executable, so the deployment folder is self-contained.
        var target = Path.Combine(baseDirectory, PropertiesFileName);
        if (File.Exists(target))
        {
            report("startup: properties file present " + target);
            return target;
        }

        foreach (var candidate in Candidates())
        {
            try
            {
                if (!File.Exists(candidate) || string.Equals(candidate, target, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                File.Copy(candidate, target, overwrite: false);
                report("startup: copied " + candidate + " -> " + target);
                return target;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                report("startup: cannot copy " + candidate + ": " + exception.Message);
            }
        }

        report("startup: no " + PropertiesFileName + " found (tried " + string.Join(" | ", Candidates()) + ")");
        return null;
    }

    /// <summary>Candidate source locations for the properties file, most specific first.</summary>
    /// <returns>the paths.</returns>
    /// <remarks>
    /// The deployment folder wins: the properties file that belongs to this checkout/binary is looked up by walking up from the startup
    /// directory (bin/Release/net8.0-windows -> ... -> the csharp folder) and by the current directory before the machine-wide
    /// <c>ADEMPIERE_HOME</c> and the user profile are tried. Those two are only fallbacks: a stale file left there by an older installation
    /// must not shadow the one shipped next to the sources (it carries an older/plaintext <c>Connection</c>, which the ported Ini cannot
    /// decrypt - the client then starts with port 0 and the self-test fails).
    /// </remarks>
    private static IEnumerable<string> Candidates()
    {
        //	The development checkout keeps the file at the repository's csharp folder; walking up from the startup directory finds it
        //	without any environment variable.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var level = 0; level < 5 && directory?.Parent is not null; level++)
        {
            directory = directory.Parent;
            yield return Path.Combine(directory.FullName, PropertiesFileName);
        }

        yield return Path.Combine(Directory.GetCurrentDirectory(), PropertiesFileName);
        yield return Path.Combine(AppContext.BaseDirectory, PropertiesFileName);

        var home = Environment.GetEnvironmentVariable("ADEMPIERE_HOME");
        if (!string.IsNullOrWhiteSpace(home))
        {
            yield return Path.Combine(home, PropertiesFileName);
        }

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(profile))
        {
            yield return Path.Combine(profile, PropertiesFileName);
        }
    }

    /// <summary>
    /// Returns the log file the client should write, creating it when needed.
    /// </summary>
    /// <param name="baseDirectory">the startup directory.</param>
    /// <param name="isClient">whether this is the client (Java <c>CLogFile</c> naming).</param>
    /// <returns>the path.</returns>
    internal static string LogFile(string baseDirectory, bool isClient)
    {
        var name = Path.Combine(LogDirectory(baseDirectory),
            (isClient ? "client." : "server.")
            + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            + ".0.log");
        return name;
    }
}
