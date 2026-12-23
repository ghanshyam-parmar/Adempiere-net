using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

using Adempiere.Spin.Util;
using Compiere.Print.Layout;

namespace Compiere.Print;

/// <summary>
/// Report engine: creates the report (query plus <see cref="PrintData"/>) for a print format.
/// Port of <c>org.compiere.print.ReportEngine</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object, as everywhere in
/// this port; <c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB"/> statements and
/// <see cref="System.Data.Common.DbDataReader"/> disposed with <c>using</c> instead of <c>DB.close</c>;
/// <c>ResultSet.wasNull()</c> → <see cref="System.Data.Common.DbDataReader.IsDBNull(int)"/>.</item>
/// <item><c>Env.parseContext(ctx, windowNo, value, false)</c> is not part of the ported <see cref="Env"/> slice. The
/// private <see cref="ParseContext"/> helper is a behaviour-verbatim copy of the same temporary substitute used by
/// <c>MLookupFactory</c>, built on the ported <c>Env.GetContext</c> overloads; delete it once <c>Env.ParseContext</c>
/// is ported.</item>
/// <item><c>Ini.P_PRINTER</c> is not emitted by the port's <see cref="Ini"/>; the printer-name property is read with the
/// Java value (<c>"Printer"</c>).</item>
/// <item><c>java.sql.Timestamp.toString()</c> (used only as the dunning document number) → the invariant
/// <c>yyyy-MM-dd HH:mm:ss.f</c> form, which is Java's <c>Timestamp.toString()</c> shape.</item>
/// <item><c>DOC_TABLE_ID</c> uses the generated <c>X_*</c> <c>Table_ID</c> constants instead of the business-model
/// constants (<c>MOrder.Table_ID</c>, <c>MInvoice.Table_ID</c>, ...), because most of those business models are not
/// ported; the values are the AD_Table ids.</item>
/// </list>
/// Documented gaps (the referenced machinery is not ported and no device layer is invented here):
/// <list type="bullet">
/// <item><c>LayoutEngine</c> and <c>ITextDocument</c> are not ported, so <c>layout()</c>, <c>getLayout()</c>,
/// <c>getCtx()</c>, <c>showView()</c>, <c>isDisplayable()</c>, <c>pageSetupDialog()</c>, the layout-recreate branches of
/// <c>setPrintFormat</c>/<c>setQuery</c>/<c>setWindowNo</c>, and <c>ILayoutView</c>/<c>setLayoutView</c> are omitted.
/// <c>m_priority</c>/<c>setPriority()</c> are omitted because their only reader was <c>print()</c>.</item>
/// <item><c>print()</c>, <c>attributeUpdate()</c>/<c>PrintServiceAttributeListener</c>, <c>getPrinterJob()</c>,
/// <c>PrintUtil</c>, <c>ArchiveEngine</c>, <c>PrinterJob</c>/<c>PrinterUtil</c> (javax.print/java.awt.print) are not
/// ported. <see cref="Print"/> is kept as a signature-only gap so link-compatible callers compile; it throws
/// <see cref="NotSupportedException"/>.</item>
/// <item>The export members <c>createHTML</c>, <c>createCSV</c>, <c>createXML</c>, <c>createDelimitedFile</c>,
/// <c>createPDF</c>, <c>createPDFData</c>, <c>createPS</c>, <c>createXLS</c>/<c>createXLSX</c> and <c>rename</c> are
/// omitted: they live in the unported <c>org.spin.util.ExportFormat*</c>/<c>org.adempiere.pdf.ITextDocument</c> classes
/// and all depend on the layout. <see cref="GetPDF()"/> is kept as a signature-only gap and throws
/// <see cref="NotSupportedException"/>; the <c>getPDF(File)</c> overload is omitted.</item>
/// <item>The static <c>main()</c> test harness is omitted: it boots the unported <c>org.compiere.Adempiere</c>
/// startup/listener and only drives layout/printing, which are the gaps above.</item>
/// </list>
/// </remarks>
public class ReportEngine
{
    /// <summary>Static logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ReportEngine));

    /// <summary>Order = 0.</summary>
    public const int ORDER = 0;

    /// <summary>Shipment = 1.</summary>
    public const int SHIPMENT = 1;

    /// <summary>Invoice = 2.</summary>
    public const int INVOICE = 2;

    /// <summary>Project = 3.</summary>
    public const int PROJECT = 3;

    /// <summary>RfQ = 4.</summary>
    public const int RFQ = 4;

    /// <summary>Remittance = 5.</summary>
    public const int REMITTANCE = 5;

    /// <summary>Check = 6.</summary>
    public const int CHECK = 6;

    /// <summary>Dunning = 7.</summary>
    public const int DUNNING = 7;

    /// <summary>Manufacturing Order = 8.</summary>
    public const int MANUFACTURING_ORDER = 8;

    /// <summary>Distribution Order = 9.</summary>
    public const int DISTRIBUTION_ORDER = 9;

    /// <summary>Payroll Check = 10.</summary>
    public const int HR_CHECK = 10;

    /// <summary>Payroll Remittance = 11.</summary>
    public const int HR_REMITTANCE = 11;

    /// <summary>Movement = 12.</summary>
    public const int MOVEMENT = 12;

    private static readonly string[] DOC_BASETABLES =
    [
        "C_Order", "M_InOut", "C_Invoice", "C_Project",
        "C_RfQResponse",
        "C_PaySelectionCheck", "C_PaySelectionCheck",
        "C_DunningRunEntry", "PP_Order", "DD_Order", "HR_PaySelectionCheck", "HR_PaySelectionCheck", "M_Movement"
    ];

    private static readonly string[] DOC_IDS =
    [
        "C_Order_ID", "M_InOut_ID", "C_Invoice_ID", "C_Project_ID",
        "C_RfQResponse_ID",
        "C_PaySelectionCheck_ID", "C_PaySelectionCheck_ID",
        "C_DunningRunEntry_ID", "PP_Order_ID", "DD_Order_ID", "HR_PaySelectionCheck_ID", "HR_PaySelectionCheck_ID",
        "M_Movement_ID"
    ];

    private static readonly int[] DOC_TABLE_ID =
    [
        X_C_Order.Table_ID, X_M_InOut.Table_ID, X_C_Invoice.Table_ID, X_C_Project.Table_ID,
        X_C_RfQResponse.Table_ID,
        X_C_PaySelectionCheck.Table_ID, X_C_PaySelectionCheck.Table_ID,
        X_C_DunningRunEntry.Table_ID, X_PP_Order.Table_ID, X_DD_Order.Table_ID, X_HR_PaySelectionCheck.Table_ID,
        X_HR_PaySelectionCheck.Table_ID, X_M_Movement.Table_ID
    ];

    /// <summary>Context.</summary>
    protected IDictionary<string, object?> m_ctx;

    /// <summary>Print format.</summary>
    protected MPrintFormat m_printFormat;

    /// <summary>Print info.</summary>
    private PrintInfo m_info;

    /// <summary>Query.</summary>
    protected MQuery? m_query;

    /// <summary>Query data.</summary>
    private PrintData? m_printData;

    /// <summary>Printer.</summary>
    private string m_printerName = Ini.GetProperty("Printer"); // Java Ini.P_PRINTER

    /// <summary>Transaction name.</summary>
    protected string? m_trxName;

    /// <summary>Layout, created on first use (Java <c>m_layout</c>).</summary>
    private LayoutEngine? m_layout;

    /// <summary>Gets the context (Java <c>getCtx()</c>).</summary>
    /// <returns>the context.</returns>
    public IDictionary<string, object?> GetCtx() => m_ctx;

    /// <summary>Where filter.</summary>
    private string? m_whereExtended;

    /// <summary>Window.</summary>
    private int m_windowNo = -1;

    private ProcessInfo? processInfo;

    private bool m_summary;

    // FR [ 237 ]
    private int m_AD_ReportView_ID;

    private string? reportType;

    /// <summary>Creates a report engine.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pf">Print format.</param>
    /// <param name="query">Optional query.</param>
    /// <param name="info">Print info.</param>
    public ReportEngine(IDictionary<string, object?> ctx, MPrintFormat pf, MQuery? query, PrintInfo info)
        : this(ctx, pf, query, info, null)
    {
    }

    /// <summary>Creates a report engine with process info.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pf">Print format.</param>
    /// <param name="query">Optional query.</param>
    /// <param name="pInfo">Process info.</param>
    /// <param name="info">Print info.</param>
    public ReportEngine(IDictionary<string, object?> ctx, MPrintFormat pf, MQuery? query, ProcessInfo pInfo,
        PrintInfo info)
        : this(ctx, pf, query, info, null)
    {
        SetProcessInfo(pInfo);
    }

    /// <summary>Creates a report engine.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pf">Print format.</param>
    /// <param name="query">Optional query.</param>
    /// <param name="info">Print info.</param>
    /// <param name="trxName">Transaction name.</param>
    public ReportEngine(IDictionary<string, object?> ctx, MPrintFormat pf, MQuery? query, PrintInfo info,
        string? trxName)
    {
        if (pf is null)
        {
            throw new ArgumentException("ReportEngine - no PrintFormat");
        }

        Log.Info(pf + " -- " + query);
        m_ctx = ctx;
        //
        m_printFormat = pf;
        m_info = info;
        m_trxName = trxName;
        // FR [ 238 ] Set default summary from print format
        SetSummary(pf.IsSummary == "Y");
        SetQuery(query); // loads Data
    }

    /// <summary>Sets the optional report view.</summary>
    /// <param name="p_AD_ReportView_ID">Report view id.</param>
    public void SetAD_ReportView_ID(int p_AD_ReportView_ID) => m_AD_ReportView_ID = p_AD_ReportView_ID;

    /// <summary>Gets the optional report view.</summary>
    /// <returns>Report view id.</returns>
    public int GetAD_ReportView_ID() => m_AD_ReportView_ID;

    /// <summary>
    /// Sets the print format. If a layout was created, re-create the layout.
    /// </summary>
    /// <param name="pf">Print format.</param>
    /// <remarks>Documented gap: the layout re-creation branch requires the unported <c>LayoutEngine</c>; only the
    /// format assignment is ported.</remarks>
    public void SetPrintFormat(MPrintFormat pf)
    {
        m_printFormat = pf;
    }

    /// <summary>
    /// Sets the query and generates the print data. If a layout was created, re-create the layout.
    /// </summary>
    /// <param name="query">Query.</param>
    /// <remarks>Documented gap: the layout update branch requires the unported <c>LayoutEngine</c>; the data is still
    /// regenerated.</remarks>
    public void SetQuery(MQuery? query)
    {
        m_query = query;
        if (query is null)
        {
            return;
        }

        //
        SetPrintData();
    }

    /// <summary>Gets the query.</summary>
    /// <returns>Query.</returns>
    public MQuery? GetQuery() => m_query;

    /// <summary>
    /// Sets the print data for the format restricted by the query. Nothing set if there is no query.
    /// Sets <c>m_printData</c>.
    /// </summary>
    protected void SetPrintData()
    {
        if (m_query is null)
        {
            return;
        }

        var de = new DataEngine(m_printFormat.GetLanguage(), m_trxName);
        // FR [ 237 ]
        SetPrintData(de.GetPrintData(m_ctx, m_printFormat, m_query, m_summary, GetAD_ReportView_ID()));
    }

    /// <summary>Gets the print data.</summary>
    /// <returns>Print data.</returns>
    public PrintData? GetPrintData() => m_printData;

    /// <summary>Sets the print data.</summary>
    /// <param name="printData">Print data.</param>
    public void SetPrintData(PrintData? printData)
    {
        if (printData is null)
        {
            return;
        }

        m_printData = printData;
    }

    /// <summary>Gets the print format (report) name.</summary>
    /// <returns>Name.</returns>
    /// <remarks>The port returns <c>""</c> when the print-format name is unset; Java returns the PO name, which is
    /// declared non-null but can be <see langword="null"/>.</remarks>
    public string GetName() => m_printFormat.Name ?? "";

    /// <summary>Gets the print format.</summary>
    /// <returns>Print format.</returns>
    public MPrintFormat GetPrintFormat() => m_printFormat;

    /// <summary>Gets the print info.</summary>
    /// <returns>Print info.</returns>
    public PrintInfo GetPrintInfo() => m_info;

    /// <summary>Gets the row count.</summary>
    /// <returns>Row count.</returns>
    public int GetRowCount() => m_printData!.GetRowCount();

    /// <summary>Gets the column count.</summary>
    /// <returns>Column count.</returns>
    public int GetColumnCount() => m_printData!.GetColumnInfo()!.Length;

    /// <summary>
    /// Prints the report.
    /// </summary>
    /// <remarks>
    /// <para>Java archived the document and printed the <c>LayoutEngine</c> pageable through
    /// <c>PrinterJob</c>/<c>PrintUtil</c>. The port renders the same layout to PDF (the in-house writer) and submits it to
    /// the resolved print queue through <see cref="Adempiere.Spin.Util.PrinterUtil"/>, copying it
    /// <see cref="PrintInfo.GetCopies"/> times.</para>
    /// <para><b>Documented gaps</b>: the print dialog (<see cref="PrintInfo.IsWithDialog"/>) has no cross-platform
    /// counterpart and is ignored; the <c>Copies</c>/<c>JobName</c>/<c>JobPriority</c> print attributes are operating-system
    /// spooler details; and <c>ArchiveEngine.archive</c> is a documented gap on that class, so the archive step is skipped
    /// (the PDF is still produced and printed).</para>
    /// </remarks>
    public void Print()
    {
        Log.Info(m_info.ToString());
        var layout = GetLayout();
        var printerName = m_info.GetPrinterName() ?? m_printerName;
        var copies = m_info.IsDocumentCopy() || m_info.GetCopies() < 1 ? 1 : m_info.GetCopies();
        var job = PrinterUtil.GetPrinterJob(printerName);
        if (!job.HasPrinter)
        {
            Log.Warning("Print Service not Found");
            return;
        }

        for (var copy = 1; copy <= copies; copy++)
        {
            if (!job.Print(layout))
            {
                Log.Warning("Could not print copy " + copy + " on " + job.PrinterName);
                return;
            }
        }
    }

    /// <summary>
    /// Creates a PDF file in temporary storage.
    /// </summary>
    /// <returns>PDF file.</returns>
    /// <remarks>Java writes the PDF from the <c>LayoutEngine</c> pageable through <c>ExportFormatPDF</c>; both are ported,
    /// so this member renders the layout with the in-house <see cref="Compiere.Print.Pdf.PdfRender"/> writer.</remarks>
    public FileInfo? GetPDF() => GetPDF(null);

    /// <summary>
    /// Creates a PDF file.
    /// </summary>
    /// <param name="file">target file, or <see langword="null"/> for a temporary one.</param>
    /// <returns>the PDF file, or <see langword="null"/> when nothing was written.</returns>
    public FileInfo? GetPDF(FileInfo? file)
    {
        file ??= new FileInfo(Path.Combine(Path.GetTempPath(), "ReportEngine-" + Guid.NewGuid().ToString("N") + ".pdf"));
        return CreatePDF(file) ? file : null;
    }

    /// <summary>
    /// Creates the PDF file (Java <c>createPDF(File)</c>).
    /// </summary>
    /// <param name="file">target file.</param>
    /// <returns>true when written.</returns>
    public bool CreatePDF(FileInfo? file)
    {
        file ??= new FileInfo(Path.Combine(Path.GetTempPath(), "ReportEngine-" + Guid.NewGuid().ToString("N") + ".pdf"));
        return new ExportFormatPDF(GetCtx(), this).CreatePDF(file);
    }

    /// <summary>
    /// Creates the PDF as a byte array (Java <c>createPDFData()</c>).
    /// </summary>
    /// <returns>PDF bytes.</returns>
    public byte[]? CreatePDFData() => new ExportFormatPDF(GetCtx(), this).GetBytes();

    /// <summary>
    /// Gets the layout, creating it on first use (Java <c>getLayout()</c>).
    /// </summary>
    /// <returns>the layout.</returns>
    public LayoutEngine GetLayout()
    {
        m_layout ??= Layout();
        return m_layout;
    }

    /// <summary>
    /// Creates the layout (Java <c>layout()</c>).
    /// </summary>
    /// <returns>the layout.</returns>
    private LayoutEngine Layout()
    {
        if (m_printFormat is null)
        {
            throw new InvalidOperationException("No print format");
        }

        if (m_printData is null)
        {
            throw new InvalidOperationException("No print data (Delete Print Format and restart)");
        }

        return new LayoutEngine(m_printFormat, m_printData, m_query, m_info, m_trxName);
    }
    /// <summary>Sets the printer (name).</summary>
    /// <param name="printerName">Valid printer name.</param>
    public void SetPrinterName(string? printerName)
    {
        if (printerName is null)
        {
            m_printerName = Ini.GetProperty("Printer"); // Java Ini.P_PRINTER
        }
        else
        {
            m_printerName = printerName;
        }
    }

    /// <summary>Gets the printer (name).</summary>
    /// <returns>Printer name.</returns>
    public string GetPrinterName() => m_printerName;

    /// <summary>
    /// Gets the report engine for a process info.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process info with AD_PInstance_ID.</param>
    /// <returns>Report engine or <see langword="null"/>.</returns>
    public static ReportEngine? Get(IDictionary<string, object?> ctx, ProcessInfo pi)
    {
        var AD_Client_ID = pi.GetAD_Client_ID();
        //
        var AD_Table_ID = 0;
        var AD_ReportView_ID = 0;
        string? tableName = null;
        var whereClause = "";
        var AD_PrintFormat_ID = 0;
        var isForm = false;
        var clientId = -1;

        // Get AD_Table_ID and TableName
        var sql = "SELECT rv.AD_ReportView_ID,rv.WhereClause,"
                  + " t.AD_Table_ID,t.TableName, pf.AD_PrintFormat_ID, pf.IsForm, pf.AD_Client_ID "
                  + "FROM AD_PInstance pi"
                  + " INNER JOIN AD_Process p ON (pi.AD_Process_ID=p.AD_Process_ID)"
                  + " INNER JOIN AD_ReportView rv ON (p.AD_ReportView_ID=rv.AD_ReportView_ID)"
                  + " INNER JOIN AD_Table t ON (rv.AD_Table_ID=t.AD_Table_ID)"
                  + " LEFT OUTER JOIN AD_PrintFormat pf ON (p.AD_ReportView_ID=pf.AD_ReportView_ID AND pf.AD_Client_ID IN (0,?)) "
                  + "WHERE pi.AD_PInstance_ID=? " // #2
                  + "ORDER BY pf.AD_Client_ID DESC, pf.IsDefault DESC"; // own first
        try
        {
            using var statement = DB.PrepareStatement(sql, [AD_Client_ID, pi.GetAD_PInstance_ID()], null);
            using var reader = statement.ExecuteReader();
            // Just get first
            if (reader.Read())
            {
                AD_ReportView_ID = GetInt(reader, 0); // required
                whereClause = GetString(reader, 1) ?? "";

                whereClause = ParseContext(ctx, 0, whereClause, false);
                //
                AD_Table_ID = GetInt(reader, 2);
                tableName = GetString(reader, 3); // required for query
                AD_PrintFormat_ID = GetInt(reader, 4); // required
                isForm = "Y".Equals(GetString(reader, 5)); // required
                clientId = GetInt(reader, 6);
            }
        }
        catch (Exception e1)
        {
            Log.Log(LogLevel.Severe, "(1) - " + sql, e1);
        }

        // Nothing found
        if (AD_ReportView_ID == 0)
        {
            // Check Print format in Report Directly
            sql = "SELECT t.AD_Table_ID,t.TableName, pf.AD_PrintFormat_ID, pf.IsForm "
                  + "FROM AD_PInstance pi"
                  + " INNER JOIN AD_Process p ON (pi.AD_Process_ID=p.AD_Process_ID)"
                  + " INNER JOIN AD_PrintFormat pf ON (p.AD_PrintFormat_ID=pf.AD_PrintFormat_ID)"
                  + " INNER JOIN AD_Table t ON (pf.AD_Table_ID=t.AD_Table_ID) "
                  + "WHERE pi.AD_PInstance_ID=?";
            try
            {
                using var statement = DB.PrepareStatement(sql, [pi.GetAD_PInstance_ID()], null);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    whereClause = "";
                    AD_Table_ID = GetInt(reader, 0);
                    tableName = GetString(reader, 1); // required for query
                    AD_PrintFormat_ID = GetInt(reader, 2); // required
                    isForm = "Y".Equals(GetString(reader, 3)); // required
                    clientId = AD_Client_ID;
                }
            }
            catch (Exception e1)
            {
                Log.Log(LogLevel.Severe, "(2) - " + sql, e1);
            }

            if (AD_PrintFormat_ID == 0)
            {
                Log.Log(LogLevel.Severe, "Report Info NOT found AD_PInstance_ID=" + pi.GetAD_PInstance_ID()
                                                                                  + ",AD_Client_ID=" + AD_Client_ID);
                return null;
            }
        }

        // Create Query from Parameters
        MQuery? query = null;
        var table = MTable.Get(ctx, AD_Table_ID);
        if (isForm && pi.GetRecord_ID() != 0) // Not temporary table - teo_sarca, BF [ 2828886 ]
        {
            var singleKeyTable = table!;
            string columnKey;
            if (singleKeyTable.IsSingleKey())
            {
                columnKey = singleKeyTable.GetKeyColumns()[0];
            }
            else
            {
                columnKey = tableName + "_ID";
            }

            query = MQuery.GetEqualQuery(columnKey, pi.GetRecord_ID());
        }
        else
        {
            // For all, the temp tables and other are validated inside method
            query = MQuery.Get(ctx, pi.GetAD_PInstance_ID(), tableName);
        }

        // Get Print Format
        MPrintFormat? format = null;
        var so = pi.GetSerializableObject();
        if (so is MPrintFormat printFormat)
        {
            format = printFormat;
        }

        if (format is null && AD_PrintFormat_ID != 0)
        {
            // We have a PrintFormat with the correct Client
            if (clientId == AD_Client_ID)
            {
                format = MPrintFormat.Get(ctx, AD_PrintFormat_ID, false);
            }
            else
            {
                format = MPrintFormat.CopyToClient(ctx, AD_PrintFormat_ID, AD_Client_ID);
            }
        }

        if (format is not null && format.GetItemCount() == 0)
        {
            Log.Info("No Items - recreating:  " + format);
            format.Delete(true);
            format = null;
        }

        // Create Format
        if (format is null && AD_ReportView_ID != 0)
        {
            format = MPrintFormat.CreateFromReportView(ctx, AD_ReportView_ID, pi.GetTitle());
        }

        if (format is null)
        {
            return null;
        }

        format.SetTranslationLanguage(format.GetLanguage());
        //
        var info = new PrintInfo(pi);
        info.SetAD_Table_ID(AD_Table_ID);

        if (query is not null)
        {
            query.SetWindowNo(pi.GetWindowNo());
            // Add to static where clause from ReportView
            query.AddRestriction(whereClause);
        }

        // FR [ 295 ]
        var re = new ReportEngine(ctx, format, query, info, pi.GetTransactionName());
        // Set Process Information
        re.SetProcessInfo(pi);
        return re;
    }

    /// <summary>
    /// Gets the document print engine for a document type.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="type">Document type.</param>
    /// <param name="Record_ID">Id.</param>
    /// <returns>Report engine or <see langword="null"/>.</returns>
    public static ReportEngine? Get(IDictionary<string, object?> ctx, int type, int Record_ID)
        => Get(ctx, type, Record_ID, null);

    /// <summary>
    /// Gets the document print engine for a document type.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="type">Document type.</param>
    /// <param name="Record_ID">Id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>Report engine or <see langword="null"/>.</returns>
    public static ReportEngine? Get(IDictionary<string, object?> ctx, int type, int Record_ID, string? trxName)
    {
        if (Record_ID < 1)
        {
            Log.Log(LogLevel.Warning, "No PrintFormat for Record_ID=" + Record_ID
                                                          + ", Type=" + type);
            return null;
        }

        // Order - Print Shipment or Invoice
        if (type == ORDER || type == SHIPMENT)
        {
            var what = GetDocumentWhat(type, Record_ID);
            if (what is not null)
            {
                type = what[0];
                Record_ID = what[1];
            }
        } // Order

        var AD_PrintFormat_ID = 0;
        var C_BPartner_ID = 0;
        string? DocumentNo = null;
        var copies = 1;

        // Language
        var client = MClient.Get(ctx);
        var language = client.GetLanguage();
        // Get Document Info
        string sql;
        if (type == CHECK)
        {
            sql = "SELECT bad.Check_PrintFormat_ID," // 1
                  + "	c.IsMultiLingualDocument,bp.AD_Language,bp.C_BPartner_ID,d.DocumentNo " // 2..5
                  + "FROM C_PaySelectionCheck d"
                  + " INNER JOIN C_PaySelection ps ON (d.C_PaySelection_ID=ps.C_PaySelection_ID)"
                  + " INNER JOIN C_BankAccountDoc bad ON (ps.C_BankAccount_ID=bad.C_BankAccount_ID AND d.PaymentRule=bad.PaymentRule)"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID) "
                  + "WHERE d.C_PaySelectionCheck_ID=?"; // info from BankAccount
        }
        else if (type == HR_CHECK)
        {
            sql = "SELECT bad.Check_PrintFormat_ID," // 1
                  + "	c.IsMultiLingualDocument,bp.AD_Language,bp.C_BPartner_ID,d.DocumentNo " // 2..5
                  + "FROM HR_PaySelectionCheck d"
                  + " INNER JOIN HR_PaySelection ps ON (d.HR_PaySelection_ID=ps.HR_PaySelection_ID)"
                  + " INNER JOIN C_BankAccountDoc bad ON (ps.C_BankAccount_ID=bad.C_BankAccount_ID AND d.PaymentRule=bad.PaymentRule)"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID) "
                  + "WHERE d.HR_PaySelectionCheck_ID=?"; // info from BankAccount
        }
        else if (type == DUNNING)
        {
            sql = "SELECT dl.Dunning_PrintFormat_ID,"
                  + " c.IsMultiLingualDocument,bp.AD_Language,bp.C_BPartner_ID,dr.DunningDate "
                  + "FROM C_DunningRunEntry d"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID)"
                  + " INNER JOIN C_DunningRun dr ON (d.C_DunningRun_ID=dr.C_DunningRun_ID)"
                  + " INNER JOIN C_DunningLevel dl ON (dl.C_DunningLevel_ID=d.C_DunningLevel_ID) "
                  + "WHERE d.C_DunningRunEntry_ID=?"; // info from Dunning
        }
        else if (type == REMITTANCE)
        {
            sql = "SELECT pf.Remittance_PrintFormat_ID,"
                  + " c.IsMultiLingualDocument,bp.AD_Language,bp.C_BPartner_ID,d.DocumentNo "
                  + "FROM C_PaySelectionCheck d"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN AD_PrintForm pf ON (c.AD_Client_ID=pf.AD_Client_ID)"
                  + " INNER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID) "
                  + "WHERE d.C_PaySelectionCheck_ID=?" // info from PrintForm
                  + " AND pf.AD_Org_ID IN (0,d.AD_Org_ID) ORDER BY pf.AD_Org_ID DESC";
        }
        else if (type == HR_REMITTANCE)
        {
            sql = "SELECT pf.Remittance_PrintFormat_ID,"
                  + " c.IsMultiLingualDocument,bp.AD_Language,bp.C_BPartner_ID,d.DocumentNo "
                  + "FROM HR_PaySelectionCheck d"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN AD_PrintForm pf ON (c.AD_Client_ID=pf.AD_Client_ID)"
                  + " INNER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID) "
                  + "WHERE d.HR_PaySelectionCheck_ID=?" // info from PrintForm
                  + " AND pf.AD_Org_ID IN (0,d.AD_Org_ID) ORDER BY pf.AD_Org_ID DESC";
        }
        else if (type == PROJECT)
        {
            sql = "SELECT pf.Project_PrintFormat_ID,"
                  + " c.IsMultiLingualDocument,bp.AD_Language,bp.C_BPartner_ID,d.Value "
                  + "FROM C_Project d"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN AD_PrintForm pf ON (c.AD_Client_ID=pf.AD_Client_ID)"
                  + " LEFT OUTER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID) "
                  + "WHERE d.C_Project_ID=?" // info from PrintForm
                  + " AND pf.AD_Org_ID IN (0,d.AD_Org_ID) ORDER BY pf.AD_Org_ID DESC";
        }
        else if (type == MANUFACTURING_ORDER)
        {
            sql = "SELECT pf.Manuf_Order_PrintFormat_ID,"
                  + " c.IsMultiLingualDocument,bp.AD_Language, 0 , d.DocumentNo "
                  + "FROM PP_Order d"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " LEFT OUTER JOIN AD_User u ON (u.AD_User_ID=d.Planner_ID)"
                  + " LEFT OUTER JOIN C_BPartner bp ON (u.C_BPartner_ID=bp.C_BPartner_ID) "
                  + " INNER JOIN AD_PrintForm pf ON (c.AD_Client_ID=pf.AD_Client_ID)"
                  + "WHERE d.PP_Order_ID=?" // info from PrintForm
                  + " AND pf.AD_Org_ID IN (0,d.AD_Org_ID) ORDER BY pf.AD_Org_ID DESC";
        }
        else if (type == DISTRIBUTION_ORDER)
        {
            sql = "SELECT pf.Distrib_Order_PrintFormat_ID,"
                  + " c.IsMultiLingualDocument,bp.AD_Language, bp.C_BPartner_ID , d.DocumentNo "
                  + "FROM DD_Order d"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN AD_PrintForm pf ON (c.AD_Client_ID=pf.AD_Client_ID)"
                  + " LEFT OUTER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID) "
                  + "WHERE d.DD_Order_ID=?" // info from PrintForm
                  + " AND pf.AD_Org_ID IN (0,d.AD_Org_ID) ORDER BY pf.AD_Org_ID DESC";
        }
        else if (type == RFQ)
        {
            sql = "SELECT COALESCE(t.AD_PrintFormat_ID, pf.AD_PrintFormat_ID),"
                  + " c.IsMultiLingualDocument,bp.AD_Language,bp.C_BPartner_ID,rr.Name "
                  + "FROM C_RfQResponse rr"
                  + " INNER JOIN C_RfQ r ON (rr.C_RfQ_ID=r.C_RfQ_ID)"
                  + " INNER JOIN C_RfQ_Topic t ON (r.C_RfQ_Topic_ID=t.C_RfQ_Topic_ID)"
                  + " INNER JOIN AD_Client c ON (rr.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN C_BPartner bp ON (rr.C_BPartner_ID=bp.C_BPartner_ID),"
                  + " AD_PrintFormat pf "
                  + "WHERE pf.AD_Client_ID IN (0,rr.AD_Client_ID)"
                  + " AND pf.AD_Table_ID=725 AND pf.IsTableBased='N'" // from RfQ PrintFormat
                  + " AND rr.C_RfQResponse_ID=? " // Info from RfQTopic
                  + "ORDER BY t.AD_PrintFormat_ID, pf.AD_Client_ID DESC, pf.AD_Org_ID DESC";
        }
        // Fix [2574162] Priority to choose invoice print format not working
        else if (type == ORDER || type == INVOICE)
        {
            sql = "SELECT pf.Order_PrintFormat_ID,pf.Shipment_PrintFormat_ID," // 1..2
                  // Prio: 1. BPartner 2. DocType, 3. PrintFormat (Org)	// see InvoicePrint
                  + " COALESCE (bp.Invoice_PrintFormat_ID,dt.AD_PrintFormat_ID,pf.Invoice_PrintFormat_ID)," // 3
                  + " pf.Project_PrintFormat_ID, pf.Remittance_PrintFormat_ID," // 4..5
                  + " c.IsMultiLingualDocument, bp.AD_Language," // 6..7
                  + " COALESCE(dt.DocumentCopies,0)+COALESCE(bp.DocumentCopies,1), " // 8
                  + " dt.AD_PrintFormat_ID,bp.C_BPartner_ID,d.DocumentNo " // 9..11
                  + "FROM " + DOC_BASETABLES[type] + " d"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN AD_PrintForm pf ON (c.AD_Client_ID=pf.AD_Client_ID)"
                  + " INNER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID)"
                  + " LEFT OUTER JOIN C_DocType dt ON ((d.C_DocType_ID>0 AND d.C_DocType_ID=dt.C_DocType_ID) OR (d.C_DocType_ID=0 AND d.C_DocTypeTarget_ID=dt.C_DocType_ID)) "
                  + "WHERE d." + DOC_IDS[type] + "=?" // info from PrintForm
                  + " AND pf.AD_Org_ID IN (0,d.AD_Org_ID) "
                  + "ORDER BY pf.AD_Org_ID DESC";
        }
        else // Get PrintFormat from Org or 0 of document client
        {
            sql = "SELECT pf.Order_PrintFormat_ID,pf.Shipment_PrintFormat_ID," // 1..2
                  // Prio: 1. BPartner 2. DocType, 3. PrintFormat (Org)	// see InvoicePrint
                  + " COALESCE (bp.Invoice_PrintFormat_ID,dt.AD_PrintFormat_ID,pf.Invoice_PrintFormat_ID)," // 3
                  + " pf.Project_PrintFormat_ID, pf.Remittance_PrintFormat_ID," // 4..5
                  + " c.IsMultiLingualDocument, bp.AD_Language," // 6..7
                  + " COALESCE(dt.DocumentCopies,0)+COALESCE(bp.DocumentCopies,1), " // 8
                  + " dt.AD_PrintFormat_ID,bp.C_BPartner_ID,d.DocumentNo, " // 9..11
                  + " pf.Manuf_Order_PrintFormat_ID, pf.Distrib_Order_PrintFormat_ID " // 12..13
                  + "FROM " + DOC_BASETABLES[type] + " d"
                  + " INNER JOIN AD_Client c ON (d.AD_Client_ID=c.AD_Client_ID)"
                  + " INNER JOIN AD_PrintForm pf ON (c.AD_Client_ID=pf.AD_Client_ID)"
                  + " INNER JOIN C_BPartner bp ON (d.C_BPartner_ID=bp.C_BPartner_ID)"
                  + " LEFT OUTER JOIN C_DocType dt ON (d.C_DocType_ID=dt.C_DocType_ID) "
                  + "WHERE d." + DOC_IDS[type] + "=?" // info from PrintForm
                  + " AND pf.AD_Org_ID IN (0,d.AD_Org_ID) "
                  + "ORDER BY pf.AD_Org_ID DESC";
        }

        //
        try
        {
            using var statement = DB.PrepareStatement(sql, [Record_ID], trxName);
            using var reader = statement.ExecuteReader();
            if (reader.Read()) // first record only
            {
                if (type == CHECK || type == HR_CHECK || type == DUNNING || type == REMITTANCE
                    || type == HR_REMITTANCE
                    || type == PROJECT || type == RFQ || type == MANUFACTURING_ORDER
                    || type == DISTRIBUTION_ORDER)
                {
                    AD_PrintFormat_ID = GetInt(reader, 0);
                    copies = 1;
                    // Set Language when enabled
                    var AD_Language = GetString(reader, 2);
                    if (AD_Language is not null) // && "Y".equals(rs.getString(2)))	// IsMultiLingualDocument
                    {
                        language = Language.GetLanguage(AD_Language);
                    }

                    C_BPartner_ID = GetInt(reader, 3);
                    if (type == DUNNING)
                    {
                        var ts = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4);
                        DocumentNo = ts?.ToString("yyyy-MM-dd HH:mm:ss.f", CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        DocumentNo = GetString(reader, 4);
                    }
                }
                else
                {
                    // Set PrintFormat
                    AD_PrintFormat_ID = GetInt(reader, type);
                    if (type != INVOICE && GetInt(reader, 8) != 0) // C_DocType.AD_PrintFormat_ID
                    {
                        AD_PrintFormat_ID = GetInt(reader, 8);
                    }

                    copies = GetInt(reader, 7);
                    // Set Language when enabled
                    var AD_Language = GetString(reader, 6);
                    if (AD_Language is not null) // && "Y".equals(rs.getString(6)))	// IsMultiLingualDocument
                    {
                        language = Language.GetLanguage(AD_Language);
                    }

                    C_BPartner_ID = GetInt(reader, 9);
                    DocumentNo = GetString(reader, 10);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "Record_ID=" + Record_ID + ", SQL=" + sql, e);
        }

        if (AD_PrintFormat_ID == 0)
        {
            Log.Log(LogLevel.Severe, "No PrintFormat found for Type=" + type + ", Record_ID=" + Record_ID);
            return null;
        }

        // Get Format & Data
        var format = MPrintFormat.Get(ctx, AD_PrintFormat_ID, false)!;
        format.SetLanguage(language); // BP Language if Multi-Lingual
        format.SetTranslationLanguage(language);
        // query
        var query = new MQuery(format.AD_Table_ID);
        query.AddRestriction(DOC_IDS[type], MQuery.EQUAL, Record_ID);
        //
        if (string.IsNullOrEmpty(DocumentNo))
        {
            DocumentNo = "DocPrint";
        }

        var info = new PrintInfo(
            DocumentNo,
            DOC_TABLE_ID[type],
            Record_ID,
            C_BPartner_ID);
        info.SetCopies(copies);
        info.SetDocumentCopy(false); // true prints "Copy" on second
        info.SetPrinterName(format.PrinterName);

        // Engine
        var re = new ReportEngine(ctx, format, query, info, trxName);
        return re;
    }

    /// <summary>
    /// Determines what order document to print.
    /// </summary>
    /// <param name="type">Document type.</param>
    /// <param name="Record_ID">Id.</param>
    /// <returns>Array with [printWhat, ID], or <see langword="null"/> on error.</returns>
    private static int[]? GetDocumentWhat(int type, int Record_ID)
    {
        var what = new int[2];
        if (type == ORDER)
        {
            what[0] = ORDER;
            what[1] = Record_ID;
            //
            var sql = "SELECT dt.DocSubTypeSO, dt.PrintDocument "
                      + "FROM C_DocType dt, C_Order o "
                      + "WHERE o.C_DocType_ID=dt.C_DocType_ID"
                      + " AND o.C_Order_ID=?";
            string? DocSubTypeSO = null;
            string? printDocument = null;
            try
            {
                using (var statement = DB.PrepareStatement(sql, [Record_ID], null))
                using (var reader = statement.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        DocSubTypeSO = GetString(reader, 0);
                        printDocument = GetString(reader, 1);
                    }
                }

                // @Trifon - Order is not completed(C_DoctType_ID=0) then try with C_DocTypeTarget_ID
                // [ 2819637 ] Wrong print format on non completed order
                if (string.IsNullOrEmpty(DocSubTypeSO))
                {
                    sql = "SELECT dt.DocSubTypeSO, dt.PrintDocument "
                          + "FROM C_DocType dt, C_Order o "
                          + "WHERE o.C_DocTypeTarget_ID=dt.C_DocType_ID"
                          + " AND o.C_Order_ID=?";
                    using var statement = DB.PrepareStatement(sql, [Record_ID], null);
                    using var reader = statement.ExecuteReader();
                    if (reader.Read())
                    {
                        DocSubTypeSO = GetString(reader, 0);
                        printDocument = GetString(reader, 1);
                    }
                }
            }
            catch (Exception e1)
            {
                Log.Log(LogLevel.Severe, "(1) - " + sql, e1);
                return null; // error
            }

            DocSubTypeSO ??= "";

            if ("0".Equals(printDocument))
            {
                what[0] = ORDER;
            }
            else if ("1".Equals(printDocument))
            {
                what[0] = SHIPMENT;
            }
            else if ("2".Equals(printDocument))
            {
                what[0] = INVOICE;
            }
            // WalkIn Receipt, WalkIn Invoice,
            else if (DocSubTypeSO == "WR" || DocSubTypeSO == "WI")
            {
                what[0] = INVOICE;
            }
            // WalkIn Pickup,
            else if (DocSubTypeSO == "WP")
            {
                what[0] = SHIPMENT;
            }
            // Offer Binding, Offer Nonbinding, Standard Order
            else
            {
                return what;
            }

            // Get Record_ID of Invoice/Receipt
            if (what[0] == INVOICE)
            {
                sql = "SELECT C_Invoice_ID REC FROM C_Invoice WHERE C_Order_ID=?" // 1
                      + " ORDER BY C_Invoice_ID DESC";
            }
            else
            {
                sql = "SELECT M_InOut_ID REC FROM M_InOut WHERE C_Order_ID=?" // 1
                      + " ORDER BY M_InOut_ID DESC";
            }

            try
            {
                using var statement = DB.PrepareStatement(sql, [Record_ID], null);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    what[1] = GetInt(reader, 0);
                }
                else // No Document Found
                {
                    what[0] = ORDER;
                }
            }
            catch (Exception e2)
            {
                Log.Log(LogLevel.Severe, "(2) - " + sql, e2);
                return null;
            }

            Log.Fine("Order => " + what[0] + " ID=" + what[1]);
        }
        else if (type == SHIPMENT)
        {
            what[0] = SHIPMENT;
            what[1] = Record_ID;
            //
            var sql = "SELECT dt.PrintDocument "
                      + "FROM C_DocType dt, M_InOut io "
                      + "WHERE io.C_DocType_ID=dt.C_DocType_ID"
                      + " AND io.M_InOut_ID=?";
            string? printDocument = null;
            try
            {
                using var statement = DB.PrepareStatement(sql, [Record_ID], null);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    printDocument = GetString(reader, 0);
                }
            }
            catch (Exception e1)
            {
                Log.Log(LogLevel.Severe, "(1) - " + sql, e1);
                return null; // error
            }

            // Java's local DocSubTypeSO is never assigned in this branch; its null check is dead and is omitted.
            if ("0".Equals(printDocument))
            {
                what[0] = ORDER;
            }
            else if ("2".Equals(printDocument))
            {
                what[0] = INVOICE;
            }
            else
            {
                return what;
            }

            // Get Record_ID of Invoice/Receipt
            if (what[0] == ORDER)
            {
                sql = "SELECT C_Order_ID REC FROM M_InOut WHERE M_InOut_ID=?" // 1
                      + " ORDER BY C_Order_ID DESC";
            }
            else
            {
                sql = "SELECT C_Invoice_ID REC FROM M_InOut WHERE M_InOut_ID=?" // 1
                      + " ORDER BY M_InOut_ID DESC";
            }

            try
            {
                using var statement = DB.PrepareStatement(sql, [Record_ID], null);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                    {
                        what[1] = GetInt(reader, 0);
                    }
                    else
                    {
                        what[0] = SHIPMENT;
                        what[1] = Record_ID;
                    }
                }
            }
            catch (Exception e2)
            {
                Log.Log(LogLevel.Severe, "(2) - " + sql, e2);
                return null;
            }

            Log.Fine("InOut => " + what[0] + " ID=" + what[1]);
        }

        return what;
    }

    /// <summary>
    /// Print confirm. Update Date Printed.
    /// </summary>
    /// <param name="type">Document type.</param>
    /// <param name="Record_ID">Record id.</param>
    /// <param name="trxName">Transaction name.</param>
    public static void PrintConfirm(int type, int Record_ID, string? trxName)
    {
        var sql = new StringBuilder();
        if (type == ORDER || type == SHIPMENT || type == INVOICE)
        {
            sql.Append("UPDATE ").Append(DOC_BASETABLES[type])
                .Append(" SET DatePrinted=SysDate, IsPrinted='Y' WHERE ")
                .Append(DOC_IDS[type]).Append('=').Append(Record_ID);
        }

        //
        if (sql.Length > 0)
        {
            var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName);
            if (no != 1)
            {
                Log.Log(LogLevel.Severe, "Updated records=" + no + " - should be just one");
            }
        }
    }

    /// <summary>Sets the extended where filter.</summary>
    /// <param name="whereExtended">Where filter.</param>
    public void SetWhereExtended(string? whereExtended) => m_whereExtended = whereExtended;

    /// <summary>Gets the extended where filter.</summary>
    /// <returns>Where filter.</returns>
    public string? GetWhereExtended() => m_whereExtended;

    /// <summary>
    /// Saves the window number of the report to parse the context.
    /// </summary>
    /// <param name="windowNo">Window number.</param>
    /// <remarks>Documented gap: the layout window-number update requires the unported <c>LayoutEngine</c>; only the
    /// field is ported.</remarks>
    public void SetWindowNo(int windowNo)
    {
        m_windowNo = windowNo;
    }

    /// <summary>Gets the window number.</summary>
    /// <returns>Window number.</returns>
    public int GetWindowNo() => m_windowNo;

    /// <summary>Sets the summary flag.</summary>
    /// <param name="summary">Summary flag.</param>
    public void SetSummary(bool summary) => m_summary = summary;

    /// <summary>Sets the report type.</summary>
    /// <param name="type">Report type.</param>
    public void SetReportType(string? type) => reportType = type;

    /// <summary>Gets the report type.</summary>
    /// <returns>Report type.</returns>
    public string? GetReportType() => reportType;

    /// <summary>Sets the process info.</summary>
    /// <param name="processInfo">Process info.</param>
    public void SetProcessInfo(ProcessInfo? processInfo) => this.processInfo = processInfo;

    /// <summary>Gets the process info.</summary>
    /// <returns>Process info.</returns>
    public ProcessInfo? GetProcessInfo() => processInfo;

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c>: a
    /// behaviour-verbatim copy of the helper used by <c>MLookupFactory</c> (Java's overload with
    /// <c>ignoreUnparsable = false</c>, the only variant this class uses), built on the ported <c>Env.GetContext</c>
    /// overloads. Delete it once <c>Env.ParseContext</c> is ported.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Number of the window (0 for the global context).</param>
    /// <param name="value">String to be parsed.</param>
    /// <param name="onlyWindow">When <see langword="true"/>, no defaults are used.</param>
    /// <returns>The parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        // jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            // odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                Log.Severe("No second tag: " + inStr);
                return ""; // no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; // token not found (Java's ignoreUnparsable = false)
            }

            outStr.Append(ctxInfo); // replace context with Context
            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }

    private static string? GetString(System.Data.Common.DbDataReader reader, int index)
        => reader.IsDBNull(index) ? null : Convert.ToString(reader.GetValue(index), CultureInfo.InvariantCulture);

    private static int GetInt(System.Data.Common.DbDataReader reader, int index)
        => reader.IsDBNull(index) ? 0 : Convert.ToInt32(reader.GetValue(index), CultureInfo.InvariantCulture);
}
