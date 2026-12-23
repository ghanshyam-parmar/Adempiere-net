using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Support;
using Compiere.Print;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Print Invoices on Paper or send PDFs.
/// Port of <c>org.compiere.process.InvoicePrint</c> (357 lines).
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>PreparedStatement</c> → <see cref="SqlStatement"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>java.io.File</c> → <see cref="FileInfo"/>; <c>Integer.valueOf</c>
/// → the boxed <see cref="int"/> parameter of <see cref="MQuery.AddRestriction(string, string, object?)"/>.</para>
/// <para>Java binds the two positional parameters with <c>setInt(1, ...)</c>/<c>setInt(2, ...)</c> after preparing the
/// statement; the ported <see cref="SqlStatement"/> binds them when prepared, so the same values are passed to one
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> call. Java's
/// <c>finally { DB.close(rs, pstmt); }</c> becomes the <c>using</c> declarations, and the <c>catch</c> keeps Java's
/// <c>log.log(SEVERE, ...)</c> plus the rethrow of the same exception (Java wraps it in <c>new Exception(e)</c>; here the
/// same message and inner exception are carried).</para>
/// <para><c>ResultSet.getInt/getString</c> → <see cref="JdbcRead.GetInt"/> / <see cref="JdbcRead.GetString"/>, which
/// map a database NULL to 0 / <see langword="null"/> like the JDBC calls. <c>rs.getString(2)</c> is assigned to the
/// nullable <c>AD_Language</c> local and <c>"Y".equals(rs.getString(3))</c> becomes the ordinal comparison used
/// everywhere in this port.</para>
/// <para><c>AdempiereUserError</c> is not ported as a separate type; the two failures are thrown as
/// <see cref="AdempiereException"/> with the same message (the substitution used by the ported import/print processes).
/// The third one (the exception thrown by the <c>catch</c>) is re-thrown as <see cref="Exception"/> because Java
/// also rethrows a plain <c>Exception</c>.</para>
/// <para>Substitutions for classes that are not on disk:</para>
/// <list type="bullet">
/// <item><c>ReportEngine.getPDF(File)</c> is not ported: the ported <see cref="ReportEngine"/> keeps only
/// <see cref="ReportEngine.GetPDF()"/>, a signature-only gap that throws <see cref="NotSupportedException"/> until the
/// layout/PDF layer exists. The email branch therefore calls <see cref="ReportEngine.GetPDF()"/> at the same point and
/// documents that the Java target file is not passed. Because that is the only use of
/// <c>MClient.getDocumentDir()</c> (and of the <c>MClient</c> lookup itself) in this class, the <c>client</c> and
/// <c>documentDir</c> locals of the Java method are omitted; the <c>File</c> for <c>MInvoice.getPDFFileName</c> is
/// omitted with them. The sibling port <c>Compiere.Model.Stage8.MRfQResponse.CreatePDF(FileInfo?)</c> documents the
/// same gap and calls <c>GetPDF()</c> without a target.</item>
/// <item><c>QueueLoader.getInstance().getQueueManager(DefaultNotifier.QUEUETYPE_DefaultNotifier)</c> is not ported
/// (<c>QueueLoader</c> and the queue transport are absent; see the <see cref="DefaultNotifier"/> remarks). The manager
/// for the queue type is therefore constructed directly: the generated <see cref="MADQueueType"/> row is looked up by
/// the same queue-type value (<see cref="DefaultNotifier.QUEUETYPE_DefaultNotifier"/>) and its id is passed to
/// <see cref="DefaultNotifier.WithQueueTypeId"/>, after which the Java fluent chain
/// (<c>withContext</c>/<c>withTransactionName</c>/<c>clearMessage</c>/<c>withApplicationType</c>/<c>withUserId</c>/
/// <c>addRecipient</c>/<c>withText</c>/<c>addAttachment</c>/<c>withDescription</c>/<c>withEntity</c>/<c>addToQueue</c>)
/// is called unchanged.</item>
/// <item><c>MPrintFormat.get</c> is a static <c>Get</c> in the ported <see cref="MPrintFormat"/> and returns
/// <see langword="null"/> when the format cannot be loaded; Java dereferences the result, so the <c>!</c> keeps the
/// NullPointerException at the same place. <c>setLanguage</c>/<c>setTranslationLanguage</c> are the generated methods
/// kept by the port.</item>
/// <item><c>MInvoice.getPDFFileName</c> exists in the ported <see cref="MInvoice"/> but is unused here for the reason
/// given above; <c>getAD_Client_ID</c>/<c>getAD_Org_ID</c> of <see cref="Env"/> are the ported statics.</item>
/// </list>
/// </remarks>
public class InvoicePrint : SvrProcess
{
    /// <summary>Mail PDF.</summary>
    private bool p_EMailPDF;

    /// <summary>Mail Template.</summary>
    private int p_R_MailText_ID;

    /// <summary>Date Invoiced From.</summary>
    private DateTime? m_dateInvoiced_From;

    /// <summary>Date Invoiced To.</summary>
    private DateTime? m_dateInvoiced_To;

    /// <summary>Business Partner.</summary>
    private int m_C_BPartner_ID;

    /// <summary>Invoice.</summary>
    private int m_C_Invoice_ID;

    /// <summary>Document No From.</summary>
    private string? m_DocumentNo_From;

    /// <summary>Document No To.</summary>
    private string? m_DocumentNo_To;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        foreach (var parameter in para)
        {
            var name = parameter.GetParameterName();
            if (parameter.GetParameter() is null)
            {
                continue;
            }

            if (name == "DateInvoiced")
            {
                m_dateInvoiced_From = parameter.GetParameterAsTimestamp();
                m_dateInvoiced_To = parameter.GetParameterToAsTimestamp();
            }
            else if (name == "EMailPDF")
            {
                p_EMailPDF = "Y" == parameter.GetParameterAsString();
            }
            else if (name == "R_MailText_ID")
            {
                p_R_MailText_ID = parameter.GetParameterAsInt();
            }
            else if (name == "C_BPartner_ID")
            {
                m_C_BPartner_ID = parameter.GetParameterAsInt();
            }
            else if (name == "C_Invoice_ID")
            {
                m_C_Invoice_ID = parameter.GetParameterAsInt();
            }
            else if (name == "DocumentNo")
            {
                m_DocumentNo_From = parameter.GetParameterAsString();
                m_DocumentNo_To = parameter.GetParameterToAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        if (m_DocumentNo_From is not null && m_DocumentNo_From.Length == 0)
        {
            m_DocumentNo_From = null;
        }

        if (m_DocumentNo_To is not null && m_DocumentNo_To.Length == 0)
        {
            m_DocumentNo_To = null;
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        //	Need to have Template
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

        //	Too broad selection
        if (m_C_BPartner_ID == 0 && m_C_Invoice_ID == 0 && m_dateInvoiced_From is null && m_dateInvoiced_To is null
            && m_DocumentNo_From is null && m_DocumentNo_To is null)
        {
            throw new AdempiereException("@RestrictSelection@");
        }

        //	Get Info
        var sql = new StringBuilder(
            "SELECT i.C_Invoice_ID,bp.AD_Language,c.IsMultiLingualDocument,"		//	1..3
            //	Prio: 1. BPartner 2. DocType, 3. PrintFormat (Org)	//	see ReportCtl+MInvoice
            + " COALESCE(bp.Invoice_PrintFormat_ID, dt.AD_PrintFormat_ID, pf.Invoice_PrintFormat_ID),"	//	4 
            + " dt.DocumentCopies+bp.DocumentCopies,"								//	5
            + " bpc.AD_User_ID, i.DocumentNo,"										//	6..7
            + " bp.C_BPartner_ID "													//	8
            + "FROM C_Invoice i"
            + " INNER JOIN C_BPartner bp ON (i.C_BPartner_ID=bp.C_BPartner_ID)"
            + " LEFT OUTER JOIN AD_User bpc ON (i.AD_User_ID=bpc.AD_User_ID)"
            + " INNER JOIN AD_Client c ON (i.AD_Client_ID=c.AD_Client_ID)"
            + " INNER JOIN AD_PrintForm pf ON (i.AD_Client_ID=pf.AD_Client_ID)"
            + " INNER JOIN C_DocType dt ON (i.C_DocType_ID=dt.C_DocType_ID)"
            + " WHERE i.AD_Client_ID=? AND i.AD_Org_ID=? AND i.isSOTrx='Y' AND "
            + "       pf.AD_Org_ID IN (0,i.AD_Org_ID) AND ");	//	more them 1 PF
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

            if (m_dateInvoiced_From is { } dateInvoicedFrom && m_dateInvoiced_To is { } dateInvoicedTo)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                sql.Append("TRUNC(i.DateInvoiced, 'DD') BETWEEN ")
                    .Append(DB.To_Date(dateInvoicedFrom, true)).Append(" AND ")
                    .Append(DB.To_Date(dateInvoicedTo, true));
                needAnd = true;
            }
            else if (m_dateInvoiced_From is { } dateInvoicedFromOnly)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                sql.Append("TRUNC(i.DateInvoiced, 'DD') >= ")
                    .Append(DB.To_Date(dateInvoicedFromOnly, true));
                needAnd = true;
            }
            else if (m_dateInvoiced_To is { } dateInvoicedToOnly)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                sql.Append("TRUNC(i.DateInvoiced, 'DD') <= ")
                    .Append(DB.To_Date(dateInvoicedToOnly, true));
                needAnd = true;
            }
            else if (m_DocumentNo_From is not null && m_DocumentNo_To is not null)
            {
                if (needAnd)
                {
                    sql.Append(" AND ");
                }

                sql.Append("i.DocumentNo BETWEEN ")
                    .Append(DB.To_String(m_DocumentNo_From)).Append(" AND ")
                    .Append(DB.To_String(m_DocumentNo_To));
            }
            else if (m_DocumentNo_From is not null)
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

        sql.Append(" ORDER BY i.C_Invoice_ID, pf.AD_Org_ID DESC");	//	more than 1 PF record
        log.Fine(sql.ToString());

        MPrintFormat? format = null;
        var old_AD_PrintFormat_ID = -1;
        var old_C_Invoice_ID = -1;
        var C_BPartner_ID = 0;
        var count = 0;
        var errors = 0;
        try
        {
            var parameters = new object?[] { Env.GetAD_Client_ID(Env.GetCtx()), Env.GetAD_Org_ID(Env.GetCtx()) };
            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, Get_TrxName());
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                var invoiceId = JdbcRead.GetInt(rs, 0);
                if (invoiceId == old_C_Invoice_ID)	//	multiple pf records
                {
                    continue;
                }

                old_C_Invoice_ID = invoiceId;
                //	Set Language when enabled
                var language = Language.GetLoginLanguage();		//	Base Language
                var aD_Language = JdbcRead.GetString(rs, 1);
                if (aD_Language is not null && "Y" == JdbcRead.GetString(rs, 2))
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
                if (p_EMailPDF && to.GetID() == 0)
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

                //	Get Format & Data
                if (aD_PrintFormat_ID != old_AD_PrintFormat_ID)
                {
                    //  Java dereferences the loaded format; the port returns null when it cannot be loaded.
                    format = MPrintFormat.Get(GetCtx(), aD_PrintFormat_ID, false);
                    old_AD_PrintFormat_ID = aD_PrintFormat_ID;
                }

                var printFormat = format!;
                printFormat.SetLanguage(language);
                printFormat.SetTranslationLanguage(language);
                //	query
                var query = new MQuery("C_Invoice_Header_v");
                query.AddRestriction("C_Invoice_ID", MQuery.EQUAL, invoiceId);

                //	Engine
                var info = new PrintInfo(documentNo, X_C_Invoice.Table_ID, invoiceId, C_BPartner_ID);
                info.SetCopies(copies);
                var re = new ReportEngine(GetCtx(), printFormat, query, info);
                var printed = false;
                if (p_EMailPDF)
                {
                    //  Java dereferences mText here; p_EMailPDF implies it was found above.
                    var subject = mText!.GetMailHeader() + " - " + documentNo;
                    mText.SetUser(to);					//	Context
                    mText.SetBPartner(C_BPartner_ID);	//	Context
                    mText.SetPO(new MInvoice(GetCtx(), invoiceId, Get_TrxName()));
                    var message = mText.GetMailText(true);
                    //
                    //  Java: File invoice = null; if (!Ini.isClient()) invoice = new
                    //  File(MInvoice.getPDFFileName(documentDir, invoiceId)); File attachment = re.getPDF(invoice);
                    //  getPDF(File) is not ported; GetPDF() is the signature-only gap and is called at the same point.
                    var attachment = re.GetPDF();
                    log.Fine(to + " - " + attachment);
                    //	Get instance for notifier
                    var notifier = new DefaultNotifier()
                        .WithQueueTypeId(MADQueueType
                            .GetByQueueType(GetCtx(), DefaultNotifier.QUEUETYPE_DefaultNotifier, Get_TrxName())
                            ?.GetID() ?? 0)
                        .WithContext(Env.GetCtx())
                        .WithTransactionName(Get_TrxName());
                    //	Send notification to queue
                    notifier
                        .ClearMessage()
                        .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
                        .WithUserId(GetAD_User_ID())
                        .AddRecipient(to.AD_User_ID)
                        .WithText(message)
                        .AddAttachment(attachment)
                        .WithDescription(subject)
                        .WithEntity(X_C_Invoice.Table_ID, invoiceId);
                    //	Add to queue
                    notifier.AddToQueue();
                    count++;
                    printed = true;
                }
                else
                {
                    ServerReportCtl.StartDocumentPrint(ReportEngine.INVOICE,
                        null, // No custom print format
                        invoiceId,
                        null, // No custom printer
                        null
                    );
                    count++;
                    printed = true;
                }

                //	Print Confirm
                if (printed)
                {
                    var sb = new StringBuilder("UPDATE C_Invoice "
                                               + "SET DatePrinted=SysDate, IsPrinted='Y' WHERE C_Invoice_ID=")
                        .Append(invoiceId);
                    DB.ExecuteUpdate(sb.ToString(), trxName: Get_TrxName());
                }
            }	//	for all entries						
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "doIt - " + sql, e);
            throw new Exception(e.Message, e);
        }

        //
        if (p_EMailPDF)
        {
            return "@Sent@=" + count + " - @Errors@=" + errors;
        }

        return "@Printed@=" + count;
    }	//	doIt
}	//	InvoicePrint
