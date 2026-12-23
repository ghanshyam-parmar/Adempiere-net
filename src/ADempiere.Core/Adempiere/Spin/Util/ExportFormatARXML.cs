using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Dynamic report export to ARXML.
/// Port of <c>org.spin.util.ExportFormatARXML</c> (60 Java lines); Java package <c>org.spin.util</c> →
/// C# namespace <see cref="Adempiere.Spin.Util"/>.
/// </summary>
/// <remarks>
/// <para>Line-for-line port; the base <see cref="AbstractExportFormat"/> and every collaborator
/// (<see cref="ReportEngine"/>, <see cref="ImpExpUtil"/>, <see cref="Env"/>, <see cref="Msg"/>) are ported.</para>
/// <para><b>Substitutions</b>: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.io.File</c> → <see cref="FileInfo"/>;
/// <c>getReportEngine() == null</c> → <see cref="AbstractExportFormat.GetReportEngine"/> <c>is null</c>;
/// <c>ImpExpUtil.exportPrintFormat</c> → <see cref="ImpExpUtil.ExportPrintFormat"/> (the port returns the written
/// <see cref="FileInfo"/> where Java returns <see langword="void"/>; the result is ignored here exactly as Java
/// ignores it). The trailing Java comment <c>// AbstractBatchImport</c> is a copy/paste artefact of the original and is
/// kept unchanged.</para>
/// </remarks>
public class ExportFormatARXML : AbstractExportFormat
{
    /// <summary>
    /// Creates the ARXML exporter.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reportEngine">Report engine.</param>
    public ExportFormatARXML(IDictionary<string, object?> ctx, ReportEngine reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <inheritdoc />
    public override string GetExtension()
    {
        return "arxml";
    }

    /// <inheritdoc />
    public override string GetName()
    {
        return Msg.GetMsg(Env.GetCtx(), "FileARXML");
    }

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        if (GetReportEngine() is null
            || GetCtx() is null)
        {
            return false;
        }

        //	Export
        ImpExpUtil.ExportPrintFormat(file, GetReportEngine()!);
        //	
        return true;
    }
}	//	AbstractBatchImport
