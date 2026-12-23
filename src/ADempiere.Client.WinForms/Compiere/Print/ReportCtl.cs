using Adempiere.Exceptions;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Report controller: turns a <see cref="ProcessInfo"/> into a report engine and opens it in the configured report viewer
/// or prints it directly. Port of <c>org.compiere.print.ReportCtl</c>.
/// </summary>
/// <remarks>
/// <para><b>Viewer-provider contract.</b> <see cref="SetReportViewerProvider"/> /
/// <see cref="GetReportViewerProvider"/> keep Java's contract exactly (including the rejection of a
/// <see langword="null"/> provider), so the client boot hook (<c>Compiere.Adempiere.ClientBoot.InitClientUi</c>, the Java
/// <c>ReportCtl.setReportViewerProvider(new SwingViewerProvider())</c> step) can install <see cref="SwingViewerProvider"/>
/// or any other implementation. The default provider is <see cref="SwingViewerProvider"/>, as in Java.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> â†’ <see cref="IDictionary{TKey,TValue}"/> of string/object, as everywhere in this
/// port.</item>
/// <item><c>instance.setReportType(...)</c>/<c>setAD_PrintFormat_ID(...)</c>/<c>saveEx()</c> â†’ the generated
/// <see cref="MPInstance.ReportType"/>/<see cref="MPInstance.AD_PrintFormat_ID"/> properties and
/// <see cref="PO.SaveEx()"/> (Java's <c>saveEx</c> throws on failure, and so does the ported member).</item>
/// <item><c>ADialog.error(int, Component, String)</c> â†’ <see cref="ADialog.Error(int, IWin32Window?, string?)"/> with a
/// <see langword="null"/> parent, which is what Java passes in this class.</item>
/// <item>The non-client branch of the "no document print format" error used Java reflection to reach the ZK
/// <c>org.adempiere.webui.window.FDialog.error(int, String)</c>. That class does not exist in this port, so the same
/// reflection is kept (<see cref="Type.GetType(string)"/> + <see cref="Type.GetMethod(string, Type[])"/> +
/// <see cref="System.Reflection.MethodBase.Invoke(object?, object?[])"/>) and its failure is wrapped in
/// <see cref="AdempiereException"/> exactly as Java wrapped it.</item>
/// <item><c>reportEngine.getPDF()</c>/<c>print()</c> are the ported <see cref="ReportEngine.GetPDF()"/> /
/// <see cref="ReportEngine.Print"/>; <c>MPaySelectionCheck.getC_PaySelectionCheck_ID()</c> â†’ the generated
/// <see cref="MPaySelectionCheck.C_PaySelectionCheck_ID"/> property; <c>DB.getSQLValue(trxName, sql, args)</c> â†’
/// <see cref="DB.GetSQLValue(string?, string, object?[])"/>.</item>
/// <item>The commented-out Java <c>startFinReport</c>/<c>PaySelection</c> blocks are dead code upstream and are not carried
/// over; the live <c>StartFinReport</c> equivalent is <see cref="ServerReportCtl.StartFinReport"/>.</item>
/// <item><see cref="PARAM_PRINTER_NAME"/>/<see cref="PARAM_PRINT_FORMAT"/>/<see cref="PARAM_PRINT_INFO"/> are Java
/// <c>@deprecated</c> aliases of the <see cref="ServerReportCtl"/> constants; they are kept (same values, same source) and
/// documented as deprecated instead of being marked <see cref="ObsoleteAttribute"/>, so that callers of the Java-shaped
/// API do not turn into build errors.</item>
/// </list>
/// <para><b>Gap.</b> The Jasper branch delegates to the ported <see cref="ServerReportCtl.RunJasperProcess"/>; the
/// JasperReports engine itself is not part of this port (see the <c>Compiere.Jr.Report</c> classes for the report
/// viewer surface and its documented Jasper gaps).</para>
/// </remarks>
public class ReportCtl
{
    /// <summary>Constant used to pass the printer name to a Jasper process (Java <c>PARAM_PRINTER_NAME</c>, deprecated).</summary>
    public const string PARAM_PRINTER_NAME = ServerReportCtl.PARAM_PRINTER_NAME;

    /// <summary>Constant used to pass the print format to a Jasper process (Java <c>PARAM_PRINT_FORMAT</c>, deprecated).</summary>
    public const string PARAM_PRINT_FORMAT = ServerReportCtl.PARAM_PRINT_FORMAT;

    /// <summary>Constant used to pass the print info to a Jasper process (Java <c>PARAM_PRINT_INFO</c>, deprecated).</summary>
    public const string PARAM_PRINT_INFO = ServerReportCtl.PARAM_PRINT_INFO;

    /// <summary>Static logger (Java <c>s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(ReportCtl));

    /// <summary>The default viewer provider when none was installed through the shared registry (Java <c>viewerProvider</c> default).</summary>
    private static readonly ReportViewerProvider s_defaultProvider = new SwingViewerProvider();


    /// <summary>Constructor that prevents instantiation (Java <c>private ReportCtl()</c>).</summary>
    private ReportCtl()
    {
    }

    /// <summary>
    /// Creates the report for a process and opens/prints it (Java <c>start(ProcessInfo, boolean)</c>).
    /// </summary>
    /// <param name="processInfo">the process info.</param>
    /// <param name="isDirectPrint">when <see langword="true"/> prints directly, otherwise opens the viewer.</param>
    /// <returns><see langword="true"/> when the report was created.</returns>
    public static bool Start(ProcessInfo processInfo, bool isDirectPrint)
        => Start(null, -1, processInfo, isDirectPrint);

    /// <summary>
    /// Creates the report for a process and opens/prints it (Java <c>start(ASyncProcess, int, ProcessInfo, boolean)</c>).
    /// </summary>
    /// <param name="parent">the window that invoked the printing, or <see langword="null"/>.</param>
    /// <param name="windowNo">the window number that invoked the printing.</param>
    /// <param name="processInfo">the process info.</param>
    /// <param name="isDirectPrint">when <see langword="true"/> prints directly, otherwise opens the viewer.</param>
    /// <returns><see langword="true"/> when the report was created.</returns>
    public static bool Start(ASyncProcess? parent, int windowNo, ProcessInfo processInfo, bool isDirectPrint)
    {
        processInfo.SetPrintPreview(!isDirectPrint);
        return Start(parent, windowNo, processInfo);
    }

    /// <summary>
    /// Creates the report for a process (Java <c>start(ASyncProcess, int, ProcessInfo)</c>): checks the special document
    /// reports first and falls back to the standard report.
    /// </summary>
    /// <param name="parent">the window that invoked the printing, or <see langword="null"/>.</param>
    /// <param name="windowNo">the window number that invoked the printing.</param>
    /// <param name="processInfo">the process info.</param>
    /// <returns><see langword="true"/> when the report was created.</returns>
    public static bool Start(ASyncProcess? parent, int windowNo, ProcessInfo processInfo)
    {
        s_log.Info("start - " + processInfo);

        var instance = new MPInstance(Env.GetCtx(), processInfo.GetAD_PInstance_ID(), null);

        if (processInfo.GetReportType() is not null)
        {
            instance.ReportType = processInfo.GetReportType();
        }

        if (processInfo.GetTransientObject() is MPrintFormat transientFormat)
        {
            instance.AD_PrintFormat_ID = transientFormat.AD_PrintFormat_ID;
        }
        else if (processInfo.GetSerializableObject() is MPrintFormat serializableFormat)
        {
            instance.AD_PrintFormat_ID = serializableFormat.AD_PrintFormat_ID;
        }

        instance.SaveEx();

        /**
         *	Order Print
         */
        if (processInfo.GetAD_Process_ID() == 110)			//	C_Order
        {
            return StartDocumentPrint(ReportEngine.ORDER, null, processInfo.GetRecord_ID(), parent, windowNo,
                !processInfo.IsPrintPreview(), null, processInfo);
        }

        if (processInfo.GetAD_Process_ID() == MProcess.GetProcess_ID("Rpt PP_Order", null))			//	C_Order
        {
            return StartDocumentPrint(ReportEngine.MANUFACTURING_ORDER, null, processInfo.GetRecord_ID(), parent,
                windowNo, !processInfo.IsPrintPreview(), null, processInfo);
        }

        if (processInfo.GetAD_Process_ID() == MProcess.GetProcess_ID("Rpt DD_Order", null))			//	C_Order
        {
            return StartDocumentPrint(ReportEngine.DISTRIBUTION_ORDER, null, processInfo.GetRecord_ID(), parent,
                windowNo, !processInfo.IsPrintPreview(), null, processInfo);
        }

        if (processInfo.GetAD_Process_ID() == 116)		//	C_Invoice
        {
            return StartDocumentPrint(ReportEngine.INVOICE, null, processInfo.GetRecord_ID(), parent, windowNo,
                !processInfo.IsPrintPreview(), null, processInfo);
        }

        if (processInfo.GetAD_Process_ID() == 117)		//	M_InOut
        {
            return StartDocumentPrint(ReportEngine.SHIPMENT, null, processInfo.GetRecord_ID(), parent, windowNo,
                !processInfo.IsPrintPreview(), null, processInfo);
        }

        if (processInfo.GetAD_Process_ID() == 217)		//	C_Project
        {
            return StartDocumentPrint(ReportEngine.PROJECT, null, processInfo.GetRecord_ID(), parent, windowNo,
                !processInfo.IsPrintPreview(), null, processInfo);
        }

        if (processInfo.GetAD_Process_ID() == 276)		//	C_RfQResponse
        {
            return StartDocumentPrint(ReportEngine.RFQ, null, processInfo.GetRecord_ID(), parent, windowNo,
                !processInfo.IsPrintPreview(), null, processInfo);
        }

        if (processInfo.GetAD_Process_ID() == 313)		//	C_Payment
        {
            return StartCheckPrint(processInfo.GetRecord_ID(), !processInfo.IsPrintPreview());
        }

        if (processInfo.GetAD_Process_ID() == 290)     // M_Movement
        {
            return StartDocumentPrint(ReportEngine.MOVEMENT, null, processInfo.GetRecord_ID(), parent, windowNo,
                !processInfo.IsPrintPreview(), null, processInfo);
        }

        /*else if (pi.AD_Process_ID == 9999999)	//	PaySelection
            return startDocumentPrint(CHECK, pi, IsDirectPrint);
        else if (pi.AD_Process_ID == 9999999)	//	PaySelection
            return startDocumentPrint(REMITTANCE, pi, IsDirectPrint);
        **/
        if (processInfo.GetAD_Process_ID() == 159)		//	Dunning
        {
            return StartDocumentPrint(ReportEngine.DUNNING, null, processInfo.GetRecord_ID(), parent, windowNo,
                !processInfo.IsPrintPreview(), null, processInfo);
        }

        //	Yamel Senih, 2015-11-13
        //	The hard-coded financial-report branch was removed upstream; the live equivalent is ServerReportCtl.
        /********************
         *	Standard Report
         *******************/
        return StartStandardReport(processInfo);
    }   //	create

    /// <summary>
    /// Starts the standard report (Java <c>startStandardReport(ProcessInfo, boolean)</c>).
    /// </summary>
    /// <param name="processInfo">process info.</param>
    /// <param name="isDirectPrint">when <see langword="true"/> prints directly, otherwise opens the viewer.</param>
    /// <returns><see langword="true"/> when OK.</returns>
    public static bool StartStandardReport(ProcessInfo processInfo, bool isDirectPrint)
    {
        processInfo.SetPrintPreview(!isDirectPrint);
        return StartStandardReport(processInfo);
    }

    /// <summary>
    /// Starts the standard report (Java <c>startStandardReport(ProcessInfo)</c>): the print format is taken from the
    /// process' transient/serializable object when present, otherwise from the process information.
    /// </summary>
    /// <param name="processInfo">process info.</param>
    /// <returns><see langword="true"/> when OK.</returns>
    public static bool StartStandardReport(ProcessInfo processInfo)
    {
        ReportEngine? reportEngine;
        //
        // Create Report Engine by using attached MPrintFormat (if any)
        var transientObject = processInfo.GetTransientObject();
        transientObject ??= processInfo.GetSerializableObject();
        if (transientObject is MPrintFormat format)
        {
            var ctx = Env.GetCtx();
            var tableName = MTable.GetTableName(ctx, format.AD_Table_ID);
            if (processInfo.GetAD_Process_ID() == 202)
            {
                tableName = "T_Report";
            }

            var query = MQuery.Get(ctx, processInfo.GetAD_PInstance_ID(), tableName);
            var info = new PrintInfo(processInfo);
            reportEngine = new ReportEngine(ctx, format, query, info);
            {
                reportEngine.SetReportType(processInfo.GetReportType());
            }

            CreateOutput(reportEngine, processInfo.IsPrintPreview(), null);
            return true;
        }

        //
        // Create Report Engine normally
        reportEngine = ReportEngine.Get(Env.GetCtx(), processInfo);
        if (reportEngine is null)
        {
            processInfo.SetSummary("No ReportEngine");
            return false;
        }

        if (processInfo.GetReportType() is not null)
        {
            reportEngine.SetReportType(processInfo.GetReportType());
        }

        CreateOutput(reportEngine, processInfo.IsPrintPreview(), null);
        return true;
    }   //	startStandardReport

    /// <summary>
    /// Starts the document print for a type (Java <c>startDocumentPrint(int, int, boolean)</c>).
    /// </summary>
    /// <param name="type">document type in <see cref="ReportEngine"/>.</param>
    /// <param name="recordId">record id.</param>
    /// <param name="isDirectPrint">when <see langword="true"/> prints directly, otherwise opens the viewer.</param>
    /// <returns><see langword="true"/> on success.</returns>
    public static bool StartDocumentPrint(int type, int recordId, bool isDirectPrint)
        => StartDocumentPrint(type, recordId, null, -1, isDirectPrint);

    /// <summary>
    /// Starts the document print for a type with a specified printer; always direct print (Java
    /// <c>startDocumentPrint(int, MPrintFormat, int, ASyncProcess, int, String)</c>).
    /// </summary>
    /// <param name="type">document type in <see cref="ReportEngine"/>.</param>
    /// <param name="customPrintFormat">custom print format, or <see langword="null"/>.</param>
    /// <param name="recordId">record id.</param>
    /// <param name="parent">the window that invoked the printing.</param>
    /// <param name="windowNo">the window number that invoked the printing.</param>
    /// <param name="printerName">the specified printer name, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> on success.</returns>
    public static bool StartDocumentPrint(int type, MPrintFormat? customPrintFormat, int recordId,
        ASyncProcess? parent, int windowNo, string? printerName)
        => StartDocumentPrint(type, customPrintFormat, recordId, parent, windowNo, true, printerName, null);

    /// <summary>
    /// Starts the document print for a type (Java <c>startDocumentPrint(int, int, ASyncProcess, int, boolean)</c>).
    /// </summary>
    /// <param name="type">document type in <see cref="ReportEngine"/>.</param>
    /// <param name="recordId">record id.</param>
    /// <param name="parent">the window that invoked the printing.</param>
    /// <param name="windowNo">the window number that invoked the printing.</param>
    /// <param name="isDirectPrint">when <see langword="true"/> prints directly, otherwise opens the viewer.</param>
    /// <returns><see langword="true"/> on success.</returns>
    public static bool StartDocumentPrint(int type, int recordId, ASyncProcess? parent, int windowNo,
        bool isDirectPrint)
        => StartDocumentPrint(type, null, recordId, parent, windowNo, isDirectPrint, null, null);

    /// <summary>
    /// Starts the document print for a type with a specified printer (Java
    /// <c>startDocumentPrint(int, MPrintFormat, int, ASyncProcess, int, boolean, String, ProcessInfo)</c>).
    /// </summary>
    /// <param name="type">document type in <see cref="ReportEngine"/>.</param>
    /// <param name="customPrintFormat">custom print format, or <see langword="null"/>.</param>
    /// <param name="recordId">record id.</param>
    /// <param name="parent">the window that invoked the printing.</param>
    /// <param name="windowNo">the window number that invoked the printing.</param>
    /// <param name="isDirectPrint">when <see langword="true"/> prints directly, otherwise opens the viewer.</param>
    /// <param name="printerName">the specified printer name, or <see langword="null"/>.</param>
    /// <param name="processInfo">process info, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> on success.</returns>
    public static bool StartDocumentPrint(int type, MPrintFormat? customPrintFormat, int recordId,
        ASyncProcess? parent, int windowNo, bool isDirectPrint, string? printerName, ProcessInfo? processInfo)
    {
        string? trxName;
        if (processInfo is not null)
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
            if (Ini.IsClient())
            {
                ADialog.Error(0, null, "NoDocPrintFormat");
            }
            else
            {
                try
                {
                    var loader = Type.GetType("Adempiere.WebUI.Window.FDialog");
                    var method = loader?.GetMethod("Error", [typeof(int), typeof(string)]);
                    if (method is null)
                    {
                        throw new TypeLoadException("org.adempiere.webui.window.FDialog is not available");
                    }

                    _ = method.Invoke(null, [0, "NoDocPrintFormat"]);
                }
                catch (Exception e)
                {
                    throw new AdempiereException(e);
                }
            }

            return false;
        }

        if (customPrintFormat is not null)
        {
            // Use custom print format if available
            reportEngine.SetPrintFormat(customPrintFormat);
        }

        if (reportEngine.GetPrintFormat() is not null)
        {
            var format = reportEngine.GetPrintFormat();

            // We have a Jasper Print Format
            // ==============================
            if (format.JasperProcess_ID > 0)
            {
                _ = ServerReportCtl.RunJasperProcess(recordId, reportEngine, isDirectPrint, printerName, processInfo);
            }
            else
            // Standard Print Format (Non-Jasper)
            // ==================================
            {
                // set generated PDF
                if (processInfo is not null)
                {
                    processInfo.SetPDFReport(reportEngine.GetPDF());
                    if (processInfo.IsBatch())
                    {
                        return true;
                    }
                }

                CreateOutput(reportEngine, !isDirectPrint, printerName);
                if (isDirectPrint)
                {
                    ReportEngine.PrintConfirm(type, recordId, trxName);
                }
            }
        }

        return true;
    }   //	StartDocumentPrint

    /// <summary>
    /// Starts the check print: finds or creates the pay-selection check of the payment (Java
    /// <c>startCheckPrint(int, boolean)</c>).
    /// </summary>
    /// <param name="C_Payment_ID">payment.</param>
    /// <param name="IsDirectPrint">when <see langword="true"/> prints directly, otherwise opens the viewer.</param>
    /// <returns><see langword="true"/> on success.</returns>
    public static bool StartCheckPrint(int C_Payment_ID, bool IsDirectPrint)
    {
        var paySelectionCheckById = GetHRPaySelectionCheckById(Env.GetCtx(), C_Payment_ID, null);
        if (paySelectionCheckById > 0)
        {
            return StartDocumentPrint(ReportEngine.HR_CHECK, paySelectionCheckById, null, -1, IsDirectPrint);
        }

        // afalcone - [ 1871567 ] Wrong value in Payment document
        _ = MPaySelectionCheck.DeleteGeneratedDraft(Env.GetCtx(), C_Payment_ID, null);
        //

        var paySelectionCheckId = 0;
        var paySelectionCheck = MPaySelectionCheck.GetOfPayment(Env.GetCtx(), C_Payment_ID, null);

        if (paySelectionCheck is not null)
        {
            paySelectionCheckId = paySelectionCheck.C_PaySelectionCheck_ID;
        }
        else
        {
            paySelectionCheck = MPaySelectionCheck.CreateForPayment(Env.GetCtx(), C_Payment_ID, null);
            if (paySelectionCheck is not null)
            {
                paySelectionCheckId = paySelectionCheck.C_PaySelectionCheck_ID;
            }
        }

        return StartDocumentPrint(ReportEngine.CHECK, paySelectionCheckId, null, -1, IsDirectPrint);
    }   //	startCheckPrint

    /// <summary>
    /// Reads the id of the HR pay-selection check of a payment (Java <c>getHRPaySelectionCheckById</c>).
    /// </summary>
    /// <param name="ctx">context (unused, as in Java; the SQL is not client-filtered).</param>
    /// <param name="paymentId">the payment id.</param>
    /// <param name="trxName">transaction name, or <see langword="null"/>.</param>
    /// <returns>the id, or 0.</returns>
    private static int GetHRPaySelectionCheckById(IDictionary<string, object?> ctx, int paymentId, string? trxName)
    {
        _ = ctx;
        const string sql =
            "SELECT MAX(HR_PaySelectionCheck_ID) FROM HR_PaySelectionCheck psc WHERE psc.C_Payment_ID = ? AND Processed=?";
        return DB.GetSQLValue(trxName, sql, paymentId, true);
    }

    /// <summary>
    /// Creates the output: opens the viewer or prints (Java <c>createOutput</c>).
    /// </summary>
    /// <param name="reportEngine">the report engine.</param>
    /// <param name="printPreview">whether to open the viewer instead of printing.</param>
    /// <param name="printerName">the printer name, or <see langword="null"/>.</param>
    private static void CreateOutput(ReportEngine reportEngine, bool printPreview, string? printerName)
    {
        if (printPreview)
        {
            Preview(reportEngine);
        }
        else
        {
            if (printerName is not null)
            {
                reportEngine.GetPrintInfo().SetPrinterName(printerName);
            }

            reportEngine.Print();
        }
    }

    /// <summary>
    /// Launches the viewer for a report through the configured provider (Java <c>preview(ReportEngine)</c>).
    /// </summary>
    /// <param name="reportEngine">the report engine.</param>
    public static void Preview(ReportEngine reportEngine)
    {
        var provider = GetReportViewerProvider();
        provider.OpenViewer(reportEngine);
    }

    /// <summary>
    /// Installs the report viewer provider (Java <c>setReportViewerProvider</c>). This is the member the client boot hook
    /// calls; a <see langword="null"/> provider is rejected with an <see cref="ArgumentException"/>, as Java throws
    /// <c>IllegalArgumentException</c>.
    /// </summary>
    /// <param name="provider">the provider; must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">when <paramref name="provider"/> is <see langword="null"/>.</exception>
    public static void SetReportViewerProvider(ReportViewerProvider provider)
    {
        if (provider is null)
        {
            throw new ArgumentException("Cannot set report viewer provider to null", nameof(provider));
        }

        Compiere.Print.ReportViewerRegistry.Set(provider);
    }

    /// <summary>
    /// Returns the installed report viewer provider (Java <c>getReportViewerProvider</c>).
    /// </summary>
    /// <returns>the provider; never <see langword="null"/>.</returns>
    public static ReportViewerProvider GetReportViewerProvider() => Compiere.Print.ReportViewerRegistry.Get() ?? s_defaultProvider;
}   //	ReportCtl