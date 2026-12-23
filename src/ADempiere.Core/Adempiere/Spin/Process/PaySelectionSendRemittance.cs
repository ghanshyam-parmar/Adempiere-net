using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Spin.Queue.Notification;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Support;
using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Remittance Advice Send Mail, used for the (C_PaySelection SendRemittance) process.
/// Port of <c>org.spin.process.PaySelectionSendRemittance</c> (197 lines) plus its generated parent
/// <c>org.spin.process.PaySelectionSendRemittanceAbstract</c> (82 lines, ported in
/// <see cref="PaySelectionSendRemittanceAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.io.File</c> → <see cref="FileInfo"/>;
/// <c>AtomicInteger</c> → <see cref="int"/> (single-threaded loop); <c>java.util.Optional</c> selection →
/// <c>foreach</c> with a <c>break</c>; <c>Query.list()</c> → <see cref="Query.List{T}"/>.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><b>Queue loader gap</b>: <c>QueueLoader.getInstance().getQueueManager(QUEUETYPE_DefaultNotifier)</c> is not
/// ported; the ported <see cref="DefaultNotifier"/> documents that it cannot be discovered by queue type and must be
/// constructed directly, which is what this port does (<c>new DefaultNotifier()</c> followed by the same fluent
/// <c>WithContext/WithTransactionName</c> calls). The notification is built and queued with the same
/// <c>AddToQueue</c> sequence.</item>
/// <item><b>Absent model class</b>: <c>MBPBankAccount</c> is not ported. <c>payment.getC_BP_BankAccount()</c> becomes
/// the generated <see cref="X_C_BP_BankAccount"/> row for <c>payment.C_BP_BankAccount_ID</c> and its
/// <c>A_EMail</c>/<c>AD_User_ID</c> column properties replace <c>getA_EMail()</c>/<c>getAD_User_ID()</c> (the port
/// convention for absent model classes: generic row from the generated <c>X_*</c> class, never an invented member).</item>
/// <item><c>payment.getC_BPartner()</c> is not exposed by the ported <see cref="MPayment"/>; the equivalent
/// <see cref="MBPartner"/> is loaded from <c>payment.C_BPartner_ID</c> with the process transaction (Java's
/// <c>getC_BPartner()</c> is the cached <c>MBPartner</c> for that same id).</item>
/// <item><c>X_AD_PrintForm</c> is a generated domain row, so the client query returns that type directly (Java's
/// <c>X_AD_PrintForm</c> is the same generated row). <c>MPrintFormat.get</c> → <see cref="MPrintFormat.Get"/>.</item>
/// <item><c>ReportEngine.getPDF()</c> is a documented signature-only gap in the ported
/// <see cref="ReportEngine"/> (the PDF/layout layer is not ported) and throws <see cref="NotSupportedException"/>
/// when executed; the call is kept so the gap surfaces exactly where Java would render the PDF.</item>
/// <item><c>getAD_User_ID()</c> is the ported <see cref="Compiere.Process.SvrProcess.GetAD_User_ID"/> member;
/// <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>; <c>log.fine</c> → <see cref="CLogger.Fine"/>.</item>
/// <item>The generated boolean flags are <c>string?</c> with <c>"Y"</c>/<c>"N"</c>, so
/// <c>contact.isActive()</c> becomes <c>contact.IsActive == "Y"</c>.</item>
/// </list>
/// </remarks>
public class PaySelectionSendRemittance : PaySelectionSendRemittanceAbstract
{
    /// <summary>Mail Template for Project Processor.</summary>
    private MMailText mailText = null!;

    /// <summary>Print Form.</summary>
    private X_AD_PrintForm? printForm;

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@C_PaySelection_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        printForm = new Query(GetCtx(), I_AD_PrintForm.Table_Name, null, Get_TrxName())
            .SetClient_ID()
            .First<X_AD_PrintForm>();
        if (printForm is null)
        {
            throw new AdempiereException("@Remittance_PrintFormat_ID@ @NotFound@");
        }

        if (printForm.Remittance_MailText_ID == 0
            && GetMailTextId() == 0)
        {
            throw new AdempiereException("@Remittance_MailText_ID@ @NotFound@");
        }

        if (GetMailTextId() == 0)
        {
            SetMailTextId(printForm.Remittance_MailText_ID);
        }

        //	Get Mail template
        mailText = new MMailText(Env.GetCtx(), GetMailTextId(), Get_TrxName());
        //	query
        var bpWhereClause = "";
        if (GetBPartnerId() != 0)
        {
            bpWhereClause = " AND C_BPartner_ID = " + GetBPartnerId();
        }

        var sent = 0;
        var all = 0;
        foreach (var payment in new Query(GetCtx(), I_C_Payment.Table_Name,
                     "EXISTS(SELECT 1 FROM C_PaySelectionCheck psc "
                     + "	WHERE psc.C_PaySelection_ID = ? "
                     + "	AND psc.C_Payment_ID = C_Payment.C_Payment_ID)"
                     + " AND DocStatus IN('CO', 'CL')" + bpWhereClause, Get_TrxName())
                 .SetParameters(GetRecord_ID())
                 .SetClient_ID()
                 .List<MPayment>())
        {
            all = all + 1;
            if (SendMail(payment))
            {
                sent = sent + 1;
            }
        }

        //
        return "@Processed@: " + all + " - @Sent@: " + sent + " - @Errors@: " + (all - sent);
    }

    /// <summary>
    /// Send Mail for each payment.
    /// </summary>
    /// <param name="payment">Payment.</param>
    /// <returns><see langword="true"/> when the mail was queued.</returns>
    private bool SendMail(MPayment payment)
    {
        string? businessPartnerBankAccountMail = null;
        MUser? businessPartnerBankAccountContact = null;
        if (payment.C_BP_BankAccount_ID != 0)
        {
            var bankAccount = new X_C_BP_BankAccount(GetCtx(), payment.C_BP_BankAccount_ID, Get_TrxName());
            businessPartnerBankAccountMail = bankAccount.A_EMail;
            if (bankAccount.AD_User_ID != 0)
            {
                businessPartnerBankAccountContact = MUser.Get(GetCtx(), bankAccount.AD_User_ID);
                if (global::Compiere.Util.Util.IsEmpty(businessPartnerBankAccountMail)
                    && !global::Compiere.Util.Util.IsEmpty(businessPartnerBankAccountContact.EMail))
                {
                    businessPartnerBankAccountMail = businessPartnerBankAccountContact.EMail;
                }
            }
        }

        if (global::Compiere.Util.Util.IsEmpty(businessPartnerBankAccountMail))
        {
            var businessPartner = new MBPartner(GetCtx(), payment.C_BPartner_ID, Get_TrxName());
            foreach (var contact in businessPartner.GetContacts(false))
            {
                if (contact.IsActive != "Y")
                {
                    continue;
                }

                businessPartnerBankAccountContact = contact;
                businessPartnerBankAccountMail = businessPartnerBankAccountContact.EMail;
                break;
            }
        }

        //
        var paymentReport = GetPDF(payment);
        //
        if (paymentReport is null)
        {
            AddLog(payment.C_Payment_ID, null, null, "@FilePDF@ @NotFound@");
            return false;
        }

        mailText.SetPO(payment);
        if (businessPartnerBankAccountContact is not null)
        {
            mailText.SetUser(businessPartnerBankAccountContact);
        }

        mailText.SetBPartner(new MBPartner(GetCtx(), payment.C_BPartner_ID, Get_TrxName()));
        var message = mailText.GetMailText(true);
        //
        log.Fine(businessPartnerBankAccountMail + " - " + paymentReport);
        //	Get instance for notifier
        var notifier = new DefaultNotifier()
            .WithContext(GetCtx())
            .WithTransactionName(Get_TrxName());
        //	Send notification to queue
        notifier
            .ClearMessage()
            .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
            .WithUserId(GetAD_User_ID())
            .WithText(message)
            .WithDescription(mailText.GetMailHeader())
            .WithEntity(payment);
        if (businessPartnerBankAccountContact is not null)
        {
            notifier.AddRecipient(businessPartnerBankAccountContact.AD_User_ID);
        }
        else if (!global::Compiere.Util.Util.IsEmpty(businessPartnerBankAccountMail))
        {
            notifier.WithApplicationType(DefaultNotifier.DefaultNotificationType_EMail)
                .AddRecipient(businessPartnerBankAccountMail);
        }
        else
        {
            AddLog(payment.C_Payment_ID, null, null, "@RequestActionEMailNoTo@");
            return false;
        }

        //	Attachment
        notifier.AddAttachment(paymentReport);
        //	Add to queue
        notifier.AddToQueue();
        AddLog(payment.C_Payment_ID, null, null, "@MessageAddedToQueue@");
        //
        return true;
    }

    /// <summary>
    /// Get PDF for payment.
    /// </summary>
    /// <param name="payment">Payment.</param>
    /// <returns>The PDF file, or <see langword="null"/>.</returns>
    private FileInfo? GetPDF(MPayment payment)
    {
        //
        var format = MPrintFormat.Get(GetCtx(), printForm!.Remittance_PrintFormat_ID, false);
        var query = new MQuery("C_PaySelection_Remittance_v");
        query.AddRestriction(I_C_Payment.COLUMNNAME_C_Payment_ID, MQuery.EQUAL, payment.C_Payment_ID);
        //	Engine
        var info = new PrintInfo(payment.DocumentNo, payment.Get_Table_ID(), payment.C_Payment_ID,
            payment.C_BPartner_ID);
        info.SetDescription(payment.GetDocumentInfo());
        var reportEngine = new ReportEngine(GetCtx(), format!, query, info);
        return reportEngine.GetPDF();
    }
}
