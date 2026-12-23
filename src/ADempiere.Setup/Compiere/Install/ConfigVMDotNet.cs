using System.Globalization;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// .NET runtime configuration.
/// Port-only replacement for the three Java JVM checks <c>org.compiere.install.ConfigVMOracle</c>,
/// <c>org.compiere.install.ConfigVMOpenJDK</c> and <c>org.compiere.install.ConfigVMMacOS</c>.
/// </summary>
/// <remarks>
/// <para>
/// This build has no Java: the server side is a self-hosted ASP.NET Core (Kestrel) application, so the setup wizard validates
/// the .NET runtime that hosts it instead of a JVM. The three Java classes were the same check under three platform labels
/// (Oracle/Sun VM, OpenJDK, Apple VM) - each only filled <c>JAVA_HOME</c> in <c>init()</c> and validated "home exists, home
/// contains <c>bin/java</c>, version is 11/17" in <c>test()</c> - so one .NET class replaces all three.
/// </para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>System.getProperty("java.home")</c> + <c>p_data.setJavaHome(javaHome)</c> → <see cref="ConfigurationData.InitDotNet"/>,
/// which determines the .NET root once (the <c>DOTNET_ROOT</c> environment variable, else the directory of the runtime
/// executing this process) and stores it in <c>DOTNET_ROOT</c> / the panel's .NET root field. Java's <c>jre</c>-suffix trim
/// disappears with it: a .NET root is always the folder that contains the host executable.</item>
/// <item><c>getPanel().okJavaHome</c> + <c>"ErrorJavaHome"</c> → the new <c>okDotNet</c> check box and the new
/// <c>"ErrorDotNetRoot"</c> bundle key; the Java message text ("Not found: Java Home", "Wrong Java Version") becomes
/// "Not found: .NET Root" / "Wrong .NET Version".</item>
/// <item><c>java.io.File.exists()</c>/<c>getAbsolutePath()</c> → <see cref="Directory.Exists(string)"/>,
/// <see cref="File.Exists(string)"/> and <see cref="Path.GetFullPath(string)"/>. In addition the port checks the .NET host
/// itself - <c>DOTNET_ROOT\dotnet.exe</c> (Windows) or <c>DOTNET_ROOT/dotnet</c> - the way the Java installer assumed
/// <c>JAVA_HOME/bin/java</c>.</item>
/// <item><c>System.getProperty("java.version")</c> → the installed runtimes reported by the host:
/// <c>&lt;dotnet&gt; --list-runtimes</c> is launched through <see cref="System.Diagnostics.Process"/> and the highest
/// <c>Microsoft.NETCore.App</c> version is parsed. The name is fully qualified because this port has a
/// <c>Compiere.Process</c> namespace that shadows <c>System.Diagnostics.Process</c> inside <c>Compiere.Install</c> (the same
/// workaround <c>Deployment.cs</c> documents). Java's path/version substring heuristic ("11"/"17") becomes "major version 8
/// or newer", the version the project targets (<c>net8.0-windows</c>).</item>
/// <item><c>System.setProperty(JAVA_HOME, ...)</c> → <see cref="Environment.SetEnvironmentVariable(string, string?)"/> on the
/// process environment (the documented counterpart used by the rest of the installer); the installer property is written in
/// addition, exactly as <c>setProperty(ConfigurationData.JAVA_HOME, ...)</c> did.</item>
/// <item><c>CLogMgt.printProperties(System.getProperties(), "System", true)</c> has no .NET counterpart (the ported
/// <see cref="CLogMgt"/> exposes no such helper), so the environment entries are logged at <see cref="CLogger.Finest"/> level.</item>
/// <item><c>setProperty(ConfigurationData.JAVA_TYPE, p_data.getJavaType())</c> → <c>p_data.SetDotNetVersion(...)</c> plus the
/// <c>ADEMPIERE_DOTNET_VERSION</c> installer property: there is no JVM type list any more, the detected runtime version is the
/// information the deployment scripts need.</item>
/// </list>
/// </remarks>
public class ConfigVMDotNet : Config
{
    /// <summary>Minimum supported .NET runtime major version (the project targets <c>net8.0-windows</c>).</summary>
    private const int MinimumMajorVersion = 8;

    /// <summary>Creates the .NET runtime configuration (Java <c>ConfigVMOpenJDK(ConfigurationData)</c> shape).</summary>
    /// <param name="data">the configuration.</param>
    public ConfigVMDotNet(ConfigurationData data)
        : base(data)
    {
    }

    /// <summary>
    /// Sets the .NET root of the runtime this setup runs with (Java <c>init</c>: <c>System.getProperty("java.home")</c> →
    /// <c>p_data.setJavaHome(javaHome)</c>).
    /// </summary>
    public override void Init()
    {
        p_data.InitDotNet();
    }

    /// <summary>Tests the .NET root and the .NET runtime version (Java <c>test</c>).</summary>
    /// <returns><see langword="null"/> when everything passed, otherwise the error message.</returns>
    public override string? Test()
    {
        ConfigurationPanel? panel = GetPanel();

        //	.NET Root
        var dotNetRoot = p_data.GetDotNetRoot();
        var pass = !string.IsNullOrEmpty(dotNetRoot)
                   && Directory.Exists(dotNetRoot)
                   && File.Exists(GetDotNetExecutable(dotNetRoot!));
        var error = "Not found: .NET Root";
        if (panel is not null)
        {
            SignalOK(panel.okDotNet, "ErrorDotNetRoot", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        if (CLogMgt.IsLevelFinest())
        {
            //	Java: CLogMgt.printProperties(System.getProperties(), "System", true) — no equivalent in the ported CLogMgt.
            foreach (string key in Environment.GetEnvironmentVariables().Keys)
            {
                log.Finest(key + "=" + Environment.GetEnvironmentVariable(key));
            }
        }

        //
        var absoluteRoot = Path.GetFullPath(dotNetRoot!);
        log.Info("OK: DotNetRoot=" + absoluteRoot);
        SetProperty(ConfigurationData.DOTNET_ROOT, absoluteRoot);
        Environment.SetEnvironmentVariable(ConfigurationData.DOTNET_ROOT, absoluteRoot);

        //	.NET Version — reported by the installed host, not guessed from the folder name (Java inspected java.version).
        var version = GetInstalledRuntimeVersion(GetDotNetExecutable(absoluteRoot), out var versionDetail);
        pass = version is not null && version.Major >= MinimumMajorVersion;
        error = "Wrong .NET Version: Should be " + MinimumMajorVersion.ToString(CultureInfo.InvariantCulture)
                + ".0 or newer"
                + (versionDetail.Length > 0 ? " - " + versionDetail : string.Empty);
        if (panel is not null)
        {
            SignalOK(panel.okDotNet, "ErrorDotNetRoot", pass, true, error);
        }

        if (!pass)
        {
            return error;
        }

        //
        log.Info("OK: Version=" + version);
        var versionText = version!.ToString();
        p_data.SetDotNetVersion(versionText);
        SetProperty(ConfigurationData.ADEMPIERE_DOTNET_VERSION, versionText);

        return null;
    }

    /// <summary>The .NET host executable inside a .NET root (Java checked <c>JAVA_HOME/bin/java</c>).</summary>
    /// <param name="dotNetRoot">the .NET root directory.</param>
    /// <returns>the full path of the .NET host executable.</returns>
    private static string GetDotNetExecutable(string dotNetRoot)
        => Path.Combine(dotNetRoot, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");

    /// <summary>
    /// Returns the highest installed .NET runtime version by running <c>dotnet --list-runtimes</c> (Java
    /// <c>System.getProperty("java.version")</c>), and a human readable detail for the error message.
    /// </summary>
    /// <param name="dotNetExecutable">the .NET host executable.</param>
    /// <param name="detail">the version found, or the reason it could not be determined.</param>
    /// <returns>the highest installed runtime version, or <see langword="null"/>.</returns>
    private Version? GetInstalledRuntimeVersion(string dotNetExecutable, out string detail)
    {
        detail = string.Empty;
        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo(dotNetExecutable)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            startInfo.ArgumentList.Add("--list-runtimes");

            using var process = System.Diagnostics.Process.Start(startInfo);
            if (process is null)
            {
                detail = "the .NET host could not be started";
                log.Warning("Cannot start " + dotNetExecutable);
                return null;
            }

            //	Read both streams before waiting: a full pipe would block the child (the usual .NET process idiom).
            var output = process.StandardOutput.ReadToEnd();
            var errors = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                detail = "dotnet --list-runtimes exited with " + process.ExitCode
                         + (errors.Length > 0 ? ": " + errors.Trim() : string.Empty);
                log.Warning(detail);
                return null;
            }

            log.Finest(output);
            var highest = ParseHighestRuntimeVersion(output);
            if (highest is null)
            {
                detail = "no installed runtime reported";
                log.Warning("No .NET runtime reported by " + dotNetExecutable);
                return null;
            }

            detail = highest.ToString();
            return highest;
        }
        catch (Exception e)
        {
            detail = e.Message;
            log.Warning(e.ToString());
            return null;
        }
    }

    /// <summary>
    /// Parses the output of <c>dotnet --list-runtimes</c>: every line is <c>&lt;name&gt; &lt;version&gt; [&lt;path&gt;]</c>
    /// (e.g. <c>Microsoft.NETCore.App 8.0.0 [C:\Program Files\dotnet\shared\Microsoft.NETCore.App]</c>); the highest version
    /// is returned.
    /// </summary>
    /// <param name="output">the standard output of <c>dotnet --list-runtimes</c>.</param>
    /// <returns>the highest version, or <see langword="null"/> when no runtime line was found.</returns>
    private static Version? ParseHighestRuntimeVersion(string output)
    {
        Version? highest = null;
        foreach (var rawLine in output.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !Version.TryParse(parts[1], out var runtimeVersion))
            {
                continue;
            }

            if (highest is null || runtimeVersion > highest)
            {
                highest = runtimeVersion;
            }
        }

        return highest;
    }
}
