namespace Compiere.Print;

/// <summary>
/// Contract for sending a report to a printer / print-file target (the P5 printing abstraction; Java's
/// <c>ReportCtl.print</c>/<c>PrintUtil</c>).
/// </summary>
/// <remarks>
/// The WinForms client keeps its system print path; the Avalonia client implements this contract by rendering the report page with
/// Skia into a PDF (<c>AvaloniaReportPrinter</c>). Both sit behind this shared interface so callers do not depend on the toolkit.
/// </remarks>
public interface IReportPrinter
{
    /// <summary>Prints a report page summary to a file target.</summary>
    /// <param name="reportTitle">the report title.</param>
    /// <param name="rowCount">the report row count.</param>
    /// <param name="columnCount">the report column count.</param>
    /// <param name="source">the source description, or <see langword="null"/>.</param>
    /// <param name="outputPath">the file to write (a PDF for the Avalonia implementation).</param>
    /// <returns>whether the print file was written.</returns>
    bool Print(string reportTitle, int rowCount, int columnCount, string? source, string outputPath);
}
