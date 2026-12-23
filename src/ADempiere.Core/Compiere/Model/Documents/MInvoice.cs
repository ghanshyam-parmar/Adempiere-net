using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Util;
using DocActionInterface = Compiere.Process.DocAction;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Process;
using Compiere.Model.Core;

namespace Compiere.Model.Documents;

/// <summary>
/// Invoice model (AP/AR invoice and credit memo).
/// Port of <c>org.compiere.model.MInvoice</c> (2,741 Java lines), split over <c>MInvoice.cs</c> (data access,
/// persistence and the document-action shell) and <c>MInvoice.PartB.cs</c> (document processing: prepare, complete,
/// void, close, reverse).
/// </summary>
/// <remarks>
/// <para>Do not set <c>DocStatus</c>/<c>C_DocType_ID</c> directly: as in Java, the document engine sets them during
/// processing. Use <c>DocAction</c> and <c>C_DocTypeTarget_ID</c> instead.</para>
/// <para>Type substitutions (house rules): <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// over <see cref="DbDataReader"/>; <c>Env.ZERO</c>/<c>Env.ONE</c> → <c>0m</c>/<c>1m</c>;
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.io.File</c>/<c>ReportEngine</c> (PDF creation) is not ported;
/// <c>System.currentTimeMillis()</c> → <see cref="DateTime.Now"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/>; <c>IllegalArgumentException</c> →
/// <see cref="ArgumentException"/>; <c>Port of</c> the <c>serialVersionUID</c> constants is omitted (unused
/// constants are not allowed).</para>
/// <para>The Java class implements <c>org.compiere.process.DocAction</c> and <c>DocumentReversalEnabled</c>; both
/// contracts exist in this port and are implemented (see <c>MInvoice.PartB.cs</c>). The alias
/// <c>DocActionInterface</c> is used because the generated <see cref="X_C_Invoice"/> property <c>DocAction</c> shadows
/// the type name inside the class.</para>
/// <para>Ported classes used as in Java: <c>MOrder</c>/<c>MOrderLine</c>, <c>MInOut</c>/<c>MInOutLine</c>,
/// <c>MBPartner</c>/<c>MBPartnerLocation</c>, <c>MPriceList</c>, <c>MTax</c>/<c>MTaxCategory</c>, <c>MCharge</c>,
/// <c>MProduct</c>, <c>MProductPricing</c>, <c>Tax</c>, <c>MUOM</c>, <c>MCurrency</c>, <c>MDocType</c>,
/// <c>MDocTypeCounter</c>, <c>MOrg</c>/<c>MOrgInfo</c>, <c>MResource</c>, <c>MPeriod</c>, <c>MUser</c>,
/// <c>MConversionRate</c>, <c>MClientInfo</c>, <c>MSalesRegion</c>, <c>MFactAcct</c>, <c>MInvoiceBatch</c>/
/// <c>MInvoiceBatchLine</c>, <c>MSysConfig</c>, <c>MRefList</c>, <c>MBankAccount</c> is not ported (see below).</para>
/// <para>Absent classes — each substitution is documented at the member that uses it:</para>
/// <list type="bullet">
/// <item><c>MRMA</c>/<c>MRMALine</c> → the generated <see cref="X_M_RMA"/>/<see cref="X_M_RMALine"/> rows. The Java
/// chains <c>MRMA.getOriginalOrder()</c>/<c>getOriginalInvoice()</c> (shipment → order/invoice) are reproduced with
/// generic queries; the <c>MRMALine</c> columns derived from the shipment line are a documented gap in
/// <see cref="MInvoiceLine.setRMALine"/>.</item>
/// <item><c>MInvoicePaySchedule</c> → a <see cref="Query"/> over the generated <see cref="X_C_InvoicePaySchedule"/>
/// rows in <see cref="validatePaySchedule"/>.</item>
/// <item><c>MPaymentTerm</c> → not ported, so <c>createPaySchedule()</c> is a documented no-op returning false (the
/// Java call chain <c>MPaymentTerm.apply</c> only ends in <see cref="validatePaySchedule"/>).</item>
/// <item><c>MMatchInv</c>/<c>MMatchPO</c> are ported, but the invoice-receipt and PO matching blocks of
/// <see cref="CompleteIt"/> and the body of <see cref="reverseMatching"/> are not wired (documented gaps).</item>
/// <item><c>MAllocationHdr</c>/<c>MAllocationLine</c>/<c>MPayment</c>/<c>MCash</c>/<c>MCashLine</c>/
/// <c>MBankStatement</c>/<c>MBankAccount</c>/<c>MPOS</c> → not ported: <c>payWithCashAsPayment()</c>,
/// <c>payWithCash()</c>, <c>allocatePrepayments()</c>, <c>reverseAllocations()</c> and the allocation block of
/// <see cref="ReverseIt"/> are documented gaps; <c>getCashBankAccount()</c>/<c>getCashBook()</c> keep the
/// <c>MSysConfig</c> gates and the <c>C_POS</c> branch and return "not found" for the absent model lookups, so
/// <c>isValidCashBook()</c> (a real precondition of prepare/complete) still works for POS cash invoices and fails
/// exactly as Java does when no account is found.</item>
/// <item><c>MProject</c> → the generated <see cref="X_C_Project"/> row (the completeIt project update is ported).</item>
/// <item><c>MLandedCost</c>/<c>MLandedCostAllocation</c> → not ported: <c>generateCostDetail(MInvoiceLine)</c> and the
/// per-line landed-cost calls are documented gaps (see <see cref="MInvoiceLine.allocateLandedCosts"/>).</item>
/// <item><c>DocumentEngine</c> (the posting engine) is not ported: <see cref="ProcessIt"/> re-implements only its
/// action parsing, dispatch and status-transition validation; role access, record locking, posting and accounting are
/// absent, and <c>ACTION_Post</c> returns false.</item>
/// <item><c>ModelValidationEngine</c>/<c>ModelValidator</c> are ported (<c>Compiere.Model</c> / <c>Compiere.Util</c>),
/// so every <c>fireDocValidate(...)</c> before/after hook is a real call and can veto the step; the Java preconditions
/// are kept in their original order around it.</item>
/// <item><c>DB.getDocumentNo</c> is not ported (<c>MSequence</c> only exposes <c>GetNextID</c>):
/// <c>setDefiniteDocumentNo()</c> overwrites the invoice date but logs a warning instead of renumbering, and the
/// payment document number of the (omitted) cash payment is not reached.</item>
/// <item><c>BPartnerNoAddressException</c> requires <c>I_C_BPartner</c>, which the generated
/// <see cref="X_C_BPartner"/> does not implement; the Java <c>log.log(SEVERE, ...)</c> of
/// <c>setBPartner</c> is reproduced with the same message code as plain text.</item>
/// <item><c>Env.getContextAsDate</c> is not ported: the reversal date context is parsed locally (see
/// <see cref="ReverseIt"/>).</item>
/// </list>
/// <para>Generated-column deviations: <see cref="X_C_Invoice"/> exposes <c>C_DocType_ID</c>, <c>C_Invoice_ID</c>,
/// <c>C_Order_ID</c>, <c>DocumentNo</c>, <c>GrandTotal</c>, <c>IsApproved</c>, <c>IsPayScheduleValid</c>,
/// <c>IsPrinted</c>, <c>IsSOTrx</c>, <c>IsTransferred</c>, <c>Processed</c>, <c>TotalLines</c> and
/// <c>DateOrdered</c> as getter-only properties, so the Java generated setters are provided here as
/// <c>setC_DocType_ID</c>, <c>setC_Order_ID</c>, <c>setDocumentNo</c>, <c>setGrandTotal</c>, <c>setTotalLines</c>,
/// <c>setIsApproved</c>, <c>setIsPayScheduleValid</c>, <c>setIsPrinted</c>, <c>setIsSOTrx</c>,
/// <c>setIsTransferred</c>, <c>setProcessed</c> and <c>setDateOrdered</c> (all write through <c>Set_ValueNoCheck</c>,
/// the call the Java generated setters make). Flag columns stay "Y"/"N" strings. Nullable amounts are read with
/// <c>?? 0m</c>; no <c>.Value</c>/<c>.HasValue</c> is used on them.</para>
/// <para>Omitted Java members: the <c>setClientOrg(int,int)</c> override (the ported <see cref="PO"/> already exposes
/// a public <c>SetClientOrg(int,int)</c>, so the Java override has no counterpart and no behaviour is lost),
/// <c>createPDF(File)</c> and the <c>DocumentEngine</c> test hook (<c>setDocumentEngine_forTestingOnly</c>, whose
/// engine type does not exist).</para>
/// </remarks>
public partial class MInvoice : X_C_Invoice, DocActionInterface, DocumentReversalEnabled
{
    /// <summary>Document status - Drafted (DR).</summary>
    private const string DOCSTATUS_Drafted = "DR";

    /// <summary>Document status - In Progress (IP).</summary>
    private const string DOCSTATUS_InProgress = "IP";

    /// <summary>Document status - Invalid (IN).</summary>
    private const string DOCSTATUS_Invalid = "IN";

    /// <summary>Document status - Completed (CO).</summary>
    private const string DOCSTATUS_Completed = "CO";

    /// <summary>Document status - Closed (CL).</summary>
    private const string DOCSTATUS_Closed = "CL";

    /// <summary>Document status - Reversed (RE).</summary>
    private const string DOCSTATUS_Reversed = "RE";

    /// <summary>Document status - Voided (VO).</summary>
    private const string DOCSTATUS_Voided = "VO";

    /// <summary>Document status - Approved (AP).</summary>
    private const string DOCSTATUS_Approved = "AP";

    /// <summary>Document status - Not Approved (NA).</summary>
    private const string DOCSTATUS_NotApproved = "NA";

    /// <summary>Document action - Complete (CO).</summary>
    private const string DOCACTION_Complete = "CO";

    /// <summary>Document action - Prepare (PR).</summary>
    private const string DOCACTION_Prepare = "PR";

    /// <summary>Document action - Close (CL).</summary>
    private const string DOCACTION_Close = "CL";

    /// <summary>Document action - None (--).</summary>
    private const string DOCACTION_None = "--";

    /// <summary>Payment rule - On Credit (P).</summary>
    private const string PAYMENTRULE_OnCredit = "P";

    /// <summary>Payment rule - Cash (B).</summary>
    private const string PAYMENTRULE_Cash = "B";

    /// <summary>AD_Reference_ID of the document status list (Java <c>X_C_Invoice.DOCSTATUS_AD_Reference_ID</c>).</summary>
    private const int DOCSTATUS_AD_Reference_ID = 131;

    /// <summary>Logger (Java's <c>s_log</c> / inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInvoice));

    /// <summary>Cache of invoices (Java <c>s_cache</c>, 2 minutes).</summary>
    private static readonly CCache<int, MInvoice> s_cache = new("C_Invoice", 20, 2);

    /// <summary>Open amount (cache).</summary>
    private decimal? m_openAmount;

    /// <summary>Invoice lines (cache).</summary>
    private MInvoiceLine[]? m_invoiceLines;

    /// <summary>Invoice taxes (cache).</summary>
    private MInvoiceTax[]? m_invoiceTaxes;

    /// <summary>Reversal flag (not a column).</summary>
    private bool m_isReversal;

    /// <summary>Process message.</summary>
    private string? m_processMsg;

    /// <summary>Just prepared flag.</summary>
    private bool m_justPrepared;

    /// <summary>Documents to post-process after this one (Java <c>docsPostProcess</c>).</summary>
    private List<PO> m_docsPostProcess = [];

    /// <summary>Gets the invoices of a business partner.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_BPartner_ID">Business partner.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Invoices.</returns>
    public static MInvoice[] getOfBPartner(IDictionary<string, object?> ctx, int C_BPartner_ID, string? trxName)
    {
        var list = new Query(ctx, Table_Name, COLUMNNAME_C_BPartner_ID + "=?", trxName)
            .SetParameters(C_BPartner_ID)
            .List<MInvoice>();
        return [.. list];
    }

    /// <summary>
    /// Creates a new invoice by copying another one.
    /// </summary>
    /// <param name="from">Invoice to copy.</param>
    /// <param name="dateDoc">Document date.</param>
    /// <param name="dateAcct">Account date.</param>
    /// <param name="docTypeTargetId">Target document type.</param>
    /// <param name="isSOTrx">Sales transaction.</param>
    /// <param name="counter">Create counter links.</param>
    /// <param name="isReversal">Reversal document.</param>
    /// <param name="trxName">Transaction.</param>
    /// <param name="setOrder">Set order links.</param>
    /// <returns>Invoice.</returns>
    public static MInvoice copyFrom(MInvoice from, DateTime? dateDoc, DateTime? dateAcct,
        int docTypeTargetId, bool isSOTrx, bool counter, bool isReversal,
        string? trxName, bool setOrder)
    {
        var to = new MInvoice(from.GetCtx(), 0, trxName);
        PO.CopyValues(from, to);
        to.Set_ValueNoCheck(COLUMNNAME_C_Invoice_ID, 0);
        to.Set_ValueNoCheck(COLUMNNAME_DocumentNo, null);
        //	For Reversal
        if (isReversal)
        {
            to.setReversal(true);
            to.Reversal_ID = from.C_Invoice_ID;
            var docType = MDocType.Get(from.GetCtx(), from.C_DocType_ID);
            //	Set Document No from flag
            if (docType.IsCopyDocNoOnReversal == "Y")
            {
                to.setDocumentNo(from.DocumentNo + Msg.GetMsg(from.GetCtx(), "^"));
            }
        }

        //
        to.DocStatus = DOCSTATUS_Drafted; //	Draft
        to.DocAction = DOCACTION_Complete;
        //
        to.setC_DocType_ID(0);
        to.C_DocTypeTarget_ID = docTypeTargetId;
        to.setIsSOTrx(isSOTrx);
        //
        to.DateInvoiced = dateDoc;
        to.DateAcct = dateAcct;
        to.DatePrinted = null;
        to.setIsPrinted(false);
        //
        to.setIsApproved(false);
        to.C_Payment_ID = 0;
        to.C_CashLine_ID = 0;
        to.IsPaid = "N";
        to.IsInDispute = "N";
        //
        //	Amounts are updated by trigger when adding lines
        to.setGrandTotal(0m);
        to.setTotalLines(0m);
        //
        to.setIsTransferred(false);
        to.Posted = "N";
        to.setProcessed(false);
        //[ 1633721 ] Reverse Documents- Processing=Y
        to.Processing = "N";
        //	delete references
        to.IsSelfService = "N";
        if (!setOrder)
        {
            to.setC_Order_ID(0);
        }

        if (counter)
        {
            to.Ref_Invoice_ID = from.C_Invoice_ID;
            //	Try to find Order link
            if (from.C_Order_ID != 0)
            {
                var peer = new MOrder(from.GetCtx(), from.C_Order_ID, from.Get_TrxName());
                if (peer.Ref_Order_ID != 0)
                {
                    to.setC_Order_ID(peer.Ref_Order_ID);
                }
            }

            // Try to find RMA link
            if (from.M_RMA_ID != 0)
            {
                //	MRMA is not ported: the generated row provides the Ref_RMA_ID column.
                var peer = new X_M_RMA(from.GetCtx(), from.M_RMA_ID, from.Get_TrxName());
                if (peer.Ref_RMA_ID > 0)
                {
                    to.M_RMA_ID = peer.Ref_RMA_ID;
                }
            }
            //
        }
        else
        {
            to.Ref_Invoice_ID = 0;
        }

        //	Save Copied
        to.SaveEx(trxName);
        if (counter)
        {
            from.Ref_Invoice_ID = to.C_Invoice_ID;
        }

        //	Lines
        // Check lines exist before copy
        if (from.getLines(true).Length > 0)
        {
            if (to.copyLinesFrom(from, counter, setOrder) == 0)
            {
                throw new InvalidOperationException("Could not create Invoice Lines");
            }
        }

        return to;
    }

    /// <summary>Gets the PDF file name.</summary>
    /// <param name="documentDir">Document directory.</param>
    /// <param name="C_Invoice_ID">Invoice.</param>
    /// <returns>File name.</returns>
    public static string getPDFFileName(string documentDir, int C_Invoice_ID)
    {
        var sb = new StringBuilder(documentDir);
        if (sb.Length == 0)
        {
            sb.Append('.');
        }

        if (!sb.ToString().EndsWith(Path.DirectorySeparatorChar))
        {
            sb.Append(Path.DirectorySeparatorChar);
        }

        sb.Append("C_Invoice_ID_")
            .Append(C_Invoice_ID)
            .Append(".pdf");
        return sb.ToString();
    }

    /// <summary>Gets an invoice from the cache.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_Invoice_ID">Invoice.</param>
    /// <returns>Invoice.</returns>
    public static MInvoice get(IDictionary<string, object?> ctx, int C_Invoice_ID)
    {
        var retValue = s_cache.Get(C_Invoice_ID);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MInvoice(ctx, C_Invoice_ID, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(C_Invoice_ID, retValue);
        }

        return retValue;
    }

    /// <summary>
    /// Creates or loads an invoice.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_Invoice_ID">Invoice to load; 0 creates a new invoice with the Java defaults.</param>
    /// <param name="trxName">Transaction.</param>
    public MInvoice(IDictionary<string, object?> ctx, int C_Invoice_ID, string? trxName = null)
        : base(ctx, C_Invoice_ID, trxName)
    {
        if (C_Invoice_ID == 0)
        {
            DocStatus = DOCSTATUS_Drafted; //	Draft
            DocAction = DOCACTION_Complete;
            //
            PaymentRule = PAYMENTRULE_OnCredit; //	Payment Terms
            DateInvoiced = DateTime.Now;
            DateAcct = DateTime.Now;
            //
            ChargeAmt = 0m;
            setTotalLines(0m);
            setGrandTotal(0m);
            //
            setIsSOTrx(true);
            IsTaxIncluded = "N";
            setIsApproved(false);
            IsDiscountPrinted = "N";
            IsPaid = "N";
            SendEMail = "N";
            setIsPrinted(false);
            setIsTransferred(false);
            IsSelfService = "N";
            setIsPayScheduleValid(false);
            IsInDispute = "N";
            Posted = "N";
            setProcessed(false);
            Processing = "N";
        }
    }

    /// <summary>Loads an invoice from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the row.</param>
    /// <param name="trxName">Transaction.</param>
    public MInvoice(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Creates an invoice from an order.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <param name="C_DocTypeTarget_ID">Target document type.</param>
    /// <param name="invoiceDate">Invoice date, or <see langword="null"/>.</param>
    public MInvoice(MOrder order, int C_DocTypeTarget_ID, DateTime? invoiceDate)
        : this(order.GetCtx(), 0, order.Get_TrxName())
    {
        SetClientOrg(order);
        setOrder(order); //	set base settings
        //
        if (C_DocTypeTarget_ID <= 0)
        {
            var odt = MDocType.Get(order.GetCtx(), order.C_DocType_ID);
            if (odt is not null)
            {
                C_DocTypeTarget_ID = odt.C_DocTypeInvoice_ID;
                if (C_DocTypeTarget_ID <= 0)
                {
                    throw new AdempiereException("@NotFound@ @C_DocTypeInvoice_ID@ - @C_DocType_ID@:"
                                                 + odt.Get_Translation(MDocType.COLUMNNAME_Name,
                                                     Env.GetAD_Language(order.GetCtx())));
                }
            }
        }

        //	Java: setC_DocTypeTarget_ID(C_DocTypeTarget_ID) - the parameter shadows the property, hence 'this.'
        this.C_DocTypeTarget_ID = C_DocTypeTarget_ID;
        if (invoiceDate is not null)
        {
            DateInvoiced = invoiceDate;
        }

        DateAcct = DateInvoiced;
        //
        SalesRep_ID = order.SalesRep_ID;
        if (order.C_SalesRegion_ID != 0)
        {
            C_SalesRegion_ID = order.C_SalesRegion_ID;
        }

        //
        C_BPartner_ID = order.Bill_BPartner_ID;
        C_BPartner_Location_ID = order.Bill_Location_ID;
        AD_User_ID = order.Bill_User_ID;
        C_POS_ID = order.C_POS_ID;
    }

    /// <summary>
    /// Creates an invoice from a shipment.
    /// </summary>
    /// <param name="ship">Shipment.</param>
    /// <param name="invoiceDate">Invoice date, or <see langword="null"/>.</param>
    public MInvoice(MInOut ship, DateTime? invoiceDate)
        : this(ship.GetCtx(), 0, ship.Get_TrxName())
    {
        SetClientOrg(ship);
        setShipment(ship); //	set base settings
        //
        setC_DocTypeTarget_ID();
        if (invoiceDate is not null)
        {
            DateInvoiced = invoiceDate;
        }

        DateAcct = DateInvoiced;
        //
        SalesRep_ID = ship.SalesRep_ID;
    }

    /// <summary>
    /// Creates an invoice from an invoice-batch line.
    /// </summary>
    /// <param name="batch">Batch.</param>
    /// <param name="line">Batch line.</param>
    public MInvoice(MInvoiceBatch batch, MInvoiceBatchLine line)
        : this(line.GetCtx(), 0, line.Get_TrxName())
    {
        SetClientOrg(line);
        setDocumentNo(line.DocumentNo);
        //
        setIsSOTrx(batch.IsSOTrx == "Y");
        var bp = new MBPartner(line.GetCtx(), line.C_BPartner_ID, line.Get_TrxName());
        setBPartner(bp); //	defaults
        //
        IsTaxIncluded = line.IsTaxIncluded;
        //	May conflict with default price list
        C_Currency_ID = batch.C_Currency_ID;
        C_ConversionType_ID = batch.C_ConversionType_ID;
        //
        //	setPaymentRule(order.getPaymentRule());
        //	setC_PaymentTerm_ID(order.getC_PaymentTerm_ID());
        //	setPOReference("");
        Description = batch.Description;
        //	setDateOrdered(order.getDateOrdered());
        //
        AD_OrgTrx_ID = line.AD_OrgTrx_ID;
        C_Project_ID = line.C_Project_ID;
        //	setC_Campaign_ID(line.getC_Campaign_ID());
        C_Activity_ID = line.C_Activity_ID;
        User1_ID = line.User1_ID;
        User2_ID = line.User2_ID;
        User3_ID = line.User3_ID;
        User4_ID = line.User4_ID;
        //
        C_DocTypeTarget_ID = line.C_DocType_ID;
        DateInvoiced = line.DateInvoiced;
        DateAcct = line.DateAcct;
        //
        SalesRep_ID = batch.SalesRep_ID;
        //
        C_BPartner_ID = line.C_BPartner_ID;
        C_BPartner_Location_ID = line.C_BPartner_Location_ID;
        AD_User_ID = line.AD_User_ID;
    }

    /// <summary>Whether this is a sales invoice.</summary>
    /// <returns><see langword="true"/> when <c>IsSOTrx</c> is <c>Y</c>.</returns>
    public bool isSOTrx() => IsSOTrx == "Y";

    /// <summary>Whether the tax is included in the amounts.</summary>
    /// <returns><see langword="true"/> when <c>IsTaxIncluded</c> is <c>Y</c>.</returns>
    private bool isTaxIncluded() => IsTaxIncluded == "Y";

    /// <summary>Whether the record is processed.</summary>
    /// <returns><see langword="true"/> when <c>Processed</c> is <c>Y</c>.</returns>
    private bool isProcessed() => Processed == "Y";

    /// <summary>Whether the record is posted.</summary>
    /// <returns><see langword="true"/> when <c>Posted</c> is <c>Y</c>.</returns>
    private bool isPosted() => Posted == "Y";

    /// <summary>Whether the invoice is paid.</summary>
    /// <returns><see langword="true"/> when <c>IsPaid</c> is <c>Y</c>.</returns>
    private bool isPaid() => IsPaid == "Y";

    /// <summary>
    /// Sets the business partner defaults and details.
    /// </summary>
    /// <remarks>
    /// Java logs a <c>BPartnerNoAddressException</c> when no location is found; that exception type requires
    /// <c>I_C_BPartner</c>, which the generated <see cref="X_C_BPartner"/> does not implement, so the same message code
    /// is logged as plain text (Java only logs it there as well).
    /// </remarks>
    /// <param name="bp">Business partner, or <see langword="null"/> to do nothing.</param>
    public void setBPartner(MBPartner? bp)
    {
        if (bp is null)
        {
            return;
        }

        C_BPartner_ID = bp.C_BPartner_ID;
        //	Set Defaults
        var ii = 0;
        if (isSOTrx())
        {
            ii = bp.C_PaymentTerm_ID;
        }
        else
        {
            ii = bp.PO_PaymentTerm_ID;
        }

        if (ii != 0)
        {
            C_PaymentTerm_ID = ii;
        }

        //
        if (isSOTrx())
        {
            ii = bp.M_PriceList_ID;
        }
        else
        {
            ii = bp.PO_PriceList_ID;
        }

        if (ii != 0)
        {
            setM_PriceList_ID(ii);
        }

        //
        var ss = bp.PaymentRule;
        if (ss is not null)
        {
            PaymentRule = ss;
        }

        //	Set Locations
        var locs = bp.GetLocations(false);
        if (locs is not null)
        {
            for (var i = 0; i < locs.Length; i++)
            {
                if ((locs[i].IsBillTo == "Y" && isSOTrx())
                    || (locs[i].IsPayFrom == "Y" && !isSOTrx()))
                {
                    C_BPartner_Location_ID = locs[i].C_BPartner_Location_ID;
                }
            }

            //	set to first
            if (C_BPartner_Location_ID == 0 && locs.Length > 0)
            {
                C_BPartner_Location_ID = locs[0].C_BPartner_Location_ID;
            }
        }

        if (C_BPartner_Location_ID == 0)
        {
            //	Java: log.log(Level.SEVERE, new BPartnerNoAddressException(bp).getLocalizedMessage()); //TODO: throw
            //	exception? - the exception type needs I_C_BPartner, which the generated row does not implement.
            Log.Severe("@BPartnerNoAddress@ - " + bp.Value + "_" + bp.Name);
        }

        //	Set Contact
        var contacts = bp.GetContacts(false);
        if (contacts is not null && contacts.Length > 0) //	get first User
        {
            AD_User_ID = contacts[0].AD_User_ID;
        }
    }

    /// <summary>
    /// Sets the order references.
    /// </summary>
    /// <param name="order">Order.</param>
    public void setOrder(MOrder? order)
    {
        if (order is null)
        {
            return;
        }

        setC_Order_ID(order.C_Order_ID);
        setIsSOTrx(order.isSOTrx());
        IsDiscountPrinted = order.IsDiscountPrinted == "Y" ? "Y" : "N";
        IsSelfService = order.IsSelfService == "Y" ? "Y" : "N";
        SendEMail = order.SendEMail == "Y" ? "Y" : "N";
        //
        setM_PriceList_ID(order.M_PriceList_ID);
        IsTaxIncluded = order.IsTaxIncluded == "Y" ? "Y" : "N";
        C_Currency_ID = order.C_Currency_ID;
        C_ConversionType_ID = order.C_ConversionType_ID;
        //
        PaymentRule = order.PaymentRule;
        C_PaymentTerm_ID = order.C_PaymentTerm_ID;
        POReference = order.POReference;
        Description = order.Description;
        setDateOrdered(order.DateOrdered);
        //
        AD_OrgTrx_ID = order.AD_OrgTrx_ID;
        C_Project_ID = order.C_Project_ID;
        C_Campaign_ID = order.C_Campaign_ID;
        C_Activity_ID = order.C_Activity_ID;
        User1_ID = order.User1_ID;
        User2_ID = order.User2_ID;
        User3_ID = order.User3_ID;
        User4_ID = order.User4_ID;
        //	Set Sales Region
        if (order.C_SalesRegion_ID != 0)
        {
            C_SalesRegion_ID = order.C_SalesRegion_ID;
        }
    }

    /// <summary>
    /// Sets the shipment references.
    /// </summary>
    /// <remarks>
    /// Java creates <c>MRMA</c> records for the RMA blocks; the class is not ported, so the generated
    /// <see cref="X_M_RMA"/> row is read and the Java <c>MRMA.getOriginalOrder()</c> chain is reproduced with generic
    /// queries (see <see cref="getOriginalOrderOfRMA"/>).
    /// </remarks>
    /// <param name="ship">Shipment.</param>
    public void setShipment(MInOut? ship)
    {
        if (ship is null)
        {
            return;
        }

        setIsSOTrx(ship.IsSOTrx == "Y");
        //
        var bp = new MBPartner(GetCtx(), ship.C_BPartner_ID, null);
        setBPartner(bp);
        //
        AD_User_ID = ship.AD_User_ID;
        //
        SendEMail = ship.SendEMail;
        //
        POReference = ship.POReference;
        Description = ship.Description;
        setDateOrdered(ship.DateOrdered);
        //
        AD_OrgTrx_ID = ship.AD_OrgTrx_ID;
        C_Project_ID = ship.C_Project_ID;
        C_Campaign_ID = ship.C_Campaign_ID;
        C_Activity_ID = ship.C_Activity_ID;
        User1_ID = ship.User1_ID;
        User2_ID = ship.User2_ID;
        User3_ID = ship.User3_ID;
        User4_ID = ship.User4_ID;
        //
        if (ship.C_Order_ID != 0)
        {
            setC_Order_ID(ship.C_Order_ID);
            var order = new MOrder(GetCtx(), ship.C_Order_ID, Get_TrxName());
            IsDiscountPrinted = order.IsDiscountPrinted == "Y" ? "Y" : "N";
            setM_PriceList_ID(order.M_PriceList_ID);
            IsTaxIncluded = order.IsTaxIncluded == "Y" ? "Y" : "N";
            C_Currency_ID = order.C_Currency_ID;
            C_ConversionType_ID = order.C_ConversionType_ID;
            PaymentRule = order.PaymentRule;
            C_PaymentTerm_ID = order.C_PaymentTerm_ID;
            //
            var dt = MDocType.Get(GetCtx(), order.C_DocType_ID);
            if (dt.C_DocTypeInvoice_ID != 0)
            {
                C_DocTypeTarget_ID = dt.C_DocTypeInvoice_ID;
            }

            // Overwrite Invoice BPartner
            C_BPartner_ID = order.Bill_BPartner_ID;
            // Overwrite Invoice Address
            C_BPartner_Location_ID = order.Bill_Location_ID;
            // Overwrite Contact
            AD_User_ID = order.Bill_User_ID;
            //	Set Sales Region
            if (order.C_SalesRegion_ID != 0)
            {
                C_SalesRegion_ID = order.C_SalesRegion_ID;
            }
        }

        // Check if Shipment/Receipt is based on RMA
        if (ship.M_RMA_ID != 0)
        {
            M_RMA_ID = ship.M_RMA_ID;

            //	MRMA is not ported: the generated row provides the document type and the sales-transaction flag.
            var rma = new X_M_RMA(GetCtx(), ship.M_RMA_ID, Get_TrxName());
            // Retrieves the invoice DocType
            var dt = MDocType.Get(GetCtx(), rma.C_DocType_ID);
            if (dt.C_DocTypeInvoice_ID != 0)
            {
                C_DocTypeTarget_ID = dt.C_DocTypeInvoice_ID;
            }

            setIsSOTrx(rma.IsSOTrx == "Y");

            var rmaOrder = getOriginalOrderOfRMA(rma);
            if (rmaOrder is not null)
            {
                setM_PriceList_ID(rmaOrder.M_PriceList_ID);
                IsTaxIncluded = rmaOrder.IsTaxIncluded == "Y" ? "Y" : "N";
                C_Currency_ID = rmaOrder.C_Currency_ID;
                C_ConversionType_ID = rmaOrder.C_ConversionType_ID;
                PaymentRule = rmaOrder.PaymentRule;
                C_PaymentTerm_ID = rmaOrder.C_PaymentTerm_ID;
                C_BPartner_Location_ID = rmaOrder.Bill_Location_ID;
            }
        }
    }

    /// <summary>
    /// Gets the original order of an RMA (substitution for <c>MRMA.getOriginalOrder()</c>).
    /// </summary>
    /// <remarks>Java: RMA → shipment (<c>M_RMA.InOut_ID</c>), then <c>M_InOut.C_Order_ID</c> → order.</remarks>
    /// <param name="rma">RMA row.</param>
    /// <returns>Order, or <see langword="null"/>.</returns>
    private MOrder? getOriginalOrderOfRMA(X_M_RMA rma)
    {
        if (rma.InOut_ID == 0)
        {
            return null;
        }

        var shipment = new MInOut(GetCtx(), rma.InOut_ID, Get_TrxName());
        if (shipment.GetID() == 0 || shipment.C_Order_ID == 0)
        {
            return null;
        }

        return new MOrder(GetCtx(), shipment.C_Order_ID, Get_TrxName());
    }

    /// <summary>
    /// Sets the target document type from a document base type.
    /// </summary>
    /// <param name="DocBaseType">Document base type (<c>MDocType.DOCBASETYPE_*</c>).</param>
    public void setC_DocTypeTarget_ID(string DocBaseType)
    {
        var sql = "SELECT C_DocType_ID FROM C_DocType "
                  + "WHERE AD_Client_ID=? AND AD_Org_ID in (0,?) AND DocBaseType=?"
                  + " AND IsActive='Y' "
                  + "ORDER BY IsDefault DESC, AD_Org_ID DESC";
        var cDocTypeId = DB.GetSQLValueEx(null, sql, AD_Client_ID, AD_Org_ID, DocBaseType);
        if (cDocTypeId <= 0)
        {
            Log.Severe("Not found for AD_Client_ID="
                       + AD_Client_ID + " - " + DocBaseType);
        }
        else
        {
            Log.Fine(DocBaseType);
            C_DocTypeTarget_ID = cDocTypeId;
            var isSoTrx = MDocType.DOCBASETYPE_ARInvoice == DocBaseType
                          || MDocType.DOCBASETYPE_ARCreditMemo == DocBaseType;
            setIsSOTrx(isSoTrx);
        }
    }

    /// <summary>
    /// Sets the target document type based on the SO flag (AR invoice or AP invoice).
    /// </summary>
    public void setC_DocTypeTarget_ID()
    {
        if (C_DocTypeTarget_ID > 0)
        {
            return;
        }

        if (isSOTrx())
        {
            setC_DocTypeTarget_ID(MDocType.DOCBASETYPE_ARInvoice);
        }
        else
        {
            setC_DocTypeTarget_ID(MDocType.DOCBASETYPE_APInvoice);
        }
    }

    /// <summary>
    /// Gets the grand total.
    /// </summary>
    /// <param name="creditMemoAdjusted">Adjust for a credit memo (negative).</param>
    /// <returns>Grand total.</returns>
    public decimal getGrandTotal(bool creditMemoAdjusted)
    {
        if (!creditMemoAdjusted)
        {
            return GrandTotal ?? 0m;
        }

        //
        var amt = GrandTotal ?? 0m;
        if (isCreditMemo())
        {
            return -amt;
        }

        return amt;
    }

    /// <summary>
    /// Gets the invoice lines of this invoice.
    /// </summary>
    /// <param name="whereClause">Where clause starting with AND.</param>
    /// <returns>Lines.</returns>
    private MInvoiceLine[] getLines(string? whereClause)
    {
        var whereClauseFinal = "C_Invoice_ID=? ";
        if (whereClause is not null)
        {
            whereClauseFinal += whereClause;
        }

        var list = new Query(GetCtx(), X_C_InvoiceLine.Table_Name, whereClauseFinal, Get_TrxName())
            .SetParameters(C_Invoice_ID)
            .SetOrderBy(X_C_InvoiceLine.COLUMNNAME_Line)
            .List<MInvoiceLine>();
        return [.. list];
    }

    /// <summary>
    /// Gets the invoice lines.
    /// </summary>
    /// <param name="requery">Requery the lines.</param>
    /// <returns>Lines.</returns>
    public MInvoiceLine[] getLines(bool requery)
    {
        if (m_invoiceLines is not null && m_invoiceLines.Length > 0 && !requery)
        {
            foreach (var line in m_invoiceLines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return m_invoiceLines;
        }

        var lines = getLines(null);
        m_invoiceLines = lines;
        //	Java's PO.set_TrxName(PO[], String) helper is not ported: the transaction is set per line.
        foreach (var line in lines)
        {
            line.Set_TrxName(Get_TrxName());
        }

        return lines;
    }

    /// <summary>Gets the lines of this invoice.</summary>
    /// <returns>Lines.</returns>
    public MInvoiceLine[] getLines() => getLines(false);

    /// <summary>
    /// Renumbers the lines.
    /// </summary>
    /// <param name="step">Start number and step.</param>
    public void renumberLines(int step)
    {
        var number = step;
        var lines = getLines(false);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            line.Line = number;
            line.SaveEx();
            number += step;
        }

        m_invoiceLines = null;
    }

    /// <summary>
    /// Copies the lines from another invoice.
    /// </summary>
    /// <param name="invoiceFrom">Invoice to copy.</param>
    /// <param name="counter">Create counter links.</param>
    /// <param name="setOrder">Set order links.</param>
    /// <returns>Number of lines copied.</returns>
    public int copyLinesFrom(MInvoice? invoiceFrom, bool counter, bool setOrder)
    {
        if (isProcessed() || isPosted() || invoiceFrom is null)
        {
            return 0;
        }

        var fromLines = invoiceFrom.getLines(false);
        var count = 0;
        foreach (var invoiceLineFrom in fromLines)
        {
            var invoiceLineTo = new MInvoiceLine(GetCtx(), 0, Get_TrxName());
            //	Java calls PO.copyValues(fromLine, toLine, client, org) in both branches; the port's CopyValues
            //	does not take/overwrite client+org, which the new line already receives from its parent.
            if (counter) //	header
            {
                PO.CopyValues(invoiceLineFrom, invoiceLineTo);
            }
            else
            {
                PO.CopyValues(invoiceLineFrom, invoiceLineTo);
            }

            invoiceLineTo.setC_Invoice_ID(C_Invoice_ID);
            invoiceLineTo.setInvoice(this);
            //	Java's set_ValueNoCheck on another instance: the port writes through the public PO column API.
            invoiceLineTo.Set_ValueOfColumn(MInvoiceLine.COLUMNNAME_C_InvoiceLine_ID, 0); // new
            //	Reset
            if (!setOrder)
            {
                invoiceLineTo.setC_OrderLine_ID(0);
            }

            invoiceLineTo.Ref_InvoiceLine_ID = 0;
            invoiceLineTo.setM_InOutLine_ID(0);
            invoiceLineTo.A_Asset_ID = 0;
            invoiceLineTo.setM_AttributeSetInstance_ID(0);
            invoiceLineTo.setS_ResourceAssignment_ID(0);
            //	New Tax
            if (C_BPartner_ID != invoiceFrom.C_BPartner_ID)
            {
                invoiceLineTo.setTax(); //	recalculate
            }

            //
            if (counter)
            {
                invoiceLineTo.Ref_InvoiceLine_ID = invoiceLineFrom.C_InvoiceLine_ID;
                if (invoiceLineFrom.C_OrderLine_ID != 0)
                {
                    var peer = new MOrderLine(GetCtx(), invoiceLineFrom.C_OrderLine_ID, Get_TrxName());
                    if (peer.Ref_OrderLine_ID != 0)
                    {
                        invoiceLineTo.setC_OrderLine_ID(peer.Ref_OrderLine_ID);
                    }
                }

                invoiceLineTo.setM_InOutLine_ID(0);
                if (invoiceLineFrom.M_InOutLine_ID != 0)
                {
                    var peer = new MInOutLine(GetCtx(), invoiceLineFrom.M_InOutLine_ID, Get_TrxName());
                    if (peer.Ref_InOutLine_ID != 0)
                    {
                        invoiceLineTo.setM_InOutLine_ID(peer.Ref_InOutLine_ID);
                    }
                }
            }

            //
            invoiceLineTo.Processed = "N";
            if (invoiceLineTo.Save(Get_TrxName()))
            {
                count++;
            }

            //	Cross Link
            if (counter)
            {
                invoiceLineFrom.Ref_InvoiceLine_ID = invoiceLineTo.C_InvoiceLine_ID;
                invoiceLineFrom.Save(Get_TrxName());
            }

            // MZ Goodwill
            // copy the landed cost
            invoiceLineTo.copyLandedCostFrom(invoiceLineFrom);
            invoiceLineTo.allocateLandedCosts();
            // end MZ
            // Set cross revert refernces
            if (invoiceFrom.isReversal())
            {
                invoiceLineTo.SetReversalLine_ID(invoiceLineFrom.GetID());
                invoiceLineTo.SaveEx();
                invoiceLineFrom.SetReversalLine_ID(invoiceLineTo.GetID());
                invoiceLineFrom.SaveEx();
            }
        }

        if (fromLines.Length != count)
        {
            Log.Severe("Line difference - From=" + fromLines.Length + " <> Saved=" + count);
        }

        return count;
    }

    /// <summary>Sets the reversal flag.</summary>
    /// <param name="isReversal">Reversal.</param>
    public void setReversal(bool isReversal) => m_isReversal = isReversal;

    /// <summary>Whether this is a reversal.</summary>
    /// <returns>Reversal.</returns>
    public bool isReversal() => m_isReversal;

    /// <summary>
    /// Gets the taxes.
    /// </summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Array of taxes.</returns>
    public MInvoiceTax[] getTaxes(bool requery)
    {
        if (m_invoiceTaxes is not null && !requery)
        {
            return m_invoiceTaxes;
        }

        var whereClause = MInvoiceTax.COLUMNNAME_C_Invoice_ID + "=?";
        var list = new Query(GetCtx(), X_C_InvoiceTax.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetID())
            .List<MInvoiceTax>();
        var taxes = new MInvoiceTax[list.Count];
        list.CopyTo(taxes);
        m_invoiceTaxes = taxes;
        return taxes;
    }

    /// <summary>Adds text to the description.</summary>
    /// <param name="description">Text.</param>
    public void addDescription(string? description)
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

    /// <summary>Whether this is a credit memo.</summary>
    /// <returns><see langword="true"/> if credit memo.</returns>
    public bool isCreditMemo()
    {
        var dt = MDocType.Get(GetCtx(),
            C_DocType_ID == 0 ? C_DocTypeTarget_ID : C_DocType_ID);
        return MDocType.DOCBASETYPE_APCreditMemo == dt.DocBaseType
               || MDocType.DOCBASETYPE_ARCreditMemo == dt.DocBaseType;
    }

    /// <summary>
    /// Sets processed, propagating it to the lines and taxes.
    /// </summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="processed">Processed.</param>
    public void setProcessed(bool processed)
    {
        Set_ValueNoCheck(COLUMNNAME_Processed, processed ? "Y" : "N");
        if (GetID() == 0)
        {
            return;
        }

        var set = "SET Processed='"
                  + (processed ? "Y" : "N")
                  + "' WHERE C_Invoice_ID=" + C_Invoice_ID;
        var noLine = DB.ExecuteUpdateEx("UPDATE C_InvoiceLine " + set, Get_TrxName());
        var noTax = DB.ExecuteUpdateEx("UPDATE C_InvoiceTax " + set, Get_TrxName());
        m_invoiceLines = null;
        m_invoiceTaxes = null;
        Log.Fine(processed + " - Lines=" + noLine + ", Tax=" + noTax);
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        Log.Fine("");
        //	No Partner Info - set Template
        if (C_BPartner_ID == 0)
        {
            setBPartner(MBPartner.GetTemplate(GetCtx(), AD_Client_ID));
        }

        if (C_BPartner_Location_ID == 0)
        {
            setBPartner(new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName()));
        }

        //	Price List
        if (M_PriceList_ID == 0)
        {
            var ii = Env.GetContextAsInt(GetCtx(), "#M_PriceList_ID");
            if (ii != 0)
            {
                setM_PriceList_ID(ii);
            }
            else
            {
                var sql = "SELECT M_PriceList_ID FROM M_PriceList WHERE AD_Client_ID=? AND IsDefault='Y'";
                ii = DB.GetSQLValue(null, sql, AD_Client_ID);
                if (ii != 0)
                {
                    setM_PriceList_ID(ii);
                }
            }
        }

        //	Currency
        if (C_Currency_ID == 0)
        {
            var sql = "SELECT C_Currency_ID FROM M_PriceList WHERE M_PriceList_ID=?";
            var ii = DB.GetSQLValue(null, sql, M_PriceList_ID);
            if (ii != 0)
            {
                C_Currency_ID = ii;
            }
            else
            {
                C_Currency_ID = Env.GetContextAsInt(GetCtx(), "#C_Currency_ID");
            }
        }

        //	Set sales region
        if (C_SalesRegion_ID == 0)
        {
            if (C_BPartner_Location_ID != 0)
            {
                var billLocation = new MBPartnerLocation(GetCtx(), C_BPartner_Location_ID, Get_TrxName());
                if (billLocation.C_SalesRegion_ID != 0)
                {
                    C_SalesRegion_ID = billLocation.C_SalesRegion_ID;
                }
            }
        }

        //	Default Sales Rep
        if (SalesRep_ID == 0)
        {
            var salesRepresentativeId = 0;
            var businessPartner = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
            if (businessPartner.SalesRep_ID != 0)
            {
                salesRepresentativeId = businessPartner.SalesRep_ID;
            }

            //	for Sales Region
            if (salesRepresentativeId == 0)
            {
                if (C_SalesRegion_ID != 0)
                {
                    var salesRegion = MSalesRegion.GetById(GetCtx(), C_SalesRegion_ID, Get_TrxName());
                    if (salesRegion is not null && salesRegion.SalesRep_ID != 0)
                    {
                        salesRepresentativeId = salesRegion.SalesRep_ID;
                    }
                }
            }

            //
            if (salesRepresentativeId == 0)
            {
                salesRepresentativeId = Env.GetContextAsInt(GetCtx(), "#SalesRep_ID");
            }

            if (salesRepresentativeId != 0)
            {
                SalesRep_ID = salesRepresentativeId;
            }
        }

        //	Document Type
        if (C_DocType_ID == 0)
        {
            setC_DocType_ID(0); //	make sure it's set to 0
        }

        if (C_DocTypeTarget_ID == 0)
        {
            setC_DocTypeTarget_ID(isSOTrx() ? MDocType.DOCBASETYPE_ARInvoice : MDocType.DOCBASETYPE_APInvoice);
        }

        //	Payment Term
        if (C_PaymentTerm_ID == 0)
        {
            var ii = Env.GetContextAsInt(GetCtx(), "#C_PaymentTerm_ID");
            if (ii != 0)
            {
                C_PaymentTerm_ID = ii;
            }
            else
            {
                var sql = "SELECT C_PaymentTerm_ID FROM C_PaymentTerm WHERE AD_Client_ID=? AND IsDefault='Y'";
                ii = DB.GetSQLValue(null, sql, AD_Client_ID);
                if (ii != 0)
                {
                    C_PaymentTerm_ID = ii;
                }
            }
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        if (C_Order_ID != 0)
        {
            Log.SaveError("Error", Msg.GetMsg(GetCtx(), "CannotDelete"));
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MInvoice[")
            .Append(GetID()).Append('-').Append(DocumentNo)
            .Append(",GrandTotal=").Append(GrandTotal);
        if (m_invoiceLines is not null)
        {
            sb.Append(" (#").Append(m_invoiceLines.Length).Append(')');
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Gets the document info (untranslated).
    /// </summary>
    /// <returns>Document info.</returns>
    public string GetDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        return dt.Name + " " + DocumentNo;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success || newRecord)
        {
            return success;
        }

        if (Is_ValueChanged("AD_Org_ID"))
        {
            var sql = "UPDATE C_InvoiceLine ol"
                      + " SET AD_Org_ID ="
                      + "(SELECT AD_Org_ID"
                      + " FROM C_Invoice o WHERE ol.C_Invoice_ID=o.C_Invoice_ID) "
                      + "WHERE C_Invoice_ID=" + C_Invoice_ID;
            var no = DB.ExecuteUpdateEx(sql, Get_TrxName());
            Log.Fine("Lines -> #" + no);
        }

        return true;
    }

    /// <summary>
    /// Sets the price list (and the currency) when valid.
    /// </summary>
    /// <param name="mPriceListId">Price list.</param>
    public void setM_PriceList_ID(int mPriceListId)
    {
        var pl = MPriceList.Get(GetCtx(), mPriceListId, null);
        if (pl is not null)
        {
            C_Currency_ID = pl.C_Currency_ID;
            base.M_PriceList_ID = mPriceListId;
        }
    }

    /// <summary>Sets the document type id.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cDocTypeId">Document type.</param>
    public void setC_DocType_ID(int cDocTypeId) => Set_ValueNoCheck(COLUMNNAME_C_DocType_ID, cDocTypeId);

    /// <summary>Sets the order id.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="cOrderId">Order.</param>
    public void setC_Order_ID(int cOrderId) => Set_ValueNoCheck(COLUMNNAME_C_Order_ID, cOrderId);

    /// <summary>Sets the document number.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="documentNo">Document number.</param>
    public void setDocumentNo(string? documentNo) => Set_ValueNoCheck(COLUMNNAME_DocumentNo, documentNo);

    /// <summary>Sets the grand total.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="grandTotal">Grand total.</param>
    public void setGrandTotal(decimal? grandTotal) => Set_ValueNoCheck(COLUMNNAME_GrandTotal, grandTotal);

    /// <summary>Sets the total of the lines.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="totalLines">Total lines.</param>
    public void setTotalLines(decimal? totalLines) => Set_ValueNoCheck(COLUMNNAME_TotalLines, totalLines);

    /// <summary>Sets the approved flag.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="isApproved">Approved.</param>
    public void setIsApproved(bool isApproved) => Set_ValueNoCheck(COLUMNNAME_IsApproved, isApproved ? "Y" : "N");

    /// <summary>Sets the pay-schedule-valid flag.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="isPayScheduleValid">Pay schedule valid.</param>
    public void setIsPayScheduleValid(bool isPayScheduleValid)
        => Set_ValueNoCheck(COLUMNNAME_IsPayScheduleValid, isPayScheduleValid ? "Y" : "N");

    /// <summary>Sets the printed flag.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="isPrinted">Printed.</param>
    public void setIsPrinted(bool isPrinted) => Set_ValueNoCheck(COLUMNNAME_IsPrinted, isPrinted ? "Y" : "N");

    /// <summary>Sets the sales-transaction flag.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="isSOTrx">Sales transaction.</param>
    public void setIsSOTrx(bool isSOTrx) => Set_ValueNoCheck(COLUMNNAME_IsSOTrx, isSOTrx ? "Y" : "N");

    /// <summary>Sets the transferred flag.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="isTransferred">Transferred.</param>
    public void setIsTransferred(bool isTransferred)
        => Set_ValueNoCheck(COLUMNNAME_IsTransferred, isTransferred ? "Y" : "N");

    /// <summary>Sets the order date.</summary>
    /// <remarks>Getter-only generated column: Java's generated setter uses <c>set_ValueNoCheck</c>.</remarks>
    /// <param name="dateOrdered">Order date.</param>
    public void setDateOrdered(DateTime? dateOrdered) => Set_ValueNoCheck(COLUMNNAME_DateOrdered, dateOrdered);

    /// <summary>
    /// Gets the document status (clear text).
    /// </summary>
    /// <returns>Document status clear text.</returns>
    public string getDocStatusName() => MRefList.GetListName(GetCtx(), DOCSTATUS_AD_Reference_ID, DocStatus);

    //	The PDF/currency helpers that close the Java class (CreatePDF, getPDFFileName(String), getCurrencyISO,
    //	getPrecision) are at the end of MInvoice.PartB.cs; the split keeps this file within the size limit.
}

/// <summary>
/// Invoice model - document processing (prepare, complete, void, close, reverse) and the document-action shell.
/// Second half of <c>MInvoice.cs</c>; see that file for the type substitutions, generated-column deviations and the
/// absent-class list.
/// </summary>
/// <remarks>
/// <para>The Java document engine (<c>DocumentEngine</c>), posting (<c>Doc</c>), the allocation/cash/payment models and
/// <c>MPaymentTerm</c> are not ported, and the <c>MMatchInv</c>/<c>MMatchPO</c> matching blocks are not wired. Every
/// omission is marked with a <c>GAP</c> comment at the exact Java call site, and the Java preconditions that do not
/// depend on the missing classes (period validation, line presence, cash-book presence, document type, tax
/// calculation, credit stop, landed costs error propagation, business-partner statistics, user last-contact, project
/// invoiced amount, reversal-date and reversal-line handling) are kept. <c>ModelValidationEngine</c> is ported, so its
/// hooks are real calls.</para>
/// <para>Naming: the members required by <see cref="Compiere.Process.DocAction"/> and
/// <see cref="DocumentReversalEnabled"/> use the interface's PascalCase names (as the other ported documents do); all
/// other members keep their Java names.</para>
/// </remarks>
public partial class MInvoice
{
    // ---------------------------------------------------------------- pay schedule / allocation (Java lines 869-1245)

    /// <summary>
    /// Validates the invoice pay schedule.
    /// </summary>
    /// <remarks>
    /// Java uses <c>MInvoicePaySchedule.getInvoicePaySchedule(...)</c>. That class is not ported, so the generated
    /// <see cref="X_C_InvoicePaySchedule"/> rows are queried directly with the same filter and order
    /// (<c>C_Invoice_ID=?</c>, ordered by <c>DueDate</c>). Java's <c>setParent(this)</c> call on each schedule has no
    /// counterpart on the generated row and is omitted; the amounts and the <c>IsValid</c> update are identical.
    /// </remarks>
    /// <returns>Whether the pay schedule is valid.</returns>
    public bool validatePaySchedule()
    {
        //	Substitution for MInvoicePaySchedule.getInvoicePaySchedule(getCtx(), getC_Invoice_ID(), 0, Get_TrxName())
        var schedule = new Query(GetCtx(), X_C_InvoicePaySchedule.Table_Name, "C_Invoice_ID=?", Get_TrxName())
            .SetParameters(C_Invoice_ID)
            .SetOrderBy(X_C_InvoicePaySchedule.COLUMNNAME_DueDate)
            .List<X_C_InvoicePaySchedule>();
        Log.Fine("#" + schedule.Count);
        if (schedule.Count == 0)
        {
            setIsPayScheduleValid(false);
            return false;
        }

        //	Add up due amounts
        var total = 0m;
        foreach (var scheduleLine in schedule)
        {
            if (scheduleLine.DueAmt is { } due)
            {
                total += due;
            }
        }

        var valid = (GrandTotal ?? 0m).CompareTo(total) == 0;
        setIsPayScheduleValid(valid);

        //	Update Schedule Lines
        foreach (var scheduleLine in schedule)
        {
            if ((scheduleLine.IsValid == "Y") != valid)
            {
                scheduleLine.IsValid = valid ? "Y" : "N";
                scheduleLine.SaveEx(Get_TrxName());
            }
        }

        return valid;
    }

    /// <summary>
    /// Gets the allocated amount in the invoice currency.
    /// </summary>
    /// <param name="allocationProcessed">Only count processed allocations.</param>
    /// <returns>Positive/negative amount or <see langword="null"/>.</returns>
    public decimal? getAllocatedAmt(bool allocationProcessed)
    {
        decimal? retValue = null;
        var sql = new StringBuilder();
        sql.Append("SELECT SUM(currencyConvert(al.Amount+al.DiscountAmt+al.WriteOffAmt,")
            .Append("ah.C_Currency_ID, i.C_Currency_ID,ah.DateTrx,COALESCE(i.C_ConversionType_ID,0), al.AD_Client_ID,al.AD_Org_ID)) ")
            .Append("FROM C_AllocationLine al")
            .Append(" INNER JOIN C_AllocationHdr ah ON (al.C_AllocationHdr_ID=ah.C_AllocationHdr_ID)")
            .Append(" INNER JOIN C_Invoice i ON (al.C_Invoice_ID=i.C_Invoice_ID) ")
            .Append("WHERE al.C_Invoice_ID=?");
        // Only for allocation processed
        if (allocationProcessed)
        {
            sql.Append(" AND ah.DocStatus IN ('CO','CL') ");
        }

        //Should be include Allocation with any document status to allow processing direct allocation of payment with invoice
        sql.Append(" AND ah.IsActive='Y' AND al.IsActive='Y'");
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), [C_Invoice_ID], Get_TrxName());
            using var rs = statement.ExecuteReader();
            if (rs.Read())
            {
                retValue = rs.IsDBNull(0) ? null : rs.GetDecimal(0);
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql.ToString());
        }

        return retValue;
    }

    /// <summary>
    /// Tests the allocation and sets the paid flag.
    /// </summary>
    /// <returns><see langword="true"/> if the flag changed.</returns>
    public bool testAllocation()
    {
        var change = false;

        if (isProcessed())
        {
            var alloc = getAllocatedAmt(false); // Included Allocation not processed
            if (alloc is null)
            {
                alloc = 0m;
            }

            var total = GrandTotal ?? 0m;
            if (!isSOTrx())
            {
                total = -total;
            }

            if (isCreditMemo())
            {
                total = -total;
            }

            var test = total.CompareTo(alloc ?? 0m) == 0;
            change = test != isPaid();
            if (change)
            {
                IsPaid = test ? "Y" : "N";
            }

            Log.Fine("Paid=" + test
                          + " (" + alloc + "=" + total + ")");
        }

        return change;
    }

    /// <summary>
    /// Sets the paid flag of the invoices of a business partner (or of a client).
    /// </summary>
    /// <remarks>
    /// Java scrolls the query with <c>POResultSet</c>; the port materializes the same query with
    /// <see cref="Query.List{T}"/> (the ported <see cref="Query"/> has no <c>scroll()</c>).
    /// </remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="C_BPartner_ID">Business partner; if 0 all partners of the client are used.</param>
    /// <param name="trxName">Transaction.</param>
    public static void setIsPaid(IDictionary<string, object?> ctx, int C_BPartner_ID, string? trxName)
    {
        var whereClause = new StringBuilder("IsPaid='N' AND DocStatus IN ('CO','CL')");
        var parameters = new List<object?>();
        if (C_BPartner_ID > 1)
        {
            whereClause.Append(" AND C_BPartner_ID=?");
            parameters.Add(C_BPartner_ID);
        }
        else
        {
            whereClause.Append(" AND AD_Client_ID=?");
            parameters.Add(Env.GetAD_Client_ID(ctx));
        }

        var invoices = new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetParameters([.. parameters])
            .List<MInvoice>();
        var counter = 0;
        foreach (var invoice in invoices)
        {
            if (invoice.testAllocation())
            {
                if (invoice.Save())
                {
                    counter++;
                }
            }
        }

        Log.Config("#" + counter);
    }

    /// <summary>
    /// Gets the open amount (used by the web interface).
    /// </summary>
    /// <returns>Open amount.</returns>
    public decimal getOpenAmt() => getOpenAmt(true, null);

    /// <summary>
    /// Gets the open amount.
    /// </summary>
    /// <param name="creditMemoAdjusted">Adjust for a credit memo (negative).</param>
    /// <param name="paymentDate">Ignored payment date.</param>
    /// <returns>Open amount.</returns>
    public decimal getOpenAmt(bool creditMemoAdjusted, DateTime? paymentDate)
    {
        if (isPaid())
        {
            return 0m;
        }

        //
        if (m_openAmount is null)
        {
            m_openAmount = GrandTotal ?? 0m;
            if (paymentDate is not null)
            {
                //	Payment Discount
                //	Payment Schedule
            }

            var allocated = getAllocatedAmt(true); // Include Allocation processed
            if (allocated is { } allocatedAmount)
            {
                allocatedAmount = Math.Abs(allocatedAmount); //	is absolute
                m_openAmount -= allocatedAmount;
            }
        }

        //
        if (!creditMemoAdjusted)
        {
            return m_openAmount ?? 0m;
        }

        if (isCreditMemo())
        {
            return -(m_openAmount ?? 0m);
        }

        return m_openAmount ?? 0m;
    }

    // ---------------------------------------------------------------- partial document engine

    /// <summary>
    /// Processes the document (Java <c>processIt</c>).
    /// </summary>
    /// <remarks>
    /// Java delegates to <c>getDocumentEngine(this, getDocStatus()).processIt(processAction, getDocAction())</c>, which
    /// is not ported. This method reproduces the engine's action parsing (first valid of process action / document
    /// action, then the <c>ACTION_None</c> no-op and the invalid-action exception) and its dispatch; the status
    /// transitions are applied exactly as the engine applies them.
    /// </remarks>
    /// <param name="processAction">Document action.</param>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        string? action = null;
        if (IsValidAction(processAction)) //	WF Selection first
        {
            action = processAction;
        }
        else if (IsValidAction(DocAction ?? "")) //	User Selection second
        {
            action = DocAction;
        }

        //	Nothing to do
        if (action is null)
        {
            if (DocActionInterface.ACTION_None == processAction
                || DocActionInterface.ACTION_None == DocAction)
            {
                Log.Info("**** No Action (Prc=" + processAction + "/Doc=" + DocAction + ") " + this);
                return true;
            }

            throw new InvalidOperationException("Status=" + DocStatus
                                                + " - Invalid Actions: Process=" + processAction
                                                + ", Doc=" + DocAction);
        }

        Log.Info("**** Action=" + action + " (Prc=" + processAction + "/Doc=" + DocAction + ") " + this);
        var success = ProcessAction(action);
        Log.Fine("**** Action=" + action + " - Success=" + success);
        return success;
    }

    /// <summary>Dispatches one validated document action.</summary>
    /// <param name="action">Action.</param>
    /// <returns><see langword="true"/> when successful.</returns>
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

                DocStatus = DocActionInterface.STATUS_Drafted;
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

                DocStatus = DocActionInterface.STATUS_Invalid;
                return true;

            case DocActionInterface.ACTION_Prepare:
                if (!IsValidAction(action))
                {
                    return false;
                }

                var preparedStatus = PrepareIt();
                DocStatus = preparedStatus;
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

                DocStatus = DocActionInterface.STATUS_Approved;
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

                DocStatus = DocActionInterface.STATUS_NotApproved;
                return true;

            case DocActionInterface.ACTION_Complete:
            case DocActionInterface.ACTION_WaitComplete:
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

                DocStatus = DocActionInterface.STATUS_InProgress;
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

                DocStatus = DocActionInterface.STATUS_Reversed;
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

                DocStatus = DocActionInterface.STATUS_Reversed;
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

                DocStatus = DocActionInterface.STATUS_Closed;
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

                DocStatus = DocActionInterface.STATUS_Voided;
                return true;

            case DocActionInterface.ACTION_Post:
                // GAP: DocumentEngine.postIt / postImmediate (Posting engine) is not ported.
                Log.Warning("Posting engine is not ported - ACTION_Post returns false for " + this);
                return false;

            default:
                return false;
        }
    }

    /// <summary>Prepares if the document is drafted/invalid, then completes it (Java <c>prepareThenCompleteIt</c>).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    private bool PrepareThenCompleteIt()
    {
        if (DocStatus == DocActionInterface.STATUS_Drafted
            || DocStatus == DocActionInterface.STATUS_Invalid) //	prepare if not prepared yet
        {
            var status = PrepareIt();
            DocStatus = status;
            if (DocActionInterface.STATUS_InProgress != status)
            {
                return false;
            }
        }

        var completedStatus = CompleteIt();
        DocStatus = completedStatus;
        var ok = DocActionInterface.STATUS_Completed == completedStatus
                 || DocActionInterface.STATUS_InProgress == completedStatus
                 || DocActionInterface.STATUS_WaitingPayment == completedStatus
                 || DocActionInterface.STATUS_WaitingConfirmation == completedStatus;
        if (ok)
        {
            // Java's postProcessDocument()/postTheDocAndAnyPostProcessDocs() posts the document and its follow-up
            // documents; the posting engine is not ported, so only the collected documents are reported.
            var postProcessingDocs = getDocsPostProcess();
            if (postProcessingDocs.Count > 0)
            {
                Log.Fine("Post-process documents not posted (engine not ported): " + postProcessingDocs.Count);
            }
        }

        return ok;
    }

    /// <summary>The actions valid for the current document status (Java <c>DocumentEngine.getActionOptions</c>).</summary>
    /// <returns>Valid actions.</returns>
    private string[] GetActionOptions()
    {
        var status = DocStatus;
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
    /// <param name="action">Action.</param>
    /// <returns><see langword="true"/> when valid.</returns>
    private bool IsValidAction(string action)
    {
        var options = GetActionOptions();
        foreach (var option in options)
        {
            if (option == action)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Unlocks the document.</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        Processing = "N";
        return true;
    }

    /// <summary>Invalidates the document.</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool InvalidateIt()
    {
        Log.Info("invalidateIt - " + ToString());
        DocAction = DOCACTION_Prepare;
        return true;
    }

    /// <summary>
    /// Prepares the document.
    /// </summary>
    /// <remarks>
    /// Ported preconditions: period open, at least one line, cash book when the payment rule is cash, document type
    /// conversion, non-stocked BOM explosion, tax calculation, pay schedule, credit stop (sales only), landed-cost error
    /// propagation (purchase only). The <c>ModelValidationEngine</c> before/after-prepare hooks are wired as in Java.
    /// </remarks>
    /// <returns>New status (in progress or invalid).</returns>
    public string PrepareIt()
    {
        Log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        MPeriod.TestPeriodOpen(GetCtx(), DateAcct, C_DocTypeTarget_ID, AD_Org_ID);

        //	Lines
        var lines = getLines(true);
        if (lines.Length == 0)
        {
            m_processMsg = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	No Cash Book
        if (PAYMENTRULE_Cash == PaymentRule
            && !isValidCashBook())
        {
            m_processMsg = "@NoCashBook@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Convert/Check DocType
        if (C_DocType_ID != C_DocTypeTarget_ID)
        {
            setC_DocType_ID(C_DocTypeTarget_ID);
        }

        if (C_DocType_ID == 0)
        {
            m_processMsg = "@C_DocType_ID@ @NotFound@";
            return DocActionInterface.STATUS_Invalid;
        }

        explodeBOM();
        if (!CalculateTaxTotal()) //	setTotals
        {
            m_processMsg = "Error calculating Tax";
            return DocActionInterface.STATUS_Invalid;
        }

        createPaySchedule();

        //	Credit Status
        if (isSOTrx() && !isReversal())
        {
            var bp = new MBPartner(GetCtx(), C_BPartner_ID, null);
            if (MBPartner.SOCREDITSTATUS_CreditStop == bp.SOCreditStatus)
            {
                m_processMsg = "@BPartnerCreditStop@ - @TotalOpenBalance@="
                               + bp.GetTotalOpenBalance(false)
                               + ", @SO_CreditLimit@=" + bp.SO_CreditLimit;
                return DocActionInterface.STATUS_Invalid;
            }
        }

        //	Landed Costs
        if (!isSOTrx())
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var error = line.allocateLandedCosts();
                if (error is not null && error.Length > 0)
                {
                    m_processMsg = error;
                    return DocActionInterface.STATUS_Invalid;
                }
            }
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Add up Amounts
        m_justPrepared = true;
        if (DOCACTION_Complete != DocAction)
        {
            DocAction = DOCACTION_Complete;
        }

        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>
    /// Explodes non-stocked BOMs into their components (the BOM line itself becomes a comment line).
    /// </summary>
    private void explodeBOM()
    {
        var where = "AND IsActive='Y' AND EXISTS "
                    + "(SELECT * FROM M_Product p WHERE C_InvoiceLine.M_Product_ID=p.M_Product_ID"
                    + " AND	p.IsBOM='Y' AND p.IsVerified='Y' AND p.IsStocked='N')";
        //
        var sql = "SELECT COUNT(*) FROM C_InvoiceLine "
                  + "WHERE C_Invoice_ID=? " + where;
        var count = DB.GetSQLValueEx(Get_TrxName(), sql, C_Invoice_ID);
        while (count != 0)
        {
            renumberLines(100);

            //	Order Lines with non-stocked BOMs
            var lines = getLines(where);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var product = MProduct.Get(GetCtx(), line.M_Product_ID);
                if (product is null)
                {
                    //	Java would throw a NullPointerException here (the SQL filter guarantees a product row).
                    Log.Warning("BOM product not found for M_Product_ID=" + line.M_Product_ID);
                    continue;
                }

                Log.Fine(product.Name ?? "");
                //	New Lines
                var lineNumber = line.Line;
                //find default BOM with valid dates and to this product
                var bom = getProductBom(product, AD_Org_ID, DateInvoiced, Get_TrxName());
                if (bom is not null)
                {
                    foreach (var productBomLineId in getProductBomLines(bom.PP_Product_BOM_ID))
                    {
                        var productBomLine = new X_PP_Product_BOMLine(GetCtx(), productBomLineId, Get_TrxName());
                        //	Validate
                        if (TimeUtil.IsValid(productBomLine.ValidFrom, productBomLine.ValidTo, DateInvoiced))
                        {
                            var newLine = new MInvoiceLine(this);
                            newLine.Line = ++lineNumber;
                            newLine.M_Product_ID = productBomLine.M_Product_ID;
                            newLine.setC_UOM_ID(productBomLine.C_UOM_ID);
                            newLine.setQty((line.QtyInvoiced ?? 0m) * (productBomLine.QtyBOM ?? 0m));
                            if (productBomLine.Description is not null)
                            {
                                newLine.Description = productBomLine.Description;
                            }

                            //
                            newLine.setPrice();
                            newLine.Save(Get_TrxName());
                        }
                    }
                }

                //	Convert into Comment Line
                line.M_Product_ID = 0;
                line.setM_AttributeSetInstance_ID(0);
                line.PriceEntered = 0m;
                line.setPriceActual(0m);
                line.PriceLimit = 0m;
                line.PriceList = 0m;
                line.setLineNetAmt(0m);
                //
                var description = product.Name;
                if (product.Description is not null)
                {
                    description += " " + product.Description;
                }

                if (line.Description is not null)
                {
                    description += " " + line.Description;
                }

                line.Description = description;
                line.SaveEx(Get_TrxName());
            } //	for all lines with BOM

            m_invoiceLines = null;
            count = DB.GetSQLValue(Get_TrxName(), sql, C_Invoice_ID);
            renumberLines(10);
        } //	while count != 0
    }

    /// <summary>
    /// Gets the BOM lines of a product BOM.
    /// </summary>
    /// <param name="productBomId">Product BOM.</param>
    /// <returns>BOM line ids.</returns>
    private List<int> getProductBomLines(int productBomId)
        => new Query(GetCtx(), X_PP_Product_BOMLine.Table_Name,
                X_PP_Product_BOMLine.COLUMNNAME_PP_Product_BOM_ID + "=?", Get_TrxName())
            .SetParameters(productBomId)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_PP_Product_BOMLine.COLUMNNAME_Line)
            .GetIDsAsList();

    /// <summary>
    /// Gets the product BOM to explode (planning data first, then the default BOM).
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="organizationId">Organization.</param>
    /// <param name="promisedDate">Promised date.</param>
    /// <param name="transactionName">Transaction.</param>
    /// <returns>Product BOM, or <see langword="null"/>.</returns>
    private X_PP_Product_BOM? getProductBom(MProduct product, int organizationId, DateTime? promisedDate,
        string? transactionName)
    {
        X_PP_Product_BOM? bom = null;
        var ctx = product.GetCtx();
        // find Default BOM in Product Data Planning
        if (organizationId > 0)
        {
            var pp = getProductPlanning(ctx, product.AD_Client_ID, organizationId, product.M_Product_ID,
                transactionName);
            if (pp is not null && pp.PP_Product_BOM_ID > 0)
            {
                bom = new X_PP_Product_BOM(ctx, pp.PP_Product_BOM_ID, transactionName);
            }
        }

        if (bom is null)
        {
            //Find BOM with Default Logic where product = bom product and bom value = value
            bom = getDefaultProductBom(product, transactionName);
        }

        return bom;
    }

    /// <summary>
    /// Gets the BOM with the default logic (product = BOM product and BOM value = product value).
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Product BOM, or <see langword="null"/>.</returns>
    private X_PP_Product_BOM? getDefaultProductBom(MProduct product, string? trxName)
        => new Query(product.GetCtx(), X_PP_Product_BOM.Table_Name, "M_Product_ID=? AND Value=?", trxName)
            .SetParameters(product.M_Product_ID, product.Value)
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .First<X_PP_Product_BOM>();

    /// <summary>
    /// Gets the product planning data of an organization.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="clientId">Client.</param>
    /// <param name="organizationId">Organization.</param>
    /// <param name="productId">Product.</param>
    /// <param name="transactionName">Transaction.</param>
    /// <returns>Product planning, or <see langword="null"/>.</returns>
    private X_PP_Product_Planning? getProductPlanning(IDictionary<string, object?> ctx, int clientId,
        int organizationId, int productId, string? transactionName)
    {
        var orgInfo = MOrgInfo.Get(ctx, organizationId, transactionName);
        var warehouseId = orgInfo?.M_Warehouse_ID ?? 0;
        if (warehouseId <= 0)
        {
            return null;
        }

        var resourceId = getPlantForWarehouse(warehouseId);
        if (resourceId <= 0)
        {
            return null;
        }

        return getProductPlanning(ctx, clientId, organizationId, warehouseId, resourceId, productId,
            transactionName);
    }

    /// <summary>
    /// Gets the plant resource of a warehouse. If more than one resource is found, the first is used.
    /// </summary>
    /// <param name="warehouseId">Warehouse.</param>
    /// <returns>Plant id (<c>S_Resource_ID</c>).</returns>
    private int getPlantForWarehouse(int warehouseId)
    {
        var sql = "SELECT MIN(" + X_S_Resource.COLUMNNAME_S_Resource_ID + ")"
                  + " FROM " + X_S_Resource.Table_Name
                  + " WHERE " + X_S_Resource.COLUMNNAME_IsManufacturingResource + "=?"
                  + " AND " + X_S_Resource.COLUMNNAME_ManufacturingResourceType + "=?"
                  + " AND " + X_S_Resource.COLUMNNAME_M_Warehouse_ID + "=?";
        //	Java passes Boolean.TRUE; the SQL compares the Y/N column, so the port passes "Y".
        return DB.GetSQLValueEx(null, sql, "Y", MResource.MANUFACTURINGRESOURCETYPE_Plant, warehouseId);
    }

    /// <summary>
    /// Gets the product planning data of a warehouse/plant.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="clientId">Client.</param>
    /// <param name="organizationId">Organization.</param>
    /// <param name="warehouseId">Warehouse.</param>
    /// <param name="resourceId">Plant resource.</param>
    /// <param name="productId">Product.</param>
    /// <param name="transactionName">Transaction.</param>
    /// <returns>Product planning, or <see langword="null"/>.</returns>
    private X_PP_Product_Planning? getProductPlanning(IDictionary<string, object?> ctx, int clientId,
        int organizationId, int warehouseId, int resourceId, int productId, string? transactionName)
    {
        Log.Info("AD_Client_ID=" + clientId + " AD_Org_ID=" + organizationId + " M_Product_ID=" + productId
                 + " M_Warehouse_ID=" + warehouseId + " S_Resource_ID=" + resourceId);
        var sqlWarehouse = X_PP_Product_Planning.COLUMNNAME_M_Warehouse_ID + "=?";
        if (warehouseId == 0)
        {
            sqlWarehouse += " OR " + X_PP_Product_Planning.COLUMNNAME_M_Warehouse_ID + " IS NULL";
        }

        var whereClause =
            " AD_Client_ID=? AND AD_Org_ID=?"
            + " AND " + X_PP_Product_Planning.COLUMNNAME_M_Product_ID + "=?"
            + " AND (" + sqlWarehouse + ")"
            + " AND " + X_PP_Product_Planning.COLUMNNAME_S_Resource_ID + "=?";

        return new Query(ctx, X_PP_Product_Planning.Table_Name, whereClause, transactionName)
            .SetParameters(clientId, organizationId, productId, warehouseId, resourceId)
            .SetOnlyActiveRecords(true)
            .First<X_PP_Product_Planning>();
    }

    /// <summary>
    /// Calculates the tax and the totals.
    /// </summary>
    /// <returns><see langword="true"/> when calculated.</returns>
    public bool CalculateTaxTotal()
    {
        Log.Fine("");
        //	Delete Taxes
        DB.ExecuteUpdateEx("DELETE C_InvoiceTax WHERE C_Invoice_ID=" + C_Invoice_ID, Get_TrxName());
        m_invoiceTaxes = null;

        //	Lines
        var totalLines = 0m;
        var taxList = new List<int>();
        foreach (var invoiceLine in getLines(true))
        {
            if (!taxList.Contains(invoiceLine.C_Tax_ID))
            {
                var invoiceTax = MInvoiceTax.get(invoiceLine, getPrecision(), false, Get_TrxName()); //	current Tax
                if (invoiceTax is not null)
                {
                    invoiceTax.IsTaxIncluded = isTaxIncluded() ? "Y" : "N";
                    if (!invoiceTax.calculateTaxFromLines())
                    {
                        return false;
                    }

                    invoiceTax.SaveEx();
                    taxList.Add(invoiceLine.C_Tax_ID);
                }
            }

            totalLines += invoiceLine.LineNetAmt ?? 0m;
        }

        //	Taxes
        var grandTotal = totalLines;
        foreach (var invoiceTax in getTaxes(true))
        {
            var taxParent = invoiceTax.getTax();
            if (taxParent.IsSummary == "Y")
            {
                foreach (var taxChild in taxParent.GetChildTaxes(false) ?? Array.Empty<MTax>())
                {
                    var documentLevel = taxChild.IsDocumentLevel == "Y";
                    var taxBaseAmount = 0m;
                    var taxAmount = 0m;
                    foreach (var invoiceLine in getLines(false))
                    {
                        if (invoiceLine.C_Tax_ID != taxParent.GetID())
                        {
                            continue;
                        }

                        //	BaseAmt
                        var baseAmount = invoiceLine.LineNetAmt ?? 0m;
                        taxBaseAmount += baseAmount;
                        //	TaxAmt
                        var amount = taxChild.CalculateTax(baseAmount, isTaxIncluded(), getPrecision());
                        if (!documentLevel && amount != 0m) //	manually entered
                        {
                        }
                        else if (documentLevel || baseAmount == 0m)
                        {
                            amount = 0m;
                        }

                        taxAmount += amount;
                    }

                    //	Calculate Tax
                    if (documentLevel || taxAmount == 0m)
                    {
                        taxAmount = taxChild.CalculateTax(taxBaseAmount, isTaxIncluded(), getPrecision());
                    }

                    var newInvoiceTax = new MInvoiceTax(GetCtx(), 0, Get_TrxName());
                    newInvoiceTax.SetClientOrg(this);
                    newInvoiceTax.setC_Invoice_ID(C_Invoice_ID);
                    newInvoiceTax.setC_Tax_ID(taxChild.C_Tax_ID);
                    newInvoiceTax.setPrecision(getPrecision());
                    newInvoiceTax.IsTaxIncluded = isTaxIncluded() ? "Y" : "N";

                    //	Set Base
                    if (isTaxIncluded())
                    {
                        newInvoiceTax.setTaxBaseAmt(taxBaseAmount - taxAmount);
                    }
                    else
                    {
                        newInvoiceTax.setTaxBaseAmt(taxBaseAmount);
                    }

                    newInvoiceTax.setTaxAmt(taxAmount);
                    newInvoiceTax.SaveEx();
                    //
                    if (!isTaxIncluded())
                    {
                        grandTotal += taxAmount;
                    }
                }

                invoiceTax.DeleteEx(true, Get_TrxName());
                invoiceTax.SaveEx();
            }
            else
            {
                if (!isTaxIncluded())
                {
                    grandTotal += invoiceTax.TaxAmt ?? 0m;
                }
            }
        }

        //
        setTotalLines(totalLines);
        setGrandTotal(grandTotal);
        return true;
    }

    /// <summary>
    /// (Re-)creates the pay schedule.
    /// </summary>
    /// <remarks>
    /// GAP: Java calls <c>MPaymentTerm.apply(this)</c>, which is not ported; that call only creates the
    /// <c>C_InvoicePaySchedule</c> rows and then calls <see cref="validatePaySchedule"/>, which is ported and can be
    /// invoked directly. No schedule is created here, so false is returned as Java does when the call fails.
    /// </remarks>
    /// <returns>Whether the schedule is valid (always false, see the remarks).</returns>
    private bool createPaySchedule()
    {
        if (C_PaymentTerm_ID == 0)
        {
            return false;
        }

        Log.Warning("MPaymentTerm is not ported - pay schedule not created for " + this);
        return false;
    }

    /// <summary>
    /// Approves the document.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool ApproveIt()
    {
        Log.Info(ToString());
        setIsApproved(true);
        return true;
    }

    /// <summary>
    /// Rejects the approval.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool RejectIt()
    {
        Log.Info(ToString());
        setIsApproved(false);
        return true;
    }

    /// <summary>
    /// Completes the document.
    /// </summary>
    /// <remarks>
    /// Ported: re-check of the preparation, the <c>ModelValidationEngine</c> before/after hooks, implicit approval, the
    /// cash-book precondition, the order-line invoiced quantity update, the RMA-line invoiced quantity update, the
    /// business-partner statistics, the user last contact/result and the project invoiced amount, plus the
    /// status/doc-action writes Java performs at the end.
    /// Gaps: the cash payment creation
    /// (<c>payWithCashAsPayment</c>/<c>payWithCash</c>), <c>MMatchInv</c>/<c>MMatchPO</c> matching, the definite
    /// document number (<c>DB.getDocumentNo</c>), <c>allocatePrepayments</c> and <c>generateCostDetail</c>.
    /// </remarks>
    /// <returns>New status (complete, in progress, invalid, waiting, …).</returns>
    public string CompleteIt()
    {
        //	Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            m_justPrepared = false;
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

        Log.Info(ToString());
        var info = new StringBuilder();

        // POS supports multiple payments
        var fromPOS = false;
        if (C_Order_ID > 0)
        {
            fromPOS = new MOrder(GetCtx(), C_Order_ID, Get_TrxName()).C_POS_ID > 0;
        }

        //	Create Cash
        if (PAYMENTRULE_Cash == PaymentRule && !fromPOS)
        {
            //	Validate Cash book
            if (!isValidCashBook())
            {
                m_processMsg = "@NoCashBook@";
                return DocActionInterface.STATUS_Invalid;
            }

            //	Validate
            if (MSysConfig.GetBooleanValue("CASH_AS_PAYMENT", true, AD_Client_ID))
            {
                info.Append(payWithCashAsPayment());
            }
            else
            {
                info.Append(payWithCash());
            }
        } //	CashBook

        //	Update Order & Match
        var matchInvoices = 0;
        var matchOrders = 0;
        foreach (var invoiceLine in getLines(false))
        {
            //	Matching - Inv-Shipment
            if (!isSOTrx()
                && invoiceLine.M_InOutLine_ID != 0
                && invoiceLine.M_Product_ID != 0
                && !isReversal())
            {
                // GAP: MMatchInv (invoice-receipt matching) is not ported - the Java block is omitted.
            }

            var multiplier = (MDocType.Get(GetCtx(), C_DocTypeTarget_ID).DocBaseType ?? "")
                .Contains("C", StringComparison.Ordinal)
                ? -1m
                : 1m;
            if (invoiceLine.C_OrderLine_ID != 0)
            {
                var orderLine = new MOrderLine(GetCtx(), invoiceLine.C_OrderLine_ID, Get_TrxName());
                if (orderLine.getParent().isReturnOrder())
                {
                    multiplier = -multiplier;
                }

                if (isSOTrx()
                    || invoiceLine.M_Product_ID == 0)
                {
                    var qtyInvoiced = (invoiceLine.QtyInvoiced ?? 0m) * multiplier;
                    orderLine.setQtyInvoiced((orderLine.QtyInvoiced ?? 0m) + qtyInvoiced);
                    orderLine.SaveEx();
                }
                //	Order Invoiced Qty updated via Matching Inv-PO
                else if (!isSOTrx()
                         && invoiceLine.M_Product_ID != 0
                         && !isReversal())
                {
                    //	MatchPO is created also from MInOut when Invoice exists before Shipment
                    // GAP: MMatchPO (invoice-PO matching) and MMatchInv post-processing are not ported.
                }
            }

            //Update QtyInvoiced RMA Line
            if (invoiceLine.M_RMALine_ID != 0)
            {
                //	MRMALine is not ported: the generated row carries QtyInvoiced.
                var rmaLine = new X_M_RMALine(GetCtx(), invoiceLine.M_RMALine_ID, Get_TrxName());
                if (rmaLine.QtyInvoiced is not null)
                {
                    rmaLine.QtyInvoiced = (rmaLine.QtyInvoiced ?? 0m) + (invoiceLine.QtyInvoiced ?? 0m);
                }
                else
                {
                    rmaLine.QtyInvoiced = invoiceLine.QtyInvoiced;
                }

                rmaLine.SaveEx(Get_TrxName());
            }
        } //	for all lines

        if (matchInvoices > 0)
        {
            info.Append(" @M_MatchInv_ID@#").Append(matchInvoices).Append(' ');
        }

        if (matchOrders > 0)
        {
            info.Append(" @M_MatchPO_ID@#").Append(matchOrders).Append(' ');
        }

        //	Update BP Statistics
        var partner = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
        //	Update total revenue and balance / credit limit (reversed on AllocationLine.processIt)
        if (MConversionRate.ConvertBase(GetCtx(), getGrandTotal(true), //	CM adjusted
                C_Currency_ID, DateAcct, C_ConversionType_ID, AD_Client_ID, AD_Org_ID) is not { } invAmt)
        {
            m_processMsg = MConversionRate.GetErrorMessage(GetCtx(), "ErrorConvertingInvoiceCurrencyToBaseCurrency",
                C_Currency_ID, MClientInfo.Get(GetCtx()).GetC_Currency_ID(), C_ConversionType_ID, DateAcct,
                Get_TrxName());
            return DocActionInterface.STATUS_Invalid;
        }

        //	Total Balance
        var newBalance = partner.GetTotalOpenBalance(false) ?? 0m;
        if (isSOTrx())
        {
            newBalance += invAmt;
            //
            if (partner.FirstSale is null)
            {
                partner.FirstSale = DateInvoiced;
            }

            var newLifeAmt = partner.ActualLifeTimeValue is { } lifeTimeValue ? lifeTimeValue + invAmt : invAmt;
            var newCreditAmt = partner.SO_CreditUsed is { } creditUsed ? creditUsed + invAmt : invAmt;
            //
            Log.Fine("GrandTotal=" + getGrandTotal(true) + "(" + invAmt
                                                              + ") BP Life=" + partner.ActualLifeTimeValue + "->" + newLifeAmt
                                                              + ", Credit=" + partner.SO_CreditUsed + "->" + newCreditAmt
                                                              + ", Balance=" + partner.GetTotalOpenBalance(false) + " -> " + newBalance);
            partner.ActualLifeTimeValue = newLifeAmt;
            //	SO_CreditUsed is a getter-only generated column: Java's generated setter uses set_ValueNoCheck.
            partner.Set_ValueOfColumn(X_C_BPartner.COLUMNNAME_SO_CreditUsed, newCreditAmt);
        } //	SO
        else
        {
            newBalance -= invAmt;
            Log.Fine("GrandTotal=" + getGrandTotal(true) + "(" + invAmt
                                                              + ") Balance=" + partner.GetTotalOpenBalance(false) + " -> " + newBalance);
        }

        partner.SetTotalOpenBalance(newBalance);
        partner.SetSOCreditStatus();
        if (!partner.Save(Get_TrxName()))
        {
            m_processMsg = "Could not update Business Partner";
            return DocActionInterface.STATUS_Invalid;
        }

        //	User - Last Result/Contact
        if (AD_User_ID != 0)
        {
            var user = new MUser(GetCtx(), AD_User_ID, Get_TrxName());
            user.LastContact = DateTime.Now;
            user.LastResult = Msg.Translate(GetCtx(), "C_Invoice_ID") + ": " + DocumentNo;
            if (!user.Save(Get_TrxName()))
            {
                m_processMsg = "Could not update Business Partner User";
                return DocActionInterface.STATUS_Invalid;
            }
        } //	user

        //	Update Project
        if (isSOTrx() && C_Project_ID != 0)
        {
            //	MProject is not ported: the generated C_Project row is used.
            var project = new X_C_Project(GetCtx(), C_Project_ID, Get_TrxName());
            decimal? amt = getGrandTotal(true);
            var currencyToId = project.C_Currency_ID;
            if (currencyToId != C_Currency_ID)
            {
                amt = MConversionRate.Convert(GetCtx(), amt, C_Currency_ID, currencyToId,
                    DateAcct, 0, AD_Client_ID, AD_Org_ID);
            }

            if (amt is not { } projectAmt)
            {
                m_processMsg = "Could not convert C_Currency_ID=" + C_Currency_ID
                               + " to Project C_Currency_ID=" + currencyToId;
                return DocActionInterface.STATUS_Invalid;
            }

            var newAmt = project.InvoicedAmt is { } invoicedAmt ? invoicedAmt + projectAmt : projectAmt;
            Log.Fine("GrandTotal=" + getGrandTotal(true) + "(" + projectAmt
                                                              + ") Project " + project.Name
                                                              + " - Invoiced=" + project.InvoicedAmt + "->" + newAmt);
            //	InvoicedAmt is a getter-only generated column: Java's generated setter uses set_ValueNoCheck.
            project.Set_ValueOfColumn(X_C_Project.COLUMNNAME_InvoicedAmt, newAmt);
            if (!project.Save(Get_TrxName()))
            {
                m_processMsg = "Could not update Project";
                return DocActionInterface.STATUS_Invalid;
            }
        } //	project

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        // Set the definite document number after completed (if needed)
        setDefiniteDocumentNo();
        // allocate prepaid Orders
        if (MDocType.Get(GetCtx(), C_DocType_ID).IsAllocateImmediate == "Y" && C_Order_ID > 0
                                                                         && new MOrder(GetCtx(), C_Order_ID, Get_TrxName()).C_POS_ID == 0
                                                                         && Reversal_ID == 0)
        {
            allocatePrepayments();
        }

        //	Counter Documents
        var counter = createCounterDoc();
        if (counter is not null)
        {
            info.Append(" - @CounterDoc@: @C_Invoice_ID@=").Append(counter.DocumentNo);
        }

        foreach (var invoiceLine in getLines())
        {
            generateCostDetail(invoiceLine);
        }

        m_processMsg = info.ToString().Trim();
        setProcessed(true);
        DocAction = DOCACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Returns the documents to post-process after this one.</summary>
    /// <returns>Documents to post-process.</returns>
    public List<PO> getDocsPostProcess() => m_docsPostProcess;

    /// <summary>
    /// Sets the definite document number after completion.
    /// </summary>
    /// <remarks>GAP: <c>DB.getDocumentNo</c> is not ported; the sequence branch only logs a warning.</remarks>
    private void setDefiniteDocumentNo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        if (dt.IsOverwriteDateOnComplete == "Y")
        {
            DateInvoiced = DateTime.Now;
        }

        if (dt.IsOverwriteSeqOnComplete == "Y")
        {
            var isOverwrite = !isReversal() || (isReversal() && dt.IsCopyDocNoOnReversal != "Y");
            if (isOverwrite)
            {
                // GAP: Java's DB.getDocumentNo(getC_DocType_ID(), Get_TrxName(), true, this) is not ported.
                Log.Warning("DB.getDocumentNo is not ported - document number of " + DocumentNo + " is kept");
            }
        }
    }

    /// <summary>
    /// Creates the counter document.
    /// </summary>
    /// <returns>Counter invoice, or <see langword="null"/>.</returns>
    private MInvoice? createCounterDoc()
    {
        //	Is this a counter doc ?
        if (Ref_Invoice_ID != 0)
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

        var counterBP = new MBPartner(GetCtx(), counterC_BPartner_ID, Get_TrxName());
        //	MOrgInfo counterOrgInfo = MOrgInfo.get(getCtx(), counterAD_Org_ID);
        Log.Info("Counter BP=" + counterBP.Name);

        //	Document Type
        var counterDocTypeTargetId = 0;
        var counterDT = MDocTypeCounter.GetCounterDocType(GetCtx(), C_DocType_ID);
        if (counterDT is not null)
        {
            Log.Fine(counterDT.ToString());
            if (counterDT.IsCreateCounter != "Y" || counterDT.IsValid != "Y")
            {
                return null;
            }

            counterDocTypeTargetId = counterDT.Counter_C_DocType_ID;
        }
        else //	indirect
        {
            counterDocTypeTargetId = MDocTypeCounter.GetCounterDocType_ID(GetCtx(), C_DocType_ID);
            Log.Fine("Indirect C_DocTypeTarget_ID=" + counterDocTypeTargetId);
            if (counterDocTypeTargetId <= 0)
            {
                return null;
            }
        }

        //	Deep Copy
        var counter = copyFrom(this, DateInvoiced, DateAcct,
            counterDocTypeTargetId, !isSOTrx(), true, false, Get_TrxName(), true);
        //
        counter.AD_Org_ID = counterAD_Org_ID;
        //	counter.setM_Warehouse_ID(counterOrgInfo.getM_Warehouse_ID());
        //
        counter.setBPartner(counterBP);
        //	Refernces (Should not be required
        counter.SalesRep_ID = SalesRep_ID;
        counter.Save(Get_TrxName());

        //	Update copied lines
        var counterLines = counter.getLines(true);
        for (var i = 0; i < counterLines.Length; i++)
        {
            var counterLine = counterLines[i];
            counterLine.SetClientOrg(counter);
            counterLine.setInvoice(counter); //	copies header values (BP, etc.)
            counterLine.setPrice();
            counterLine.setTax();
            //
            counterLine.Save(Get_TrxName());
        }

        Log.Fine(counter.ToString());

        //	Document Action
        if (counterDT is not null)
        {
            var counterDocAction = counterDT.DocAction;
            if (counterDocAction is not null)
            {
                counter.DocAction = counterDocAction;
                counter.ProcessIt(counterDocAction);
                counter.Save(Get_TrxName());
            }
        }

        return counter;
    }

    /// <summary>
    /// Voids the document.
    /// </summary>
    /// <remarks>
    /// Ported: the <c>ModelValidationEngine</c> before/after hooks, the closed/reversed/voided rejection, the
    /// not-processed branch that zeroes the lines (and unlinks the shipment lines), and the period check that selects
    /// the reversal variant.
    /// </remarks>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool VoidIt()
    {
        Log.Info(ToString());
        // Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        if (DOCSTATUS_Closed == DocStatus
            || DOCSTATUS_Reversed == DocStatus
            || DOCSTATUS_Voided == DocStatus)
        {
            m_processMsg = "Document Closed: " + DocStatus;
            DocAction = DOCACTION_None;
            return false;
        }

        //	Not Processed
        if (DOCSTATUS_Drafted == DocStatus
            || DOCSTATUS_Invalid == DocStatus
            || DOCSTATUS_InProgress == DocStatus
            || DOCSTATUS_Approved == DocStatus
            || DOCSTATUS_NotApproved == DocStatus)
        {
            //	Set lines to 0
            var lines = getLines(false);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var old = line.QtyInvoiced ?? 0m;
                if (old.CompareTo(0m) != 0)
                {
                    line.setQty(0m);
                    line.TaxAmt = 0m;
                    line.setLineNetAmt(0m);
                    line.LineTotalAmt = 0m;
                    line.addDescription(Msg.GetMsg(GetCtx(), "Voided") + " (" + old + ")");
                    //	Unlink Shipment
                    if (line.M_InOutLine_ID != 0)
                    {
                        var ioLine = new MInOutLine(GetCtx(), line.M_InOutLine_ID, Get_TrxName());
                        ioLine.IsInvoiced = "N";
                        ioLine.Save(Get_TrxName());
                        line.setM_InOutLine_ID(0);
                    }

                    line.Save(Get_TrxName());
                }
            }

            addDescription(Msg.GetMsg(GetCtx(), "Voided"));
            IsPaid = "Y";
            C_Payment_ID = 0;
        }
        else
        {
            var isAccrual = false;
            try
            {
                MPeriod.TestPeriodOpen(GetCtx(), DateAcct, C_DocType_ID, AD_Org_ID);
            }
            catch (PeriodClosedException)
            {
                isAccrual = true;
            }

            if (isAccrual)
            {
                return ReverseAccrualIt();
            }

            return ReverseCorrectIt();
        }

        // After Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        setProcessed(true);
        DocAction = DOCACTION_None;
        return true;
    }

    /// <summary>
    /// Closes the document.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool CloseIt()
    {
        Log.Info(ToString());
        // Before Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        setProcessed(true);
        DocAction = DOCACTION_None;

        // After Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Reverses the allocations of an invoice.
    /// </summary>
    /// <remarks>
    /// GAP: Java reverses every <c>MAllocationHdr</c> of the invoice through
    /// <c>MAllocationHdr.getOfInvoice(...)</c>/<c>reverseAccrualIt()</c>/<c>reverseCorrectIt()</c>. Those classes are not
    /// ported, so no allocation header is reversed; the Java call site is kept so the gap is explicit.
    /// </remarks>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <param name="invoice">Invoice.</param>
    private void reverseAllocations(bool isAccrual, MInvoice invoice)
    {
        Log.Warning("MAllocationHdr is not ported - allocations of " + invoice
                    + " are not reversed (isAccrual=" + isAccrual + ")");
    }

    /// <summary>
    /// Reverses the invoice.
    /// </summary>
    /// <remarks>
    /// Ported: period validation, allocation reversal call (stubbed), reload, deep copy, reversal-line quantity/amount
    /// negation, matching reversal call (stubbed), the reversal's own completion through the partial engine, the cleanup
    /// of the reversed lines' shipment links and the invoice status writes. Gaps: the <c>MAllocationHdr</c>/
    /// <c>MAllocationLine</c> creation block and <c>MMatchInv</c>/<c>MMatchPO</c> reversal. Java's
    /// <c>Env.getContextAsDate</c> is reproduced with a local parse of <c>#Date</c>; a missing/unparsable value is
    /// treated as absent (Java's <c>Optional.of</c> would throw a NullPointerException).
    /// </remarks>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <returns>The reversal invoice, or <see langword="null"/> on failure.</returns>
    public MInvoice? ReverseIt(bool isAccrual)
    {
        var currentDate = DateTime.Now;
        var loginDateOptional = GetContextAsDate(GetCtx(), "#Date");
        var reversalDate = isAccrual ? loginDateOptional ?? currentDate : DateAcct;
        var reversalDateInvoice = isAccrual ? reversalDate : DateInvoiced;
        MPeriod.TestPeriodOpen(GetCtx(), reversalDate, C_DocType_ID, AD_Org_ID);
        // reverse allocations
        reverseAllocations(isAccrual, this);

        // Reload invoice from DB
        Load(Get_TrxName()); //	reload allocation reversal info
        setReversal(true);
        //	Deep Copy
        var reversal = copyFrom(this, reversalDateInvoice, reversalDate, C_DocType_ID, isSOTrx(), false, true,
            Get_TrxName(), true);
        if (reversal is null)
        {
            m_processMsg = "Could not create Invoice Reversal";
            return null;
        }

        reversal.setReversal(true);
        //	Reverse Line Qty
        foreach (var reversalInvoiceLine in reversal.getLines(false))
        {
            reversalInvoiceLine.QtyEntered = -(reversalInvoiceLine.QtyEntered ?? 0m);
            reversalInvoiceLine.QtyInvoiced = -(reversalInvoiceLine.QtyInvoiced ?? 0m);
            reversalInvoiceLine.setLineNetAmt(-(reversalInvoiceLine.LineNetAmt ?? 0m));
            if (reversalInvoiceLine.TaxAmt is { } taxAmt && taxAmt.CompareTo(0m) != 0)
            {
                reversalInvoiceLine.TaxAmt = -taxAmt;
            }

            if (reversalInvoiceLine.LineTotalAmt is { } lineTotalAmt && lineTotalAmt.CompareTo(0m) != 0)
            {
                reversalInvoiceLine.LineTotalAmt = -lineTotalAmt;
            }

            reversalInvoiceLine.SaveEx(Get_TrxName());
        }

        //	Reverse/Delete Matching
        if (!isSOTrx())
        {
            if (!reverseMatching(reversalDate))
            {
                return null;
            }
        }

        reversal.setC_Order_ID(C_Order_ID);
        reversal.addDescription("{->" + DocumentNo + ")");
        //FR1948157
        reversal.Reversal_ID = C_Invoice_ID;
        reversal.SaveEx(Get_TrxName());
        //
        if (!reversal.ProcessIt(DocActionInterface.ACTION_Complete))
        {
            m_processMsg = "Reversal ERROR: " + reversal.GetProcessMsg();
            return null;
        }

        reversal.C_Payment_ID = 0;
        reversal.CloseIt();
        reversal.Processing = "N";
        reversal.DocStatus = DOCSTATUS_Reversed;
        reversal.DocAction = DOCACTION_None;
        reversal.SaveEx(Get_TrxName());
        m_processMsg = reversal.DocumentNo;
        //
        addDescription("(" + reversal.DocumentNo + "<-)");

        //	Clean up Reversed (this)
        foreach (var invoiceLine in getLines(false))
        {
            if (invoiceLine.M_InOutLine_ID == 0)
            {
                continue;
            }

            var inOutLine = new MInOutLine(GetCtx(), invoiceLine.M_InOutLine_ID, Get_TrxName());
            inOutLine.IsInvoiced = "N";
            inOutLine.SaveEx(Get_TrxName());
            //	Reconsiliation
            invoiceLine.setM_InOutLine_ID(0);
            invoiceLine.SaveEx(Get_TrxName());
        }

        setProcessed(true);
        Reversal_ID = reversal.C_Invoice_ID;
        DocStatus = DOCSTATUS_Reversed; //	may come from void
        DocAction = DOCACTION_None;
        C_Payment_ID = 0;

        //	Create Allocation
        // GAP: MAllocationHdr/MAllocationLine are not ported - the Java allocation header (with the original and the
        // reversal allocation line) is not created and therefore not completed here.

        return reversal;
    }

    /// <summary>
    /// Reverses the matching of the invoice.
    /// </summary>
    /// <remarks>
    /// GAP: Java reverses the <c>MMatchInv</c> and <c>MMatchPO</c> records of this invoice. Neither class is ported, so
    /// this logs and returns <see langword="true"/>; matching records are left untouched.
    /// </remarks>
    /// <param name="reversalDate">Reversal date.</param>
    /// <returns><see langword="true"/>, see the remarks.</returns>
    protected bool reverseMatching(DateTime? reversalDate)
    {
        Log.Warning("MMatchInv/MMatchPO are not ported - matching reversal skipped for "
                    + DocumentNo + " on " + reversalDate);
        return true;
    }

    /// <summary>
    /// Reverse Correction - same date.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info(ToString());
        // Before reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        var reversal = ReverseIt(false);
        if (reversal is null)
        {
            return false;
        }

        // After reverse Correct
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        m_processMsg = reversal.DocumentNo;
        return true;
    }

    /// <summary>
    /// Reverse Accrual - none.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info(ToString());
        // Before reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        var reversal = ReverseIt(true);
        if (reversal is null)
        {
            return false;
        }

        // After reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Re-activates the document.
    /// </summary>
    /// <returns>false, as in Java (the validation hooks are wired, then the method returns false).</returns>
    public bool ReActivateIt()
    {
        Log.Info(ToString());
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

    /// <summary>
    /// Gets the summary.
    /// </summary>
    /// <returns>Summary of the document.</returns>
    public string GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(DocumentNo);
        //	: Grand Total = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "GrandTotal")).Append('=').Append(GrandTotal)
            .Append(" (#").Append(getLines(false).Length).Append(')');
        //	 - Description
        if (Description is not null && Description.Length > 0)
        {
            sb.Append(" - ").Append(Description);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Gets the process message.
    /// </summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg() => m_processMsg;

    /// <summary>
    /// Gets the document owner (responsible).
    /// </summary>
    /// <returns><c>AD_User_ID</c>.</returns>
    public int GetDoc_User_ID() => SalesRep_ID;

    /// <summary>
    /// Gets the document approval amount.
    /// </summary>
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt() => GrandTotal;

    /// <summary>
    /// Sets the invoice from an RMA.
    /// </summary>
    /// <remarks>
    /// Java takes <c>MRMA</c>, which is not ported; the generated <see cref="X_M_RMA"/> row is used. The Java
    /// <c>MRMA.getOriginalInvoice()</c> chain (shipment invoice, else the invoice of the shipment's order) is
    /// reproduced by <see cref="getOriginalInvoiceOfRMA"/>.
    /// </remarks>
    /// <param name="rma">RMA row.</param>
    public void setRMA(X_M_RMA rma)
    {
        M_RMA_ID = rma.M_RMA_ID;
        AD_Org_ID = rma.AD_Org_ID;
        Description = rma.Description;
        C_BPartner_ID = rma.C_BPartner_ID;
        SalesRep_ID = rma.SalesRep_ID;

        setGrandTotal(rma.Amt);
        setIsSOTrx(rma.IsSOTrx == "Y");
        setTotalLines(rma.Amt);

        var originalInvoice = getOriginalInvoiceOfRMA(rma);

        if (originalInvoice is null)
        {
            throw new InvalidOperationException("Not invoiced - RMA: " + rma.DocumentNo);
        }

        C_BPartner_Location_ID = originalInvoice.C_BPartner_Location_ID;
        AD_User_ID = originalInvoice.AD_User_ID;
        C_Currency_ID = originalInvoice.C_Currency_ID;
        IsTaxIncluded = originalInvoice.IsTaxIncluded;
        setM_PriceList_ID(originalInvoice.M_PriceList_ID);
        C_Project_ID = originalInvoice.C_Project_ID;
        C_Activity_ID = originalInvoice.C_Activity_ID;
        C_Campaign_ID = originalInvoice.C_Campaign_ID;
        User1_ID = originalInvoice.User1_ID;
        User2_ID = originalInvoice.User2_ID;
        User3_ID = originalInvoice.User3_ID;
        User4_ID = originalInvoice.User4_ID;
    }

    /// <summary>
    /// Gets the original invoice of an RMA (substitution for <c>MRMA.getOriginalInvoice()</c>).
    /// </summary>
    /// <param name="rma">RMA row.</param>
    /// <returns>Invoice, or <see langword="null"/>.</returns>
    private MInvoice? getOriginalInvoiceOfRMA(X_M_RMA rma)
    {
        if (rma.InOut_ID == 0)
        {
            return null;
        }

        var shipment = new MInOut(GetCtx(), rma.InOut_ID, Get_TrxName());
        if (shipment.GetID() == 0)
        {
            return null;
        }

        var invId = shipment.C_Invoice_ID;
        if (invId == 0)
        {
            invId = DB.GetSQLValueEx(null, "SELECT C_Invoice_ID FROM C_Invoice WHERE C_Order_ID=?",
                shipment.C_Order_ID);
        }

        if (invId <= 0)
        {
            return null;
        }

        return new MInvoice(GetCtx(), invId, Get_TrxName());
    }

    /// <summary>
    /// Whether the document status is complete or closed.
    /// </summary>
    /// <returns><see langword="true"/> if CO, CL or RE.</returns>
    public bool isComplete()
    {
        var ds = DocStatus;
        return DOCSTATUS_Completed == ds
               || DOCSTATUS_Closed == ds
               || DOCSTATUS_Reversed == ds;
    }

    // ---------------------------------------------------------------- cash handling (Java lines 2577-2675)

    /// <summary>
    /// Gets the bank account for cash-as-payment.
    /// </summary>
    /// <remarks>
    /// Ported: the <c>CASH_AS_PAYMENT</c> gate and the POS branch (generated <see cref="X_C_POS"/> row). GAP: Java's
    /// default branch calls <c>MBankAccount.getDefault</c>, which is not ported; this returns -1 (the Java "not found"
    /// value) and logs, so <see cref="isValidCashBook"/> fails exactly as Java does when no account exists.
    /// </remarks>
    /// <returns>Bank account id, or -1.</returns>
    private int getCashBankAccount()
    {
        if (!MSysConfig.GetBooleanValue("CASH_AS_PAYMENT", true, AD_Client_ID)) //	Bank As Payment
        {
            return -1;
        }

        if (C_POS_ID != 0)
        {
            //	MPOS is not ported: the generated C_POS row carries the bank account.
            return new X_C_POS(GetCtx(), C_POS_ID, Get_TrxName()).C_BankAccount_ID;
        }

        //	Default
        // GAP: MBankAccount.getDefault(getCtx(), getAD_Org_ID(), X_C_Bank.BANKTYPE_CashJournal) is not ported.
        Log.Warning("MBankAccount.getDefault is not ported - no default cash bank account for AD_Org_ID=" + AD_Org_ID);
        return -1;
    }

    /// <summary>
    /// Gets the cash book.
    /// </summary>
    /// <remarks>
    /// Ported: the <c>CASH_AS_PAYMENT</c> gate and the POS branch (generated <see cref="X_C_POS"/> row). GAP: Java's
    /// default branch calls <c>MCash.get</c>, which is not ported; this returns -1 (the Java "not found" value) and logs.
    /// </remarks>
    /// <returns>Cash book id, or -1.</returns>
    private int getCashBook()
    {
        if (MSysConfig.GetBooleanValue("CASH_AS_PAYMENT", true, AD_Client_ID)) //	Bank As Payment
        {
            return -1;
        }

        if (C_POS_ID != 0)
        {
            //	MPOS is not ported: the generated C_POS row carries the cash book.
            return new X_C_POS(GetCtx(), C_POS_ID, Get_TrxName()).C_CashBook_ID;
        }

        // GAP: MCash.get(getCtx(), getAD_Org_ID(), getDateInvoiced(), getC_Currency_ID(), Get_TrxName()) is not ported.
        Log.Warning("MCash.get is not ported - no cash book for AD_Org_ID=" + AD_Org_ID);
        return -1;
    }

    /// <summary>
    /// Whether a valid cash book exists.
    /// </summary>
    /// <returns><see langword="true"/> when a cash bank account or cash book exists.</returns>
    private bool isValidCashBook() => getCashBankAccount() > 0 || getCashBook() > 0;

    /// <summary>
    /// Pays the invoice with cash as a payment.
    /// </summary>
    /// <remarks>
    /// GAP: Java creates and completes an <c>MPayment</c> and adds it to a bank statement. Those classes are not
    /// ported, so only the Java precondition (a cash bank account must exist) is kept; no payment is created and the
    /// Java success message cannot be produced ("" is returned).
    /// </remarks>
    /// <returns>Message (empty, see the remarks).</returns>
    private string payWithCashAsPayment()
    {
        var cashAccountId = getCashBankAccount();
        if (cashAccountId <= 0)
        {
            throw new AdempiereException("@NoCashBook@");
        }

        //
        // GAP: MPayment/MBankStatement are not ported - the cash payment is not created.
        Log.Warning("MPayment is not ported - cash payment not created for " + this);
        return "";
    }

    /// <summary>
    /// Pays the invoice with cash.
    /// </summary>
    /// <remarks>
    /// GAP: Java creates an <c>MCashLine</c> and links it to the invoice. Those classes are not ported, so only the
    /// Java precondition (a cash book must exist) is kept; no cash line is created ("" is returned).
    /// </remarks>
    /// <returns>Message (empty, see the remarks).</returns>
    private string payWithCash()
    {
        var cashBookId = getCashBook();
        if (cashBookId <= 0)
        {
            throw new AdempiereException("@NoCashBook@");
        }

        // GAP: MCash/MCashLine are not ported - the cash line is not created.
        Log.Warning("MCashLine is not ported - cash line not created for " + this);
        return "";
    }

    /// <summary>
    /// Creates the allocation of the invoice to the prepayments of the same order.
    /// </summary>
    /// <remarks>
    /// GAP: Java allocates each open <c>MPayment</c> prepayment of the order through
    /// <c>MAllocationHdr</c>/<c>MAllocationLine</c>. None of those classes is ported, so no allocation is created; the
    /// method keeps the Java entry point and logs the gap.
    /// </remarks>
    private void allocatePrepayments()
    {
        Log.Warning("MPayment/MAllocationHdr are not ported - prepayments of order "
                    + C_Order_ID + " are not allocated for " + this);
    }

    /// <summary>
    /// Creates the cost detail of a landed-cost allocation.
    /// </summary>
    /// <remarks>
    /// GAP: Java iterates the <c>MLandedCostAllocation</c> records of the line and calls
    /// <c>CostEngineFactory.getCostEngine(client).createCostDetailForLandedCostAllocation</c>. The allocation class is
    /// not ported (the cost engine itself is), so this logs the gap and creates no cost detail.
    /// </remarks>
    /// <param name="invoiceLine">Invoice line.</param>
    private void generateCostDetail(MInvoiceLine invoiceLine)
    {
        Log.Warning("MLandedCostAllocation is not ported - no cost detail for " + invoiceLine);
    }

    /// <summary>
    /// Gets the completed invoices of an order.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="c_order_id">Order.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Invoices.</returns>
    public static List<MInvoice> getOfOrder(IDictionary<string, object?> ctx, int c_order_id, string? trxName)
    {
        var where = COLUMNNAME_C_Order_ID + "=?"
                    + " AND " + COLUMNNAME_DocStatus + " IN ('CO','CL')";
        return new Query(ctx, Table_Name, where, trxName)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(c_order_id)
            .List<MInvoice>();
    }

    /// <summary>
    /// Parses a date from the context (substitution for <c>Env.getContextAsDate</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>Date, or <see langword="null"/> when missing/unparsable.</returns>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        var value = Env.GetContext(ctx, context);
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        return DateTime.TryParse(value, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    // ---------------------------------------------------------------- PDF / currency helpers (Java lines 1262-1316)

    /// <summary>
    /// Creates the PDF.
    /// </summary>
    /// <remarks>Java's <c>ReportEngine</c> is not ported; the Java null/failure path is returned.</remarks>
    /// <returns><see langword="null"/>, see the remarks.</returns>
    public string? CreatePDF()
    {
        Log.Severe("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    /// <summary>
    /// Gets the PDF file name of this invoice.
    /// </summary>
    /// <param name="documentDir">Document directory.</param>
    /// <returns>File name.</returns>
    public string getPDFFileName(string documentDir) => getPDFFileName(documentDir, C_Invoice_ID);

    /// <summary>
    /// Gets the ISO code of the invoice currency.
    /// </summary>
    /// <returns>Currency ISO code.</returns>
    public string? getCurrencyISO() => MCurrency.GetISO_Code(GetCtx(), C_Currency_ID);

    /// <summary>
    /// Gets the currency precision.
    /// </summary>
    /// <returns>Precision.</returns>
    public int getPrecision() => MCurrency.GetStdPrecision(GetCtx(), C_Currency_ID);

    // ---------------------------------------------------------------- DocAction / DocumentReversalEnabled contract

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">Status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (DocAction contract).</summary>
    /// <param name="docAction">Action.</param>
    public void SetDocAction(string? docAction) => DocAction = docAction;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();

    /// <summary>Returns the invoice currency (DocAction contract).</summary>
    /// <returns>Currency.</returns>
    public int GetC_Currency_ID() => C_Currency_ID;

    /// <summary>Returns the reversal document id (DocumentReversalEnabled contract).</summary>
    /// <returns>Reversal id.</returns>
    public int GetReversal_ID() => Reversal_ID;

    /// <summary>Sets the reversal document id (DocumentReversalEnabled contract).</summary>
    /// <param name="reversalId">Reversal id.</param>
    public void SetReversal_ID(int reversalId) => Reversal_ID = reversalId;

    /// <summary>Whether this document is a reversal (DocumentReversalEnabled contract).</summary>
    /// <returns>Reversal flag.</returns>
    public bool IsReversal() => isReversal();

    /// <summary>Sets the reversal flag (DocumentReversalEnabled contract).</summary>
    /// <param name="isReversalValue">Reversal flag.</param>
    public void SetReversal(bool isReversalValue) => setReversal(isReversalValue);

    /// <inheritdoc />
    PO? DocumentReversalEnabled.ReverseIt(bool isAccrual) => ReverseIt(isAccrual);
}
