using System.Collections.Generic;

namespace Compiere.Process;

/// <summary>
/// Document action contract implemented by documents that support the action workflow.
/// Port of <c>org.compiere.process.DocAction</c>.
/// </summary>
/// <remarks>
/// Deviation: Java's <c>createPDF</c> returns a <c>java.io.File</c>; the port returns the PDF file path.
/// </remarks>
public interface DocAction
{
    /// <summary>Complete.</summary>
    public const string ACTION_Complete = "CO";
    /// <summary>Wait complete.</summary>
    public const string ACTION_WaitComplete = "WC";
    /// <summary>Approve.</summary>
    public const string ACTION_Approve = "AP";
    /// <summary>Reject.</summary>
    public const string ACTION_Reject = "RJ";
    /// <summary>Post.</summary>
    public const string ACTION_Post = "PO";
    /// <summary>Void.</summary>
    public const string ACTION_Void = "VO";
    /// <summary>Close.</summary>
    public const string ACTION_Close = "CL";
    /// <summary>Reverse - correct.</summary>
    public const string ACTION_Reverse_Correct = "RC";
    /// <summary>Reverse - accrual.</summary>
    public const string ACTION_Reverse_Accrual = "RA";
    /// <summary>Re-activate.</summary>
    public const string ACTION_ReActivate = "RE";
    /// <summary>None.</summary>
    public const string ACTION_None = "--";
    /// <summary>Prepare.</summary>
    public const string ACTION_Prepare = "PR";
    /// <summary>Unlock.</summary>
    public const string ACTION_Unlock = "XL";
    /// <summary>Invalidate.</summary>
    public const string ACTION_Invalidate = "IN";
    /// <summary>Re-open.</summary>
    public const string ACTION_ReOpen = "OP";

    /// <summary>Drafted.</summary>
    public const string STATUS_Drafted = "DR";
    /// <summary>Completed.</summary>
    public const string STATUS_Completed = "CO";
    /// <summary>Approved.</summary>
    public const string STATUS_Approved = "AP";
    /// <summary>Invalid.</summary>
    public const string STATUS_Invalid = "IN";
    /// <summary>Not approved.</summary>
    public const string STATUS_NotApproved = "NA";
    /// <summary>Voided.</summary>
    public const string STATUS_Voided = "VO";
    /// <summary>Reversed.</summary>
    public const string STATUS_Reversed = "RE";
    /// <summary>Closed.</summary>
    public const string STATUS_Closed = "CL";
    /// <summary>Unknown.</summary>
    public const string STATUS_Unknown = "??";
    /// <summary>In progress.</summary>
    public const string STATUS_InProgress = "IP";
    /// <summary>Waiting payment.</summary>
    public const string STATUS_WaitingPayment = "WP";
    /// <summary>Waiting confirmation.</summary>
    public const string STATUS_WaitingConfirmation = "WC";

    /// <summary>AD_Reference_ID of the document action list.</summary>
    public const int AD_REFERENCE_ID = 135;

    /// <summary>AD_Reference_ID of the document status list.</summary>
    public const int DOCSTATUS_AD_REFERENCE_ID = 131;

    /// <summary>Sets the document status.</summary>
    void SetDocStatus(string? newStatus);

    /// <summary>The document status.</summary>
    string? GetDocStatus();

    /// <summary>Executes the action.</summary>
    bool ProcessIt(string action);

    /// <summary>Unlocks the document.</summary>
    bool UnlockIt();

    /// <summary>Invalidates the document.</summary>
    bool InvalidateIt();

    /// <summary>Prepares the document.</summary>
    string? PrepareIt();

    /// <summary>Approves the document.</summary>
    bool ApproveIt();

    /// <summary>Rejects the document.</summary>
    bool RejectIt();

    /// <summary>Completes the document.</summary>
    string? CompleteIt();

    /// <summary>Voids the document.</summary>
    bool VoidIt();

    /// <summary>Closes the document.</summary>
    bool CloseIt();

    /// <summary>Reverses the document (correct).</summary>
    bool ReverseCorrectIt();

    /// <summary>Reverses the document (accrual).</summary>
    bool ReverseAccrualIt();

    /// <summary>Re-activates the document.</summary>
    bool ReActivateIt();

    /// <summary>The summary.</summary>
    string? GetSummary();

    /// <summary>The document number.</summary>
    string? GetDocumentNo();

    /// <summary>The document info.</summary>
    string? GetDocumentInfo();

    /// <summary>Creates the PDF (returns the file path).</summary>
    string? CreatePDF();

    /// <summary>The process message.</summary>
    string? GetProcessMsg();

    /// <summary>The user of the document.</summary>
    int GetDoc_User_ID();

    /// <summary>The currency.</summary>
    int GetC_Currency_ID();

    /// <summary>The approval amount.</summary>
    decimal? GetApprovalAmt();

    /// <summary>The client.</summary>
    int GetAD_Client_ID();

    /// <summary>The organization.</summary>
    int GetAD_Org_ID();

    /// <summary>The document action.</summary>
    string? GetDocAction();

    /// <summary>Saves the document.</summary>
    bool Save();

    /// <summary>Saves the document and throws on failure.</summary>
    void SaveEx();

    /// <summary>The context.</summary>
    IDictionary<string, object?> GetCtx();

    /// <summary>The record id.</summary>
    int GetID();

    /// <summary>The table id.</summary>
    int GetTableID();

    /// <summary>The logger.</summary>
    Util.CLogger GetLogger();

    /// <summary>The transaction name.</summary>
    string? GetTrxName();
}
