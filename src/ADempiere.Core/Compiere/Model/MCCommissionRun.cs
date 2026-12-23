using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Process;
using Compiere.Util;

// The generated X_C_CommissionRun exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Commission Run.
/// Line-for-line port of <c>org.compiere.model.MCCommissionRun</c> (366 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage11</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere/Model/Stage11/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Pairs with</b> the already ported <c>MCommissionRun</c> (the commission engine, Java
/// <c>MCommissionRun</c>): this class is the document wrapper around the same
/// <see cref="X_C_CommissionRun"/> row and implements the document workflow.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>System.currentTimeMillis()</c> -&gt; <see cref="DateTime.Now"/>; <c>StringBuffer</c> -&gt;
/// <see cref="StringBuilder"/>; flags are the <c>"Y"</c>/<c>"N"</c> strings.</para>
/// <para><b>Generated-base substitutions</b>: the generated <c>X_C_CommissionRun</c> does not emit the Java
/// <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> constants, so <see cref="DocActionInterface.ACTION_*"/>/
/// <see cref="DocActionInterface.STATUS_*"/> are used (the same values Java's <c>DocumentEngine</c>/<c>DocAction</c>
/// resolves to). The generated Java base supplies the <c>DocAction</c> members through <c>PO</c>; the ported bases do
/// not, so the same member block the ported <c>MCommissionRun</c>/<c>MAllocationHdr</c> use is declared here.</para>
/// <para><b>Absent dependency — documented substitution</b>: Java's <c>createPDF(File)</c> returns <see langword="null"/>
/// (the <c>ReportEngine</c> call is commented out) and <c>createPDF()</c> only creates a temp file for that dead path, so
/// the ported members return <see langword="null"/> and create no file (the same treatment the ported
/// <c>MCommissionRun</c> documents).</para>
/// <para><b>Gaps</b>: <c>DB.getDocumentNo(...)</c> is not ported, so <c>setDefiniteDocumentNo()</c> keeps the
/// overwrite-date behaviour but cannot assign a definite document number when <c>IsOverwriteSeqOnComplete</c> is set (a
/// warning is logged instead); the Java column-index lookup is preserved so the gap is reported only when Java would
/// have tried the sequence. <c>ModelValidationEngine</c>/<c>ModelValidator</c> are ported, so the Java
/// <c>TIMING_*</c> document hooks are called exactly as Java calls them.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in the port); <c>java.io.File</c>
/// (replaced by the path string the <see cref="DocActionInterface"/> port defines).</para>
/// </remarks>
public class MCCommissionRun : X_C_CommissionRun, DocActionInterface
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCCommissionRun));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_CommissionRun_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MCCommissionRun(IDictionary<string, object?> ctx, int C_CommissionRun_ID, string? trxName)
        : base(ctx, C_CommissionRun_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MCCommissionRun(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get Document Info.
    /// </summary>
    /// <returns>document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        return dt.Name + " " + DocumentNo;
    }	//	getDocumentInfo

    /// <summary>
    /// Create PDF.
    /// </summary>
    /// <returns>File or null.</returns>
    /// <remarks>Java creates a temp file only as the argument of the commented-out <c>ReportEngine</c> call; the port
    /// creates nothing and returns <see langword="null"/>.</remarks>
    public string? CreatePDF()
    {
        return null;
    }	//	getPDF

    /// <summary>
    /// Create PDF file.
    /// </summary>
    /// <param name="file">output file.</param>
    /// <returns>file if success.</returns>
    public string? CreatePDF(string? file)
    {
        _ = file;
        //	ReportEngine re = ReportEngine.get (getCtx(), ReportEngine.INVOICE, getC_Invoice_ID());
        //	if (re == null)
        return null;
        //	return re.getPDF(file);
    }	//	createPDF

    /// <summary>
    /// Process document.
    /// </summary>
    /// <param name="processAction">document action.</param>
    /// <returns>true if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }	//	processIt

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>
    /// Unlock Document.
    /// </summary>
    /// <returns>true if success.</returns>
    public bool UnlockIt()
    {
        s_log.Info("unlockIt - " + ToString());
        //	setProcessing(false);
        return true;
    }	//	unlockIt

    /// <summary>
    /// Invalidate Document.
    /// </summary>
    /// <returns>true if success.</returns>
    public bool InvalidateIt()
    {
        s_log.Info("invalidateIt - " + ToString());
        DocAction = DocActionInterface.ACTION_Prepare;
        return true;
    }	//	invalidateIt

    /// <summary>
    /// Prepare Document.
    /// </summary>
    /// <returns>new status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        s_log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        var dt = MDocType.Get(GetCtx(), C_DocType_ID);

        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), DateDoc, dt.DocBaseType, AD_Org_ID))
        {
            m_processMsg = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Add up Amounts
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
        if (!DocActionInterface.ACTION_Complete.Equals(DocAction))
        {
            DocAction = DocActionInterface.ACTION_Complete;
        }

        return DocActionInterface.STATUS_InProgress;
    }	//	prepareIt

    /// <summary>
    /// Approve Document.
    /// </summary>
    /// <returns>true if success.</returns>
    public bool ApproveIt()
    {
        s_log.Info("approveIt - " + ToString());
        IsApproved = "Y"; //	setIsApproved(true)
        return true;
    }	//	approveIt

    /// <summary>
    /// Reject Approval.
    /// </summary>
    /// <returns>true if success.</returns>
    public bool RejectIt()
    {
        s_log.Info("rejectIt - " + ToString());
        IsApproved = "N"; //	setIsApproved(false)
        return true;
    }	//	rejectIt

    /// <summary>
    /// Complete Document.
    /// </summary>
    /// <returns>new status (Complete, In Progress, Invalid, Waiting ..).</returns>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (!DocActionInterface.STATUS_InProgress.Equals(status))
            {
                return status;
            }
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Implicit Approval
        if (IsApproved != "Y") //	!isApproved()
        {
            ApproveIt();
        }

        s_log.Info(ToString());
        //

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        //	Set Definitive Document No
        SetDefiniteDocumentNo();

        Processed = "Y"; //	setProcessed(true)
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }	//	completeIt

    /// <summary>
    /// Set the definite document number after completed.
    /// </summary>
    private void SetDefiniteDocumentNo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        if (dt.IsOverwriteDateOnComplete == "Y") //	dt.isOverwriteDateOnComplete()
        {
            DateDoc = DateTime.Now; //	new Timestamp(System.currentTimeMillis())
        }

        if (dt.IsOverwriteSeqOnComplete == "Y") //	dt.isOverwriteSeqOnComplete()
        {
            var index = GetColumnIndex("C_DocType_ID"); //	p_info.getColumnIndex("C_DocType_ID")
            if (index == -1)
            {
                index = GetColumnIndex("C_DocTypeTarget_ID"); //	p_info.getColumnIndex("C_DocTypeTarget_ID")
            }

            if (index != -1) //	get based on Doc Type (might return null)
            {
                //	Java: value = DB.getDocumentNo(get_ValueAsInt(index), get_TrxName(), true); DB.getDocumentNo is
                //	not ported, so the definite number cannot be assigned.
                s_log.Warning("IsOverwriteSeqOnComplete is set but DB.getDocumentNo is not ported - number not overwritten");
            }
        }
    }

    /// <summary>
    /// Void Document. Same as Close.
    /// </summary>
    /// <returns>true if success.</returns>
    public bool VoidIt()
    {
        s_log.Info("voidIt - " + ToString());
        return CloseIt();
    }	//	voidIt

    /// <summary>
    /// Close Document. Cancel not delivered Quantities.
    /// </summary>
    /// <returns>true if success.</returns>
    public bool CloseIt()
    {
        s_log.Info("closeIt - " + ToString());

        //	Close Not delivered Qty
        DocAction = DocActionInterface.ACTION_None;
        return true;
    }	//	closeIt

    /// <summary>
    /// Reverse Correction.
    /// </summary>
    /// <returns>false.</returns>
    public bool ReverseCorrectIt()
    {
        s_log.Info("reverseCorrectIt - " + ToString());
        return false;
    }	//	reverseCorrectionIt

    /// <summary>
    /// Reverse Accrual - none.
    /// </summary>
    /// <returns>false.</returns>
    public bool ReverseAccrualIt()
    {
        s_log.Info("reverseAccrualIt - " + ToString());
        return false;
    }	//	reverseAccrualIt

    /// <summary>
    /// Re-activate.
    /// </summary>
    /// <returns>true if success.</returns>
    public bool ReActivateIt()
    {
        s_log.Info("reActivateIt - " + ToString());
        Processed = "N"; //	setProcessed(false)
        if (ReverseCorrectIt())
        {
            return true;
        }

        return false;
    }	//	reActivateIt

    /// <summary>
    /// Get Summary.
    /// </summary>
    /// <returns>Summary of Document.</returns>
    public string GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(DocumentNo);
        //	sb.append(": ").append(Msg.translate(getCtx(),"TotalLines")).append("=").append(getTotalLines())
        //		.append(" (#").append(getLines(false).length).append(")");
        //	 - Description
        if (Description is not null && Description.Length > 0)
        {
            sb.Append(" - ").Append(Description);
        }

        return sb.ToString();
    }	//	getSummary

    /// <summary>
    /// Get Process Message.
    /// </summary>
    /// <returns>clear text error message.</returns>
    public string? GetProcessMsg()
    {
        return m_processMsg;
    }	//	getProcessMsg

    /// <summary>
    /// Get Document Owner (Responsible).
    /// </summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        //	return getSalesRep_ID();
        return 0;
    }	//	getDoc_User_ID

    /// <summary>
    /// Get Document Approval Amount.
    /// </summary>
    /// <returns>amount.</returns>
    public decimal? GetApprovalAmt()
    {
        return null;	//	getTotalLines();
    }	//	getApprovalAmt

    /// <summary>
    /// Get Document Currency.
    /// </summary>
    /// <returns>C_Currency_ID.</returns>
    public int GetC_Currency_ID()
    {
        //	MPriceList pl = MPriceList.get(getCtx(), getM_PriceList_ID());
        //	return pl.getC_Currency_ID();
        return 0;
    }	//	getC_Currency_ID

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MCCommissionRun[")
            .Append(GetSummary()).Append(']');
        return sb.ToString();
    }

    // ---------------------------------------------------------------- DocAction members
    // The generated Java base supplies these through PO/X_C_CommissionRun; the ported bases do not, so they are
    // provided here (same block as the MCommissionRun/MAllocationHdr/MPayment ports).

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>PO.setDocAction</c>).</summary>
    /// <param name="docActionValue">Document action.</param>
    public void SetDocAction(string? docActionValue) => DocAction = docActionValue;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Document action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the value logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();
}
