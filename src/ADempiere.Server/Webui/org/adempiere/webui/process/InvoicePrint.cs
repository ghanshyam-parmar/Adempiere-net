using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Spin.Queue.Notification;
using Adempiere.Spin.Queue.Util;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Support;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using org.zkoss.zk.ui.util;

namespace org.adempiere.webui.process;

/// <summary>
/// Port of <c>org.adempiere.webui.process.InvoicePrint</c> (Java 364 lines): prints invoices on paper or sends PDFs by
/// e-mail. It reads the selection parameters (DateInvoiced range, EMailPDF flag, R_MailText_ID, C_BPartner_ID,
/// C_Invoice_ID, DocumentNo range), loads the optional mail template, validates the selection, queries the SO invoices
/// with their print format/copies/user/document no/partner, renders each invoice's PDF via <see cref="ReportEngine"/>
/// (e-mail branch: sends the mail text + PDF to the notification queue), marks each invoice printed, then shows a single
/// PDF or the merged PDFs in a <see cref="SimplePDFViewer"/> window.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <c>string</c>/<c>object?</c>;
/// <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>PreparedStatement</c>/<c>ResultSet</c> → the ported <see cref="SqlStatement"/> /
/// <see cref="System.Data.Common.DbDataReader"/> read with <see cref="JdbcRead.GetInt"/> /
/// <see cref="JdbcRead.GetString"/>; <c>java.io.File</c>/<c>FileInputStream</c> → <see cref="FileInfo"/> /
/// <see cref="FileStream"/>; <c>File.createTempFile</c> → a unique temp file path.</item>
/// <item><c>AdempiereUserError</c> is not a separate ported type: the failures are thrown as
/// <see cref="AdempiereException"/> with the same message (the substitution used by the ported processes).</item>
/// <item><c>MPrintFormat.get</c> → <see cref="MPrintFormat.Get"/> (nullable; Java dereferences, so the port keeps the
/// same failure point with <c>!</c>); <c>getPDF(File)</c> → <see cref="ReportEngine.GetPDF(FileInfo?)"/>.</item>
/// <item><c>QueueLoader.getInstance().getQueueManager(DefaultNotifier.QUEUETYPE_DefaultNotifier)</c> → the ported
/// <see cref="QueueLoader.GetInstance"/> / <see cref="QueueLoader.GetQueueManager(string)"/> cast to
/// <see cref="DefaultNotifier"/>; the fluent chain is unchanged.</item>
/// <item><c>MClient.getDocumentDir()</c> → the generated <see cref="MClient.DocumentDir"/> property (via the ported
/// <c>AD_Client</c> row); <c>MUser.get_ID()</c> → <see cref="PO.GetID"/>, <c>getEMail()</c> → <see cref="MUser.EMail"/>.
/// </item>
/// <item><c>DB.close(rs, pstmt)</c> → <c>using</c> declarations; <c>DB.executeUpdateEx</c> →
/// <see cref="DB.ExecuteUpdateEx(string, string?, int)"/>; <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(Compiere.Util.LogLevel, string, Exception)"/>.</item>
/// <item><c>Clients.showBusy(null, false)</c> → the ported <see cref="Clients.showBusy"/> stand-in (records the request;
/// the ZK page effect is not ported).</item>
/// <item><c>SessionManager.getAppDesktop().showWindow(win, "center")</c> → the ported
/// <see cref="SessionManager.getAppDesktop"/> / <see cref="IDesktop.showWindow(object?, string?)"/>.</item>
/// <item>The malformed SQL text of the Java string concatenations (missing whitespace before <c>FROM</c>/<c>COALESCE</c>
/// and the missing <c>AND</c> before <c>i.DocStatus</c>) is reproduced verbatim, as in the sibling Core
/// <c>Compiere.Process.InvoicePrint</c> port.</item>
/// </list>
/// </remarks>
public class InvoicePrint : SvrProcess
{
    /// <summary>Mail PDF.</summary>
    private bool p_EMailPDF;

    /// <summary>Mail Template.</summary>
    private int p_R_MailText_ID;

    private DateTime? m_dateInvoiced_From;

    private DateTime? m_dateInvoiced_To;

    private int m_C_BPartner_ID;

    private int m_C_Invoice_ID;

    private string? m_DocumentNo_From;

    private string? m_DocumentNo_To;

    /// <inheritdoc />
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() == null)
            {
                //  Java: empty statement for a null parameter
                continue;
            }
            else if (name == "DateInvoiced")
            {
                m_dateInvoiced_From = para[i].GetParameterAsTimestamp();
                m_dateInvoiced_To = para[i].GetParameterToAsTimestamp();
            }
            else if (name == "EMailPDF")
            {
                p_EMailPDF = "Y".Equals(para[i].GetParameter());
            }
            else if (name == "R_MailText_ID")
            {
                p_R_MailText_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_BPartner_ID")
            {
                m_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_Invoice_ID")
            {
                m_C_Invoice_ID = para[i].GetParameterAsInt();
            }
            else if (name == "DocumentNo")
            {
                m_DocumentNo_From = (string?)para[i].GetParameter();
                m_DocumentNo_To = para[i].GetParameterToAsString();
            }
            else
            {
                log.Log(Compiere.Util.LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        if (m_DocumentNo_From != null && m_DocumentNo_From.Length == 0)
        {
            m_DocumentNo_From = null;
        }

        if (m_DocumentNo_To != null && m_DocumentNo_To.Length == 0)
        {
            m_DocumentNo_To = null;
        }
    }  //  prepare

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //  Need to have Template
        if (p_EMailPDF && p_R_MailText_ID == 0)
        {
            throw new AdempiereException("@NotFound@: @R_MailText_ID@");
        }

        log.Info("C_BPartner_ID=" + m_C_BPartner_ID
            + ", C_Invoice_ID=" + m_C_Invoice_ID
            + ", EmailPDF=" + p_EMailPDF + ",R_MailText_ID=" + p_R_MailText_ID
            + ", DateInvoiced=" + m_dateInvoiced_From + "-" + m_dateInvoiced_To
            + ", DocumentNo=" + m_DocumentNo_From + "-" + m_DocumentNo_To);

        MMailText? mText = null;
        if (p_R_MailText_ID != 0)
        {
            mText = new MMailText(GetCtx(), p_R_MailText_ID, Get_TrxName());
            if (mText.GetID() != p_R_MailText_ID)
            {
                throw new AdempiereException("@NotFound@: @R_MailText_ID@ - " + p_R_MailText_ID);
            }
        }

        //  Too broad selection
        if (m_C_BPartner_ID == 0 && m_C_Invoice_ID == 0 && m_dateInvoiced_From == null && m_dateInvoiced_To == null
            && m_DocumentNo_From == null && m_DocumentNo_To == null)
        {
            throw new AdempiereException("@RestrictSelection@");
        }

        MClient client = MClient.Get(GetCtx());

        //  Get Info
        var sql = new StringBuilder(
            "SELECT i.C_Invoice_ID,bp.AD_Language,c.IsMultiLingualDocument,"        //  1..3
            //  Prio: 1. BPartner 2. DocType, 3. PrintFormat (Org)	//	see ReportCtl+MInvoice
            + " COALESCE(bp.Invoice_PrintFormat_ID, dt.AD_PrintFormat_ID, pf.Invoice_PrintFormat_ID),"    //  4
            + " dt.DocumentCopies+bp.DocumentCopies,"                               //  5
            + " bpc.AD_User_ID, i.DocumentNo,"                                      //  6..7
            + " bp.C_BPartner_ID "                                                  //  8
            + "FROM C_Invoice i"
            + " INNER JOIN C_BPartner bp ON (i.C_BPartner_ID=bp.C_BPartner_ID)"
            + " LEFT OUTER JOIN AD_User bpc ON (i.AD_User_ID=bpc.AD_User_ID)"
            + " INNER JOIN AD_Client c ON (i.AD_Client_ID=c.AD_Client_ID)"
            + " INNER JOIN AD_PrintForm pf ON (i.AD_Client_ID=pf.AD_Client_ID)"
            + " INNER JOIN C_DocType dt ON (i.C_DocType_ID=dt.C_DocType_ID)"
            + " WHERE i.AD_Client_ID=? AND i.AD_Org_ID=? AND i.isSOTrx='Y' AND "
            + "       pf.AD_Org_ID IN (0,i.AD_Org_ID) AND ");   //  more them 1 PF
        var needAnd = false;
        if (m_C_Invoice_ID != 0)
        {
            sql.Append("i.C_Invoice_ID=").Append(m_C_Invoice_ID);
        }
        else
        {
            if (m_C_BPartner_ID != 0)
            {
                sql.Append("i.C_BPartner_ID=").Append(m_C_BPartner_ID);
                needAnd = true;
            }

            if (m_dateInvoiced_From != null && m_dateInvoiced_To != null)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                sql.Append("TRUNC(i.DateInvoiced, 'DD') BETWEEN ")
                    .Append(DB.To_Date(m_dateInvoiced_From.Value, true)).Append(" AND ")
                    .Append(DB.To_Date(m_dateInvoiced_To.Value, true));
                needAnd = true;
            }
            else if (m_dateInvoiced_From != null)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                sql.Append("TRUNC(i.DateInvoiced, 'DD') >= ")
                    .Append(DB.To_Date(m_dateInvoiced_From.Value, true));
                needAnd = true;
            }
            else if (m_dateInvoiced_To != null)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                sql.Append("TRUNC(i.DateInvoiced, 'DD') <= ")
                    .Append(DB.To_Date(m_dateInvoiced_To.Value, true));
                needAnd = true;
            }
            else if (m_DocumentNo_From != null && m_DocumentNo_To != null)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                sql.Append("i.DocumentNo BETWEEN ")
                    .Append(DB.To_String(m_DocumentNo_From)).Append(" AND ")
                    .Append(DB.To_String(m_DocumentNo_To));
            }
            else if (m_DocumentNo_From != null)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                if (m_DocumentNo_From.IndexOf('%') == -1)
                {
                    sql.Append("i.DocumentNo >= ")
                        .Append(DB.To_String(m_DocumentNo_From));
                }
                else
                {
                    sql.Append("i.DocumentNo LIKE ")
                        .Append(DB.To_String(m_DocumentNo_From));
                }
            }

            if (p_EMailPDF)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                /* if emailed to customer only select COmpleted & CLosed invoices */
                sql.Append("i.DocStatus IN ('CO','CL') ");
            }
        }

        sql.Append(" ORDER BY i.C_Invoice_ID, pf.AD_Org_ID DESC");    //  more than 1 PF record
        log.Fine(sql.ToString());

        MPrintFormat? format = null;
        var old_AD_PrintFormat_ID = -1;
        var old_C_Invoice_ID = -1;
        var C_BPartner_ID = 0;
        var count = 0;
        var errors = 0;

        var pdfList = new List<FileInfo>();

        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), new object?[]
            {
                Env.GetAD_Client_ID(Env.GetCtx()),
                Env.GetAD_Org_ID(Env.GetCtx())
            }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                var invoiceId = JdbcRead.GetInt(rs, 0);
                if (invoiceId == old_C_Invoice_ID)   //  multiple pf records
                {
                    continue;
                }

                old_C_Invoice_ID = invoiceId;
                //  Set Language when enabled
                var language = Language.GetLoginLanguage();        //  Base Language
                var aD_Language = JdbcRead.GetString(rs, 1);
                if (aD_Language != null && "Y".Equals(JdbcRead.GetString(rs, 2)))
                {
                    language = Language.GetLanguage(aD_Language);
                }

                //
                var aD_PrintFormat_ID = JdbcRead.GetInt(rs, 3);
                var copies = JdbcRead.GetInt(rs, 4);
                if (copies == 0)
                {
                    copies = 1;
                }

                var aD_User_ID = JdbcRead.GetInt(rs, 5);
                var to = new MUser(GetCtx(), aD_User_ID, Get_TrxName());
                var documentNo = JdbcRead.GetString(rs, 6);
                C_BPartner_ID = JdbcRead.GetInt(rs, 7);
                //
                var documentDir = client.DocumentDir;
                if (documentDir == null || documentDir.Length == 0)
                {
                    documentDir = ".";
                }

                //
                if (p_EMailPDF && (to.GetID() == 0 || to.EMail == null || to.EMail.Length == 0))
                {
                    AddLog(invoiceId, null, null, documentNo + " @RequestActionEMailNoTo@");
                    errors++;
                    continue;
                }

                if (aD_PrintFormat_ID == 0)
                {
                    AddLog(invoiceId, null, null, documentNo + " No Print Format");
                    errors++;
                    continue;
                }

                //  Get Format & Data
                if (aD_PrintFormat_ID != old_AD_PrintFormat_ID)
                {
                    format = MPrintFormat.Get(GetCtx(), aD_PrintFormat_ID, false);
                    old_AD_PrintFormat_ID = aD_PrintFormat_ID;
                }

                var printFormat = format!;
                printFormat.SetLanguage(language);
                printFormat.SetTranslationLanguage(language);
                //  query
                var query = new MQuery("C_Invoice_Header_v");
                query.AddRestriction("C_Invoice_ID", MQuery.EQUAL, invoiceId);

                //  Engine
                var info = new PrintInfo(
                    documentNo,
                    X_C_Invoice.Table_ID,
                    invoiceId,
                    C_BPartner_ID);
                info.SetCopies(copies);
                var re = new ReportEngine(GetCtx(), printFormat, query, info);
                var printed = false;
                if (p_EMailPDF)
                {
                    var subject = mText!.GetMailHeader() + " - " + documentNo;
                    mText.SetUser(to);                  //  Context
                    mText.SetBPartner(C_BPartner_ID);   //  Context
                    mText.SetPO(new MInvoice(GetCtx(), invoiceId, Get_TrxName()));
                    var message = mText.GetMailText(true);
                    //
                    FileInfo? invoice = null;
                    if (!Ini.IsClient())
                    {
                        invoice = new FileInfo(MInvoice.getPDFFileName(documentDir, invoiceId));
                    }

                    var attachment = re.GetPDF(invoice);
                    log.Fine(to + " - " + attachment);
                    //  Get instance for notifier
                    //  Java: (DefaultNotifier) QueueLoader.getInstance()
                    //      .getQueueManager(DefaultNotifier.QUEUETYPE_DefaultNotifier)
                    //  The ported DefaultNotifier does not derive from the ported QueueManager (its QueueManager
                    //  state is inlined), so the notifier is constructed directly with the queue-type id of the
                    //  same queue type (the substitution used by Core Compiere.Process.InvoicePrint).
                    var notifier = new DefaultNotifier()
                        .WithQueueTypeId(MADQueueType
                            .GetByQueueType(GetCtx(), DefaultNotifier.QUEUETYPE_DefaultNotifier, Get_TrxName())
                            ?.GetID() ?? 0)
                        .WithContext(Env.GetCtx())
                        .WithTransactionName(Get_TrxName());
                    //  Send notification to queue
                    notifier
                        .ClearMessage()
                        .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
                        .WithUserId(GetAD_User_ID())
                        .AddRecipient(to.AD_User_ID)
                        .WithText(message)
                        .AddAttachment(attachment)
                        .WithDescription(subject)
                        .WithEntity(MInvoice.Table_ID, invoiceId);
                    //  Add to queue
                    notifier.AddToQueue();
                    count++;
                    printed = true;
                }
                else
                {
                    if (re != null)
                    {
                        var pdf = re.GetPDF();
                        if (pdf != null)
                        {
                            pdfList.Add(pdf);
                        }
                    }

                    count++;
                    printed = true;
                }

                //  Print Confirm
                if (printed)
                {
                    var sb = new StringBuilder("UPDATE C_Invoice "
                        + "SET DatePrinted=SysDate, IsPrinted='Y' WHERE C_Invoice_ID=")
                        .Append(invoiceId);
                    DB.ExecuteUpdateEx(sb.ToString(), Get_TrxName());
                }
            }   //  for all entries
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "doIt - " + sql, e);
            throw new Exception(e.Message, e);
        }

        if (pdfList.Count > 1)
        {
            try
            {
                var outFile = new FileInfo(Path.Combine(Path.GetTempPath(),
                    "InvoicePrint" + Guid.NewGuid().ToString("N") + ".pdf"));
                if (!outFile.Exists)
                {
                    using var created = File.Create(outFile.FullName);
                }

                AEnv.mergePdf(pdfList, outFile);

                Clients.showBusy(null, false);
                var win = new SimplePDFViewer(GetName(), new FileStream(outFile.FullName, FileMode.Open, FileAccess.Read));
                win.setAttribute(Window.MODE_KEY, Window.MODE_HIGHLIGHTED);
                if (SessionManager.getAppDesktop() is IDesktop desktop)
                {
                    desktop.showWindow(win, "center");
                }
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, e.Message, e);
            }
        }
        else if (pdfList.Count > 0)
        {
            Clients.showBusy(null, false);
            try
            {
                var win = new SimplePDFViewer(GetName(), new FileStream(pdfList[0].FullName, FileMode.Open, FileAccess.Read));
                win.setAttribute(Window.MODE_KEY, Window.MODE_HIGHLIGHTED);
                if (SessionManager.getAppDesktop() is IDesktop desktop)
                {
                    desktop.showWindow(win, "center");
                }
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, e.Message, e);
            }
        }

        //
        if (p_EMailPDF)
        {
            return "@Sent@=" + count + " - @Errors@=" + errors;
        }

        return "@Printed@=" + count;
    }  //  doIt
}  //  InvoicePrint
