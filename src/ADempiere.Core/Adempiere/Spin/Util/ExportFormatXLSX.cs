using Adempiere.Print.Export;
using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Dynamic report export to XLSX.
/// Port of <c>org.spin.util.ExportFormatXLSX</c> (82 Java lines); Java package <c>org.spin.util</c> →
/// C# namespace <see cref="Adempiere.Spin.Util"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port of the concrete exporter; the base <see cref="AbstractExportFormat"/> and
/// <see cref="PrintDataExcelExporter"/> are ported. It is the XLSX twin of the already-ported
/// <c>ExportFormatXLS</c>, and uses the same documented substitutions.</para>
/// <para><b>Substitutions</b>: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.io.File</c> → <see cref="FileInfo"/>; <c>CLogger.getCLogger</c> →
/// <see cref="CLogger.GetCLogger(Type)"/>; <c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>;
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>; <c>getPrintData()</c>/<c>getPrintFormat()</c> are
/// the nullable <see cref="AbstractExportFormat.GetPrintData"/>/<see cref="AbstractExportFormat.GetPrintFormat"/>; the
/// print data is dereferenced with the null-forgiving operator because Java passes it through unconditionally to the
/// same constructor.</para>
/// <para><b>Ported exporter API</b>: Java's second constructor
/// <c>PrintDataExcelExporter(PrintData, MPrintFormat, boolean isXLSX)</c> and its
/// <c>export(File, Language)</c> are not part of the ported exporter (Apache POI is replaced by the delimited
/// <c>AbstractExcelExporter.Export(FileInfo, Language, TextExportFormat)</c>); the ported <c>PrintDataExcelExporter</c>
/// documents that gap, so this class calls the two-argument constructor and
/// <c>AbstractExcelExporter.Export(FileInfo, Language)</c> exactly as the sibling <c>ExportFormatXLS</c> does.</para>
/// <para><b>Java <c>@Deprecated</c> not carried as <see cref="ObsoleteAttribute"/></b>: the ported caller convention
/// keeps deprecated members unmarked because bindings to them raise CS0618, which is an error under
/// <c>-warnaserror</c> — and this class's own one-argument override calls the overload.</para>
/// </remarks>
public class ExportFormatXLSX : AbstractExportFormat
{
    /// <summary>
    /// Creates the XLSX exporter.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reportEngine">Report engine.</param>
    public ExportFormatXLSX(IDictionary<string, object?> ctx, ReportEngine reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <summary>Static logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ExportFormatXLSX));

    /// <inheritdoc />
    public override string GetExtension()
    {
        return "xlsx";
    }

    /// <inheritdoc />
    public override string GetName()
    {
        return Msg.GetMsg(Env.GetCtx(), "FileXLSX");
    }

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        return ExportToFile(file, null);
    }

    /// <summary>
    /// For old compatibility.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <param name="language">Language, or <see langword="null"/> to use the report language.</param>
    /// <returns><see langword="true"/> when the file was written.</returns>
    public bool ExportToFile(FileInfo file, Language? language)
    {
        if (GetReportEngine() is null
            || GetCtx() is null)
        {
            return false;
        }

        //	
        try
        {
            var exp = new PrintDataExcelExporter(GetPrintData()!, GetPrintFormat()!);
            if (language is null)
            {
                language = GetLanguage();
            }

            exp.Export(file, language);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message);
            return false;
        }

        //	
        return true;
    }
}	//	AbstractBatchImport
