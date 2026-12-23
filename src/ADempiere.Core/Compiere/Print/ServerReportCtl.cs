using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Server Report Control: document printing, standard reports and financial reports.
/// Port of <c>org.compiere.print.ServerReportCtl</c>.
/// </summary>
/// <remarks>
/// Substitutions and assumptions:
/// <list type="bullet">
/// <item><c>ReportEngine</c> is ported in parallel into this folder. The members this class calls
/// (<c>Get(ctx, type, recordId, trxName)</c>, <c>Get(ctx, ProcessInfo)</c>, the constructor,
/// <c>SetPrintFormat</c>/<c>GetPrintFormat</c>, <c>GetQuery</c>, <c>GetPrintInfo</c>, <c>PrintConfirm</c>) match that
/// port. Java's <c>reportEngine.getPDF()</c> and <c>reportEngine.print()</c> are known-gap members of that port (their
/// bodies throw <see cref="NotSupportedException"/> until <c>LayoutEngine</c>/<c>ITextDocument</c> are ported); the
/// calls are kept exactly where Java makes them, as Java writes them.</item>
/// <item><c>org.compiere.process.ServerProcessCtl</c> is not ported in this batch (it lands later); the call in
/// <see cref="RunJasperProcess"/> keeps Java's static entry point <c>process(ASyncProcess, ProcessInfo, Trx)</c> as
/// <c>ServerProcessCtl.Process(null, jasperProcessInfo, trx)</c> — the same <c>null</c> parent that Java passes for a
/// synchronous run.</item>
/// <item><c>org.spin.util.ReportExportHandler</c> / <c>AbstractExportFormat</c> are extension classes that are not
/// ported; the export branch of <see cref="CreateOutput"/> is therefore omitted with a precise gap (see there).</item>
/// <item><c>MArchive</c> is not needed by this class. <c>java.io.File</c> → <see cref="System.IO.FileInfo"/> (as
/// <see cref="ProcessInfo.SetPDFReport"/> and the other ported classes use), <c>java.util.Vector</c> →
/// <see cref="List{T}"/>, <c>java.util.logging.Level</c> → <see cref="LogLevel"/>, <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey, TValue}"/> of string/object, <c>java.io.IOException</c> →
/// <see cref="System.IO.IOException"/>.</item>
/// </list>
/// </remarks>
public class ServerReportCtl
{
    /// <summary>Constant used to pass the printer name to a Jasper process.</summary>
    public const string PARAM_PRINTER_NAME = "PRINTER_NAME";

    /// <summary>Constant used to pass the print format to a Jasper process.</summary>
    public const string PARAM_PRINT_FORMAT = "PRINT_FORMAT";

    /// <summary>Constant used to pass the print info to a Jasper process.</summary>
    public const string PARAM_PRINT_INFO = "PRINT_INFO";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(ServerReportCtl));

    /// <summary>
    /// Start Document Print for Type with specified printer.
    /// </summary>
    /// <param name="type">report type.</param>
    /// <param name="customPrintFormat">custom print format, or <see langword="null"/>.</param>
    /// <param name="recordId">record id.</param>
    /// <param name="printerName">printer name, or <see langword="null"/>.</param>
    /// <param name="processInfo">process info, or <see langword="null"/>.</param>
    /// <returns>true if printed.</returns>
    public static bool StartDocumentPrint(int type, MPrintFormat? customPrintFormat, int recordId, string? printerName,
        ProcessInfo? processInfo)
    {
        string? trxName;
        if (processInfo is not null && processInfo.GetTransactionName() is not null)
        {
            trxName = processInfo.GetTransactionName();
        }
        else
        {
            trxName = null;
        }

        var reportEngine = ReportEngine.Get(Env.GetCtx(), type, recordId, trxName);
        if (reportEngine is null)
        {
            var log = CLogger.GetCLogger(typeof(ServerReportCtl));
            log.Warning("NoDocPrintFormat");
            return false;
        }

        if (customPrintFormat is not null)
        {
            // Use custom print format if available
            reportEngine.SetPrintFormat(customPrintFormat);
        }

        if (reportEngine.GetPrintFormat() is not null)
        {
            var format = reportEngine.GetPrintFormat()!;

            // We have a Jasper Print Format
            // ==============================
            if (format.JasperProcess_ID > 0)
            {
                var result = RunJasperProcess(recordId, reportEngine, true, printerName, processInfo);
                return result;
            }

            // Standard Print Format (Non-Jasper)
            // ==================================
            // set generated PDF
            if (processInfo is not null)
            {
                processInfo.SetPDFReport(reportEngine.GetPDF());
            }

            if (!CreateOutput(reportEngine, processInfo, printerName))
            {
                //	Nothing was exported: the document was not printed, so it must be
                //	not confirmed as printed and the process must not report OK.
                //	A failed export already reported its own reason; keep it.
                if (processInfo is not null && !processInfo.IsError())
                {
                    processInfo.SetSummary("OutputNotCreated", true);
                }

                return false;
            }

            ReportEngine.PrintConfirm(type, recordId, trxName);
        }

        return true;
    }   //	StartDocumentPrint

    /// <summary>
    /// Runs a Jasper process that prints the record.
    /// </summary>
    /// <param name="recordId">record id.</param>
    /// <param name="reportEngine">report engine.</param>
    /// <param name="isDirectPrint">true for direct print, false for print preview.</param>
    /// <param name="printerName">printer name, or <see langword="null"/>.</param>
    /// <param name="processInfo">process info, or <see langword="null"/>.</param>
    /// <returns>true (as in Java).</returns>
    public static bool RunJasperProcess(int recordId, ReportEngine reportEngine, bool isDirectPrint,
        string? printerName, ProcessInfo? processInfo)
    {
        Trx? trx;
        if (processInfo is not null && processInfo.GetTransactionName() is not null)
        {
            trx = Trx.Get(processInfo.GetTransactionName()!, false);
        }
        else
        {
            trx = null;
        }

        var format = reportEngine.GetPrintFormat()!;
        var jasperProcessInfo = new ProcessInfo("", format.JasperProcess_ID);
        jasperProcessInfo.SetPrintPreview(!isDirectPrint);
        var query = reportEngine.GetQuery();
        if (query is not null)
        {
            recordId = (int)query.GetCode(0)!;
        }

        jasperProcessInfo.SetRecord_ID(recordId);
        var jasperPrintParams = new List<ProcessInfoParameter>();
        ProcessInfoParameter pip;
        if (printerName is not null && printerName.Trim().Length > 0)
        {
            // Override printer name
            pip = new ProcessInfoParameter(PARAM_PRINTER_NAME, printerName, null, null, null);
            jasperPrintParams.Add(pip);
        }

        pip = new ProcessInfoParameter(PARAM_PRINT_FORMAT, format, null, null, null);
        jasperPrintParams.Add(pip);
        pip = new ProcessInfoParameter(PARAM_PRINT_INFO, reportEngine.GetPrintInfo(), null, null, null);
        jasperPrintParams.Add(pip);

        jasperProcessInfo.SetParameter(jasperPrintParams.ToArray());

        ServerProcessCtl.Process(null,		// Parent set to null for synchronous processing, see bugtracker 3010932
            jasperProcessInfo,
            trx);

        if (processInfo is not null)
        {
            processInfo.SetPDFReport(jasperProcessInfo.GetPDFReport());
        }

        var result = true;
        return result;
    }

    /// <summary>
    /// Create output (server only).
    /// </summary>
    /// <param name="reportEngine">report engine.</param>
    /// <param name="processInfo">process info, or <see langword="null"/>.</param>
    /// <param name="printerName">printer name, or <see langword="null"/>.</param>
    /// <returns>true if the output was created.</returns>
    /// <remarks>
    /// Gap: when a report type is requested, Java builds a <c>ReportExportHandler</c>, resolves an
    /// <c>AbstractExportFormat</c> exporter from the report type extension, writes a temporary file (exported by the
    /// exporter) and calls <c>processInfo.setReportAsFile(tempFile)</c>. <c>ReportExportHandler</c> and
    /// <c>AbstractExportFormat</c> are <c>org.spin.util</c> extensions that are not ported (they also need the PDF/CSV/XLS
    /// exporters), so that branch is omitted; it answers <see langword="false"/> exactly like Java's "no exporter" path,
    /// so <see cref="StartDocumentPrint"/> does not confirm a document that was never produced.
    /// </remarks>
    private static bool CreateOutput(ReportEngine reportEngine, ProcessInfo? processInfo, string? printerName)
    {
        if (processInfo is null
            || global::Compiere.Util.Util.IsEmpty(processInfo.GetReportType()))
        {
            if (printerName is not null)
            {
                reportEngine.GetPrintInfo().SetPrinterName(printerName);
            }

            reportEngine.Print();
            return true;
        }

        //	Export
        //	Gap: ReportExportHandler / AbstractExportFormat are not ported; see the remarks.
        s_log.Warning("createOutput - report export is not ported, no exporter for report type "
                      + processInfo.GetReportType());
        return false;
    }

    /// <summary>
    /// Create Report.
    /// Called from ProcessCtl.
    /// - Check special reports first, if not, create standard Report.
    /// </summary>
    /// <param name="parent">async process (unused, as in Java).</param>
    /// <param name="processInfo">process info.</param>
    /// <returns>true if created.</returns>
    public static bool Start(ASyncProcess? parent, ProcessInfo processInfo)
    {
        /**
         *	Order Print
         */
        if (processInfo.GetAD_Process_ID() == 110)			//	C_Order
        {
            return StartDocumentPrint(ReportEngine.ORDER, null, processInfo.GetRecord_ID(), null, processInfo);
        }

        if (processInfo.GetAD_Process_ID() == MProcess.GetProcess_ID("Rpt PP_Order", null))			//	C_Order
        {
            return StartDocumentPrint(ReportEngine.MANUFACTURING_ORDER, null, processInfo.GetRecord_ID(), null,
                processInfo);
        }

        if (processInfo.GetAD_Process_ID() == MProcess.GetProcess_ID("Rpt DD_Order", null))			//	C_Order
        {
            return StartDocumentPrint(ReportEngine.DISTRIBUTION_ORDER, null, processInfo.GetRecord_ID(), null,
                processInfo);
        }
        else if (processInfo.GetAD_Process_ID() == 116)		//	C_Invoice
        {
            return StartDocumentPrint(ReportEngine.INVOICE, null, processInfo.GetRecord_ID(), null, processInfo);
        }
        else if (processInfo.GetAD_Process_ID() == 117)		//	M_InOut
        {
            return StartDocumentPrint(ReportEngine.SHIPMENT, null, processInfo.GetRecord_ID(), null, processInfo);
        }
        else if (processInfo.GetAD_Process_ID() == 217)		//	C_Project
        {
            return StartDocumentPrint(ReportEngine.PROJECT, null, processInfo.GetRecord_ID(), null, processInfo);
        }
        else if (processInfo.GetAD_Process_ID() == 276)		//	C_RfQResponse
        {
            return StartDocumentPrint(ReportEngine.RFQ, null, processInfo.GetRecord_ID(), null, processInfo);
        }
        else if (processInfo.GetAD_Process_ID() == 159)		//	Dunning
        {
            return StartDocumentPrint(ReportEngine.DUNNING, null, processInfo.GetRecord_ID(), null, processInfo);
        }
        else if (processInfo.GetAD_Process_ID() == 202			//	Financial Report
                 || processInfo.GetAD_Process_ID() == 204)			//	Financial Statement
        {
            return StartFinReport(processInfo);
        }

        /********************
         *	Standard Report
         *******************/
        return StartStandardReport(processInfo);
    }   //	create

    /// <summary>
    /// Start Standard Report.
    /// - Get Table Info &amp; submit.
    /// </summary>
    /// <param name="processInfo">Process Info.</param>
    /// <param name="isDirectPrint">if true, prints directly - otherwise View.</param>
    /// <returns>true if OK.</returns>
    public static bool StartStandardReport(ProcessInfo processInfo, bool isDirectPrint)
    {
        processInfo.SetPrintPreview(!isDirectPrint);
        return StartStandardReport(processInfo);
    }

    /// <summary>
    /// Start Standard Report.
    /// - Get Table Info &amp; submit.
    /// A report can be created from:
    /// <list type="number">
    /// <item>attached MPrintFormat, if any (see ProcessInfo.setTransientObject/setSerializableObject)</item>
    /// <item>process information (AD_Process.AD_PrintFormat_ID, AD_Process.AD_ReportView_ID)</item>
    /// </list>
    /// </summary>
    /// <param name="processInfo">process info.</param>
    /// <returns>true if OK.</returns>
    public static bool StartStandardReport(ProcessInfo processInfo)
    {
        ReportEngine? re;
        //
        // Create Report Engine by using attached MPrintFormat (if any)
        var o = processInfo.GetTransientObject();
        if (o is null)
        {
            o = processInfo.GetSerializableObject();
        }

        if (o is MPrintFormat format)
        {
            var ctx = Env.GetCtx();
            var tableName = MTable.GetTableName(ctx, format.AD_Table_ID);
            var query = MQuery.Get(ctx, processInfo.GetAD_PInstance_ID(), tableName);
            var info = new PrintInfo(processInfo);
            re = new ReportEngine(ctx, format, query, info);
            CreateOutput(re, processInfo, null);
            return true;
        }

        // Create Report Engine normally
        re = ReportEngine.Get(Env.GetCtx(), processInfo);
        if (re is null)
        {
            processInfo.SetSummary("No ReportEngine");
            return false;
        }

        CreateOutput(re, processInfo, null);
        return true;
    }   //	startStandardReport

    /// <summary>
    /// Start Financial Report.
    /// </summary>
    /// <param name="pi">Process Info.</param>
    /// <returns>true if OK.</returns>
    public static bool StartFinReport(ProcessInfo pi)
    {
        //  Create Query from Parameters
        var tableName = pi.GetAD_Process_ID() == 202 ? "T_Report" : "T_ReportStatement";
        var query = MQuery.Get(Env.GetCtx(), pi.GetAD_PInstance_ID(), tableName);

        //	Get PrintFormat
        var format = pi.GetTransientObject() as MPrintFormat;
        if (format is null)
        {
            format = pi.GetSerializableObject() as MPrintFormat;
        }

        if (format is null)
        {
            s_log.Log(LogLevel.Severe, "startFinReport - No PrintFormat");
            return false;
        }

        var printInfo = new PrintInfo(pi);

        var reportEngine = new ReportEngine(Env.GetCtx(), format, query, printInfo);
        CreateOutput(reportEngine, pi, null);
        return true;
    }   //	startFinReport
}
