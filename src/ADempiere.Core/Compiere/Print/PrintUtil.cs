using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Print Utilities.
/// Port of <c>org.compiere.print.PrintUtil</c>.
/// </summary>
/// <remarks>
/// This class is the Java print-service layer: almost every member returns or accepts <c>javax.print</c> /
/// <c>java.awt.print</c> types, which .NET does not have, so those members are omitted rather than invented.
/// Kept: the pure priority calculation and <see cref="SetupPrintForm"/> (print-form/format creation).
/// <para>Omitted members (each needs an unported type):</para>
/// <list type="bullet">
/// <item><c>s_prats</c> (default <c>HashPrintRequestAttributeSet</c>) and <c>getDefaultPrintRequestAttributes()</c>:
/// <c>PrintRequestAttributeSet</c> has no counterpart.</item>
/// <item><c>getDefaultFlavor()</c>: <c>javax.print.DocFlavor</c> is not ported.</item>
/// <item><c>getPrintServices()</c> / <c>getDefaultPrintService()</c>: <c>PrintService</c> and
/// <c>PrintServiceLookup</c> are not ported.</item>
/// <item><c>print(Pageable, String, String, int, boolean)</c>, <c>print(Pageable, PrintRequestAttributeSet)</c> and
/// <c>print(PrinterJob, PrintRequestAttributeSet, boolean, boolean)</c>: <c>java.awt.print.Pageable</c>,
/// <c>PrinterJob</c>, <c>javax.print.attribute.*</c>, and <c>org.spin.util.PrinterUtil</c> are not ported (the
/// asynchronous print thread is therefore not reproduced).</item>
/// <item><c>dump(PrinterJob)</c>, <c>dump(PrintServiceAttributeSet)</c>, <c>dump(PrintRequestAttributeSet)</c>,
/// <c>dump(DocFlavor, String)</c> and <c>dump(DocFlavor)</c>: debug helpers over those same unported types (the last two
/// also open <c>javax.swing</c> dialogs).</item>
/// <item><c>testPS()</c>, <c>testSPS()</c> and <c>main(String[])</c>: developer test harnesses that use the AWT print
/// API and <c>Adempiere.startupClient</c>.</item>
/// </list>
/// <para>Substitutions: <c>getJobPriority</c> returns <c>javax.print.attribute.standard.JobPriority</c> in Java; the
/// port returns the same 1-100 <see cref="int"/> priority value. <c>java.util.logging.Level</c> →
/// <see cref="LogLevel"/>. <c>CLogMgt.enable(boolean)</c> has no counterpart here, so
/// <see cref="SetupPrintForm"/> saves the level with <see cref="CLogMgt.GetLevel"/>, switches it off and restores it,
/// which is what Java's <c>enable(false)</c>/<c>enable(true)</c> pair does.</para>
/// </remarks>
public class PrintUtil
{
    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(PrintUtil));

    /// <summary>
    /// Get Job Priority based on pages printed.
    /// The more pages, the lower the priority.
    /// </summary>
    /// <param name="pages">number of pages.</param>
    /// <param name="copies">number of copies.</param>
    /// <param name="withDialog">dialog gets lower priority than direct print.</param>
    /// <returns>Job Priority (Java returns a <c>JobPriority</c> attribute with this value).</returns>
    public static int GetJobPriority(int pages, int copies, bool withDialog)
    {
        //	Set priority (the more pages, the lower the priority)
        var priority = copies * pages;
        if (withDialog)				//	 prefer direct print
        {
            priority *= 2;
        }

        priority = 100 - priority;	//	convert to 1-100 supported range
        if (priority < 10)
        {
            priority = 10;
        }
        else if (priority > 100)
        {
            priority = 100;
        }

        return priority;
    }   //	getJobPriority

    /// <summary>
    /// Create Print Form &amp; Print Formats for a new Client.
    /// - Order, Invoice, etc.
    /// Called from VSetup.
    /// </summary>
    /// <param name="AD_Client_ID">new Client.</param>
    public static void SetupPrintForm(int AD_Client_ID)
    {
        log.Config("AD_Client_ID=" + AD_Client_ID);
        var ctx = Env.GetCtx();
        //	Java: CLogMgt.enable(false) ... CLogMgt.enable(true)
        var savedLevel = CLogMgt.GetLevel();
        CLogMgt.SetLevel(LogLevel.Off);
        //
        //	Order Template
        var Order_PrintFormat_ID = MPrintFormat.CopyToClient(ctx, 100, AD_Client_ID).GetID();

        //	Invoice
        var Invoice_PrintFormat_ID = MPrintFormat.CopyToClient(ctx, 102, AD_Client_ID).GetID();

        //	Shipment
        var Shipment_PrintFormat_ID = MPrintFormat.CopyToClient(ctx, 104, AD_Client_ID).GetID();

        //	Check (Java keeps the copied id in an unused local; the copy side effect is kept, the local is not)
        MPrintFormat.CopyToClient(ctx, 106, AD_Client_ID);

        //	Remittance
        var Remittance_PrintFormat_ID = MPrintFormat.CopyToClient(ctx, 108, AD_Client_ID).GetID();

        //	TODO: MPrintForm
        //	MPrintForm form = new MPrintForm();
        var AD_PrintForm_ID = DB.GetNextID(AD_Client_ID, "AD_PrintForm", null);
        var sql = "INSERT INTO AD_PrintForm(AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,AD_PrintForm_ID,"
                  + "Name,Order_PrintFormat_ID,Invoice_PrintFormat_ID,Remittance_PrintFormat_ID,Shipment_PrintFormat_ID)"
                  //
                  + " VALUES (" + AD_Client_ID + ",0,'Y',SysDate,0,SysDate,0," + AD_PrintForm_ID + ","
                  + "'" + Msg.Translate(ctx, "Standard") + "',"
                  + Order_PrintFormat_ID + "," + Invoice_PrintFormat_ID + ","
                  + Remittance_PrintFormat_ID + "," + Shipment_PrintFormat_ID + ")";
        var no = DB.ExecuteUpdate(sql, null);
        if (no != 1)
        {
            log.Log(LogLevel.Severe, "PrintForm NOT inserted");
        }
        //
        CLogMgt.SetLevel(savedLevel);
    }   //	createDocuments
}   //  PrintUtil
