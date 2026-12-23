using System.Drawing;
using System.Drawing.Printing;
using Compiere.Drawing;
using Compiere.Swing;

namespace Compiere.Print;

/// <summary>
/// WinForms implementation of the shared <see cref="IReportPrinter"/> (P5): prints the report page through
/// <see cref="PrintDocument"/>.
/// </summary>
/// <remarks>
/// <para>
/// The page is painted by the shared <see cref="ReportPagePainter"/> over <see cref="WinFormsPainter"/> â€” the same code as the Avalonia
/// preview/PDF â€” onto the printer page (560x420 points). With an output path the print goes to that file
/// (<c>PrinterSettings.PrintToFile</c>: the driver's spool file); without one it goes to the default printer.
/// </para>
/// <para>
/// The WinForms report viewer (<see cref="SwingViewerProvider"/>) remains the on-screen viewer; this class is the print side of the
/// shared <see cref="IReportPrinter"/> contract.
/// </para>
/// </remarks>
public sealed class SwingReportPrinter : IReportPrinter
{
    /// <summary>The print page width in points (the preview frame width).</summary>
    public const int PageWidth = 560;

    /// <summary>The print page height in points (the preview frame height).</summary>
    public const int PageHeight = 420;

    /// <summary>The printers installed on this machine (the printer-selection list).</summary>
    /// <returns>the installed printer names.</returns>
    public static IReadOnlyList<string> InstalledPrinters()
    {
        var names = new List<string>();
        foreach (string name in PrinterSettings.InstalledPrinters)
        {
            names.Add(name);
        }

        return names;
    }

    /// <inheritdoc />
    public bool Print(string reportTitle, int rowCount, int columnCount, string? source, string outputPath)
        => Print(reportTitle, rowCount, columnCount, source, outputPath, null, null);

    /// <summary>Prints the report page to the named printer (or the default printer when the name is empty).</summary>
    /// <param name="reportTitle">the report title.</param>
    /// <param name="rowCount">the report row count.</param>
    /// <param name="columnCount">the report column count.</param>
    /// <param name="source">the source description, or <see langword="null"/>.</param>
    /// <param name="outputPath">the file to print to (empty for the printer).</param>
    /// <param name="printerName">the printer to use, or <see langword="null"/> for the default printer.</param>
    /// <returns>whether the print was sent.</returns>
    public bool Print(string reportTitle, int rowCount, int columnCount, string? source, string outputPath,
        string? printerName) => Print(reportTitle, rowCount, columnCount, source, outputPath, null, printerName);

    /// <summary>Prints the report page including the given table (real rows).</summary>
    /// <param name="reportTitle">the report title.</param>
    /// <param name="rowCount">the report row count.</param>
    /// <param name="columnCount">the report column count.</param>
    /// <param name="source">the source description, or <see langword="null"/>.</param>
    /// <param name="outputPath">the file to print to (empty for the default printer).</param>
    /// <param name="data">the report table, or <see langword="null"/> for the summary page.</param>
    /// <returns>whether the print was sent (and the output file written, when a path was given).</returns>
    public bool Print(string reportTitle, int rowCount, int columnCount, string? source, string outputPath,
        ReportTableData? data, string? printerName = null)
    {
        ArgumentNullException.ThrowIfNull(reportTitle);
        ArgumentNullException.ThrowIfNull(outputPath);
        if (outputPath.Length > 0)
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(directory))
            {
                _ = Directory.CreateDirectory(directory);
            }

            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }

        var titleFont = new CFont(CFont.Dialog, 12, CFontStyle.Bold);
        var bodyFont = new CFont(CFont.Dialog, 12, CFontStyle.Regular);
        using var document = new PrintDocument
        {
            DocumentName = reportTitle,
        };
        if (!string.IsNullOrEmpty(printerName))
        {
            //	Printer selection (Java PrintUtil.printer): an unknown name makes PrinterSettings throw InvalidPrinterException.
            document.PrinterSettings.PrinterName = printerName;
        }

        if (outputPath.Length > 0)
        {
            document.PrinterSettings.PrintToFile = true;
            document.PrinterSettings.PrintFileName = outputPath;
        }

        document.PrintPage += (_, e) =>
        {
            if (e.Graphics is not null)
            {
                var painter = new WinFormsPainter(e.Graphics);
                ReportPagePainter.Paint(painter, new Rectangle(0, 0, PageWidth, PageHeight), reportTitle, rowCount,
                    columnCount, source, titleFont, bodyFont, data);
            }

            e.HasMorePages = false;
        };
        try
        {
            document.Print();
        }
        catch (InvalidPrinterException)
        {
            return false;
        }

        return outputPath.Length == 0 || (File.Exists(outputPath) && new FileInfo(outputPath).Length > 0);
    }
}
