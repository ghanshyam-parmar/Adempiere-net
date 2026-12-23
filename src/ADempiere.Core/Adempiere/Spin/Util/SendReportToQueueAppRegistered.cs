using Compiere.Print;

namespace Adempiere.Spin.Util;

/// <summary>
/// Report export bundle that registers the "send report to queue" action.
/// Port of <c>org.spin.util.SendReportToQueueAppRegistered</c> (33 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; generated base class <c>ReportExport</c> → the ported
/// <see cref="ReportExport"/> (Java's <c>super(ctx, reportEngine)</c> also loads the default exporters).</item>
/// <item><c>addExportFormat(...)</c> → <see cref="ReportExport.AddExportFormat"/>;
/// <c>new SendReportToQueue(getCtx(), reportEngine)</c> → the staged <see cref="SendReportToQueue"/>.</item>
/// </list>
/// </remarks>
public class SendReportToQueueAppRegistered : ReportExport
{
    /// <summary>
    /// Creates the export bundle and registers the "send report to queue" action.
    /// </summary>
    /// <param name="ctx">Context (Java accepts <see langword="null"/>).</param>
    /// <param name="reportEngine">Report engine (Java accepts <see langword="null"/>).</param>
    public SendReportToQueueAppRegistered(IDictionary<string, object?>? ctx, ReportEngine? reportEngine)
        : base(ctx, reportEngine)
    {
        AddExportFormat(new SendReportToQueue(GetCtx()!, reportEngine!));
    }
} //	AbstractReportExport
