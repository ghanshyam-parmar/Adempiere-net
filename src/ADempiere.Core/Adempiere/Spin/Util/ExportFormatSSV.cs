using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Semicolon separated (SSV) exporter of the dynamic report export.
/// Port of <c>org.spin.util.ExportFormatSSV</c> (56 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.util</c> -&gt; C# namespace <see cref="Adempiere.Spin.Util"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties ctx</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>, nullable because the ported
/// <see cref="ExportFormatCSV"/> constructor accepts and stores <see langword="null"/>;
/// <c>org.compiere.print.ReportEngine</c> -&gt; <see cref="ReportEngine"/>, nullable for the same reason;
/// <c>java.io.File</c> -&gt; <see cref="FileInfo"/>.</para>
/// <para>The Java overrides keep their roles: <c>getExtension()</c> -&gt; <see cref="GetExtension"/> (the literal
/// <c>"ssv"</c>, as in Java), <c>getName()</c> -&gt; <see cref="GetName"/> through
/// <c>Msg.GetMsg(Env.GetCtx(), "FileSSV")</c> (the ported <see cref="Msg"/> member) with Java's message key, and
/// <c>exportToFile(File)</c> -&gt; <see cref="ExportToFile"/>. The Java null guard on
/// <c>getReportEngine()</c>/<c>getCtx()</c> is preserved, and Java's <c>createCSV(file, ';', null)</c> is the ported
/// <c>ExportFormatCSV.CreateCSV(FileInfo, char, Language?)</c> with the same semicolon delimiter and a
/// <see langword="null"/> language. The Java class comment marker (<c>// AbstractBatchImport</c>) is kept
/// verbatim.</para>
/// </remarks>
public class ExportFormatSSV : ExportFormatCSV
{
    /// <summary>
    /// Creates the SSV exporter.
    /// </summary>
    /// <param name="ctx">Context (Java accepts <see langword="null"/>).</param>
    /// <param name="reportEngine">Report engine (Java accepts <see langword="null"/>).</param>
    public ExportFormatSSV(IDictionary<string, object?>? ctx, ReportEngine? reportEngine)
        : base(ctx, reportEngine)
    {
    }

    /// <inheritdoc />
    public override string GetExtension() => "ssv";

    /// <inheritdoc />
    public override string GetName() => Msg.GetMsg(Env.GetCtx(), "FileSSV");

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        if (GetReportEngine() is null
            || GetCtx() is null)
        {
            return false;
        }

        //	
        return CreateCSV(file, ';', null);
    }
}	//	AbstractBatchImport
