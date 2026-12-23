using Compiere.Print;

namespace Adempiere.Spin.Util;

/// <summary>
/// Dynamic report export: holds a report engine and the list of supported export formats.
/// Port of <c>org.spin.util.ReportExport</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/> (nullable here, because Java's constructor accepts and stores
/// <see langword="null"/>); <c>java.io.File</c>-free class; <c>ArrayList</c> → <see cref="List{T}"/>.</item>
/// <item><b>Exporter gap (precise)</b>: Java's <c>loadDefaultFormat()</c> also instantiates
/// <c>ExportFormatPS</c>, <c>ExportFormatXML</c>, <c>ExportFormatPDF</c>, <c>ExportFormatTXT</c>,
/// <c>ExportFormatSSV</c>, <c>ExportFormatCSV</c>, <c>ExportFormatXLS</c>, <c>ExportFormatXLSX</c> and
/// <c>ExportFormatARXML</c>. Those nine classes are <b>not ported</b> in this slice (only
/// <see cref="ExportFormatHTML"/> is), so the default list is a subset: it contains HTML only. Nothing is invented
/// for the missing classes; call <see cref="AddExportFormat"/> to register them once they are ported. Java's insertion
/// order is preserved for the formats that exist (HTML was fourth in Java; here it is the only entry).</item>
/// <item><c>getReportEngine()</c>/<c>getCtx()</c> return nullable values because Java's constructor accepts
/// <see langword="null"/> for both.</item>
/// </list>
/// </remarks>
public class ReportExport
{
    /// <summary>Report engine.</summary>
    private readonly ReportEngine? reportEngine;

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?>? ctx;

    /// <summary>Export format list.</summary>
    private readonly List<AbstractExportFormat> exportFormatList;

    /// <summary>
    /// Creates a report export and loads the default format list.
    /// </summary>
    /// <param name="ctx">Context (Java accepts <see langword="null"/>).</param>
    /// <param name="reportEngine">Report engine (Java accepts <see langword="null"/>).</param>
    public ReportExport(IDictionary<string, object?>? ctx, ReportEngine? reportEngine)
    {
        this.ctx = ctx;
        this.reportEngine = reportEngine;
        exportFormatList = [];
        //	Load Default Export Format
        LoadDefaultFormat();
    }

    /// <summary>Gets the report engine.</summary>
    /// <returns>The report engine, or <see langword="null"/>.</returns>
    public ReportEngine? GetReportEngine() => reportEngine;

    /// <summary>Gets the context.</summary>
    /// <returns>The context, or <see langword="null"/>.</returns>
    public IDictionary<string, object?>? GetCtx() => ctx;

    /// <summary>
    /// Adds an export format to the list.
    /// </summary>
    /// <param name="supportedFormat">Exporter to add; a <see langword="null"/> value is ignored (as in Java).</param>
    public void AddExportFormat(AbstractExportFormat? supportedFormat)
    {
        if (supportedFormat is null)
        {
            return;
        }

        //	Add
        exportFormatList.Add(supportedFormat);
    }

    /// <summary>
    /// Gets the export format list.
    /// </summary>
    /// <returns>The list (never <see langword="null"/>).</returns>
    public List<AbstractExportFormat> GetExportFormatList() => exportFormatList;

    /// <summary>
    /// Loads the default formats.
    /// </summary>
    /// <remarks>
    /// Java adds PS, XML, PDF, HTML, TXT, SSV, CSV, XLS, XLSX and ARXML. Only <see cref="ExportFormatHTML"/> is
    /// ported; see the type remarks for the precise gap.
    /// </remarks>
    private void LoadDefaultFormat()
    {
        //	HTML (Java position 4 of 10)
        AddExportFormat(new ExportFormatHTML(GetCtx()!, GetReportEngine()!));
    }
} //	ReportExport
