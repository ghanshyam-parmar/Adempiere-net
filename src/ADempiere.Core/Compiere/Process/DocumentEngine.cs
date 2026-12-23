using Adempiere.Core.Domains.Models;
using Compiere.Db.Core;
using Compiere.Interfaces;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Document Action Engine.
/// Port of <c>org.compiere.process.DocumentEngine</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>FILE</c> → <see cref="string"/> (PDF path); <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/>; <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>;
/// <c>requireNonNull</c> → <see cref="ArgumentNullException"/>.</item>
/// <item>Java inherits the <c>DocAction</c> constants; C# does not inherit interface constants, so every constant is
/// qualified with <see cref="DocAction"/>.</item>
/// <item>Java's <c>document.get_ID()</c> / <c>get_Table_ID()</c> are <see cref="DocAction.GetID"/> /
/// <see cref="DocAction.GetTableID"/> in the ported interface; <c>document.get_Logger()</c> is
/// <see cref="DocAction.GetLogger"/>.</item>
/// <item>The protected <c>getLogger()</c> (the class logger field) is renamed <see cref="GetLoggerInternal"/> because
/// the ported <see cref="DocAction"/> interface already uses <see cref="GetLogger"/> for Java's <c>get_Logger()</c>.</item>
/// <item><c>MClient.isClientAccounting()</c> and <c>MClient.isClientAccountingImmediate()</c> are not ported; the two
/// private helpers below read the same <c>MSysConfig</c> entry (<c>CLIENT_ACCOUNTING</c> = D/Q/I) that
/// <c>MClient</c> reads in Java.</item>
/// <item><c>Env.getRemoteCallCtx</c> is not ported; the server call uses <see cref="Env.GetCtx"/> because the remote
/// call context only strips client-identifying entries, which has no effect on the ported server stub.</item>
/// <item>Gap: <c>org.compiere.acct.Doc</c> is not ported, so <see cref="PostImmediate(bool)"/> performs every check the
/// Java method performs before posting and then throws <see cref="NotSupportedException"/> where Java creates the
/// posting document. The two <c>getDoc</c> overloads are omitted for the same reason.</item>
/// <item>Gap: <c>MInvoice.getDocsPostProcess()</c> / <c>MInOut.getDocsPostProcess()</c> are not ported (the model
/// classes are not ported), so <see cref="PostProcessDocument"/> returns an empty list; Java's per-document
/// <c>setProcessedOn</c>/<c>saveEx</c> loop therefore has nothing to iterate, which is the same behaviour as a
/// document without post-process documents.</item>
/// <item>Gap: the <c>M*</c> models are not ported, so the table IDs used by <see cref="GetValidActions"/> are read from
/// the generated <c>X_*</c> classes (<c>X_M_InOut.Table_ID</c> etc.), which is where the Java models inherit them.
/// For tables that Java references through an <c>I_*</c> interface the ported interface constant is used.</item>
/// <item>Java's <c>ArrayList</c> → <see cref="List{T}"/>; <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>PreparedStatement</c> → <see cref="SqlStatement"/> from <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>.</item>
/// </list>
/// </remarks>
public class DocumentEngine : DocAction
{
    /// <summary>Document Engine - basic constructor.</summary>
    public DocumentEngine()
    {
        document = null;
        docStatus = null;
    }

    /// <summary>Doc Engine (Drafted).</summary>
    /// <param name="po">Document.</param>
    public DocumentEngine(DocAction po)
        : this(po, null)
    {
    }

    /// <summary>Doc Engine.</summary>
    /// <param name="po">Document.</param>
    /// <param name="status">Initial document status.</param>
    /// <remarks>Java uses <c>requireNonNull</c> and <c>Optional.ofNullable(status).orElse(STATUS_Drafted)</c>.</remarks>
    public DocumentEngine(DocAction po, string? status)
    {
        ArgumentNullException.ThrowIfNull(po);
        document = po;
        docStatus = status ?? DocAction.STATUS_Drafted;
        ctx = po.GetCtx();
        clientId = Env.GetAD_Client_ID(po.GetCtx());
        tableId = po.GetTableID();
        recordId = po.GetID();
        trxName = po.GetTrxName();
    }

    /// <summary>Persistent Document.</summary>
    private DocAction? document;

    /// <summary>Document Status.</summary>
    private string? docStatus = DocAction.STATUS_Drafted;

    /// <summary>Process Message.</summary>
    private string? message;

    /// <summary>Actual Doc Action.</summary>
    private string? action;

    /// <summary>Context.</summary>
    protected IDictionary<string, object?>? ctx;

    /// <summary>Client.</summary>
    protected int? clientId;

    /// <summary>Table.</summary>
    protected int? tableId;

    /// <summary>Record.</summary>
    protected int? recordId;

    /// <summary>Transaction name.</summary>
    protected string? trxName;

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(DocumentEngine));

    /// <summary>Returns the class logger.</summary>
    /// <returns>The logger.</returns>
    /// <remarks>Java names this <c>getLogger</c>; see the type remarks for the rename.</remarks>
    protected CLogger GetLoggerInternal() => log;

    /// <summary>Get Doc Status.</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => docStatus;   //	getDocStatus

    /// <summary>Set Doc Status - Ignored.</summary>
    /// <param name="ignored">Status is not set directly.</param>
    public void SetDocStatus(string? ignored)
    {
        // Ignored as docStatus is not set directly
    }

    /// <summary>Document is Drafted.</summary>
    /// <returns><see langword="true"/> if drafted.</returns>
    public bool IsDrafted() => DocAction.STATUS_Drafted.Equals(docStatus);

    /// <summary>Document is Invalid.</summary>
    /// <returns><see langword="true"/> if Invalid.</returns>
    public bool IsInvalid() => DocAction.STATUS_Invalid.Equals(docStatus);

    /// <summary>Document is In Progress.</summary>
    /// <returns><see langword="true"/> if In Progress.</returns>
    public bool IsInProgress() => DocAction.STATUS_InProgress.Equals(docStatus);

    /// <summary>Document is Approved.</summary>
    /// <returns><see langword="true"/> if Approved.</returns>
    public bool IsApproved() => DocAction.STATUS_Approved.Equals(docStatus);

    /// <summary>Document is Not Approved.</summary>
    /// <returns><see langword="true"/> if Not Approved.</returns>
    public bool IsNotApproved() => DocAction.STATUS_NotApproved.Equals(docStatus);

    /// <summary>Document is Waiting Payment or Confirmation.</summary>
    /// <returns><see langword="true"/> if Waiting Payment.</returns>
    public bool IsWaiting()
        => DocAction.STATUS_WaitingPayment.Equals(docStatus)
           || DocAction.STATUS_WaitingConfirmation.Equals(docStatus);

    /// <summary>Document is Completed.</summary>
    /// <returns><see langword="true"/> if Completed.</returns>
    public bool IsCompleted() => DocAction.STATUS_Completed.Equals(docStatus);

    /// <summary>Document is Reversed.</summary>
    /// <returns><see langword="true"/> if Reversed.</returns>
    public bool IsReversed() => DocAction.STATUS_Reversed.Equals(docStatus);

    /// <summary>Document is Closed.</summary>
    /// <returns><see langword="true"/> if Closed.</returns>
    public bool IsClosed() => DocAction.STATUS_Closed.Equals(docStatus);

    /// <summary>Document is Voided.</summary>
    /// <returns><see langword="true"/> if Voided.</returns>
    public bool IsVoided() => DocAction.STATUS_Voided.Equals(docStatus);

    /// <summary>Document Status is Unknown.</summary>
    /// <returns><see langword="true"/> if unknown.</returns>
    public bool IsUnknown()
        => DocAction.STATUS_Unknown.Equals(docStatus) ||
           !(IsDrafted() || IsInvalid() || IsInProgress() || IsNotApproved()
             || IsApproved() || IsWaiting() || IsCompleted()
             || IsReversed() || IsClosed() || IsVoided());

    /// <summary>
    /// Process actual document.
    /// Checks if user (document) action is valid and then process action.
    /// Calls the individual actions which call the document action.
    /// </summary>
    /// <param name="processAction">Document action based on workflow.</param>
    /// <param name="docAction">Document action based on document.</param>
    /// <returns><see langword="true"/> if performed.</returns>
    public bool ProcessIt(string? processAction, string? docAction)
    {
        message = null;
        action = null;
        //	Std User Workflows - see MWFNodeNext.isValidFor
        if (IsValidAction(processAction))   //	WF Selection first
        {
            action = processAction;
        }
        //
        else if (IsValidAction(docAction))   //	User Selection second
        {
            action = docAction;
        }
        //	Nothing to do
        else if (DocAction.ACTION_None.Equals(processAction)
                 || DocAction.ACTION_None.Equals(docAction))
        {
            if (document is not null)
            {
                document.GetLogger().Info("**** No Action (Prc=" + processAction + "/Doc=" + docAction + ") " + document);
            }

            return true;
        }
        else
        {
            throw new InvalidOperationException("Status=" + GetDocStatus()
                                                + " - Invalid Actions: Process=" + processAction + ", Doc=" + docAction);
        }

        if (document is not null)
        {
            document.GetLogger().Info("**** Action=" + action + " (Prc=" + processAction + "/Doc=" + docAction + ") " + document);
        }

        var success = ProcessIt(action);
        if (document is not null)
        {
            document.GetLogger().Fine("**** Action=" + action + " - Success=" + success);
        }

        return success;
    }   //	process

    /// <summary>
    /// Process actual document - do not call directly.
    /// Calls the individual actions which call the document action.
    /// </summary>
    /// <param name="docAction">Document action.</param>
    /// <returns><see langword="true"/> if performed.</returns>
    public bool ProcessIt(string? docAction)
    {
        message = null;
        action = docAction;
        //
        if (DocAction.ACTION_Unlock.Equals(action))
        {
            return UnlockIt();
        }

        if (DocAction.ACTION_Invalidate.Equals(action))
        {
            return InvalidateIt();
        }

        if (DocAction.ACTION_Prepare.Equals(action))
        {
            return DocAction.STATUS_InProgress.Equals(PrepareIt());
        }

        if (DocAction.ACTION_Approve.Equals(action))
        {
            return ApproveIt();
        }

        if (DocAction.ACTION_Reject.Equals(action))
        {
            return RejectIt();
        }

        if (DocAction.ACTION_Complete.Equals(action)
            || DocAction.ACTION_WaitComplete.Equals(action))
        {
            return PrepareThenCompleteIt();
        }

        if (DocAction.ACTION_ReActivate.Equals(action))
        {
            return ReActivateIt();
        }

        if (DocAction.ACTION_Reverse_Accrual.Equals(action))
        {
            return ReverseAccrualIt();
        }

        if (DocAction.ACTION_Reverse_Correct.Equals(action))
        {
            return ReverseCorrectIt();
        }

        if (DocAction.ACTION_Close.Equals(action))
        {
            return CloseIt();
        }

        if (DocAction.ACTION_Void.Equals(action))
        {
            return VoidIt();
        }

        if (DocAction.ACTION_Post.Equals(action))
        {
            return PostIt();
        }

        //
        return false;
    }   //	processDocument

    /// <summary>Explicit interface implementation; Java's single <c>processIt(String)</c> is
    /// <see cref="ProcessIt(string?)"/>.</summary>
    /// <param name="action">Document action.</param>
    /// <returns><see langword="true"/> if performed.</returns>
    bool DocAction.ProcessIt(string action) => ProcessIt(action);

    /// <summary>Prepare (if needed) and complete the document.</summary>
    /// <returns><see langword="true"/> if completed, in progress or waiting.</returns>
    private bool PrepareThenCompleteIt()
    {
        string? status;
        if (IsDrafted() || IsInvalid())   //	prepare if not prepared yet
        {
            status = PrepareIt();
            if (!DocAction.STATUS_InProgress.Equals(status))
            {
                return false;
            }
        }

        status = CompleteIt();
        var ok = DocAction.STATUS_Completed.Equals(status)
                 || DocAction.STATUS_InProgress.Equals(status)
                 || DocAction.STATUS_WaitingPayment.Equals(status)
                 || DocAction.STATUS_WaitingConfirmation.Equals(status);
        if (document is not null && ok)
        {
            var docsPostProcess = PostProcessDocument();
            PostTheDocAndAnyPostProcessDocs(status, docsPostProcess);
        }

        return ok;
    }

    /// <summary>Posts this document and every post-process document.</summary>
    /// <param name="status">Document status.</param>
    /// <param name="docsPostProcess">Post-process documents.</param>
    protected void PostTheDocAndAnyPostProcessDocs(string? status, List<PO> docsPostProcess)
    {
        if (DocAction.STATUS_Completed.Equals(status) && IsClientAccountingImmediate())
        {
            //  Only reached when the document exists: the caller checks it.
            document!.SaveEx();
            PostIt();

            if (docsPostProcess.Count > 0)
            {
                foreach (var docafter in docsPostProcess)
                {
                    _ = GetNewDocumentEngine()
                        .WithContext(docafter.GetCtx())
                        .WithAD_Client_ID(docafter.GetAD_Client_ID())
                        .WithAD_Table_ID(docafter.Get_Table_ID())
                        .WithRecord_ID(docafter.GetID())
                        .WithTrxName(docafter.Get_TrxName())
                        .PostImmediate(true);   // Force
                }
            }
        }
    }

    /// <summary>Creates an empty document engine.</summary>
    /// <returns>The engine.</returns>
    protected static DocumentEngine Get() => new();

    /// <summary>Creates an engine for a document.</summary>
    /// <param name="doc">Document.</param>
    /// <param name="docStatus">Document status.</param>
    /// <returns>The engine.</returns>
    protected static DocumentEngine Get(DocAction doc, string? docStatus) => new(doc, docStatus);

    /// <summary>Creates a new engine for fluent use.</summary>
    /// <returns>The engine.</returns>
    protected DocumentEngine GetNewDocumentEngine() => new();

    /// <summary>Is client accounting set to immediate posting?</summary>
    /// <returns><see langword="true"/> when <c>CLIENT_ACCOUNTING</c> is <c>I</c>.</returns>
    /// <remarks>Java calls <c>MClient.isClientAccountingImmediate()</c>; see the type remarks.</remarks>
    private bool IsClientAccountingImmediate()
    {
        var clientAccounting = MSysConfig.GetValue(
            "CLIENT_ACCOUNTING", CLIENT_ACCOUNTING_DISABLED, Env.GetAD_Client_ID(Env.GetCtx()));
        return CLIENT_ACCOUNTING_IMMEDIATE.Equals(clientAccounting, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Loads the post-process documents of the current document.</summary>
    /// <returns>The post-process documents; empty because the models are not ported.</returns>
    /// <remarks>Java checks <c>document instanceof MInvoice</c> / <c>MInOut</c> and reads
    /// <c>getDocsPostProcess()</c>; see the type remarks.</remarks>
    protected List<PO> PostProcessDocument()
    {
        var docsPostProcess = new List<PO>();

        //  PostProcess documents when invoice or inout (this is to postprocess
        //  the generated MatchPO and MatchInv if any)

        if (docsPostProcess.Count > 0)
        {
            // Process (this is to update the ProcessedOn flag with
            // a timestamp after the original document to ensure
            // postings are completed in order)
            foreach (var docafter in docsPostProcess)
            {
                docafter.SetProcessedOn("Processed", true, false);
                docafter.SaveEx();
            }
        }

        return docsPostProcess;
    }

    /// <summary>
    /// Unlock Document.
    /// Status: Drafted.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool UnlockIt()
    {
        if (!IsValidAction(DocAction.ACTION_Unlock))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.UnlockIt())
            {
                docStatus = DocAction.STATUS_Drafted;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_Drafted;
        return true;
    }   //	unlockIt

    /// <summary>
    /// Invalidate Document.
    /// Status: Invalid.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool InvalidateIt()
    {
        if (!IsValidAction(DocAction.ACTION_Invalidate))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.InvalidateIt())
            {
                docStatus = DocAction.STATUS_Invalid;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_Invalid;
        return true;
    }   //	invalidateIt

    /// <summary>
    /// Process Document.
    /// Status is set by process.
    /// </summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        if (!IsValidAction(DocAction.ACTION_Prepare))
        {
            return docStatus;
        }

        if (document is not null)
        {
            docStatus = document.PrepareIt();
            document.SetDocStatus(docStatus);
        }

        return docStatus;
    }   //	processIt

    /// <summary>
    /// Approve Document.
    /// Status: Approved.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool ApproveIt()
    {
        if (!IsValidAction(DocAction.ACTION_Approve))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.ApproveIt())
            {
                docStatus = DocAction.STATUS_Approved;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_Approved;
        return true;
    }   //	approveIt

    /// <summary>
    /// Reject Approval.
    /// Status: Not Approved.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool RejectIt()
    {
        if (!IsValidAction(DocAction.ACTION_Reject))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.RejectIt())
            {
                docStatus = DocAction.STATUS_NotApproved;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_NotApproved;
        return true;
    }   //	rejectIt

    /// <summary>
    /// Complete Document.
    /// Status is set by process.
    /// </summary>
    /// <returns>New document status (Complete, In Progress, Invalid, Waiting ..).</returns>
    public string? CompleteIt()
    {
        if (!IsValidAction(DocAction.ACTION_Complete))
        {
            return docStatus;
        }

        if (document is not null)
        {
            docStatus = document.CompleteIt();
            document.SetDocStatus(docStatus);
        }

        return docStatus;
    }   //	completeIt

    /// <summary>
    /// Post Document.
    /// Does not change status.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool PostIt()
    {
        if (!IsValidAction(DocAction.ACTION_Post)
            || document is null)
        {
            return false;
        }

        const bool force = true;
        var error = PostImmediate(force);
        return error is null;
    }   //	postIt

    /// <summary>
    /// Void Document.
    /// Status: Voided.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool VoidIt()
    {
        if (!IsValidAction(DocAction.ACTION_Void))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.VoidIt())
            {
                docStatus = DocAction.STATUS_Voided;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_Voided;
        return true;
    }   //	voidIt

    /// <summary>
    /// Close Document.
    /// Status: Closed.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool CloseIt()
    {
        if (document is not null   //	orders can be closed at any time
            && document.GetTableID() == I_C_Order.Table_ID)
        {
            //  Java has an empty statement here.
        }
        else if (!IsValidAction(DocAction.ACTION_Close))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.CloseIt())
            {
                docStatus = DocAction.STATUS_Closed;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_Closed;
        return true;
    }   //	closeIt

    /// <summary>
    /// Reverse Correct Document.
    /// Status: Reversed.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool ReverseCorrectIt()
    {
        if (!IsValidAction(DocAction.ACTION_Reverse_Correct))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.ReverseCorrectIt())
            {
                docStatus = DocAction.STATUS_Reversed;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_Reversed;
        return true;
    }   //	reverseCorrectIt

    /// <summary>
    /// Reverse Accrual Document.
    /// Status: Reversed.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool ReverseAccrualIt()
    {
        if (!IsValidAction(DocAction.ACTION_Reverse_Accrual))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.ReverseAccrualIt())
            {
                docStatus = DocAction.STATUS_Reversed;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_Reversed;
        return true;
    }   //	reverseAccrualIt

    /// <summary>
    /// Re-activate Document.
    /// Status: In Progress.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool ReActivateIt()
    {
        if (!IsValidAction(DocAction.ACTION_ReActivate))
        {
            return false;
        }

        if (document is not null)
        {
            if (document.ReActivateIt())
            {
                docStatus = DocAction.STATUS_InProgress;
                document.SetDocStatus(docStatus);
                return true;
            }

            return false;
        }

        docStatus = DocAction.STATUS_InProgress;
        return true;
    }   //	reActivateIt

    /// <summary>Set Document Status to new Status.</summary>
    /// <param name="newStatus">New status.</param>
    internal void SetStatus(string? newStatus)
    {
        docStatus = newStatus;
    }   //	setStatus

    /**************************************************************************
     * 	Get Action Options based on current Status
     *	@return array of actions
     */
    /// <summary>Get Action Options based on current Status.</summary>
    /// <returns>Array of actions.</returns>
    public string[] GetActionOptions()
    {
        if (IsInvalid())
        {
            return
            [
                DocAction.ACTION_Prepare, DocAction.ACTION_Invalidate,
                DocAction.ACTION_Unlock, DocAction.ACTION_Void,
            ];
        }

        if (IsDrafted())
        {
            return
            [
                DocAction.ACTION_Prepare, DocAction.ACTION_Invalidate, DocAction.ACTION_Complete,
                DocAction.ACTION_Unlock, DocAction.ACTION_Void,
            ];
        }

        if (IsInProgress() || IsApproved())
        {
            return
            [
                DocAction.ACTION_Complete, DocAction.ACTION_WaitComplete,
                DocAction.ACTION_Approve, DocAction.ACTION_Reject,
                DocAction.ACTION_Unlock, DocAction.ACTION_Void, DocAction.ACTION_Prepare,
            ];
        }

        if (IsNotApproved())
        {
            return
            [
                DocAction.ACTION_Reject, DocAction.ACTION_Prepare,
                DocAction.ACTION_Unlock, DocAction.ACTION_Void,
            ];
        }

        if (IsWaiting())
        {
            return
            [
                DocAction.ACTION_Complete, DocAction.ACTION_WaitComplete,
                DocAction.ACTION_ReActivate, DocAction.ACTION_Void, DocAction.ACTION_Close,
            ];
        }

        if (IsCompleted())
        {
            return
            [
                DocAction.ACTION_Close, DocAction.ACTION_ReActivate,
                DocAction.ACTION_Reverse_Accrual, DocAction.ACTION_Reverse_Correct,
                DocAction.ACTION_Post, DocAction.ACTION_Void,
            ];
        }

        if (IsClosed())
        {
            return [DocAction.ACTION_Post, DocAction.ACTION_ReOpen];
        }

        if (IsReversed() || IsVoided())
        {
            return [DocAction.ACTION_Post];
        }

        return [];
    }   //	getActionOptions

    /// <summary>Is The Action Valid based on current state.</summary>
    /// <param name="action">Action.</param>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool IsValidAction(string? action)
    {
        var options = GetActionOptions();
        for (var i = 0; i < options.Length; i++)
        {
            if (options[i].Equals(action))
            {
                return true;
            }
        }

        return false;
    }   //	isValidAction

    /// <summary>Get Process Message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg() => message;   //	getProcessMsg

    /// <summary>Get Process Message.</summary>
    /// <param name="msg">Clear text error message.</param>
    public void SetProcessMsg(string? msg)
    {
        message = msg;
    }   //	setProcessMsg

    /// <summary>Document Exception Message.</summary>
    private const string EXCEPTION_MSG = "Document Engine is not a Document";

    /// <summary>Client accounting is disabled (default).</summary>
    private const string CLIENT_ACCOUNTING_DISABLED = "D";

    /// <summary>Client accounting queues documents for manual posting.</summary>
    private const string CLIENT_ACCOUNTING_QUEUE = "Q";

    /// <summary>Client accounting posts immediately.</summary>
    private const string CLIENT_ACCOUNTING_IMMEDIATE = "I";

    /*************************************************************************
     * 	Get Summary
     *	@return throw exception
     */
    /// <summary>Get Summary.</summary>
    /// <returns>Never returns; throws.</returns>
    public string? GetSummary() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Document No.</summary>
    /// <returns>Never returns; throws.</returns>
    public string? GetDocumentNo() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Document Info.</summary>
    /// <returns>Never returns; throws.</returns>
    public string? GetDocumentInfo() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Document Owner.</summary>
    /// <returns>Never returns; throws.</returns>
    public int GetDoc_User_ID() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Document Currency.</summary>
    /// <returns>Never returns; throws.</returns>
    public int GetC_Currency_ID() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Document Approval Amount.</summary>
    /// <returns>Never returns; throws.</returns>
    public decimal? GetApprovalAmt() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Document Client.</summary>
    /// <returns>Never returns; throws.</returns>
    public int GetAD_Client_ID() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Document Organization.</summary>
    /// <returns>Never returns; throws.</returns>
    public int GetAD_Org_ID() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Doc Action.</summary>
    /// <returns>Document Action.</returns>
    public string? GetDocAction() => action;

    /// <summary>Save Document.</summary>
    /// <returns>Never returns; throws.</returns>
    public bool Save() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Save Document.</summary>
    public void SaveEx() => throw new InvalidOperationException(EXCEPTION_MSG);

    /// <summary>Get Context.</summary>
    /// <returns>Context.</returns>
    public IDictionary<string, object?> GetCtx()
    {
        if (document is not null)
        {
            return document.GetCtx();
        }

        throw new InvalidOperationException(EXCEPTION_MSG);
    }   //	getCtx

    /// <summary>Get ID of record.</summary>
    /// <returns>ID.</returns>
    public int GetID()
    {
        if (document is not null)
        {
            return document.GetID();
        }

        throw new InvalidOperationException(EXCEPTION_MSG);
    }   //	get_ID

    /// <summary>Get AD_Table_ID.</summary>
    /// <returns>AD_Table_ID.</returns>
    public int GetTableID()
    {
        if (document is not null)
        {
            return document.GetTableID();
        }

        throw new InvalidOperationException(EXCEPTION_MSG);
    }   //	get_Table_ID

    /// <summary>Get Logger.</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger()
    {
        if (document is not null)
        {
            return document.GetLogger();
        }

        throw new InvalidOperationException(EXCEPTION_MSG);
    }   //	get_Logger

    /// <summary>Get Transaction.</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => null;   //	get_TrxName

    /// <summary>CreatePDF.</summary>
    /// <returns><see langword="null"/>.</returns>
    public string? CreatePDF() => null;

    /// <summary>
    /// Get list of valid document action into the options array parameter.
    /// Set default document action into the docAction array parameter.
    /// </summary>
    /// <param name="docStatus">Document status.</param>
    /// <param name="processing">Processing flag (string <c>Y</c>/<c>N</c> or boolean).</param>
    /// <param name="orderType">Order type.</param>
    /// <param name="isSOTrx">Sales transaction flag.</param>
    /// <param name="tableId">Table ID.</param>
    /// <param name="docAction">Default document action (out).</param>
    /// <param name="options">Valid options (out).</param>
    /// <returns>Number of valid options.</returns>
    public static int GetValidActions(string? docStatus, object? processing,
        string? orderType, string? isSOTrx, int tableId, string?[]? docAction,
        string?[]? options)
    {
        if (options is null)
        {
            throw new ArgumentException("Option array parameter is null");
        }

        if (docAction is null)
        {
            throw new ArgumentException("Doc action array parameter is null");
        }

        var index = 0;

        //		Locked
        if (processing is not null)
        {
            var locked = "Y".Equals(processing);
            if (!locked && processing is bool processingFlag)
            {
                locked = processingFlag;
            }

            if (locked)
            {
                options[index++] = DocAction.ACTION_Unlock;
            }
        }

        //	Approval required           ..  NA
        if (DocAction.STATUS_NotApproved.Equals(docStatus))
        {
            options[index++] = DocAction.ACTION_Prepare;
            options[index++] = DocAction.ACTION_Void;
        }
        //	Draft/Invalid				..  DR/IN
        else if (DocAction.STATUS_Drafted.Equals(docStatus)
                 || DocAction.STATUS_Invalid.Equals(docStatus))
        {
            options[index++] = DocAction.ACTION_Complete;
            options[index++] = DocAction.ACTION_Prepare;
            options[index++] = DocAction.ACTION_Void;
        }
        //	In Process                  ..  IP
        else if (DocAction.STATUS_InProgress.Equals(docStatus)
                 || DocAction.STATUS_Approved.Equals(docStatus))
        {
            options[index++] = DocAction.ACTION_Complete;
            options[index++] = DocAction.ACTION_Void;
        }
        //	Complete                    ..  CO
        else if (DocAction.STATUS_Completed.Equals(docStatus))
        {
            options[index++] = DocAction.ACTION_Close;
        }
        //	Waiting Payment
        else if (DocAction.STATUS_WaitingPayment.Equals(docStatus)
                 || DocAction.STATUS_WaitingConfirmation.Equals(docStatus))
        {
            options[index++] = DocAction.ACTION_Void;
            options[index++] = DocAction.ACTION_Prepare;
        }
        //	Closed, Voided, REversed    ..  CL/VO/RE
        else if (DocAction.STATUS_Closed.Equals(docStatus)
                 || DocAction.STATUS_Voided.Equals(docStatus)
                 || DocAction.STATUS_Reversed.Equals(docStatus))
        {
            return 0;
        }

        /********************
         *  Order
         */
        if (tableId == I_C_Order.Table_ID)
        {
            //	Draft                       ..  DR/IP/IN
            if (DocAction.STATUS_Drafted.Equals(docStatus)
                || DocAction.STATUS_InProgress.Equals(docStatus)
                || DocAction.STATUS_Invalid.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Prepare;
                options[index++] = DocAction.ACTION_Close;
                //	Draft Sales Order Quote/Proposal - Process
                if ("Y".Equals(isSOTrx)
                    && ("OB".Equals(orderType) || "ON".Equals(orderType)))
                {
                    docAction[0] = DocAction.ACTION_Prepare;
                }
            }
            //	Complete                    ..  CO
            else if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_ReActivate;
            }
            else if (DocAction.STATUS_WaitingPayment.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_ReActivate;
                options[index++] = DocAction.ACTION_Close;
            }
        }

        else if (tableId == X_M_Requisition.Table_ID)
        {
            //	Draft                       ..  DR/IP/IN
            if (DocAction.STATUS_Drafted.Equals(docStatus)
                || DocAction.STATUS_InProgress.Equals(docStatus)
                || DocAction.STATUS_Invalid.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Prepare;
                options[index++] = DocAction.ACTION_Close;
            }
            //	Complete                    ..  CO
            else if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_ReActivate;
            }
            else if (DocAction.STATUS_WaitingPayment.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_ReActivate;
                options[index++] = DocAction.ACTION_Close;
            }
        }

        /********************
         *  Shipment
         */
        else if (tableId == X_M_InOut.Table_ID)
        {
            //	Complete                    ..  CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_Reverse_Correct;
                options[index++] = DocAction.ACTION_Reverse_Accrual;
            }
        }
        /********************
         *  Invoice
         */
        else if (tableId == X_C_Invoice.Table_ID)
        {
            //	Complete                    ..  CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_Reverse_Correct;
                options[index++] = DocAction.ACTION_Reverse_Accrual;
            }
        }
        /********************
         *  Payment
         */
        else if (tableId == X_C_Payment.Table_ID)
        {
            //	Complete                    ..  CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_Reverse_Correct;
                options[index++] = DocAction.ACTION_Reverse_Accrual;
            }
        }
        /********************
         *  GL Journal
         */
        else if (tableId == X_GL_Journal.Table_ID || tableId == X_GL_JournalBatch.Table_ID)
        {
            //	Complete                    ..  CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Reverse_Correct;
                options[index++] = DocAction.ACTION_Reverse_Accrual;
                options[index++] = DocAction.ACTION_ReActivate;
            }
        }
        /********************
         *  Allocation
         */
        else if (tableId == X_C_AllocationHdr.Table_ID)
        {
            //	Complete                    ..  CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_Reverse_Correct;
                options[index++] = DocAction.ACTION_Reverse_Accrual;
            }
        }
        //[ 1782412 ]
        /********************
         *  Cash
         */
        else if (tableId == X_C_Cash.Table_ID)
        {
            //	Complete                    ..  CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
            }
        }
        /********************
         *  Bank Statement
         */
        else if (tableId == X_C_BankStatement.Table_ID)
        {
            //	Complete                    ..  CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
            }
        }
        /********************
         *  Inventory Movement, Physical Inventory
         */
        else if (tableId == X_M_Movement.Table_ID
                 || tableId == X_M_Inventory.Table_ID)
        {
            //	Complete                    ..  CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_Reverse_Correct;
                options[index++] = DocAction.ACTION_Reverse_Accrual;
            }
        }
        /********************
         *  Production
         */
        else if (tableId == X_M_Production.Table_ID)
        {
            //	Draft                       ..  DR/IP/IN
            if (DocAction.STATUS_Drafted.Equals(docStatus)
                || DocAction.STATUS_InProgress.Equals(docStatus)
                || DocAction.STATUS_Invalid.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Prepare;
            }
            //	Complete                    ..  CO
            else if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_Reverse_Correct;
                options[index++] = DocAction.ACTION_Reverse_Accrual;
            }
        }

        /********************
         * Production Batch
         */
        else if (tableId == X_M_ProductionBatch.Table_ID)
        {
            // Complete .. CO
            if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
            }
        }

        /********************
         *  Manufacturing Order
         */
        else if (tableId == I_PP_Order.Table_ID)
        {
            if (DocAction.STATUS_Drafted.Equals(docStatus)
                || DocAction.STATUS_InProgress.Equals(docStatus)
                || DocAction.STATUS_Invalid.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Prepare;
                options[index++] = DocAction.ACTION_Close;
            }
            //	Complete                    ..  CO
            else if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_ReActivate;
            }
        }
        /********************
         *  Manufacturing Cost Collector
         */
        else if (tableId == I_PP_Cost_Collector.Table_ID)
        {
            if (DocAction.STATUS_Drafted.Equals(docStatus)
                || DocAction.STATUS_InProgress.Equals(docStatus)
                || DocAction.STATUS_Invalid.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Prepare;
                options[index++] = DocAction.ACTION_Close;
            }
            //	Complete                    ..  CO
            else if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_Reverse_Correct;
            }
        }
        /********************
         *  Distribution Order
         */
        else if (tableId == I_DD_Order.Table_ID)
        {
            if (DocAction.STATUS_Drafted.Equals(docStatus)
                || DocAction.STATUS_InProgress.Equals(docStatus)
                || DocAction.STATUS_Invalid.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Prepare;
                options[index++] = DocAction.ACTION_Close;
            }
            //	Complete                    ..  CO
            else if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_ReActivate;
            }
        }
        /********************
         *  Payroll Process
         */
        else if (tableId == I_HR_Process.Table_ID)
        {
            if (DocAction.STATUS_Drafted.Equals(docStatus)
                || DocAction.STATUS_InProgress.Equals(docStatus)
                || DocAction.STATUS_Invalid.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Prepare;
                options[index++] = DocAction.ACTION_Close;
            }
            //	Complete                    ..  CO
            else if (DocAction.STATUS_Completed.Equals(docStatus))
            {
                options[index++] = DocAction.ACTION_Void;
                options[index++] = DocAction.ACTION_ReActivate;
                options[index++] = DocAction.ACTION_Reverse_Correct;
                options[index++] = DocAction.ACTION_Reverse_Accrual;
            }
        }

        return index;
    }

    /// <summary>Fill Vector with DocAction Ref_List(135) values.</summary>
    /// <param name="v_value">Values (out).</param>
    /// <param name="v_name">Names (out).</param>
    /// <param name="v_description">Descriptions (out).</param>
    /// <remarks>Java's <c>ArrayList&lt;String&gt;</c> can hold <see langword="null"/>; the parameters therefore accept
    /// nullable entries and the database <c>NULL</c> values are added unchanged (the description is normalized to an
    /// empty string, as in Java).</remarks>
    public static void ReadReferenceList(List<string?>? v_value, List<string?>? v_name,
        List<string?>? v_description)
    {
        if (v_value is null)
        {
            throw new ArgumentException("v_value parameter is null");
        }

        if (v_name is null)
        {
            throw new ArgumentException("v_name parameter is null");
        }

        if (v_description is null)
        {
            throw new ArgumentException("v_description parameter is null");
        }

        string sql;
        if (Env.IsBaseLanguage(Env.GetCtx(), "AD_Ref_List"))
        {
            sql = "SELECT Value, Name, Description FROM AD_Ref_List "
                  + "WHERE AD_Reference_ID=? ORDER BY Name";
        }
        else
        {
            sql = "SELECT l.Value, t.Name, t.Description "
                  + "FROM AD_Ref_List l, AD_Ref_List_Trl t "
                  + "WHERE l.AD_Ref_List_ID=t.AD_Ref_List_ID"
                  + " AND t.AD_Language='" + Env.GetAD_Language(Env.GetCtx()) + "'"
                  + " AND l.AD_Reference_ID=? ORDER BY t.Name";
        }

        try
        {
            using var preparedStatement = DB.PrepareStatement(
                sql, new object?[] { DocAction.AD_REFERENCE_ID }, null);
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var value = resultSet.IsDBNull(0) ? null : resultSet.GetString(0);
                var name = resultSet.IsDBNull(1) ? null : resultSet.GetString(1);
                var description = resultSet.IsDBNull(2) ? null : resultSet.GetString(2);
                if (description is null)
                {
                    description = "";
                }

                //
                v_value.Add(value);
                v_name.Add(name);
                v_description.Add(description);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
        // Java's finally DB.close(resultSet, preparedStatement) is covered by the using declarations.
    }

    /// <summary>
    /// Checks the access rights of the given role/client for the given document actions.
    /// </summary>
    /// <param name="clientId">Client.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="docTypeId">Document type.</param>
    /// <param name="options">Options.</param>
    /// <param name="maxIndex">Number of options.</param>
    /// <returns>Number of valid actions in the <paramref name="options"/> array.</returns>
    public static int CheckActionAccess(int clientId, int roleId, int docTypeId, string?[] options, int maxIndex)
        => MRole.Get(Env.GetCtx(), roleId).CheckActionAccess(clientId, docTypeId, options, maxIndex);

    /// <summary>
    /// Post Immediate.
    /// </summary>
    /// <param name="ctx">Client Context.</param>
    /// <param name="clientId">Client ID of Document.</param>
    /// <param name="tableId">AD_Table_ID of Document.</param>
    /// <param name="recordId">Record_ID of this document.</param>
    /// <param name="force">Force posting.</param>
    /// <param name="trxName">Ignored, retained for backward compatibility.</param>
    /// <returns><see langword="null"/> if success or error message.</returns>
    public static string? PostImmediate(IDictionary<string, object?> ctx,
        int clientId, int tableId, int recordId, bool force, string? trxName)
    {
        var docEngine = Get()
            .WithContext(ctx)
            .WithAD_Client_ID(clientId)
            .WithAD_Table_ID(tableId)
            .WithRecord_ID(recordId)
            .WithTrxName(trxName);

        return docEngine.PostImmediate(force);
    }

    /// <summary>Sets the transaction name of this engine.</summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>This engine.</returns>
    public DocumentEngine WithTrxName(string? trxName)
    {
        if (document is null)
        {
            this.trxName = trxName;
        }

        return this;
    }

    /// <summary>Sets the record ID of this engine.</summary>
    /// <param name="recordId">Record ID.</param>
    /// <returns>This engine.</returns>
    public DocumentEngine WithRecord_ID(int recordId)
    {
        if (document is null)
        {
            this.recordId = recordId;
        }

        return this;
    }

    /// <summary>Sets the table ID of this engine.</summary>
    /// <param name="tableId">Table ID.</param>
    /// <returns>This engine.</returns>
    public DocumentEngine WithAD_Table_ID(int tableId)
    {
        if (document is null)
        {
            this.tableId = tableId;
        }

        return this;
    }

    /// <summary>Sets the client ID of this engine.</summary>
    /// <param name="clientId">Client ID.</param>
    /// <returns>This engine.</returns>
    public DocumentEngine WithAD_Client_ID(int clientId)
    {
        if (document is null)
        {
            this.clientId = clientId;
        }

        return this;
    }

    /// <summary>Sets the context of this engine.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>This engine.</returns>
    public DocumentEngine WithContext(IDictionary<string, object?> ctx)
    {
        if (document is null)
        {
            this.ctx = ctx;
        }

        return this;
    }

    /// <summary>
    /// Process document. This replaces DocAction.processIt().
    /// </summary>
    /// <param name="doc">Document.</param>
    /// <param name="processAction">Process action.</param>
    /// <returns><see langword="true"/> if performed.</returns>
    public static bool ProcessIt(DocAction doc, string? processAction)
    {
        var engine = Get(doc, doc.GetDocStatus());
        return engine.ProcessIt(processAction, doc.GetDocAction());
    }

    /// <summary>
    /// Post Immediate.
    /// </summary>
    /// <param name="force">Force posting.</param>
    /// <returns><see langword="null"/> if success or error message.</returns>
    /// <remarks>Gap: <c>org.compiere.acct.Doc</c> is not ported; see the type remarks. Every check the Java method
    /// performs before creating the posting document is kept, and the preconditions throw exactly as Java's
    /// <c>requireNonNull</c> calls do.</remarks>
    public string? PostImmediate(bool force)
    {
        var context = ctx ?? throw new ArgumentNullException(nameof(ctx));
        var localClientId = clientId ?? throw new ArgumentNullException(nameof(clientId));
        var localTableId = tableId ?? throw new ArgumentNullException(nameof(tableId));
        var localRecordId = recordId ?? throw new ArgumentNullException(nameof(recordId));

        var tableName = MTable.GetTableName(context, localTableId);

        //  Ensure the table has Posted column / i.e. GL_JournalBatch can be
        //  completed but not posted
        if (tableName is null || MColumn.GetColumn_ID(tableName, "Posted") <= 0)
        {
            return null;
        }

        string? error = null;
        if (IsClientAccounting())
        {
            GetLoggerInternal().Info("Table=" + tableName + ", Record=" + localRecordId);
            //  Java passes the schemas to Doc.get, which is not ported; the lookup is kept for its cache side effect.
            _ = MAcctSchema.GetClientAcctSchema(context, localClientId, trxName);
            throw new NotSupportedException(
                "Posting is not available: org.compiere.acct.Doc is not ported (Table=" + tableName
                + ", Record=" + localRecordId + ").");
        }

        //  try to get from Server when enabled
        var serverConnection = GetServerConnection();
        if (serverConnection.IsAppsServerOK(true))
        {
            GetLoggerInternal().Config("trying server");
            try
            {
                var server = GetServer();
                if (server is not null)
                {
                    var p = Env.GetCtx();   // Java Env.getRemoteCallCtx is not ported; see the type remarks.
                    error = server.PostImmediate(p, localClientId,
                        localTableId, localRecordId, force, null);   // don't pass transaction to server
                    GetLoggerInternal().Config("from Server: " + (error is null ? "OK" : error));
                }
                else
                {
                    error = "NoAppsServer";
                }
            }
            catch (Exception e)
            {
                GetLoggerInternal().Log(LogLevel.Warning, "(RE)", e);
                error = e.Message;
            }
        }

        return error;
    }   //  postImmediate

    /// <summary>Is client accounting enabled (queue or immediate)?</summary>
    /// <returns><see langword="true"/> when <c>CLIENT_ACCOUNTING</c> is <c>I</c> or <c>Q</c>.</returns>
    /// <remarks>Java calls <c>MClient.isClientAccounting()</c>; see the type remarks.</remarks>
    private bool IsClientAccounting()
    {
        var clientAccounting = MSysConfig.GetValue(
            "CLIENT_ACCOUNTING", CLIENT_ACCOUNTING_DISABLED, Env.GetAD_Client_ID(Env.GetCtx()));
        return CLIENT_ACCOUNTING_IMMEDIATE.Equals(clientAccounting, StringComparison.OrdinalIgnoreCase)
               || CLIENT_ACCOUNTING_QUEUE.Equals(clientAccounting, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Get the server connection. Used for testing only.</summary>
    /// <returns>The server connection.</returns>
    public CConnection GetServerConnection() => CConnection.Get();

    /// <summary>Get the server. Used for testing only.</summary>
    /// <returns>The server, or <see langword="null"/> when there is none.</returns>
    public Server? GetServer() => GetServerConnection().GetServer();

    /// <summary>Returns the document (for testing).</summary>
    /// <returns>The document, or <see langword="null"/> for a bare engine.</returns>
    protected object? GetDocument() => document;
}   //	DocumentEnine
