using System.Diagnostics;
using System.Text;

namespace Adempiere;

/// <summary>
/// Launches the original ADempiere Java Swing client (forms, controls, buttons) on the IKVM.NET JVM for .NET.
/// </summary>
/// <remarks>
/// <para>The Java client is compiled from the Java sources to Java 8 bytecode (IKVM accepts class files up to
/// version 52) into <c>Java\adempiere-client.jar</c> by <c>tools\build-java-client.ps1</c>; its third-party runtime
/// libraries live in <c>Java\lib</c>. The <c>IKVM</c> and <c>IKVM.Image.JRE</c> packages put the IKVM JRE image in
/// <c>ikvm\win-x64\bin\java.exe</c> next to the executable; this class starts it with the client jar on the class
/// path, <c>ADEMPIERE_HOME</c>/<c>PropertyFile</c> pointing at the application folder (the properties file the
/// WinForms host provisions, whose encrypted Connection the Java SecureEngine decrypts) and
/// <c>org.adempiere.Adempiere</c> as the main class.</para>
/// <para><b>Switches:</b> with no switch the IKVM Swing UI is the default (the WinForms controls remain available
/// with <c>--winforms</c> for comparison/diagnostics); diagnostics switches (<c>--selftest</c>, <c>--ui-smoke</c>,
/// <c>--printers</c>, <c>--connection-probe</c>, ...) keep running on the WinForms port; <c>--swing</c> forces the
/// IKVM Swing UI. Any other argument is forwarded to the Java main (a start class name).</para>
/// </remarks>
internal static class JavaSwingUi
{
    /// <summary>Whether the IKVM-hosted Java Swing UI should be launched for these arguments.</summary>
    public static bool IsRequested(string[] args)
    {
        if (args.Any(a => string.Equals(a, "--winforms", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (args.Any(a => string.Equals(a, "--swing", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        //	Any other switch is a WinForms diagnostic switch (--selftest, --ui-smoke, --printers, ...).
        return !args.Any(a => a.StartsWith("--", StringComparison.Ordinal));
    }

    /// <summary>Starts the IKVM JVM with the compiled ADempiere Swing client and waits for it.</summary>
    public static int Run(string[] args)
    {
        var baseDir = AppContext.BaseDirectory;
        var java = Path.Combine(baseDir, "ikvm", "win-x64", "bin", "java.exe");
        if (!File.Exists(java))
        {
            Log(baseDir, "IKVM java.exe not found at " + java + " (is the IKVM.Image.JRE package restored for win-x64?)");
            return 1;
        }

        var jar = Path.Combine(baseDir, "Java", "adempiere-client.jar");
        if (!File.Exists(jar))
        {
            Log(baseDir, "Java client jar not found at " + jar + " (run tools\\build-java-client.ps1)");
            return 1;
        }

        var classpath = jar + ";" + Path.Combine(baseDir, "Java", "lib", "*");
        var properties = Path.Combine(baseDir, "Adempiere.properties");

        var psi = new ProcessStartInfo(java)
        {
            UseShellExecute = false,
            WorkingDirectory = baseDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = false,
        };
        psi.ArgumentList.Add("-DADEMPIERE_HOME=" + baseDir);
        psi.ArgumentList.Add("-Denv.ADEMPIERE_HOME=" + baseDir);
        if (File.Exists(properties))
        {
            psi.ArgumentList.Add("-DPropertyFile=" + properties);
        }

        psi.ArgumentList.Add("-cp");
        psi.ArgumentList.Add(classpath);
        psi.ArgumentList.Add("org.adempiere.Adempiere");
        foreach (var arg in args)
        {
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                psi.ArgumentList.Add(arg);
            }
        }

        var logDirectory = Path.Combine(baseDir, "log");
        _ = Directory.CreateDirectory(logDirectory);
        var logPath = Path.Combine(logDirectory, "swing-client.log");
        using var log = new StreamWriter(logPath, append: false, new UTF8Encoding(false)) { AutoFlush = true };
        log.WriteLine("java: " + java);
        log.WriteLine("jar: " + jar);
        log.WriteLine("properties: " + properties);
        log.WriteLine("args: " + string.Join(" ", psi.ArgumentList));

        try
        {
            using var process = new System.Diagnostics.Process { StartInfo = psi };
            process.OutputDataReceived += (_, e) => { if (e.Data is not null) { lock (log) { log.WriteLine(e.Data); } } };
            process.ErrorDataReceived += (_, e) => { if (e.Data is not null) { lock (log) { log.WriteLine(e.Data); } } };
            if (!process.Start())
            {
                Log(baseDir, "could not start " + java);
                return 1;
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Exception ex)
        {
            Log(baseDir, "failed to launch IKVM Swing client: " + ex);
            return 1;
        }
    }

    private static void Log(string baseDir, string message)
    {
        try
        {
            var logDirectory = Path.Combine(baseDir, "log");
            _ = Directory.CreateDirectory(logDirectory);
            File.AppendAllText(Path.Combine(logDirectory, "swing-client.log"), message + Environment.NewLine);
        }
        catch (IOException)
        {
            //	ignore logging failures
        }
    }
}
