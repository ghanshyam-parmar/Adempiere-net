using Compiere.Print;

namespace Adempiere.Spin.Util;

/// <summary>
/// Dynamic report export variant that registers the "test" exporter.
/// Port of <c>org.spin.util.ReportExportTest</c> (35 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.util</c> -&gt; C# namespace <see cref="Adempiere.Spin.Util"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties ctx</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>, nullable because the ported
/// <see cref="ReportExport"/> constructor accepts and stores <see langword="null"/>;
/// <c>org.compiere.print.ReportEngine</c> -&gt; <see cref="ReportEngine"/>, nullable for the same reason.</para>
/// <para>The Java constructor chain is unchanged: <c>super(ctx, reportEngine)</c> loads the default exporter list and
/// <c>addExportFormat(new ExportFormatTest(ctx, reportEngine))</c> appends the test format
/// (<see cref="ExportFormatTest"/> -&gt; <see cref="ReportExport.AddExportFormat"/>). The Java class comment marker
/// (<c>// AbstractReportExport</c>) is kept verbatim as the closing comment, although the ported base is
/// <see cref="ReportExport"/>.</para>
/// </remarks>
public class ReportExportTest : ReportExport
{
    /// <summary>
    /// Creates the report export and registers the test exporter.
    /// </summary>
    /// <param name="ctx">Context (Java accepts <see langword="null"/>).</param>
    /// <param name="reportEngine">Report engine (Java accepts <see langword="null"/>).</param>
    public ReportExportTest(IDictionary<string, object?>? ctx, ReportEngine? reportEngine)
        : base(ctx, reportEngine)
    {
        AddExportFormat(new ExportFormatTest(ctx, reportEngine));
    }
}	//	AbstractReportExport
