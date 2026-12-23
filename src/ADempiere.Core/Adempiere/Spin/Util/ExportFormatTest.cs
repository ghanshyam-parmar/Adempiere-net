using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// "Test" exporter of the dynamic report export: the CSV dialect written with the '-' delimiter and the <c>txt</c>
/// extension.
/// Port of <c>org.spin.util.ExportFormatTest</c> (56 Java lines).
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
/// <c>"txt"</c>, as in Java), <c>getName()</c> -&gt; <see cref="GetName"/> through
/// <c>Msg.GetMsg(Env.GetCtx(), "FileTest")</c> (the ported <see cref="Msg"/> member) with Java's message key, and
/// <c>exportToFile(File)</c> -&gt; <see cref="ExportToFile"/>. The Java null guard on
/// <c>getReportEngine()</c>/<c>getCtx()</c> is preserved, and Java's <c>createCSV(file, '-', null)</c> is the ported
/// <c>ExportFormatCSV.CreateCSV(FileInfo, char, Language?)</c> with the same '-' delimiter and a
/// <see langword="null"/> language. The Java class comment marker (<c>// AbstractBatchImport</c>) is kept verbatim.</para>
/// </remarks>
public class ExportFormatTest : ExportFormatCSV
{
    /// <summary>
    /// Creates the test exporter.
    /// </summary>
    /// <param name="ctx">Context (Java accepts <see langword="null"/>).</param>
    /// <param name="reportEngine">Report engine (Java accepts <see langword="null"/>).</param>
    public ExportFormatTest(IDictionary<string, object?>? ctx, ReportEngine? reportEngine)
        : base(ctx, reportEngine)
    {
    }

    /// <inheritdoc />
    public override string GetExtension() => "txt";

    /// <inheritdoc />
    public override string GetName() => Msg.GetMsg(Env.GetCtx(), "FileTest");

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        if (GetReportEngine() is null
            || GetCtx() is null)
        {
            return false;
        }

        //	
        return CreateCSV(file, '-', null);
    }
}	//	AbstractBatchImport
