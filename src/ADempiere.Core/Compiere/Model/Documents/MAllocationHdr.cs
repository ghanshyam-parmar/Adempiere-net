using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Cost;
using Compiere.Process;
using Compiere.Util;

// The generated X_C_AllocationHdr exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Payment Allocation Model.
/// Allocation trigger updates the business partner.
/// Port of <c>org.compiere.model.MAllocationHdr</c> (1,274 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -> C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>;
/// <c>PreparedStatement</c> -> <c>DB.PrepareStatement(sql, parameters, trxName)</c>;
/// <c>java.math.BigDecimal</c> -> <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -> <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -> <c>0m</c>; <c>System.currentTimeMillis()</c> -> <see cref="DateTime.Now"/>.</description></item>
/// <item><description>The Java generated <c>X_C_AllocationHdr</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are
/// not emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used; <c>MDocType.DOCBASETYPE_PaymentAllocation</c>/<c>MPeriodControl.DOCBASETYPE_PaymentAllocation</c> are
/// declared here as <c>DOCBASETYPE_PaymentAllocation</c> with the Java value (<c>"CMA"</c>).</description></item>
/// <item><description>Flag columns are <c>"Y"</c>/<c>"N"</c> strings; <c>setProcessed(boolean)</c> (Java override) is
/// exposed as <see cref="SetProcessed"/> because the generated <c>Processed</c> property setter cannot be overridden.
/// <c>setPosted</c>/<c>setProcessing</c>/<c>setIsApproved</c>/<c>setIsManual</c> map to their generated property
/// setters.</description></item>
/// <item><description><c>java.util.Optional</c> and <c>java.util.stream</c> pipelines are written as plain loops with
/// the same order of effects; <c>AtomicReference</c>/<c>AtomicInteger</c> become ordinary locals.</description></item>
/// <item><description><c>Env.getContextAsDate(ctx, "#Date")</c> has no counterpart in the ported <see cref="Env"/>;
/// <see cref="GetContextAsDate"/> reproduces it (today when the context value is missing, as Java does).</description></item>
/// <item><description><c>MConversionRate</c> lives in <c>Compiere.Model.Cost</c>
/// (<c>convertBase</c>/<c>convert</c>/<c>getErrorMessage</c> -> <c>ConvertBase</c>/<c>Convert</c>/<c>GetErrorMessage</c>).
/// Java's <c>BigDecimal.scale()</c>/<c>setScale(p, RoundingMode.HALF_UP)</c> have no direct <see cref="decimal"/>
/// counterpart: <see cref="DecimalScale"/> reads the CLR scale and rounding uses
/// <see cref="MidpointRounding.AwayFromZero"/> (the nearest CLR equivalent of HALF_UP).</description></item>
/// <item><description><c>MClient.getC_Currency_ID()</c> has no equivalent on the ported <see cref="MClient"/> (AD_Client
/// has no currency column in this dictionary); the accounting-schema currency is read from
/// <see cref="MClientInfo.GetC_Currency_ID"/>, which is what Java's method resolves to.</description></item>
/// <item><description><c>MInvoice</c> is being ported in parallel; the peer file (<c>MInvoice.PartB.cs</c>) provides the
/// allocation members called here - <c>getOpenAmt()</c>/<c>getAllocatedAmt(boolean)</c>/<c>testAllocation()</c> - so no
/// invoice-side behaviour is duplicated. The invoice is otherwise used through its generated properties
/// (<c>C_BPartner_ID</c>, <c>DateAcct</c>, <c>C_Currency_ID</c>, <c>C_ConversionType_ID</c>, <c>IsSOTrx</c>,
/// <c>DocumentNo</c>) and its <c>isSOTrx()</c> member.</description></item>
/// <item><description><c>MPayment.getReversal()</c> (Java generated navigation getter) becomes
/// <see cref="MPayment.GetReversal"/>; it returns <see langword="null"/> when no reversal is set.</description></item>
/// <item><description><c>serialVersionUID</c> is omitted (no Java serialization in .NET).</description></item>
/// </list>
/// <para>Gaps (unported dependencies):</para>
/// <list type="bullet">
/// <item><description><c>org.compiere.acct.Doc</c> (the posting engine) is not ported: the ported
/// <see cref="DocumentEngine"/> validates and then cannot create the posting document, so
/// <c>processIt("PO")</c> keeps the validation path only. Statuses are stored exactly as Java stores them.</description></item>
/// <item><description><c>DB.getDatabase().forUpdate(partner, 0)</c> has no counterpart (the ported <see cref="DB"/>
/// exposes no database object); the row lock is omitted and noted at the call site.</description></item>
/// <item><description><c>DB.getDocumentNo(...)</c> is not ported, so <see cref="CopyFrom"/> keeps Java's
/// "document number = null" and relies on the sequence assigned while saving.</description></item>
/// <item><description>Java's deprecated, never-called <c>updateBP(HashSet&lt;Integer&gt;)</c> is omitted (unused
/// member) - the used variant is <see cref="UpdateBP"/>.</description></item>
/// </list>
/// </remarks>
public sealed class MAllocationHdr : X_C_AllocationHdr, DocActionInterface, DocumentReversalEnabled
{
    /// <summary>Document base type of a payment allocation (Java <c>MDocType.DOCBASETYPE_PaymentAllocation</c>).</summary>
    private const string DOCBASETYPE_PaymentAllocation = "CMA";

    /// <summary>Tolerance for the open-balance difference (Java <c>BigDecimal.valueOf(0.02)</c>).</summary>
    private static readonly decimal TOLERANCE = 0.02m;

    /// <summary>Get Allocations of Payment.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cPaymentId">Payment.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Allocations of payment.</returns>
    public static MAllocationHdr[] GetOfPayment(IDictionary<string, object?> ctx, int cPaymentId, string? trxName)
    {
        const string sql = "SELECT * FROM C_AllocationHdr h "
                           + "WHERE IsActive='Y'"
                           + " AND EXISTS (SELECT * FROM C_AllocationLine l "
                           + "WHERE h.C_AllocationHdr_ID=l.C_AllocationHdr_ID AND l.C_Payment_ID=?)";
        var list = new List<MAllocationHdr>();
        try
        {
            using var statement = DB.PrepareStatement(sql, [cPaymentId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MAllocationHdr(ctx, reader, trxName));
            }
        }
        catch (Exception e)
        {
            logger.Log(LogLevel.Severe, sql, e);
        }

        return [.. list];
    }

    /// <summary>Get Allocations of Invoice.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cInvoiceId">Invoice.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Allocations of the invoice.</returns>
    public static MAllocationHdr[] GetOfInvoice(IDictionary<string, object?> ctx, int cInvoiceId, string? trxName)
    {
        const string sql = "SELECT * FROM C_AllocationHdr h "
                           + "WHERE IsActive='Y'"
                           + " AND EXISTS (SELECT * FROM C_AllocationLine l "
                           + "WHERE h.C_AllocationHdr_ID=l.C_AllocationHdr_ID AND l.C_Invoice_ID=?)";
        var list = new List<MAllocationHdr>();
        try
        {
            using var statement = DB.PrepareStatement(sql, [cInvoiceId], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MAllocationHdr(ctx, reader, trxName));
            }
        }
        catch (Exception e)
        {
            logger.Log(LogLevel.Severe, sql, e);
        }

        return [.. list];
    }

    /// <summary>Get Allocations of Cash.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCashId">Cash ID.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Allocations of the cash.</returns>
    public static MAllocationHdr[] GetOfCash(IDictionary<string, object?> ctx, int cCashId, string? trxName)
    {
        const string whereClause = "IsActive='Y'"
                                   + " AND EXISTS (SELECT 1 FROM C_CashLine cl, C_AllocationLine al "
                                   + "where cl.C_Cash_ID=? and al.C_CashLine_ID=cl.C_CashLine_ID "
                                   + "AND C_AllocationHdr.C_AllocationHdr_ID=al.C_AllocationHdr_ID)";
        //	Java: MTable.get (ctx, I_C_AllocationHdr.Table_ID).createQuery (whereClause, trxName); the ported Query takes
        //	the table name, which resolves to the same AD_Table.
        var list = new Query(ctx, I_C_AllocationHdr.Table_Name, whereClause, trxName)
            .SetParameters(cCashId)
            .List<MAllocationHdr>();
        return [.. list];
    }

    /// <summary>Logger.</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(MAllocationHdr));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cAllocationHdrId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MAllocationHdr(IDictionary<string, object?> ctx, int cAllocationHdrId, string? trxName)
        : base(ctx, cAllocationHdrId, trxName)
    {
        if (cAllocationHdrId == 0)
        {
            //	setDocumentNo (null);
            DateTrx = DateTime.Now;
            DateAcct = DateTrx;
            DocAction = DocActionInterface.ACTION_Complete; //	CO
            DocStatus = DocActionInterface.STATUS_Drafted; //	DR
            //	setC_Currency_ID (0);
            ApprovalAmt = 0m; //	Env.ZERO
            IsApproved = "N";
            IsManual = "N";
            //
            Posted = "N";
            Processed = "N";
            Processing = "N";
        }
    }

    /// <summary>Mandatory New Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="isManual">Manual transaction.</param>
    /// <param name="dateTrx">Date (if null, today).</param>
    /// <param name="cCurrencyId">Currency.</param>
    /// <param name="description">Description.</param>
    /// <param name="trxName">Transaction.</param>
    public MAllocationHdr(IDictionary<string, object?> ctx, bool isManual, DateTime? dateTrx,
        int cCurrencyId, string? description, string? trxName)
        : this(ctx, 0, trxName)
    {
        IsManual = isManual ? "Y" : "N";
        if (dateTrx is not null)
        {
            DateTrx = dateTrx;
            DateAcct = dateTrx;
        }

        C_Currency_ID = cCurrencyId;
        if (description is not null)
        {
            Description = description;
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MAllocationHdr(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Lines.</summary>
    private MAllocationLine[]? m_lines;

    /// <summary>Get Lines.</summary>
    /// <param name="requery">If true requery.</param>
    /// <returns>Lines.</returns>
    public MAllocationLine[] GetLines(bool requery)
    {
        if (m_lines is not null && m_lines.Length != 0 && !requery)
        {
            foreach (var line in m_lines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return m_lines;
        }

        //
        const string sql = "SELECT * FROM C_AllocationLine WHERE C_AllocationHdr_ID=?";
        var list = new List<MAllocationLine>();
        try
        {
            using var statement = DB.PrepareStatement(sql, [C_AllocationHdr_ID], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var line = new MAllocationLine(GetCtx(), reader, Get_TrxName());
                line.SetParent(this);
                list.Add(line);
            }
        }
        catch (Exception e)
        {
            logger.Log(LogLevel.Severe, sql, e);
        }

        //
        m_lines = [.. list];
        return m_lines;
    }

    /// <summary>Set Processed.</summary>
    /// <param name="processed">Processed.</param>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        if (GetID() == 0)
        {
            return;
        }

        var sql = "UPDATE C_AllocationHdr SET Processed='"
                  + (processed ? "Y" : "N")
                  + "' WHERE C_AllocationHdr_ID=" + C_AllocationHdr_ID;
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        m_lines = null;
        logger.Fine(processed + " - #" + no);
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>Whether the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (C_DocType_ID <= 0)
        {
            //	Java: stream of MDocType.getOfDocBaseType(...) sorted by isDefault descending, then findFirst.
            MDocType? defaultDocType = null;
            MDocType? firstDocType = null;
            foreach (var docType in MDocType.GetOfDocBaseType(GetCtx(), DOCBASETYPE_PaymentAllocation))
            {
                firstDocType ??= docType;
                if (docType.IsDefault == "Y")
                {
                    defaultDocType = docType;
                    break;
                }
            }

            var selectedDocType = defaultDocType ?? firstDocType;
            if (selectedDocType is not null)
            {
                C_DocType_ID = selectedDocType.C_DocType_ID;
            }

            if (C_DocType_ID <= 0)
            {
                throw new AdempiereException("@C_DocType_ID@ @FillMandatory@");
            }
        }

        //	Changed from Not to Active
        if (!newRecord && Is_ValueChanged(COLUMNNAME_IsActive) && IsActive == "Y")
        {
            logger.Severe("Cannot Re-Activate deactivated Allocations");
            return false;
        }

        return true;
    }

    /// <summary>Before Delete.</summary>
    /// <returns><see langword="true"/> when the accounting was deleted.</returns>
    protected override bool BeforeDelete()
    {
        var trxName = Get_TrxName();
        if (global::Compiere.Util.Util.IsEmpty(trxName))
        {
            logger.Warning("No transaction");
        }

        if (Posted == "Y")
        {
            MPeriod.TestPeriodOpen(GetCtx(), DateTrx, DOCBASETYPE_PaymentAllocation, AD_Org_ID);
            Posted = "N";
            MFactAcct.DeleteEx(X_C_AllocationHdr.Table_ID, GetID(), trxName);
        }

        //	Mark as Inactive
        IsActive = "N"; //	updated DB for line delete/process
        const string sql = "UPDATE C_AllocationHdr SET IsActive='N' WHERE C_AllocationHdr_ID=?";
        DB.ExecuteUpdate(sql, [C_AllocationHdr_ID], trxName);

        //	Unlink
        GetLines(true);
        if (!UpdateBP(true))
        {
            return false;
        }

        foreach (var allocationLine in GetLines(false))
        {
            allocationLine.DeleteEx(true, trxName);
        }

        return true;
    }

    /// <summary>After Save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        return success;
    }

    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns>True if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMessage = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }

    /// <summary>Process Message.</summary>
    private string? m_processMessage;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Unlock Document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        logger.Info(ToString());
        Processing = "N";
        return true;
    }

    /// <summary>Invalidate Document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        logger.Info(ToString());
        DocAction = DocActionInterface.ACTION_Prepare;
        return true;
    }

    /// <summary>Prepare Document.</summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        logger.Info(ToString());
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Std Period open?
        MPeriod.TestPeriodOpen(GetCtx(), DateAcct, DOCBASETYPE_PaymentAllocation, AD_Org_ID);
        GetLines(false);
        if (m_lines is null || m_lines.Length == 0)
        {
            m_processMessage = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        var allocationLines = GetLines(false);
        //	Stop the Document Workflow if invoice to allocate is as paid
        if (!IsReversal())
        {
            foreach (var allocationLine in allocationLines)
            {
                if (allocationLine.C_Invoice_ID == 0)
                {
                    continue;
                }

                const string whereClause = I_C_Invoice.COLUMNNAME_C_Invoice_ID + "=? AND "
                                           + I_C_Invoice.COLUMNNAME_IsPaid + "=? AND "
                                           + I_C_Invoice.COLUMNNAME_DocStatus + " NOT IN (?,?)";
                var invoiceIsPaid = new Query(GetCtx(), I_C_Invoice.Table_Name, whereClause, Get_TrxName())
                    .SetClient_ID()
                    .SetParameters(allocationLine.C_Invoice_ID, "Y",
                        DocActionInterface.STATUS_Voided, DocActionInterface.STATUS_Reversed)
                    .Match();
                if (invoiceIsPaid)
                {
                    throw new AdempiereException("@ValidationError@ @C_Invoice_ID@ @IsPaid@");
                }
            }
        }

        //	Add up Amounts & validate
        var approval = 0m; //	Env.ZERO
        foreach (var allocationLine in allocationLines)
        {
            approval += (allocationLine.WriteOffAmt ?? 0m) + (allocationLine.DiscountAmt ?? 0m);
            if (allocationLine.C_BPartner_ID == 0)
            {
                m_processMessage = Msg.ParseTranslation(GetCtx(), "@C_BPartner_ID@ @NotFound@");
                throw new AdempiereException(m_processMessage);
            }

            if (allocationLine.C_Invoice_ID > 0)
            {
                var invoice = allocationLine.GetC_Invoice();
                if (invoice is not null
                    && invoice.DateAcct is DateTime invoiceDateAcct
                    && DateAcct is DateTime allocationDateAcct
                    && invoiceDateAcct > allocationDateAcct)
                {
                    m_processMessage = Msg.ParseTranslation(GetCtx(), "@ValidationError@  "
                        + " @C_Invoice_ID@ " + invoice.DocumentNo + " @DateAcct@" + invoice.DateAcct
                        + " @C_AllocationHdr_ID@ " + GetDocumentInfo() + " @DateAcct@ " + DateAcct);
                    throw new AdempiereException(m_processMessage);
                }
            }

            if (allocationLine.C_Payment_ID > 0)
            {
                var payment = allocationLine.GetC_Payment();
                if (payment is not null
                    && payment.DateAcct is DateTime paymentDateAcct
                    && DateAcct is DateTime allocationDateAcct2
                    && paymentDateAcct > allocationDateAcct2)
                {
                    m_processMessage = Msg.ParseTranslation(GetCtx(), "@ValidationError@ "
                        + " @C_Payment_ID@ " + payment.DocumentNo + " @DateAcct@" + payment.DateAcct
                        + " @C_AllocationHdr_ID@ " + GetDocumentInfo() + " @DateAcct@ " + DateAcct);
                    throw new AdempiereException(m_processMessage);
                }
            }
        }

        ApprovalAmt = approval;
        //
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
        if (!DocActionInterface.ACTION_Complete.Equals(DocAction))
        {
            DocAction = DocActionInterface.ACTION_Complete;
        }

        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        logger.Info(ToString());
        IsApproved = "Y";
        return true;
    }

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        logger.Info(ToString());
        IsApproved = "N";
        return true;
    }

    /// <summary>Complete Document.</summary>
    /// <returns>New status (Complete, In Progress, Invalid, Waiting ..).</returns>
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

        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Implicit Approval
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        logger.Info(ToString());

        //	Link
        GetLines(false);
        if (!UpdateBP(IsReversal()))
        {
            return DocActionInterface.STATUS_Invalid;
        }

        foreach (var allocationLine in GetLines(false))
        {
            allocationLine.ProcessIt(IsReversal());
        }

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMessage = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Void Document. Same as Close.</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        logger.Info(ToString());
        var retValue = false;
        if (DocActionInterface.STATUS_Closed.Equals(DocStatus)
            || DocActionInterface.STATUS_Reversed.Equals(DocStatus)
            || DocActionInterface.STATUS_Voided.Equals(DocStatus))
        {
            m_processMessage = "Document Closed: " + DocStatus;
            DocAction = DocActionInterface.ACTION_None;
            return false;
        }

        //	Not Processed
        if (DocActionInterface.STATUS_Drafted.Equals(DocStatus)
            || DocActionInterface.STATUS_Invalid.Equals(DocStatus)
            || DocActionInterface.STATUS_InProgress.Equals(DocStatus)
            || DocActionInterface.STATUS_Approved.Equals(DocStatus))
        {
            //	Before Void
            m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
            if (m_processMessage is not null)
            {
                return false;
            }

            //	Set lines to 0
            var allocationLines = GetLines(true);
            if (!UpdateBP(true))
            {
                return false;
            }

            foreach (var allocationLine in allocationLines)
            {
                allocationLine.SetAmount(0m); //	Env.ZERO
                allocationLine.SetDiscountAmt(0m); //	Env.ZERO
                allocationLine.SetWriteOffAmt(0m); //	Env.ZERO
                allocationLine.SetOverUnderAmt(0m); //	Env.ZERO
                allocationLine.SaveEx();
                //	Unlink invoices
                allocationLine.ProcessIt(true);
            }

            AddDescription(Msg.GetMsg(GetCtx(), "Voided"));
            retValue = true;
        }
        else
        {
            var accrual = false;
            try
            {
                MPeriod.TestPeriodOpen(GetCtx(), DateTrx, DOCBASETYPE_PaymentAllocation, AD_Org_ID);
            }
            catch (AdempiereException e) when (e.Message is not null
                                              && e.Message.StartsWith("@PeriodClosed@", StringComparison.Ordinal))
            {
                //	Java catches PeriodClosedException; the ported MPeriod throws AdempiereException with the same marker.
                accrual = true;
            }

            if (accrual)
            {
                return ReverseAccrualIt();
            }

            return ReverseCorrectIt();
        }

        // After Void
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMessage is not null)
        {
            return false;
        }

        DocAction = DocActionInterface.ACTION_None;

        return retValue;
    }

    /// <summary>Close Document.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        logger.Info(ToString());
        // Before Close
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMessage is not null)
        {
            return false;
        }

        DocAction = DocActionInterface.ACTION_None;

        // After Close
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Reverse Correction.</summary>
    /// <returns>True if success.</returns>
    public bool ReverseCorrectIt()
    {
        logger.Info(ToString());
        // Before reverseCorrect
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMessage is not null)
        {
            return false;
        }

        var reversal = ReverseIt(false);
        if (reversal is null)
        {
            return false;
        }

        // After reverseCorrect
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMessage is not null)
        {
            return false;
        }

        DocAction = DocActionInterface.ACTION_None;
        return true;
    }

    /// <summary>Reverse Accrual - none.</summary>
    /// <returns>False.</returns>
    public bool ReverseAccrualIt()
    {
        logger.Info(ToString());
        // Before reverseAccrual
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMessage is not null)
        {
            return false;
        }

        var reversal = ReverseIt(true);
        if (reversal is null)
        {
            return false;
        }

        // After reverseAccrual
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMessage is not null)
        {
            return false;
        }

        DocAction = DocActionInterface.ACTION_None;
        return true;
    }

    /// <summary>Re-activate.</summary>
    /// <returns>False.</returns>
    public bool ReActivateIt()
    {
        logger.Info(ToString());
        // Before reActivate
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMessage is not null)
        {
            return false;
        }

        // After reActivate
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (m_processMessage is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MAllocationHdr[");
        sb.Append(GetID()).Append('-').Append(GetSummary()).Append(']');
        return sb.ToString();
    }

    /// <summary>Get Document Info.</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        return Msg.GetElement(GetCtx(), "C_AllocationHdr_ID") + " " + DocumentNo;
    }

    /// <summary>Create PDF.</summary>
    /// <returns>File or null.</returns>
    /// <remarks>Java's <c>createPDF(File)</c> body returns <see langword="null"/> (ReportEngine is commented out);
    /// the ported contract returns a path, so <see langword="null"/> is returned without creating a file.</remarks>
    public string? CreatePDF()
    {
        return null;
    }

    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(DocumentNo);
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "ApprovalAmt")).Append('=').Append(ApprovalAmt)
            .Append(" (#").Append(GetLines(false).Length).Append(')');
        //	 - Description
        if (!global::Compiere.Util.Util.IsEmpty(Description))
        {
            sb.Append(" - ").Append(Description);
        }

        return sb.ToString();
    }

    /// <summary>Get Process Message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg()
    {
        return m_processMessage;
    }

    /// <summary>Get Document Owner (Responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        return CreatedBy;
    }

    /// <summary>Add to Description.</summary>
    /// <param name="description">Text.</param>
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

    /// <summary>
    /// Reverse Allocation.
    /// Period needs to be open.
    /// </summary>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <returns>The reversal allocation, or <see langword="null"/>.</returns>
    public PO? ReverseIt(bool isAccrual)
    {
        if (IsActive != "Y"
            || DocStatus == DocActionInterface.STATUS_Voided
            || DocStatus == DocActionInterface.STATUS_Reversed)
        {
            // Goodwill: don't throw exception here
            //	BF: Reverse is not allowed at Payment void when Allocation is already reversed at Invoice void
            //throw new IllegalStateException("Allocation already reversed (not active)");
            logger.Warning("Allocation already reversed (not active)");
            return null;
        }

        //	Java: Timestamp currentDate = new Timestamp(System.currentTimeMillis()) and
        //	Optional.of(Env.getContextAsDate(...)).orElseGet(() -> currentDate); the ported helper never returns null.
        var loginDate = GetContextAsDate(GetCtx(), "#Date");
        var reversalDate = isAccrual ? loginDate : DateAcct;

        MAllocationHdr reversalAllocationHdr;

        //	Can we delete posting
        MPeriod.TestPeriodOpen(GetCtx(), reversalDate, DOCBASETYPE_PaymentAllocation, AD_Org_ID);
        SetReversal(true);
        if (isAccrual)
        {
            reversalAllocationHdr = CopyFrom(this, reversalDate, reversalDate, Get_TrxName());
            if (reversalAllocationHdr is null)
            {
                m_processMessage = "Could not create Payment Allocation Reversal";
                return null;
            }

            //	Reverse Line Amt
            foreach (var reverseAllocationLine in reversalAllocationHdr.GetLines(false))
            {
                reverseAllocationLine.SetAmount(-(reverseAllocationLine.Amount ?? 0m));
                reverseAllocationLine.SetDiscountAmt(-(reverseAllocationLine.DiscountAmt ?? 0m));
                reverseAllocationLine.SetWriteOffAmt(-(reverseAllocationLine.WriteOffAmt ?? 0m));
                reverseAllocationLine.SetOverUnderAmt(-(reverseAllocationLine.OverUnderAmt ?? 0m));
                reverseAllocationLine.SaveEx(Get_TrxName());
            }

            reversalAllocationHdr.SetReversal(true);
            reversalAllocationHdr.Set_ValueOfColumn(COLUMNNAME_DocumentNo, DocumentNo + "^");
            reversalAllocationHdr.AddDescription("{->" + DocumentNo + ")");
            reversalAllocationHdr.SetReversal_ID(C_AllocationHdr_ID);
            reversalAllocationHdr.SaveEx();
            //
            if (!DocumentEngine.ProcessIt(reversalAllocationHdr, DocActionInterface.ACTION_Complete))
            {
                m_processMessage = "Reversal ERROR: " + reversalAllocationHdr.GetProcessMsg();
                return null;
            }

            DocumentEngine.ProcessIt(reversalAllocationHdr, DocActionInterface.ACTION_Close);
            reversalAllocationHdr.Processing = "N";
            reversalAllocationHdr.DocStatus = DocActionInterface.STATUS_Reversed;
            reversalAllocationHdr.DocAction = DocActionInterface.ACTION_None;
            reversalAllocationHdr.SaveEx();

            m_processMessage = reversalAllocationHdr.DocumentNo;
            AddDescription("(" + reversalAllocationHdr.DocumentNo + "<-)");
            AddDescription(Msg.GetMsg(GetCtx(), "Voided"));
            SetReversal_ID(reversalAllocationHdr.Reversal_ID);
            SetProcessed(true);
            DocStatus = DocActionInterface.STATUS_Reversed; //	may come from void
            DocAction = DocActionInterface.ACTION_None;
            return reversalAllocationHdr;
        }
        else
        {
            //	Set Inactive
            IsActive = "N";
            if (Posted != "Y")
            {
                Posted = "Y";
            }

            Set_ValueNoCheck(COLUMNNAME_DocumentNo, DocumentNo + "^");
            DocStatus = DocActionInterface.STATUS_Reversed; //	for direct calls
            if (!Save() || IsActive == "Y")
            {
                throw new InvalidOperationException("Cannot de-activate allocation");
            }

            //	Delete Posting
            MFactAcct.DeleteEx(X_C_AllocationHdr.Table_ID, C_AllocationHdr_ID, Get_TrxName());
            //	Unlink Invoices
            var allocationLines = GetLines(true);
            if (!UpdateBP(true))
            {
                return null;
            }

            foreach (var allocationLine in allocationLines)
            {
                allocationLine.SetIsActive(false);
                allocationLine.SetAmount(0m); //	Env.ZERO
                allocationLine.SetDiscountAmt(0m); //	Env.ZERO
                allocationLine.SetWriteOffAmt(0m); //	Env.ZERO
                allocationLine.SetOverUnderAmt(0m); //	Env.ZERO
                allocationLine.SaveEx();
                allocationLine.ProcessIt(true); //	reverse
            }

            AddDescription(Msg.GetMsg(GetCtx(), "Voided"));
            SetProcessed(true);
            DocStatus = DocActionInterface.STATUS_Reversed; //	may come from void
            DocAction = DocActionInterface.ACTION_None;
            return this;
        }
    }

    /// <summary>Document Status is Complete or Closed.</summary>
    /// <returns>True if CO, CL or RE.</returns>
    public bool IsComplete()
    {
        var ds = DocStatus;
        return DocActionInterface.STATUS_Completed.Equals(ds)
               || DocActionInterface.STATUS_Closed.Equals(ds)
               || DocActionInterface.STATUS_Reversed.Equals(ds);
    }

    /// <summary>Update Business Partners balance.</summary>
    /// <param name="isReverse">Whether the allocation is being reversed.</param>
    /// <returns>True when the partners were updated.</returns>
    private bool UpdateBP(bool isReverse)
    {
        var allocationLines = GetLines(false);
        foreach (var allocationLine in allocationLines)
        {
            if (!((allocationLine.C_BPartner_ID > 0 && allocationLine.C_Invoice_ID != 0)
                  || (allocationLine.C_BPartner_ID > 0 && allocationLine.C_Payment_ID != 0)))
            {
                continue;
            }

            var isSOTrxInvoice = false;
            MInvoice? invoice = null;
            var paymentProcessed = false;
            var paymentIsReceipt = false;

            if (allocationLine.C_Invoice_ID > 0)
            {
                invoice = new MInvoice(GetCtx(), allocationLine.C_Invoice_ID, Get_TrxName());
                isSOTrxInvoice = invoice.IsSOTrx == "Y";
            }

            var partner = new MBPartner(GetCtx(), allocationLine.C_BPartner_ID, Get_TrxName());
            //	GAP: DB.getDatabase().forUpdate(partner, 0) - the ported DB exposes no database object, so the row lock
            //	is omitted.

            var allocationAmount = (allocationLine.Amount ?? 0m)
                                   + (allocationLine.DiscountAmt ?? 0m)
                                   + (allocationLine.WriteOffAmt ?? 0m);
            var openBalanceDifference = 0m; //	Env.ZERO
            //	Java: MClient client = MClient.get(getCtx(), getAD_Client_ID()); client.getC_Currency_ID().
            //	MClient has no currency member in the port; MClientInfo resolves the same accounting-schema currency.
            var clientInfo = MClientInfo.Get(GetCtx(), GetAD_Client_ID());

            // get payment information
            if (allocationLine.C_Payment_ID > 0)
            {
                var conversionTypeId = 0;
                DateTime? paymentDate = null;
                var payment = new MPayment(GetCtx(), allocationLine.C_Payment_ID, Get_TrxName());
                conversionTypeId = payment.C_ConversionType_ID;
                paymentDate = payment.DateAcct;
                paymentProcessed = payment.Processed == "Y";
                paymentIsReceipt = payment.IsReceipt == "Y";

                // Adjust open amount with allocated amount.
                if (paymentProcessed)
                {
                    if (invoice is not null)
                    {
                        // If payment is already processed, only adjust open balance by discount and write off amounts.
                        var amount = MConversionRate.ConvertBase(GetCtx(),
                            (allocationLine.WriteOffAmt ?? 0m) + (allocationLine.DiscountAmt ?? 0m),
                            C_Currency_ID, paymentDate, conversionTypeId, GetAD_Client_ID(), AD_Org_ID);
                        if (amount is null)
                        {
                            m_processMessage = MConversionRate.GetErrorMessage(GetCtx(),
                                "ErrorConvertingAllocationCurrencyToBaseCurrency",
                                C_Currency_ID, clientInfo.GetC_Currency_ID(), conversionTypeId, paymentDate,
                                Get_TrxName());
                            throw new AdempiereException(m_processMessage);
                        }

                        openBalanceDifference += amount ?? 0m;
                    }
                    else
                    {
                        // Allocating payment to payment.
                        var amount = MConversionRate.ConvertBase(GetCtx(), allocationAmount,
                            C_Currency_ID, paymentDate, conversionTypeId, GetAD_Client_ID(), AD_Org_ID);
                        if (amount is null)
                        {
                            m_processMessage = MConversionRate.GetErrorMessage(GetCtx(),
                                "ErrorConvertingAllocationCurrencyToBaseCurrency",
                                C_Currency_ID, clientInfo.GetC_Currency_ID(), conversionTypeId, paymentDate,
                                Get_TrxName());
                            throw new AdempiereException(m_processMessage);
                        }

                        openBalanceDifference += amount ?? 0m;
                    }
                }
                else
                {
                    // If payment has not been processed, adjust open balance by entire allocated amount.
                    var allocationAmountBase = MConversionRate.ConvertBase(GetCtx(), allocationAmount,
                        C_Currency_ID, DateAcct, conversionTypeId, GetAD_Client_ID(), AD_Org_ID);
                    if (allocationAmountBase is null)
                    {
                        m_processMessage = MConversionRate.GetErrorMessage(GetCtx(),
                            "ErrorConvertingAllocationCurrencyToBaseCurrency",
                            C_Currency_ID, clientInfo.GetC_Currency_ID(), conversionTypeId, DateAcct,
                            Get_TrxName());
                        throw new AdempiereException(m_processMessage);
                    }

                    openBalanceDifference += allocationAmountBase ?? 0m;
                }
            }
            else if (invoice is not null)
            {
                // adjust open balance by discount and write off amounts.
                var amount = MConversionRate.ConvertBase(GetCtx(),
                    (allocationLine.WriteOffAmt ?? 0m) + (allocationLine.DiscountAmt ?? 0m),
                    C_Currency_ID, invoice.DateAcct, invoice.C_ConversionType_ID, GetAD_Client_ID(), AD_Org_ID);
                if (amount is null)
                {
                    m_processMessage = MConversionRate.GetErrorMessage(GetCtx(),
                        "ErrorConvertingAllocationCurrencyToBaseCurrency",
                        C_Currency_ID, clientInfo.GetC_Currency_ID(), invoice.C_ConversionType_ID, invoice.DateAcct,
                        Get_TrxName());
                    throw new AdempiereException(m_processMessage);
                }

                openBalanceDifference += amount ?? 0m;
            }

            var invoiceAmountAccounted = 0m; //	BigDecimal.ZERO
            var allocationAmountAccounted = 0m; //	BigDecimal.ZERO
            // Adjust open amount for currency gain/loss
            if (invoice is not null
                && (C_Currency_ID != clientInfo.GetC_Currency_ID()
                    || C_Currency_ID != invoice.C_Currency_ID))
            {
                if (C_Currency_ID != invoice.C_Currency_ID)
                {
                    var convertedAllocation = MConversionRate.Convert(GetCtx(), allocationAmount,
                        C_Currency_ID, invoice.C_Currency_ID, DateAcct, invoice.C_ConversionType_ID,
                        GetAD_Client_ID(), AD_Org_ID);
                    if (convertedAllocation is null)
                    {
                        m_processMessage = MConversionRate.GetErrorMessage(GetCtx(),
                            "ErrorConvertingAllocationCurrencyToInvoiceCurrency",
                            C_Currency_ID, invoice.C_Currency_ID, invoice.C_ConversionType_ID, DateAcct,
                            Get_TrxName());
                        throw new AdempiereException(m_processMessage);
                    }

                    allocationAmount = convertedAllocation ?? 0m;
                }

                var invoiceOpenAmt = invoice.getOpenAmt();
                if (invoiceOpenAmt != 0m)
                {
                    var convertedInvoiceAmount = MConversionRate.ConvertBase(GetCtx(), invoiceOpenAmt,
                        invoice.C_Currency_ID, invoice.DateAcct, invoice.C_ConversionType_ID,
                        GetAD_Client_ID(), AD_Org_ID);
                    if (convertedInvoiceAmount is null)
                    {
                        m_processMessage = MConversionRate.GetErrorMessage(GetCtx(),
                            "ErrorConvertingInvoiceCurrencyToBaseCurrency",
                            invoice.C_Currency_ID, clientInfo.GetC_Currency_ID(), invoice.C_ConversionType_ID,
                            invoice.DateAcct, Get_TrxName());
                        throw new AdempiereException(m_processMessage);
                    }

                    invoiceAmountAccounted = convertedInvoiceAmount ?? 0m;
                }

                var convertedAllocationAmount = MConversionRate.ConvertBase(GetCtx(), allocationAmount,
                    invoice.C_Currency_ID, DateAcct, invoice.C_ConversionType_ID, GetAD_Client_ID(), AD_Org_ID);
                if (convertedAllocationAmount is null)
                {
                    m_processMessage = MConversionRate.GetErrorMessage(GetCtx(),
                        "ErrorConvertingInvoiceCurrencyToBaseCurrency",
                        invoice.C_Currency_ID, clientInfo.GetC_Currency_ID(), invoice.C_ConversionType_ID,
                        DateAcct, Get_TrxName());
                    throw new AdempiereException(m_processMessage);
                }

                allocationAmountAccounted = convertedAllocationAmount ?? 0m;
                openBalanceDifference = openBalanceDifference + invoiceAmountAccounted - allocationAmountAccounted;
            }
            else if (allocationLine.C_Invoice_ID > 0)
            {
                allocationAmountAccounted = allocationAmount;
                invoiceAmountAccounted = invoice is null ? 0m : invoice.getOpenAmt();
            }

            //Calculate new Balance Business Partners
            var newBalance = 0m; //	BigDecimal.ZERO
            if (allocationLine.C_Invoice_ID > 0 && invoice is not null)
            {
                var invoiceOpenAmt = invoice.getOpenAmt();
                if (allocationAmount == invoiceAmountAccounted)
                {
                    openBalanceDifference = openBalanceDifference + invoiceAmountAccounted - allocationAmountAccounted;
                }
                else
                {
                    //	allocation as a percentage of the invoice
                    var multiplier = invoiceOpenAmt == 0m
                        ? 1m //	BigDecimal.ONE
                        : Math.Round(allocationAmount / invoiceOpenAmt, 8, MidpointRounding.AwayFromZero);
                    //	Reduce Orig Invoice Accounted
                    invoiceAmountAccounted *= multiplier;
                    //	Difference based on percentage of Orig Invoice
                    openBalanceDifference = openBalanceDifference + invoiceAmountAccounted - allocationAmountAccounted;
                    //	ignore Tolerance
                    if (Math.Abs(openBalanceDifference) < TOLERANCE)
                    {
                        openBalanceDifference = 0m; //	Env.ZERO
                    }

                    //	Round
                    var precision = MCurrency.GetStdPrecision(GetCtx(), clientInfo.GetC_Currency_ID());
                    if (DecimalScale(openBalanceDifference) > precision)
                    {
                        openBalanceDifference = Math.Round(openBalanceDifference, precision,
                            MidpointRounding.AwayFromZero);
                    }
                }
            }

            //	Update Balance if exists balance difference
            newBalance = partner.TotalOpenBalance ?? 0m; //	Env.ZERO

            var originalBalance = newBalance;

            if (openBalanceDifference != 0m)
            {
                if (isReverse)
                {
                    newBalance += openBalanceDifference;
                }
                else
                {
                    newBalance -= openBalanceDifference;
                }
            }

            if (newBalance != originalBalance)
            {
                partner.SetTotalOpenBalance(newBalance);
            }

            // Update BP Credit Used only for Customer Invoices and for payment-to-payment allocations.
            var newCreditAmount = 0m; //	BigDecimal.ZERO
            if (isSOTrxInvoice || (invoice is null && paymentIsReceipt && paymentProcessed))
            {
                newCreditAmount = partner.SO_CreditUsed ?? 0m;

                if (isReverse)
                {
                    newCreditAmount += invoiceAmountAccounted;
                }
                else
                {
                    newCreditAmount -= invoiceAmountAccounted;
                }

                var precision = MCurrency.GetStdPrecision(GetCtx(), clientInfo.GetC_Currency_ID());
                if (DecimalScale(newCreditAmount) > precision)
                {
                    newCreditAmount = Math.Round(newCreditAmount, precision, MidpointRounding.AwayFromZero);
                }

                //	Java: partner.setSO_CreditUsed(newCreditAmount); the ported MBPartner exposes no setter for the
                //	getter-only generated property, so the same column is written directly (set_ValueNoCheck semantics).
                partner.Set_ValueOfColumn(X_C_BPartner.COLUMNNAME_SO_CreditUsed, newCreditAmount);
            }

            partner.SetSOCreditStatus();
            partner.SaveEx();

            //	Java guards this with log.isLoggable(Level.FINE); the ported CLogger has no isLoggable check.
            logger.Fine("TotalOpenBalance=" + partner.TotalOpenBalance + "(" + openBalanceDifference
                       + ", Credit=" + partner.SO_CreditUsed + "->" + newCreditAmount
                       + ", Balance=" + partner.TotalOpenBalance + " -> " + newBalance);
        }

        return true;
    }

    /// <summary>Reversal Flag.</summary>
    private bool m_isReversal;

    /// <summary>Set Reversal.</summary>
    /// <param name="reversal">Reversal.</param>
    public void SetReversal(bool reversal)
    {
        m_isReversal = reversal;
    }

    /// <summary>Is Reversal.</summary>
    /// <returns>Is reversal.</returns>
    public bool IsReversal()
    {
        return m_isReversal;
    }

    /// <summary>
    /// Create new Allocation by copying.
    /// </summary>
    /// <param name="allocationHdrFrom">Allocation.</param>
    /// <param name="dateAcct">Date of the document accounting date.</param>
    /// <param name="dateTrx">Date of the document transaction.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Allocation.</returns>
    public static MAllocationHdr CopyFrom(MAllocationHdr allocationHdrFrom, DateTime? dateAcct, DateTime? dateTrx,
        string? trxName)
    {
        var allocationHdrTo = new MAllocationHdr(allocationHdrFrom.GetCtx(), 0, trxName);
        //	Java: PO.copyValues(allocationHdrFrom, allocationHdrTo, clientId, orgId); the ported PO.CopyValues does not
        //	copy client/org, so they are set afterwards like Java's overload does.
        PO.CopyValues(allocationHdrFrom, allocationHdrTo);
        allocationHdrTo.SetClientOrg(allocationHdrFrom.GetAD_Client_ID(), allocationHdrFrom.GetAD_Org_ID());
        allocationHdrTo.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
        allocationHdrTo.DocStatus = DocActionInterface.STATUS_Drafted; //	Draft
        allocationHdrTo.DocAction = DocActionInterface.ACTION_Complete;
        allocationHdrTo.DateTrx = dateAcct;
        allocationHdrTo.DateAcct = dateTrx;
        allocationHdrTo.IsManual = "N";
        allocationHdrTo.IsApproved = "N";
        allocationHdrTo.Posted = "N";
        allocationHdrTo.Processed = "N";
        allocationHdrTo.SaveEx();
        //	Lines
        if (allocationHdrTo.CopyLinesFrom(allocationHdrFrom) == 0)
        {
            throw new AdempiereException("Could not create Allocation Lines");
        }

        return allocationHdrTo;
    }

    /// <summary>Copy Lines From other Allocation.</summary>
    /// <param name="allocationHdrFrom">Allocation.</param>
    /// <returns>Number of lines copied.</returns>
    public int CopyLinesFrom(MAllocationHdr? allocationHdrFrom)
    {
        if (Processed == "Y" || Posted == "Y" || allocationHdrFrom is null)
        {
            return 0;
        }

        var lines = 0;
        var allocationLines = allocationHdrFrom.GetLines(false);
        foreach (var allocationLineFrom in allocationLines)
        {
            var allocationLineTo = new MAllocationLine(GetCtx(), 0, allocationLineFrom.Get_TrxName());
            PO.CopyValues(allocationLineFrom, allocationLineTo);
            allocationLineTo.SetClientOrg(allocationLineFrom.GetAD_Client_ID(), allocationLineFrom.GetAD_Org_ID());
            allocationLineTo.SetC_AllocationHdr_ID(C_AllocationHdr_ID);
            allocationLineTo.SetParent(this);
            allocationLineTo.Set_ValueOfColumn(MAllocationLine.COLUMNNAME_C_AllocationLine_ID, 0); // new
            if (allocationLineTo.C_Payment_ID != 0)
            {
                var payment = new MPayment(GetCtx(), allocationLineTo.C_Payment_ID, Get_TrxName());
                if (DocActionInterface.STATUS_Reversed.Equals(payment.DocStatus))
                {
                    var reversal = payment.GetReversal();
                    if (reversal is not null)
                    {
                        allocationLineTo.SetPaymentInfo(reversal.C_Payment_ID, 0);
                    }
                }
            }

            allocationLineTo.SaveEx();

            if (allocationHdrFrom.IsReversal())
            {
                allocationLineTo.SetReversalLine_ID(allocationLineFrom.GetID());
                allocationLineTo.SaveEx();
                allocationLineFrom.SetReversalLine_ID(allocationLineTo.GetID());
                allocationLineFrom.SaveEx();
            }

            lines++;
        }

        if (allocationLines.Length != lines)
        {
            logger.Log(LogLevel.Warning, "Line difference - From=" + allocationLines.Length + " <> Saved=" + lines);
        }

        return lines;
    }

    // ---------------------------------------------------------------- DocAction / DocumentReversalEnabled members
    // The generated Java base supplies these through PO/X_C_AllocationHdr; the ported bases do not, so they are
    // provided here (same block as the MJournal/MInOut ports).

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>PO.setDocAction</c>).</summary>
    /// <param name="docAction">Document action.</param>
    public void SetDocAction(string? docAction) => DocAction = docAction;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Document action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the currency (DocAction contract).</summary>
    /// <returns>Currency.</returns>
    public int GetC_Currency_ID() => C_Currency_ID;

    /// <summary>Returns the approval amount (DocAction contract).</summary>
    /// <returns>Approval amount.</returns>
    public decimal? GetApprovalAmt() => ApprovalAmt;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the value logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();

    /// <summary>Returns the reversal document id (DocumentReversalEnabled contract).</summary>
    /// <returns>Reversal id.</returns>
    public int GetReversal_ID() => Reversal_ID;

    /// <summary>Sets the reversal document id (DocumentReversalEnabled contract).</summary>
    /// <param name="reversalId">Reversal id.</param>
    public void SetReversal_ID(int reversalId)
        => Set_ValueNoCheck(COLUMNNAME_Reversal_ID, reversalId < 1 ? null : reversalId);

    /// <summary>
    /// Java's <c>Env.getContextAsDate(ctx, context)</c>: the context value parsed as a date, or today when the value is
    /// empty (Java logs and returns today).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date, never <see langword="null"/>.</returns>
    private static DateTime GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        var text = Env.GetContext(ctx, context);
        if (global::Compiere.Util.Util.IsEmpty(text))
        {
            logger.Severe("No value for: " + context);
            return DateTime.Now;
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : DateTime.Now;
    }

    /// <summary>Returns the scale (digits after the decimal point) of a <see cref="decimal"/>.</summary>
    /// <param name="value">Value.</param>
    /// <returns>Scale.</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}
