using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// RMA Model.
/// Port of <c>org.compiere.model.MRMA</c> (924 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>java.util.List</c> → <see cref="List{T}"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>Env.ZERO</c> → <c>0m</c>; <c>java.io.File</c>/<c>ReportEngine</c> (PDF creation) is not ported, so
/// <see cref="CreatePDF"/> returns <see langword="null"/> (the Java failure path) and the
/// <c>createPDF(File)</c> overload is omitted.</para>
/// <para>Classes referenced by the Java source and used as ported here:
/// <see cref="MInOut"/>, <see cref="MInOutLine"/>, <see cref="MOrder"/>, <see cref="MInvoice"/>,
/// <see cref="MRMALine"/>, <see cref="MBPartner"/>, and the enclosing-namespace
/// <c>MOrg</c>/<c>MDocType</c>/<c>MDocTypeCounter</c>. Java's <c>getC_Order_ID()</c>, <c>getInOut_ID()</c>,
/// <c>getM_RMA_ID()</c> and <c>getAmt()</c> are the generated getters; their C# counterparts are the generated
/// properties.</para>
/// <para>Generated-base surrogates: <c>X_M_RMA</c> exposes <c>InOut_ID</c>, <c>C_Order_ID</c> and
/// <c>M_RMA_ID</c> as getter-only properties, so the Java generated setters are provided here as
/// <see cref="SetInOut_ID"/>, <see cref="SetC_Order_ID"/> and <see cref="SetM_RMA_ID"/>, which write the same
/// columns through the public <c>Set_ValueOfColumn</c>. Likewise the <c>set_ValueNoCheck</c> calls that the Java
/// <c>copyFrom</c> performs on <i>another</i> instance are replaced by <c>Set_ValueOfColumn</c> (the port rule
/// forbids calling the protected <c>Set_ValueNoCheck</c> on another instance).</para>
/// <para><c>PO.copyValues(from, to, client, org)</c> is replaced by <see cref="PO.CopyValues(PO,PO)"/> followed by
/// an explicit <c>SetClientOrg(client, org)</c>, because the ported <c>CopyValues</c> intentionally skips
/// client/organization (and key/standard columns). Java's <c>PO.getAllIDs</c> and
/// <c>Query.firstIdOnly</c> do not exist in this port and are replaced by
/// <see cref="Query.GetIDsAsList"/>.</para>
/// <para>Document processing: the Java class implements <c>org.compiere.process.DocAction</c> and delegates
/// <c>processIt</c> to <c>DocumentEngine</c>. The ported <see cref="Compiere.Process.DocAction"/> contract exists,
/// so it is implemented; the missing engine is reproduced locally as
/// <see cref="ProcessIt"/>/<c>ProcessAction</c>/<c>GetActionOptions</c>/<c>IsValidAction</c>, exactly as the
/// sibling port <see cref="MInOut"/> does (valid-action dispatch plus the resulting status transitions). Posting
/// (<c>Doc</c>) is not ported: <c>ACTION_Post</c> returns <see langword="false"/> and no document is ever posted.</para>
/// <para><c>DB.getDocumentNo(...)</c> is not ported, so the sequence part of <see cref="SetDefiniteDocumentNo"/>
/// logs a warning instead of renumbering the document (the Java RMA has no document date to overwrite).</para>
/// <para>Flag columns are "Y"/"N" strings: <see cref="SetProcessed"/> therefore binds <c>"Y"</c>/<c>"N"</c> to the
/// <c>Processed=?</c> parameter of its update statement where Java binds a <see cref="bool"/>.</para>
/// <para>Omitted Java members: <c>createPDF(File)</c> (needs <c>java.io.File</c>; see above). Everything else,
/// including the counter-document creation and the line copy, is ported.</para>
/// </remarks>
public class MRMA : X_M_RMA, DocActionInterface
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRMA));

    /// <summary>Lines.</summary>
    private MRMALine[]? m_lines;

    /// <summary>The Shipment.</summary>
    private MInOut? m_inout;

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Standard Constructor.</summary>
    public MRMA(IDictionary<string, object?> ctx, int M_RMA_ID, string? trxName)
        : base(ctx, M_RMA_ID, trxName)
    {
        if (M_RMA_ID == 0)
        {
            //	setName (null);
            //	setSalesRep_ID (0);
            //	setC_DocType_ID (0);
            //	setM_InOut_ID (0);
            SetDocAction(DocActionInterface.ACTION_Complete); // CO
            SetDocStatus(DocActionInterface.STATUS_Drafted); // DR
            IsApproved = "N";
            Processed = "N";
        }
    }

    /// <summary>Load Constructor.</summary>
    public MRMA(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    // ---------------------------------------------------------------- generated-setter surrogates

    /// <summary>Sets the shipment id (Java <c>setInOut_ID</c>; the property is getter-only).</summary>
    public void SetInOut_ID(int inOutId) => Set_ValueOfColumn(COLUMNNAME_InOut_ID, inOutId);

    /// <summary>Sets the order id (Java <c>setC_Order_ID</c>; the property is getter-only).</summary>
    public void SetC_Order_ID(int cOrderId) => Set_ValueOfColumn(COLUMNNAME_C_Order_ID, cOrderId);

    /// <summary>Sets the RMA id (Java <c>setM_RMA_ID</c>; the property is getter-only).</summary>
    public void SetM_RMA_ID(int mRmaId) => Set_ValueOfColumn(COLUMNNAME_M_RMA_ID, mRmaId);

    /// <summary>Sets the organization (Java generated setter; the property is getter-only).</summary>
    public void SetAD_Org_ID(int adOrgId) => Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, adOrgId);

    // ---------------------------------------------------------------- DocAction contract

    /// <inheritdoc />
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <inheritdoc />
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>setDocAction</c>).</summary>
    public void SetDocAction(string? docAction) => DocAction = docAction;

    /// <inheritdoc />
    public string? GetDocAction() => DocAction;

    /// <inheritdoc />
    public string? GetDocumentNo() => DocumentNo;

    /// <inheritdoc />
    public int GetTableID() => Get_Table_ID();

    /// <inheritdoc />
    public CLogger GetLogger() => Get_Logger();

    /// <inheritdoc />
    public string? GetTrxName() => Get_TrxName();

    // ---------------------------------------------------------------- data access

    /// <summary>Get Lines.</summary>
    public MRMALine[] GetLines(bool requery)
    {
        var lines = m_lines;
        if (lines is not null && !requery)
        {
            foreach (var line in lines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return lines;
        }

        var list = new Query(GetCtx(), X_M_RMALine.Table_Name, "M_RMA_ID=?", Get_TrxName())
            .SetParameters(M_RMA_ID)
            .SetOrderBy(MRMALine.COLUMNNAME_Line)
            .List<MRMALine>();

        m_lines = [.. list];
        return m_lines;
    }

    /// <summary>Get Lines as list (Java <c>getLinesAsList</c>).</summary>
    public List<MRMALine> GetLinesAsList()
        => new Query(GetCtx(), X_M_RMALine.Table_Name, "M_RMA_ID=?", Get_TrxName())
            .SetParameters(M_RMA_ID)
            .SetOrderBy(MRMALine.COLUMNNAME_Line)
            .List<MRMALine>();

    /// <summary>Get Shipment.</summary>
    public MInOut? GetShipment()
    {
        if (m_inout is null && InOut_ID != 0)
        {
            m_inout = new MInOut(GetCtx(), InOut_ID, Get_TrxName());
        }

        return m_inout;
    }

    /// <summary>Get Return for this RMA.</summary>
    public List<MInOut> GetReturns()
        => new Query(GetCtx(), X_M_InOut.Table_Name, "M_RMA_ID=?", Get_TrxName())
            .SetParameters(M_RMA_ID)
            .List<MInOut>();

    /// <summary>Get the original order on which the shipment/receipt defined is based upon.</summary>
    public MOrder? GetOriginalOrder()
    {
        var shipment = GetShipment();
        if (shipment is null || shipment.C_Order_ID == 0)
        {
            return null;
        }

        return new MOrder(GetCtx(), shipment.C_Order_ID, Get_TrxName());
    }

    /// <summary>Get the original invoice on which the shipment/receipt defined is based upon.</summary>
    public MInvoice? GetOriginalInvoice()
    {
        var shipment = GetShipment();
        if (shipment is null)
        {
            return null;
        }

        var invId = 0;

        if (shipment.C_Invoice_ID != 0)
        {
            invId = shipment.C_Invoice_ID;
        }
        else
        {
            const string SqlStmt = "SELECT C_Invoice_ID FROM C_Invoice WHERE C_Order_ID=?";
            invId = DB.GetSQLValueEx(null, SqlStmt, shipment.C_Order_ID);
        }

        if (invId <= 0)
        {
            return null;
        }

        return new MInvoice(GetCtx(), invId, Get_TrxName());
    }

    /// <summary>Set M_InOut_ID.</summary>
    public void SetM_InOut_ID(int M_InOut_ID)
    {
        SetInOut_ID(M_InOut_ID);
        C_Currency_ID = 0;
        Amt = 0m;
        C_BPartner_ID = 0;
        m_inout = null;
    }

    /// <summary>Get Document Info (untranslated).</summary>
    public string? GetDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        return dt.Name + " " + GetDocumentNo();
    }

    /// <summary>Create PDF.</summary>
    /// <remarks>
    /// Java creates a temporary file and delegates to the (unported) <c>ReportEngine</c>; both paths return
    /// <see langword="null"/>.
    /// </remarks>
    public string? CreatePDF()
    {
        Log.Severe("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        if (Processed == "Y")
        {
            return false;
        }

        if (DocActionInterface.STATUS_Invalid == GetDocStatus()
            || DocActionInterface.STATUS_Drafted == GetDocStatus()
            || DocActionInterface.STATUS_Unknown == GetDocStatus())
        {
            foreach (var rmaLine in GetLinesAsList())
            {
                rmaLine.DeleteEx(false, Get_TrxName());
            }

            return true;
        }

        return false;
    }

    /// <summary>Before Save: set BPartner and Currency.</summary>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord)
        {
            SetC_Order_ID(0);
        }

        GetShipment();
        //	Set BPartner
        if (C_BPartner_ID == 0)
        {
            if (m_inout is not null)
            {
                C_BPartner_ID = m_inout.C_BPartner_ID;
            }
        }

        //	Set Currency
        if (C_Currency_ID == 0)
        {
            if (m_inout is not null)
            {
                if (m_inout.C_Order_ID != 0)
                {
                    var order = new MOrder(GetCtx(), m_inout.C_Order_ID, Get_TrxName());
                    C_Currency_ID = order.C_Currency_ID;
                }
                else if (m_inout.C_Invoice_ID != 0)
                {
                    var invoice = new MInvoice(GetCtx(), m_inout.C_Invoice_ID, Get_TrxName());
                    C_Currency_ID = invoice.C_Currency_ID;
                }
            }
        }

        // Verification whether Shipment/Receipt matches RMA for sales transaction
        if (m_inout is not null && (m_inout.IsSOTrx == "Y") != (IsSOTrx == "Y"))
        {
            Log.SaveError("RMA.IsSOTrx <> InOut.IsSOTrx", "");
            return false;
        }

        return true;
    }

    // ---------------------------------------------------------------- document engine (local reproduction)

    /// <summary>Process document (Java <c>processIt</c>).</summary>
    /// <remarks>
    /// Java delegates to <c>DocumentEngine(this, getDocStatus()).processIt(processAction, getDocAction())</c>,
    /// which is not ported. This reproduces the engine's action parsing (first valid of process action / document
    /// action, then <c>ACTION_None</c> no-op and invalid-action exception), its dispatch and its status
    /// transitions. Role access, record locking and posting are absent.
    /// </remarks>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        string? action = null;
        if (IsValidAction(processAction)) //	WF Selection first
        {
            action = processAction;
        }
        else if (IsValidAction(GetDocAction() ?? "")) //	User Selection second
        {
            action = GetDocAction();
        }

        //	Nothing to do
        if (action is null)
        {
            if (DocActionInterface.ACTION_None == processAction
                || DocActionInterface.ACTION_None == GetDocAction())
            {
                Log.Info("**** No Action (Prc=" + processAction + "/Doc=" + GetDocAction() + ") " + this);
                return true;
            }

            throw new InvalidOperationException("Status=" + GetDocStatus()
                                                + " - Invalid Actions: Process=" + processAction
                                                + ", Doc=" + GetDocAction());
        }

        Log.Info("**** Action=" + action + " (Prc=" + processAction + "/Doc=" + GetDocAction() + ") " + this);
        var success = ProcessAction(action);
        Log.Fine("**** Action=" + action + " - Success=" + success);
        return success;
    }

    /// <summary>Dispatches one validated document action.</summary>
    private bool ProcessAction(string action)
    {
        switch (action)
        {
            case DocActionInterface.ACTION_Unlock:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!UnlockIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Drafted);
                return true;

            case DocActionInterface.ACTION_Invalidate:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!InvalidateIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Invalid);
                return true;

            case DocActionInterface.ACTION_Prepare:
                if (!IsValidAction(action))
                {
                    return false;
                }

                var preparedStatus = PrepareIt();
                SetDocStatus(preparedStatus);
                return DocActionInterface.STATUS_InProgress == preparedStatus;

            case DocActionInterface.ACTION_Approve:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ApproveIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Approved);
                return true;

            case DocActionInterface.ACTION_Reject:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!RejectIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_NotApproved);
                return true;

            case DocActionInterface.ACTION_Complete:
            case DocActionInterface.ACTION_WaitComplete:
                if (!IsValidAction(action))
                {
                    return false;
                }

                return PrepareThenCompleteIt();

            case DocActionInterface.ACTION_ReActivate:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReActivateIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_InProgress);
                return true;

            case DocActionInterface.ACTION_Reverse_Accrual:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReverseAccrualIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Reversed);
                return true;

            case DocActionInterface.ACTION_Reverse_Correct:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReverseCorrectIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Reversed);
                return true;

            case DocActionInterface.ACTION_Close:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!CloseIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Closed);
                return true;

            case DocActionInterface.ACTION_Void:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!VoidIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Voided);
                return true;

            case DocActionInterface.ACTION_Post:
                // GAP: the posting engine (Doc) is not ported.
                Log.Warning("Posting engine is not ported - ACTION_Post returns false for " + this);
                return false;

            default:
                return false;
        }
    }

    /// <summary>Prepare the document if needed, then complete it.</summary>
    private bool PrepareThenCompleteIt()
    {
        if (GetDocStatus() == DocActionInterface.STATUS_Drafted
            || GetDocStatus() == DocActionInterface.STATUS_Invalid) //	prepare if not prepared yet
        {
            var status = PrepareIt();
            SetDocStatus(status);
            if (DocActionInterface.STATUS_InProgress != status)
            {
                return false;
            }
        }

        var completedStatus = CompleteIt();
        SetDocStatus(completedStatus);
        return DocActionInterface.STATUS_Completed == completedStatus
               || DocActionInterface.STATUS_InProgress == completedStatus
               || DocActionInterface.STATUS_WaitingPayment == completedStatus
               || DocActionInterface.STATUS_WaitingConfirmation == completedStatus;
    }

    /// <summary>The actions valid for the current document status (Java <c>DocumentEngine.getActionOptions</c>).</summary>
    private string[] GetActionOptions()
    {
        var status = GetDocStatus();
        if (DocActionInterface.STATUS_Invalid == status)
        {
            return
            [
                DocActionInterface.ACTION_Prepare, DocActionInterface.ACTION_Invalidate,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_Drafted == status)
        {
            return
            [
                DocActionInterface.ACTION_Prepare, DocActionInterface.ACTION_Invalidate,
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_InProgress == status || DocActionInterface.STATUS_Approved == status)
        {
            return
            [
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_WaitComplete,
                DocActionInterface.ACTION_Approve, DocActionInterface.ACTION_Reject,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void,
                DocActionInterface.ACTION_Prepare
            ];
        }

        if (DocActionInterface.STATUS_NotApproved == status)
        {
            return
            [
                DocActionInterface.ACTION_Reject, DocActionInterface.ACTION_Prepare,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_WaitingPayment == status
            || DocActionInterface.STATUS_WaitingConfirmation == status)
        {
            return
            [
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_WaitComplete,
                DocActionInterface.ACTION_ReActivate, DocActionInterface.ACTION_Void,
                DocActionInterface.ACTION_Close
            ];
        }

        if (DocActionInterface.STATUS_Completed == status)
        {
            return
            [
                DocActionInterface.ACTION_Close, DocActionInterface.ACTION_ReActivate,
                DocActionInterface.ACTION_Reverse_Accrual, DocActionInterface.ACTION_Reverse_Correct,
                DocActionInterface.ACTION_Post, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_Closed == status)
        {
            return [DocActionInterface.ACTION_Post, DocActionInterface.ACTION_ReOpen];
        }

        if (DocActionInterface.STATUS_Reversed == status || DocActionInterface.STATUS_Voided == status)
        {
            return [DocActionInterface.ACTION_Post];
        }

        return [];
    }

    /// <summary>Whether the action is valid for the current status (Java <c>DocumentEngine.isValidAction</c>).</summary>
    private bool IsValidAction(string action)
    {
        foreach (var option in GetActionOptions())
        {
            if (option == action)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Unlock Document.</summary>
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        Processing = "N";
        return true;
    }

    /// <summary>Invalidate Document.</summary>
    public bool InvalidateIt()
    {
        Log.Info("invalidateIt - " + ToString());
        return true;
    }

    /// <summary>Prepare Document.</summary>
    public string? PrepareIt()
    {
        Log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        var lines = GetLines(false);
        if (lines.Length == 0)
        {
            m_processMsg = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        foreach (var line in lines)
        {
            if (!line.CheckQty())
            {
                m_processMsg = "@AmtReturned>Shipped@";
                return DocActionInterface.STATUS_Invalid;
            }
        }

        // Updates Amount
        Amt = GetTotalAmount();

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    public bool ApproveIt()
    {
        Log.Info("approveIt - " + ToString());
        IsApproved = "Y";
        return true;
    }

    /// <summary>Reject Approval.</summary>
    public bool RejectIt()
    {
        Log.Info("rejectIt - " + ToString());
        IsApproved = "N";
        return true;
    }

    /// <summary>Complete Document.</summary>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (DocActionInterface.STATUS_InProgress != status)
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
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        Log.Info("completeIt - " + ToString());

        //	Counter Documents
        var counter = CreateCounterDoc();
        if (counter is not null)
        {
            m_processMsg = "@CounterDoc@: RMA=" + counter.GetDocumentNo();
        }

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        // Set the definite document number after completed (if needed)
        SetDefiniteDocumentNo();

        //
        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_Close);
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Set the definite document number after completed.</summary>
    private void SetDefiniteDocumentNo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        /* No Document Date on RMA
        if (dt.isOverwriteDateOnComplete()) {
            setDate???(new Timestamp (System.currentTimeMillis()));
        }
        */
        if (dt.IsOverwriteSeqOnComplete == "Y")
        {
            // GAP: Java's DB.getDocumentNo(getC_DocType_ID(), get_TrxName(), true, this) is not ported.
            Log.Warning("DB.getDocumentNo is not ported - document number of " + GetDocumentNo() + " is kept");
        }
    }

    /// <summary>Create Counter Document.</summary>
    private MRMA? CreateCounterDoc()
    {
        //	Is this a counter doc ?
        if (Ref_RMA_ID > 0)
        {
            return null;
        }

        //	Org Must be linked to BPartner
        var org = MOrg.Get(GetCtx(), AD_Org_ID);
        var counterC_BPartner_ID = org.GetLinkedC_BPartner_ID(Get_TrxName());
        if (counterC_BPartner_ID == 0)
        {
            return null;
        }

        //	Business Partner needs to be linked to Org
        var bp = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
        var counterAD_Org_ID = bp.GetAD_OrgBP_ID_Int();
        if (counterAD_Org_ID == 0)
        {
            return null;
        }

        //	Document Type
        var C_DocTypeTarget_ID = 0;
        var counterDT = MDocTypeCounter.GetCounterDocType(GetCtx(), C_DocType_ID);
        if (counterDT is not null)
        {
            Log.Fine(counterDT.ToString());
            if (counterDT.IsCreateCounter != "Y" || counterDT.IsValid != "Y")
            {
                return null;
            }

            C_DocTypeTarget_ID = counterDT.Counter_C_DocType_ID;
        }
        else //	indirect
        {
            C_DocTypeTarget_ID = MDocTypeCounter.GetCounterDocType_ID(GetCtx(), C_DocType_ID);
            Log.Fine("Indirect C_DocTypeTarget_ID=" + C_DocTypeTarget_ID);
            if (C_DocTypeTarget_ID <= 0)
            {
                return null;
            }
        }

        //	Deep Copy
        var counter = CopyFrom(this, C_DocTypeTarget_ID, IsSOTrx != "Y", true, Get_TrxName());

        //
        counter.SetAD_Org_ID(counterAD_Org_ID);
        counter.C_BPartner_ID = counterC_BPartner_ID;
        counter.SaveEx(Get_TrxName());

        //	Update copied lines
        var counterLines = counter.GetLines(true);
        foreach (var counterLine in counterLines)
        {
            counterLine.SetClientOrg(counter);
            //
            counterLine.SaveEx(Get_TrxName());
        }

        Log.Fine(counter.ToString());

        //	Document Action
        if (counterDT is not null)
        {
            var docAction = counterDT.DocAction;
            if (docAction is not null)
            {
                counter.SetDocAction(docAction);
                counter.ProcessIt(docAction);
                counter.SaveEx(Get_TrxName());
            }
        }

        return counter;
    }

    /// <summary>Create a new RMA by copying.</summary>
    public static MRMA CopyFrom(MRMA from, int C_DocType_ID, bool isSOTrx, bool counter, string? trxName)
    {
        var to = new MRMA(from.GetCtx(), 0, null);
        to.Set_TrxName(trxName);
        PO.CopyValues(from, to);
        to.SetClientOrg(from.GetAD_Client_ID(), from.GetAD_Org_ID());
        to.Set_ValueOfColumn(COLUMNNAME_M_RMA_ID, 0);
        to.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
        to.DocStatus = DocActionInterface.STATUS_Drafted; //	Draft
        to.SetDocAction(DocActionInterface.ACTION_Complete);
        to.C_DocType_ID = C_DocType_ID;
        to.IsSOTrx = isSOTrx ? "Y" : "N";
        to.IsApproved = "N";
        to.Processed = "N";
        to.Processing = "N";

        to.Name = from.Name;
        to.Description = from.Description;
        to.SalesRep_ID = from.SalesRep_ID;
        to.Help = from.Help;
        to.M_RMAType_ID = from.M_RMAType_ID;
        to.Amt = from.Amt;

        to.SetC_Order_ID(0);
        //	Try to find Order/Shipment/Receipt link
        if (from.C_Order_ID != 0)
        {
            var peer = new MOrder(from.GetCtx(), from.C_Order_ID, from.Get_TrxName());
            if (peer.Ref_Order_ID != 0)
            {
                to.SetC_Order_ID(peer.Ref_Order_ID);
            }
        }

        if (from.InOut_ID != 0)
        {
            var peer = new MInOut(from.GetCtx(), from.InOut_ID, from.Get_TrxName());
            if (peer.Ref_InOut_ID != 0)
            {
                to.SetInOut_ID(peer.Ref_InOut_ID);
            }
        }

        to.Ref_RMA_ID = from.M_RMA_ID;

        to.SaveEx(trxName);
        if (counter)
        {
            from.Ref_RMA_ID = to.M_RMA_ID;
        }

        if (to.CopyLinesFrom(from, counter) == 0)
        {
            throw new InvalidOperationException("Could not create RMA Lines");
        }

        return to;
    }

    /// <summary>Copy Lines From other RMA.</summary>
    public int CopyLinesFrom(MRMA? otherRMA, bool counter)
    {
        if (Processed == "Y" || otherRMA is null)
        {
            return 0;
        }

        var fromLines = otherRMA.GetLines(false);
        var count = 0;
        foreach (var fromLine in fromLines)
        {
            var line = new MRMALine(GetCtx(), 0, null);
            line.Set_TrxName(Get_TrxName());
            PO.CopyValues(fromLine, line);
            if (counter) //	header
            {
                line.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
            }
            else
            {
                line.SetClientOrg(fromLine.GetAD_Client_ID(), fromLine.GetAD_Org_ID());
            }

            line.SetM_RMA_ID(M_RMA_ID);
            line.Set_ValueOfColumn(MRMALine.COLUMNNAME_M_RMALine_ID, 0); //	new
            if (counter)
            {
                line.Ref_RMALine_ID = fromLine.M_RMALine_ID;
                if (fromLine.M_InOutLine_ID != 0)
                {
                    var peer = new MInOutLine(GetCtx(), fromLine.M_InOutLine_ID, Get_TrxName());
                    if (peer.Ref_InOutLine_ID != 0)
                    {
                        line.M_InOutLine_ID = peer.Ref_InOutLine_ID;
                    }
                }
            }

            //
            line.Processed = "N";
            if (line.Save(Get_TrxName()))
            {
                count++;
            }

            //	Cross Link
            if (counter)
            {
                fromLine.Ref_RMALine_ID = line.M_RMALine_ID;
                fromLine.SaveEx(Get_TrxName());
            }
        }

        if (fromLines.Length != count)
        {
            Log.Severe("Line difference - From=" + fromLines.Length + " <> Saved=" + count);
        }

        return count;
    }

    /// <summary>Void Document.</summary>
    public bool VoidIt()
    {
        Log.Info("voidIt - " + ToString());
        // Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        var lines = GetLines(true);
        // Set Qty and Amt on all lines to be Zero
        foreach (var rmaLine in lines)
        {
            rmaLine.AddDescription(Msg.GetMsg(GetCtx(), "Voided") + " (" + rmaLine.Qty + ")");
            rmaLine.Qty = 0m;
            rmaLine.Amt = 0m;
            rmaLine.SaveEx();
        }

        AddDescription(Msg.GetMsg(GetCtx(), "Voided"));
        Amt = 0m;

        // After Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_None);
        return true;
    }

    /// <summary>Close Document.</summary>
    public bool CloseIt()
    {
        Log.Info("closeIt - " + ToString());
        // Before Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Reverse Correction.</summary>
    public bool ReverseCorrectIt()
    {
        Log.Info("reverseCorrectIt - " + ToString());
        // Before reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>Reverse Accrual - none.</summary>
    public bool ReverseAccrualIt()
    {
        Log.Info("reverseAccrualIt - " + ToString());
        // Before reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>Re-activate.</summary>
    public bool ReActivateIt()
    {
        Log.Info("reActivateIt - " + ToString());
        // Before reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>Set Processed. Propagate to Lines.</summary>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        if (GetID() <= 0)
        {
            return;
        }

        var noLine = DB.ExecuteUpdateEx("UPDATE M_RMALine SET Processed=? WHERE M_RMA_ID=?",
            new object?[] { processed ? "Y" : "N", GetID() },
            Get_TrxName());
        m_lines = null;
        Log.Fine("setProcessed - " + processed + " - Lines=" + noLine);
    }

    /// <summary>Add to Description.</summary>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    }

    /// <summary>Get the total amount based on the lines.</summary>
    public decimal GetTotalAmount()
    {
        var lines = GetLines(true);

        var amt = 0m;

        foreach (var line in lines)
        {
            amt += line.LineNetAmt ?? 0m;
        }

        return amt;
    }

    /// <summary>Updates the amount on the document.</summary>
    public void UpdateAmount()
    {
        Amt = GetTotalAmount();
    }

    /// <summary>Get Summary.</summary>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(GetDocumentNo());
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ").Append(Msg.Translate(GetCtx(), "Amt")).Append("=").Append(Amt)
            .Append(" (#").Append(GetLines(false).Length).Append(")");
        //	 - Description
        var description = Description;
        if (description is not null && description.Length > 0)
        {
            sb.Append(" - ").Append(description);
        }

        return sb.ToString();
    }

    /// <summary>Retrieves all the charge lines that are present on the document.</summary>
    public MRMALine[] GetChargeLines()
    {
        var whereClause = new StringBuilder();
        whereClause.Append("IsActive='Y' AND M_RMA_ID=");
        whereClause.Append(GetID());
        whereClause.Append(" AND C_Charge_ID IS NOT null");

        var rmaLineIds = new Query(GetCtx(), X_M_RMALine.Table_Name, whereClause.ToString(), Get_TrxName())
            .GetIDsAsList();

        var chargeLineList = new List<MRMALine>();

        foreach (var rmaLineId in rmaLineIds)
        {
            var rmaLine = new MRMALine(GetCtx(), rmaLineId, Get_TrxName());
            chargeLineList.Add(rmaLine);
        }

        return [.. chargeLineList];
    }

    /// <summary>Get whether Tax is included (based on the original order).</summary>
    public bool IsTaxIncluded()
    {
        var order = GetOriginalOrder();

        if (order is not null && order.GetID() != 0)
        {
            // Java calls MOrder.isTaxIncluded(), a private helper in the ported MOrder; the generated flag has the
            // same meaning.
            return order.IsTaxIncluded == "Y";
        }

        return true;
    }

    /// <summary>Get Process Message.</summary>
    public string? GetProcessMsg() => m_processMsg;

    /// <summary>Get Document Owner (Responsible).</summary>
    public int GetDoc_User_ID() => SalesRep_ID;

    /// <summary>Get Document Approval Amount.</summary>
    public decimal? GetApprovalAmt() => Amt;

    /// <summary>Get Document Currency.</summary>
    public int GetC_Currency_ID() => C_Currency_ID;

    /// <summary>Document Status is Complete or Closed.</summary>
    public bool IsComplete()
    {
        var ds = GetDocStatus();
        return DocActionInterface.STATUS_Completed == ds
               || DocActionInterface.STATUS_Closed == ds
               || DocActionInterface.STATUS_Reversed == ds;
    }
}
