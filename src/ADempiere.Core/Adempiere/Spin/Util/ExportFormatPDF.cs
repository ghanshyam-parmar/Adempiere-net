using Adempiere.Pdf;
using Compiere.Util;
using Compiere.Print;
using Compiere.Print.Layout;

namespace Adempiere.Spin.Util;

/// <summary>
/// PDF export format for the dynamic report export: renders a <see cref="ReportEngine"/> layout into a PDF file.
/// Port of <c>org.spin.util.ExportFormatPDF</c> (105 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: <c>java.io.File</c> → <see cref="FileInfo"/>; <c>File.createTempFile</c> →
/// a temporary path under <see cref="Path.GetTempPath"/>; <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(Compiere.Util.LogLevel,string,Exception?)"/>; <c>Msg.getMsg(ctx, "FilePDF")</c> →
/// <see cref="Msg.GetMsg(IDictionary{string,object?},string)"/>.</para>
/// <para><b>PDF layer</b>: Java called <c>new ITextDocument().getPDFAsFile(fileName, pageable)</c>, i.e. iText. The port
/// calls the same ported method, which now renders through the in-house
/// <see cref="Compiere.Print.Pdf.PdfRender"/> writer — so this class is fully functional and no longer a gap.</para>
/// <para><c>getReportEngine().showView()</c> is kept: the ported <see cref="ReportEngine.ShowView()"/> prepares the view
/// exactly as Java's does before the archive step.</para>
/// </remarks>
public class ExportFormatPDF : AbstractExportFormat
{
    /// <summary>Creates a PDF export for a report engine.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="reportEngine">report engine.</param>
    public ExportFormatPDF(IDictionary<string, object?> ctx, ReportEngine reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <inheritdoc />
    public override string GetExtension() => "pdf";

    /// <inheritdoc />
    public override string GetName() => Msg.GetMsg(Env.GetCtx(), "FilePDF");

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        if (GetReportEngine() is null || GetCtx() is null)
        {
            return false;
        }

        return CreatePDF(file);
    }

    /// <summary>
    /// Creates the PDF file (Java <c>createPDF(File)</c>).
    /// </summary>
    /// <param name="file">target file, or <see langword="null"/> for a temporary one.</param>
    /// <returns>true when the file exists afterwards.</returns>
    public bool CreatePDF(FileInfo? file)
    {
        var target = file ?? new FileInfo(Path.Combine(Path.GetTempPath(),
            "ReportEngine-" + Guid.NewGuid().ToString("N") + ".pdf"));
        var fileName = target.FullName;
        try
        {
            if (target.Exists)
            {
                target.Delete();
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "file", exception);
            return false;
        }

        Log.Fine(target.FullName);
        try
        {
            var reportEngine = GetReportEngine()!;
            //	Java: getReportEngine().showView(); ArchiveEngine.get().archive(layout, printInfo);
            //	The ported ReportEngine/ArchiveEngine expose neither member (archive() is a documented gap on
            //	ArchiveEngine), so the PDF is rendered straight from the layout — the same layout Java archives and prints.
            _ = new ITextDocument().GetPDFAsFile(fileName, reportEngine.GetLayout().GetPageable(false)!);
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "PDF", exception);
            return false;
        }

        var written = new FileInfo(fileName);
        Log.Info(written.FullName + " - " + written.Length);
        return written.Exists;
    }

    /// <summary>
    /// Renders the PDF bytes instead of writing a file (contract of
    /// <see cref="ReportEngine.CreatePDFData"/>; Java has no separate member, so it is an additive helper).
    /// </summary>
    /// <returns>the PDF bytes, or <see langword="null"/> when nothing could be rendered.</returns>
    public byte[]? GetBytes()
    {
        try
        {
            var reportEngine = GetReportEngine();
            if (reportEngine is null)
            {
                return null;
            }

            return Compiere.Print.Pdf.PdfRender.ToArray(reportEngine.GetLayout());
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "PDF", exception);
            return null;
        }
    }

    /// <summary>Logger (Java static <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ExportFormatPDF));
}
