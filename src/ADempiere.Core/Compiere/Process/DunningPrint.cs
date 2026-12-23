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
/// Dunning Letter Print.
/// Port of <c>org.compiere.process.DunningPrint</c> (200 lines) and of its generated parent
/// <c>org.compiere.process.DunningPrintAbstract</c> (the parameter fields/getters and the <c>prepare()</c> body).
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>List</c> →
/// <see cref="List{T}"/>; <c>Integer.valueOf</c> → the boxed <see cref="int"/> overload of
/// <see cref="MQuery.AddRestriction(string, string, int)"/>; <c>java.io.File</c> → <see cref="FileInfo"/>.</para>
/// <para><c>DunningPrintAbstract</c> is not on disk as a separate type: its parameter constants, fields and
/// <c>prepare()</c> body are folded into this class (the convention of the sibling ports, e.g.
/// <c>Compiere.Process.InvoiceGenerate</c>), and the generated process id/value/name accessors the process never
/// calls are omitted (unused members).</para>
/// <para>Substitutions for classes that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MDunningRun</c> is not ported. The run is a generated <see cref="X_C_DunningRun"/> row;
/// <c>MDunningRun.getDunningRunList(ctx, onlyUnprocessed)</c> is reproduced in <see cref="GetDunningRunList"/> with the
/// same <see cref="Query"/> (where clause, active records, client filter, order by <c>DunningDate</c>), and
/// <c>getEntries(false)</c> in <see cref="GetEntries"/> (same where clause, active records, order by
/// <c>C_DunningLevel_ID, C_DunningRunEntry_ID</c>). <c>get_ID()</c>/<c>setProcessed(boolean)</c>/<c>saveEx()</c> are the
/// generated <see cref="PO.GetID"/>, <see cref="X_C_DunningRun.Processed"/> (<c>"Y"</c>) and
/// <see cref="PO.SaveEx()"/> members.</item>
/// <item><c>MDunningRunEntry</c> is not ported. The entry is a generated <see cref="X_C_DunningRunEntry"/> row, so the
/// Java generated getters/setters become its properties (e.g. <c>getC_DunningRunEntry_ID()</c> →
/// <see cref="X_C_DunningRunEntry.C_DunningRunEntry_ID"/>, <c>setProcessed(true)</c> → <c>Processed = "Y"</c>,
/// <c>isProcessed()</c> → <c>Processed == "Y"</c>). The model's <c>beforeSave</c> hook (marking the entry lines
/// processed and updating the partner credit stop / payment term when the entry is saved processed) is not reproduced
/// because the model class is not ported: the process saves the generated row and only the column values the process
/// itself sets are written. That is the one behavioural gap of this port.</item>
/// <item><c>MDunningLevel</c> is on disk and is used unchanged.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; both failures are thrown as
/// <see cref="AdempiereException"/> with the same message (the project convention).</item>
/// <item><c>QueueLoader.getInstance().getQueueManager(DefaultNotifier.QUEUETYPE_DefaultNotifier)</c> is not ported
/// (the queue transport is absent; see the <see cref="DefaultNotifier"/> remarks). The manager is constructed directly
/// from the generated <see cref="MADQueueType"/> row of that queue type, exactly as the sibling
/// <c>Compiere.Process.InvoicePrint</c> port does, after which the Java fluent chain is called unchanged.</item>
/// <item><c>ReportEngine.print()</c> and <c>ReportEngine.getPDF()</c> are signature-only gaps in the ported
/// <see cref="ReportEngine"/> (they require the unported layout/print/PDF layer and throw
/// <see cref="NotSupportedException"/>); the calls are kept at the same places, so the Java call sites keep their
/// shape.</item>
/// <item><c>entry.getAmt().signum()</c> is expressed as <c>(entry.Amt ?? 0m) &lt;= 0m</c>: the generated column is
/// nullable, while Java's <c>getAmt()</c> would throw on a NULL amount; a NULL amount is therefore treated as zero
/// (skipped by the balance filter) instead.</item>
/// </list>
/// </remarks>
public class DunningPrint : SvrProcess
{
    /// <summary>Count (Java <c>count</c>).</summary>
    private int count;

    /// <summary>Errors (Java <c>errors</c>).</summary>
    private int errors;

    /// <summary>Parameter value for EMail PDF (Java <c>isEMailPDF</c>).</summary>
    private bool isEMailPDF;

    /// <summary>Parameter value for Mail Template (Java <c>mailTextId</c>).</summary>
    private int mailTextId;

    /// <summary>Parameter value for Dunning Run (Java <c>dunningRunId</c>).</summary>
    private int dunningRunId;

    /// <summary>Parameter value for Only If BP has Balance (Java <c>isOnlyIfBPBalance</c>).</summary>
    private bool isOnlyIfBPBalance;

    /// <summary>Parameter value for Print Unprocessed Entries Only (Java <c>isPrintUnprocessedOnly</c>).</summary>
    private bool isPrintUnprocessedOnly;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// The body of <c>DunningPrintAbstract.prepare()</c>.
    /// </summary>
    protected override void Prepare()
    {
        isEMailPDF = GetParameterAsBoolean("EMailPDF");
        mailTextId = GetParameterAsInt("R_MailText_ID");
        dunningRunId = GetParameterAsInt("C_DunningRun_ID");
        isOnlyIfBPBalance = GetParameterAsBoolean("IsOnlyIfBPBalance");
        isPrintUnprocessedOnly = GetParameterAsBoolean("PrintUnprocessedOnly");
    }

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        log.Info("C_DunningRun_ID=" + dunningRunId + ",R_MailText_ID=" + mailTextId
                                                      + ", EmailPDF=" + isEMailPDF + ",IsOnlyIfBPBalance=" + isOnlyIfBPBalance
                                                      + ",PrintUnprocessedOnly=" + isPrintUnprocessedOnly);

        //	Need to have Template
        if (isEMailPDF && mailTextId == 0)
        {
            throw new AdempiereException("@NotFound@: @R_MailText_ID@");
        }

        MMailText? text = null;
        if (isEMailPDF)
        {
            text = new MMailText(GetCtx(), mailTextId, Get_TrxName());
            if (isEMailPDF && text.GetID() == 0)
            {
                throw new AdempiereException("@NotFound@: @R_MailText_ID@ - " + mailTextId);
            }
        }

        //	get Dunning
        if (dunningRunId != 0)
        {
            var dunningRun = new X_C_DunningRun(GetCtx(), dunningRunId, Get_TrxName());
            if (dunningRun.GetID() == 0)
            {
                throw new AdempiereException("@NotFound@: @C_DunningRun_ID@ - " + dunningRunId);
            }

            //	Process
            ProcessDunning(dunningRun, text);
        }
        else
        {
            var dunningList = GetDunningRunList(GetCtx(), isPrintUnprocessedOnly);
            if (dunningList != null)
            {
                foreach (var dunningRun in dunningList)
                {
                    ProcessDunning(dunningRun, text);
                }
            }
        }

        //
        if (isEMailPDF)
        {
            return "@Sent@=" + count + " - @Errors@=" + errors;
        }

        return "@Printed@=" + count;
    }	//	doIt

    /// <summary>
    /// Process Dunning for send or print.
    /// </summary>
    /// <param name="dunningRun">Dunning run.</param>
    /// <param name="text">Mail text (only when e-mailing).</param>
    private void ProcessDunning(X_C_DunningRun dunningRun, MMailText? text)
    {
        var internalError = 0;
        foreach (var entry in GetEntries(dunningRun))
        {
            //	Print Format on Dunning Level
            var level = new MDunningLevel(GetCtx(), entry.C_DunningLevel_ID, Get_TrxName());
            MPrintFormat? format = null;
            if (level.Dunning_PrintFormat_ID > 0)
            {
                format = MPrintFormat.Get(GetCtx(), level.Dunning_PrintFormat_ID, false);
            }

            if (isOnlyIfBPBalance && (entry.Amt ?? 0m) <= 0m)
            {
                continue;
            }

            if (isPrintUnprocessedOnly && entry.Processed == "Y")
            {
                continue;
            }

            //	To BPartner
            var bp = new MBPartner(GetCtx(), entry.C_BPartner_ID, Get_TrxName());
            if (bp.GetID() == 0)
            {
                AddLog(entry.GetID(), null, null, "@NotFound@: @C_BPartner_ID@ " + entry.C_BPartner_ID);
                errors++;
                continue;
            }

            //	To User
            var to = new MUser(GetCtx(), entry.AD_User_ID, Get_TrxName());
            if (isEMailPDF)
            {
                if (to.GetID() == 0)
                {
                    AddLog(entry.GetID(), null, null, "@NotFound@: @AD_User_ID@ - " + bp.Name);
                    errors++;
                    continue;
                }
            }

            //	query
            var query = new MQuery("C_Dunning_Header_v");
            query.AddRestriction("C_DunningRunEntry_ID", MQuery.EQUAL, entry.C_DunningRunEntry_ID);

            //	Engine
            var info = new PrintInfo(
                bp.Name,
                X_C_DunningRunEntry.Table_ID,
                entry.C_DunningRunEntry_ID,
                entry.C_BPartner_ID);
            info.SetDescription(bp.Name + ", Amt=" + entry.Amt);
            ReportEngine? re = null;
            if (format != null)
            {
                re = new ReportEngine(GetCtx(), format, query, info);
            }

            var printed = false;
            if (isEMailPDF)
            {
                if (text == null)
                {
                    continue;
                }

                text.SetUser(to);	//	variable context
                text.SetBPartner(bp);
                text.SetPO(entry);
                var message = text.GetMailText(true);
                //	Get instance for notifier
                //	Java: QueueLoader.getInstance().getQueueManager(...); the queue transport is not ported, so the
                //	notifier is constructed from the same queue type (see the type remarks).
                var notifier = new DefaultNotifier()
                    .WithQueueTypeId(MADQueueType
                        .GetByQueueType(GetCtx(), DefaultNotifier.QUEUETYPE_DefaultNotifier, Get_TrxName())
                        ?.GetID() ?? 0)
                    .WithContext(GetCtx())
                    .WithTransactionName(Get_TrxName());
                //	Send notification to queue
                notifier
                    .ClearMessage()
                    .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
                    .AddRecipient(to.AD_User_ID)
                    .WithText(message)
                    .WithDescription(text.GetMailHeader())
                    .WithEntity(entry);
                //	Attachment
                if (re != null)
                {
                    var attachment = re.GetPDF();
                    log.Fine(to + " - " + attachment);
                    notifier.AddAttachment(attachment);
                }

                //	Add to queue
                notifier.AddToQueue();
                AddLog(entry.GetID(), null, null, bp.Name + " @RequestActionEMailOK@");
                count++;
                printed = true;
            }
            else
            {
                if (re != null)
                {
                    re.Print();
                    count++;
                    printed = true;
                }
            }

            if (printed)
            {
                entry.Processed = "Y";	//	Java: entry.setProcessed(true)
                entry.Save();
            }
        }	//	for all dunning letters

        //	Add Errors
        errors += internalError;
        if (internalError == 0)
        {
            dunningRun.Processed = "Y";	//	Java: dunningRun.setProcessed(true)
            dunningRun.SaveEx();
        }
    }

    /// <summary>
    /// Reproduces <c>MDunningRun.getDunningRunList(Properties, boolean)</c> (the model class is not ported).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="onlyUnprocessed">Only unprocessed runs.</param>
    /// <returns>The active runs of the client, ordered by <c>DunningDate</c>.</returns>
    private static List<X_C_DunningRun> GetDunningRunList(IDictionary<string, object?> ctx, bool onlyUnprocessed)
    {
        //	Search Dunning Run Entry
        return new Query(
                ctx,
                I_C_DunningRun.Table_Name,
                onlyUnprocessed ? "Processed = 'N'" : "",
                null)
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .SetOrderBy(X_C_DunningRun.COLUMNNAME_DunningDate)
            .List<X_C_DunningRun>();
    }	//	getDunningRunList

    /// <summary>
    /// Reproduces <c>MDunningRun.getEntries(boolean)</c> (the model class is not ported).
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <returns>The active entries of the run.</returns>
    /// <remarks>Java's in-object entry cache is not reproduced because the run is a generated row, so the query is
    /// always re-run - which is what Java's <c>requery=true</c> path does; the process only ever calls
    /// <c>getEntries(false)</c> on a freshly loaded run, where both paths return the same rows.</remarks>
    private List<X_C_DunningRunEntry> GetEntries(X_C_DunningRun run)
    {
        //	Search Dunning Run Entry
        return new Query(
                GetCtx(),
                I_C_DunningRunEntry.Table_Name,
                "C_DunningRun_ID=?",
                Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(run.C_DunningRun_ID)
            .SetOrderBy("C_DunningLevel_ID, C_DunningRunEntry_ID")
            .List<X_C_DunningRunEntry>();
    }	//	getEntries
}	//	DunningPrint
