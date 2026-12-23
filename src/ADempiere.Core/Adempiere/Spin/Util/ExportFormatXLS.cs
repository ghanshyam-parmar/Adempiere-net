using Adempiere.Print.Export;
using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Dynamic report export to XLS.
/// Port of <c>org.spin.util.ExportFormatXLS</c> (86 Java lines); Java package <c>org.spin.util</c> →
/// C# namespace <see cref="Adempiere.Spin.Util"/>.
/// </summary>
/// <remarks>
/// <para>Line-for-line port; the base <see cref="AbstractExportFormat"/> and
/// <see cref="PrintDataExcelExporter"/> are ported.</para>
/// <para><b>Substitutions</b>: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.io.File</c> → <see cref="FileInfo"/>; <c>CLogger.getCLogger</c> →
/// <see cref="CLogger.GetCLogger(Type)"/>; <c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>;
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>; <c>getPrintData()</c>/<c>getPrintFormat()</c> are
/// the nullable <see cref="AbstractExportFormat.GetPrintData"/>/non-null
/// <see cref="AbstractExportFormat.GetPrintFormat"/>; the print data is dereferenced with the null-forgiving operator
/// because Java passes it through unconditionally to the same constructor.</para>
/// <para><b>Java <c>@Deprecated</c> not carried as <see cref="ObsoleteAttribute"/></b>: the ported caller convention
/// (see <c>MCostQueue</c>/<c>MStorage</c>) is to keep deprecated members unmarked because bindings to them raise
/// CS0618, which is an error under <c>-warnaserror</c> — and this class's own one-argument override calls the overload.</para>
/// </remarks>
public class ExportFormatXLS : AbstractExportFormat
{
    /// <summary>
    /// Creates the XLS exporter.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reportEngine">Report engine.</param>
    public ExportFormatXLS(IDictionary<string, object?> ctx, ReportEngine reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <summary>Static logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ExportFormatXLS));

    /// <inheritdoc />
    public override string GetExtension()
    {
        return "xls";
    }

    /// <inheritdoc />
    public override string GetName()
    {
        return Msg.GetMsg(Env.GetCtx(), "FileXLS");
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
