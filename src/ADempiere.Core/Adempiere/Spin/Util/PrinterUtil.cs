using System.Diagnostics;
using System.Runtime.InteropServices;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Printer discovery and printing for the port: enumerates the operating system's print queues and sends a rendered
/// document to them.
/// </summary>
/// <remarks>
/// <para><b>Documented substitution — the Java printing API.</b> Java used <c>javax.print.PrintServiceLookup</c> and
/// <c>java.awt.print.PrinterJob</c>. .NET has no cross-platform printing API in the base class library, so the port does
/// what a .NET application has to do:</para>
/// <list type="bullet">
/// <item><b>Enumeration</b>: on Windows the printer queues are the sub-keys of
/// <c>HKLM\SYSTEM\CurrentControlSet\Control\Print\Printers</c>; on Unix-like systems the CUPS queue names come from
/// <c>lpstat -a</c>. Both are read through in-box APIs only (Microsoft.Win32.Registry / <see cref="Process"/>).</item>
/// <item><b>Printing</b>: a document is rendered to PDF (the in-house writer) and handed to the operating system — Windows
/// through the registered <c>printto</c> shell verb, Unix-like systems through <c>lp</c>/<c>lpr</c>. This is the only
/// portable route without a native printing dependency, and it is exactly what a desktop deployment does anyway.</item>
/// </list>
/// <para>The Java <c>getPrinterJob()</c> factory returns a <see cref="PrinterJob"/> here: a small object carrying the
/// resolved printer name that renders and submits a <see cref="Compiere.Print.Layout.LayoutEngine"/>. <c>setPrintService</c>
/// has no counterpart (the queue name is the service), so the printer is chosen when the job is created, like Java's
/// <c>getPrinterJob(String)</c>.</para>
/// <para>Upstream quirk preserved: <c>getPrintService(String)</c> returns the <b>default</b> queue when the requested name is
/// not found, exactly as Java falls back to <c>PrintServiceLookup.lookupDefaultPrintService()</c>.</para>
/// </remarks>
public static class PrinterUtil
{
    /// <summary>Logger (Java static <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(PrinterUtil));

    /// <summary>Registry path of the Windows print queues.</summary>
    private const string WindowsPrintersKey = @"SYSTEM\CurrentControlSet\Control\Print\Printers";

    /// <summary>
    /// Returns a print job for the configured printer (Java <c>getPrinterJob()</c>).
    /// </summary>
    /// <returns>the print job.</returns>
    public static PrinterJob GetPrinterJob() => GetPrinterJob(Ini.GetProperty(Ini.P_PRINTER));

    /// <summary>
    /// Returns a print job for a printer name (Java <c>getPrinterJob(String)</c>).
    /// </summary>
    /// <param name="printerName">printer name; <see langword="null"/> or empty uses the configured/default printer.</param>
    /// <returns>the print job.</returns>
    public static PrinterJob GetPrinterJob(string? printerName)
    {
        var requested = printerName;
        if (string.IsNullOrEmpty(requested))
        {
            requested = Ini.GetProperty(Ini.P_PRINTER);
        }

        var resolved = requested;
        if (!string.IsNullOrEmpty(requested))
        {
            var found = GetPrinterNames().FirstOrDefault(name =>
                string.Equals(name, requested, StringComparison.OrdinalIgnoreCase));
            if (found is null)
            {
                Log.Warning("Not found: " + requested + " - Used: " + GetDefaultPrinterName());
                resolved = GetDefaultPrinterName();
            }
            else
            {
                resolved = found;
            }
        }
        else
        {
            resolved = GetDefaultPrinterName();
        }

        if (resolved is null)
        {
            Log.Warning("Print Service not Found");
        }

        return new PrinterJob(resolved);
    }

    /// <summary>
    /// Returns the available printer (queue) names (Java <c>getPrinterNames</c>).
    /// </summary>
    /// <returns>printer names; empty when none can be discovered.</returns>
    public static string[] GetPrinterNames()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return GetWindowsPrinterNames();
        }

        return GetCupsPrinterNames();
    }

    /// <summary>
    /// Returns the print service for a name, falling back to the default queue (Java <c>getPrintService</c>).
    /// </summary>
    /// <param name="currentService">requested queue name.</param>
    /// <returns>queue name; never <see langword="null"/> unless no printer exists.</returns>
    public static string? GetPrintService(string? currentService)
    {
        var names = GetPrinterNames();
        var match = names.FirstOrDefault(name =>
            string.Equals(name, currentService, StringComparison.OrdinalIgnoreCase));
        return match ?? GetDefaultPrinterName();
    }

    /// <summary>
    /// Returns the default printer name: the configured value when it exists, else the first discovered queue.
    /// </summary>
    /// <returns>queue name, or <see langword="null"/> when no printer exists.</returns>
    public static string? GetDefaultPrinterName()
    {
        var configured = Ini.GetProperty(Ini.P_PRINTER);
        var names = GetPrinterNames();
        if (!string.IsNullOrEmpty(configured))
        {
            var match = names.FirstOrDefault(name =>
                string.Equals(name, configured, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        return names.Length > 0 ? names[0] : null;
    }

    /// <summary>Sends a PDF file to a print queue through the operating system.</summary>
    /// <param name="pdf">the PDF file.</param>
    /// <param name="printerName">queue name; <see langword="null"/> uses the default queue.</param>
    /// <returns>true when the submission command was started successfully.</returns>
    /// <remarks>The Java code printed a <c>Pageable</c> through <c>PrinterJob.print</c>; the port renders the same pages to
    /// PDF first (see <see cref="Compiere.Print.Pdf.PdfRender"/>) and then hands the file to the spooler.</remarks>
    public static bool PrintPdf(FileInfo pdf, string? printerName = null)
    {
        if (!pdf.Exists)
        {
            Log.Warning("File does not exist: " + pdf.FullName);
            return false;
        }

        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = pdf.FullName,
                    UseShellExecute = true,
                    Verb = "printto",
                    Arguments = "\"" + (printerName ?? GetDefaultPrinterName() ?? string.Empty) + "\"",
                };
                using var process = global::System.Diagnostics.Process.Start(startInfo);
                return process is not null;
            }

            var queue = printerName ?? GetDefaultPrinterName();
            var lp = new ProcessStartInfo
            {
                FileName = "lp",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            lp.ArgumentList.Add("-d");
            lp.ArgumentList.Add(queue ?? "lp");
            lp.ArgumentList.Add(pdf.FullName);
            using var lpProcess = global::System.Diagnostics.Process.Start(lp);
            return lpProcess is not null;
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "print", exception);
            return false;
        }
    }

    /// <summary>Reads the Windows print queues from the registry.</summary>
    /// <returns>queue names.</returns>
    private static string[] GetWindowsPrinterNames()
    {
        try
        {
            #pragma warning disable CA1416
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(WindowsPrintersKey);
            return key?.GetSubKeyNames() ?? [];
#pragma warning restore CA1416
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "printers", exception);
            return [];
        }
    }

    /// <summary>Reads the CUPS queue names through <c>lpstat -a</c>.</summary>
    /// <returns>queue names.</returns>
    private static string[] GetCupsPrinterNames()
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "lpstat",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.ArgumentList.Add("-a");
            using var process = global::System.Diagnostics.Process.Start(startInfo);
            if (process is null)
            {
                return [];
            }

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(5000);
            return output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault())
                .Where(name => !string.IsNullOrEmpty(name))
                .Select(name => name!)
                .ToArray();
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "printers", exception);
            return [];
        }
    }
}

/// <summary>
/// Print job handle: the resolved queue plus the ability to submit a rendered layout.
/// Substitute for <c>java.awt.print.PrinterJob</c> (see the remarks on <see cref="PrinterUtil"/>).
/// </summary>
public sealed class PrinterJob
{
    /// <summary>Creates a job for a queue.</summary>
    /// <param name="printerName">queue name.</param>
    internal PrinterJob(string? printerName)
    {
        PrinterName = printerName;
    }

    /// <summary>The resolved queue name.</summary>
    public string? PrinterName { get; }

    /// <summary>Whether a queue was resolved.</summary>
    public bool HasPrinter => !string.IsNullOrEmpty(PrinterName);

    /// <summary>
    /// Prints a layout: renders it to PDF and submits it to the queue.
    /// </summary>
    /// <param name="layout">the layout.</param>
    /// <returns>true when submitted.</returns>
    public bool Print(Compiere.Print.Layout.LayoutEngine layout)
    {
        try
        {
            var pdf = new FileInfo(Path.Combine(Path.GetTempPath(),
                "PrintJob-" + Guid.NewGuid().ToString("N") + ".pdf"));
            using (var stream = new FileStream(pdf.FullName, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                Compiere.Print.Pdf.PdfRender.WriteTo(layout, stream);
            }

            return PrinterUtil.PrintPdf(pdf, PrinterName);
        }
        catch (Exception exception)
        {
            CLogger.GetCLogger(typeof(PrinterJob)).Log(LogLevel.Severe, "print", exception);
            return false;
        }
    }
}
