using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Template for DocAction.
/// Port of <c>org.compiere.process.DocActionTemplate</c> (430 Java lines).
/// </summary>
/// <remarks>
/// <para>This is the skeleton class developers copy to implement a document action. In Java it extends <c>PO</c>,
/// implements <c>DocAction</c> with an all-default implementation and has a private constructor, so it is never
/// instantiated.</para>
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>java.io.File</c> → the PDF file path (<see cref="string"/>?), the same substitution the ported
/// <see cref="DocAction"/> contract documents. <c>File.createTempFile(prefix, suffix)</c> → a path built in
/// <see cref="System.IO.Path.GetTempPath"/>, with the same <c>get_TableName() + get_ID() + "_"</c> prefix and the
/// <c>.pdf</c> suffix.</item>
/// <item><c>serialVersionUID</c> is omitted (no Java serialization in .NET).</item>
/// <item><c>initPO</c> returns <c>null</c> in Java and the Java <c>PO</c> constructor then throws
/// <c>IllegalArgumentException("Invalid PO Info - null")</c>, which is why the template can never be constructed. The
/// ported <see cref="PO"/> constructor rejects a null <see cref="POInfo"/> and the overridden
/// <see cref="InitPO"/> return type is non-nullable, so the same failure is raised from <see cref="InitPO"/> with a
/// <see cref="NotSupportedException"/>.</item>
/// <item>The Java constructor calls <c>super(null)</c>. The ported <see cref="PO"/> constructor throws on a null
/// context, so the ambient <see cref="Env.GetCtx"/> is passed instead; the constructor still fails at
/// <see cref="InitPO"/> exactly where Java fails.</item>
/// <item><c>ModelValidationEngine</c>, <c>ModelValidator</c>, <c>DocumentEngine</c> and <c>MDocType</c> are ported, so
/// the calls are the real ported calls. Java's inherited <c>log</c> is a class logger; <see cref="Log"/> is that logger
/// here, while the <see cref="DocAction"/> contract's <see cref="GetLogger"/> bridges to
/// <see cref="PO.Get_Logger"/>.</item>
/// <item>The commented-out Java code blocks (period-open check, line count, approval/processed flags, report engine
/// PDF, definite document number) are kept as comments, as in Java.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c>, and the actual creation of the temporary PDF file in
/// <see cref="CreatePDF()"/> (Java creates it only to pass it to <c>createPDF(File)</c>, whose body discards it and
/// returns <see langword="null"/>; the template can never be instantiated, so the file is never created here).</para>
/// </remarks>
public class DocActionTemplate : PO, DocAction
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DocActionTemplate));

    /// <summary>
    /// DocActionTemplate.
    /// </summary>
    /// <remarks>Java's constructor is private, so the class cannot be subclassed or instantiated there either.</remarks>
    private DocActionTemplate()
        : base(Env.GetCtx())
    {
    }	//	DocActionTemplate

    /// <summary>
    /// Init PO.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always: Java's <c>initPO</c> returns <see langword="null"/>, which the Java
    /// PO constructor rejects as invalid PO info.</exception>
    protected override POInfo InitPO(IDictionary<string, object?> ctx)
        => throw new NotSupportedException("Invalid PO Info - null");	//	Java: return null;

    /// <inheritdoc />
    protected override int Get_AccessLevel()
    {
        return 0;
    }

    /// <summary>
    /// Get Document Info.
    /// </summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), 0);
        return dt.Name + " " + GetDocumentNo();
    }	//	getDocumentInfo

    /// <summary>
    /// Create PDF.
    /// </summary>
    /// <returns>File path or <see langword="null"/>.</returns>
    public string? CreatePDF()
    {
        try
        {
            //	Java: File temp = File.createTempFile(get_TableName()+get_ID()+"_", ".pdf"); return createPDF (temp);
            var temp = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                Get_TableName() + GetID() + "_" + Guid.NewGuid().ToString("N") + ".pdf");
            return CreatePDF(temp);
        }
        catch (Exception e)
        {
            Log.Severe("Could not create PDF - " + e.Message);
        }

        return null;
    }	//	getPDF

    /// <summary>
    /// Create PDF file.
    /// </summary>
    /// <param name="file">Output file.</param>
    /// <returns>File if success.</returns>
    public string? CreatePDF(string file)
    {
        //	ReportEngine re = ReportEngine.get (getCtx(), ReportEngine.INVOICE, getC_Invoice_ID());
        //	if (re == null)
        return null;
        //	return re.getPDF(file);
    }	//	createPDF

    /// <summary>
    /// Process document.
    /// </summary>
    /// <param name="processAction">Document action.</param>
    /// <returns><see langword="true"/> if performed.</returns>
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
    /// <returns><see langword="true"/> if success.</returns>
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        //	setProcessing(false);
        return true;
    }	//	unlockIt

    /// <summary>
    /// Invalidate Document.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool InvalidateIt()
    {
        Log.Info("invalidateIt - " + ToString());
        //	setDocAction(DOCACTION_Prepare);
        return true;
    }	//	invalidateIt

    /// <summary>
    /// Prepare Document.
    /// </summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        Log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocAction.STATUS_Invalid;
        }

        /**
        MDocType dt = MDocType.get(getCtx(), getC_DocTypeTarget_ID());

        //	Std Period open?
        if (!MPeriod.isOpen(getCtx(), getDateAcct(), dt.getDocBaseType()))
        {
            m_processMsg = "@PeriodClosed@";
            return DocAction.STATUS_Invalid;
        }
        MLine[] lines = getLines(false);
        if (lines.length == 0)
        {
            m_processMsg = "@NoLines@";
            return DocAction.STATUS_Invalid;
        }
        **/
        //	Add up Amounts
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocAction.STATUS_Invalid;
        }

        m_justPrepared = true;
        //	if (!DOCACTION_Complete.equals(getDocAction()))
        //		setDocAction(DOCACTION_Complete);
        return DocAction.STATUS_InProgress;
    }	//	prepareIt

    /// <summary>
    /// Approve Document.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool ApproveIt()
    {
        Log.Info("approveIt - " + ToString());
        //	setIsApproved(true);
        return true;
    }	//	approveIt

    /// <summary>
    /// Reject Approval.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool RejectIt()
    {
        Log.Info("rejectIt - " + ToString());
        //	setIsApproved(false);
        return true;
    }	//	rejectIt

    /// <summary>
    /// Complete Document.
    /// </summary>
    /// <returns>New status (Complete, In Progress, Invalid, Waiting ..).</returns>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (DocAction.STATUS_InProgress != status)
            {
                return status;
            }
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (m_processMsg is not null)
        {
            return DocAction.STATUS_Invalid;
        }

        //	Implicit Approval
        //	if (!isApproved())
        ApproveIt();
        Log.Info(ToString());
        //

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
            return DocAction.STATUS_Invalid;
        }

        // setDefiniteDocumentNo();

        //	setProcessed(true);
        //	setDocAction(DOCACTION_Close);
        return DocAction.STATUS_Completed;
    }	//	completeIt

    /**
     * 	Set the definite document number after completed
     */
    /*
    private void setDefiniteDocumentNo() {
        MDocType dt = MDocType.get(getCtx(), getC_DocType_ID());
        if (dt.isOverwriteDateOnComplete()) {
            setDateInvoiced(new Timestamp (System.currentTimeMillis()));
        }
        if (dt.isOverwriteSeqOnComplete()) {
            String value = null;
            int index = p_info.getColumnIndex("C_DocType_ID");
            if (index == -1)
                index = p_info.getColumnIndex("C_DocTypeTarget_ID");
            if (index != -1)		//	get based on Doc Type (might return null)
                value = DB.getDocumentNo(get_ValueAsInt(index), get_TrxName(), true);
            if (value != null) {
                setDocumentNo(value);
            }
        }
    }
    */

    /// <summary>
    /// Void Document. Same as Close.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool VoidIt()
    {
        Log.Info("voidIt - " + ToString());
        return CloseIt();
    }	//	voidIt

    /// <summary>
    /// Close Document. Cancel not delivered Quantities.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool CloseIt()
    {
        Log.Info("closeIt - " + ToString());

        //	Close Not delivered Qty
        //	setDocAction(DOCACTION_None);
        return true;
    }	//	closeIt

    /// <summary>
    /// Reverse Correction.
    /// </summary>
    /// <returns><see langword="false"/>.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info("reverseCorrectIt - " + ToString());
        return false;
    }	//	reverseCorrectionIt

    /// <summary>
    /// Reverse Accrual - none.
    /// </summary>
    /// <returns><see langword="false"/>.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info("reverseAccrualIt - " + ToString());
        return false;
    }	//	reverseAccrualIt

    /// <summary>
    /// Re-activate.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    public bool ReActivateIt()
    {
        Log.Info("reActivateIt - " + ToString());
        //	setProcessed(false);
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
    public string? GetSummary()
    {
        var sb = new System.Text.StringBuilder();
        //	sb.append(getDocumentNo());
        //	: Total Lines = 123.00 (#1)
        //	sb.append(": ")
        //		.append(Msg.translate(getCtx(),"TotalLines")).append("=").append(getTotalLines())
        //		.append(" (#").append(getLines(false).length).append(")");
        //	 - Description
        //	if (getDescription() != null && getDescription().length() > 0)
        //		sb.append(" - ").append(getDescription());
        return sb.ToString();
    }	//	getSummary

    /// <summary>
    /// Get Document no.
    /// </summary>
    /// <returns>Document No.</returns>
    public string? GetDocumentNo()
    {
        return "-";
    }	//	getDocumentNo

    /// <summary>
    /// Get Process Message.
    /// </summary>
    /// <returns>Clear text error message.</returns>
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
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt()
    {
        return null;	//getTotalLines();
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

    /// <summary>
    /// Set Doc Status.
    /// </summary>
    /// <param name="newStatus">Status.</param>
    public void SetDocStatus(string? newStatus)
    {
    }

    /// <summary>
    /// Get Doc Status.
    /// </summary>
    /// <returns>Doc status.</returns>
    public string? GetDocStatus()
    {
        return null;
    }

    /// <summary>
    /// Get Doc Action.
    /// </summary>
    /// <returns>Doc action.</returns>
    public string? GetDocAction()
    {
        return null;
    }

    /// <summary>
    /// Save.
    /// </summary>
    /// <returns><see langword="false"/>.</returns>
    public override bool Save()
    {
        return false;
    }

    // ---------------------------------------------------------------- DocAction contract bridges

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract; Java <c>get_TrxName</c>).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();
}	//	DocActionTemplate
