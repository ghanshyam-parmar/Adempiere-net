using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Util;

// The DocAction constants are used from the ported interface; the alias keeps the document action type distinct from
// the document-status/rule strings handled by this class.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Payment Print/Export model.
/// Port of <c>org.compiere.model.MPaySelectionCheck</c> (693 Java lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently removes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c> (the ported
/// <see cref="Env"/> declares no arithmetic constants); <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>;
/// <c>java.util.List</c> -&gt; <see cref="List{T}"/>; <c>java.util.concurrent.atomic.AtomicInteger</c> -&gt; a plain
/// <c>int</c> with the same increments; <c>java.util.Arrays.stream(...).filter(...).forEach(...)</c> pipelines are
/// written as plain <c>foreach</c> loops that test the same predicate first;
/// <c>org.adempiere.exceptions.AdempiereException</c> -&gt; <see cref="AdempiereException"/>;
/// <c>IllegalArgumentException</c> -&gt; <see cref="ArgumentException"/>.</description></item>
/// <item><description>The Java generated reference-list constants are not emitted by the C# generator, so
/// <c>PAYMENTRULE_*</c> (Java <c>X_C_PaySelectionCheck</c> values) and <c>TENDERTYPE_*</c>/<c>TRXTYPE_*</c> (Java
/// <c>X_C_Payment</c> values) are declared here with their Java values. The full <c>PAYMENTRULE_*</c> set is kept even
/// where this class does not use every member, exactly as the Java generated base exposes it to callers (the
/// <c>MPaySelectionLine</c> port follows the same convention). <c>setPaymentRule</c> is a plain column write here
/// (the C# generated property), since this class never overrides it.</description></item>
/// <item><description>Java's <c>payment.getTenderType().equals(...)</c> would throw a <c>NullPointerException</c> on a
/// null tender type; the port compares with the constant on the left
/// (<c>TENDERTYPE_CreditCard == payment.TenderType</c>), which is the null-safe form of the same test.</description></item>
/// <item><description>Java's <c>Integer.parseInt(...)</c> in <see cref="ConfirmPrint"/> is a
/// <see cref="int.Parse(string)"/> inside the same <c>try</c>/<c>catch</c> of
/// <see cref="FormatException"/> (Java's <c>NumberFormatException</c>), with the same severe-level log.</description></item>
/// <item><description>The <c>C_PaySelectionCheck.C_PaySelection_ID</c> column and the
/// <c>C_PaySelectionLine.OpenAmt</c>/<c>DiscountAmt</c>/<c>DifferenceAmt</c> columns are getter-only on the generated
/// C# bases; they are written through the public <c>Set_ValueOfColumn</c>, which is the port's equivalent of the
/// generated Java setter on a new record (Java's <c>set_Value</c> allows non-updateable columns while the record is
/// new). All flag columns are <c>"Y"</c>/<c>"N"</c> strings.</description></item>
/// </list>
/// <para>Absent classes (never invented here; their generated rows plus <see cref="Query"/> are used instead):</para>
/// <list type="bullet">
/// <item><description><c>MPaymentBatch</c>: absent from the port. <see cref="ConfirmPrint"/> takes the generated
/// <see cref="X_C_PaymentBatch"/> row instead (the same substitution <c>PaymentExportList</c> already documents); the
/// only behaviours used are <c>C_PaymentBatch_ID</c> and <c>saveEx()</c>. Callers may be rebased later if a model
/// class is ported.</description></item>
/// <item><description><c>MPayment.setBankACH(MPaySelectionCheck)</c> is not part of the ported
/// <see cref="MPayment"/>: the same effects are reproduced by the private <see cref="SetBankACH"/> helper, documented
/// at its site (own bank account, partner bank account routing/account, description, receipt flag, tender type and the
/// validation result). The ported five-argument <c>MPayment.SetBankACH(int, bool, string?, string?, string?)</c> is not
/// the Java overload this class calls.</description></item>
/// <item><description><c>getC_PaySelection()</c> (Java relation loader returning <c>I_C_PaySelection</c>) is replaced by
/// a generated <see cref="X_C_PaySelection"/> load of the same id; only <c>C_DocType_ID</c> is read from it.</description></item>
/// <item><description>Java's <c>MPaySelection.getLines(true)</c> returns <c>List&lt;MPaySelectionLine&gt;</c>; the ported
/// <see cref="MPaySelection.GetLines(bool)"/> returns the generated <see cref="X_C_PaySelectionLine"/> list, which
/// <see cref="DeleteGeneratedDraft"/> deletes through <c>DeleteEx</c> (same rows, same order).</description></item>
/// </list>
/// <para>Faithfully reproduced Java defect: in <see cref="CreateForPayment"/>, Java increments the allocation counter
/// with <c>numInv.updateAndGet(line -&gt; line ++)</c>. The post-increment lambda returns the <em>old</em> value, so the
/// atomic is written back unchanged: the counter never leaves 0, every generated line number stays <c>10 * 1</c>, and
/// the trailing <c>if (numInv.get() &gt; 0)</c> never updates the check quantity. The port keeps that behaviour instead
/// of "fixing" it, and documents it here.</para>
/// <para>Callers may be rebased later: <see cref="MPaySelection"/> (and its processes) still reference the absent check
/// model in its own documented GAPs; now that <see cref="MPaySelectionCheck"/> exists those call sites can be rebased
/// onto it without changing the persisted columns.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and <c>getQty()</c>/<c>isProcessed()</c>
/// style bean accessors, which are the generated <c>Qty</c> (int) and <c>Processed</c> ("Y"/"N") properties.</para>
/// </remarks>
public sealed class MPaySelectionCheck : X_C_PaySelectionCheck
{
    /// <summary>Payment rule: cash.</summary>
    public const string PAYMENTRULE_Cash = "B";

    /// <summary>Payment rule: credit card.</summary>
    public const string PAYMENTRULE_CreditCard = "K";

    /// <summary>Payment rule: direct deposit.</summary>
    public const string PAYMENTRULE_DirectDeposit = "T";

    /// <summary>Payment rule: check.</summary>
    public const string PAYMENTRULE_Check = "S";

    /// <summary>Payment rule: on credit.</summary>
    public const string PAYMENTRULE_OnCredit = "P";

    /// <summary>Payment rule: direct debit.</summary>
    public const string PAYMENTRULE_DirectDebit = "D";

    /// <summary>Payment rule: mixed.</summary>
    public const string PAYMENTRULE_Mixed = "M";

    /// <summary>Tender type: credit card (Java <c>X_C_Payment.TENDERTYPE_CreditCard</c>).</summary>
    private const string TENDERTYPE_CreditCard = "C";

    /// <summary>Tender type: direct deposit (Java <c>X_C_Payment.TENDERTYPE_DirectDeposit</c>).</summary>
    private const string TENDERTYPE_DirectDeposit = "A";

    /// <summary>Tender type: direct debit (Java <c>X_C_Payment.TENDERTYPE_DirectDebit</c>).</summary>
    private const string TENDERTYPE_DirectDebit = "D";

    /// <summary>Tender type: mobile payment interbank (Java <c>X_C_Payment.TENDERTYPE_MobilePaymentInterbank</c>).</summary>
    private const string TENDERTYPE_MobilePaymentInterbank = "P";

    /// <summary>Tender type: Zelle (Java <c>X_C_Payment.TENDERTYPE_Zelle</c>).</summary>
    private const string TENDERTYPE_Zelle = "Z";

    /// <summary>Transaction type: credit payment (Java <c>X_C_Payment.TRXTYPE_CreditPayment</c>).</summary>
    private const string TRXTYPE_CreditPayment = "C";

    /// <summary>Logger.</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(MPaySelectionCheck));

    /// <summary>Parent.</summary>
    private MPaySelection? parent;

    /// <summary>Payment Selection lines of this check.</summary>
    private List<MPaySelectionLine>? paySelectionLines;

    /// <summary>Get the Check for Payment.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paymentId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Pay selection check for the payment, or <see langword="null"/>.</returns>
    public static MPaySelectionCheck? GetOfPayment(IDictionary<string, object?> ctx, int paymentId, string? trxName)
    {
        MPaySelectionCheck? retValue = null;
        var paySelectionChecks = new Query(ctx, Table_Name,
                COLUMNNAME_C_Payment_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(paymentId)
            .List<MPaySelectionCheck>();

        var count = 0;
        foreach (var paySelectionCheck in paySelectionChecks)
        {
            if (retValue is null)
            {
                retValue = paySelectionCheck;
            }
            else if (retValue.Processed != "Y" && paySelectionCheck.Processed == "Y")
            {
                retValue = paySelectionCheck;
            }

            count++;
        }

        if (count > 1)
        {
            logger.Warning("More then one for C_Payment_ID=" + paymentId);
        }

        return retValue;
    }

    /// <summary>Create Check for Payment.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paymentId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Pay selection check for the payment, or <see langword="null"/>.</returns>
    public static MPaySelectionCheck? CreateForPayment(IDictionary<string, object?> ctx, int paymentId, string? trxName)
    {
        if (paymentId == 0)
        {
            return null;
        }

        var payment = new MPayment(ctx, paymentId, null);
        //	Map Payment Rule <- Tender Type
        var paymentRule = PAYMENTRULE_Check;
        if (TENDERTYPE_CreditCard == payment.TenderType)
        {
            paymentRule = PAYMENTRULE_CreditCard;
        }
        else if (TENDERTYPE_DirectDebit == payment.TenderType)
        {
            paymentRule = PAYMENTRULE_DirectDebit;
        }
        else if (TENDERTYPE_DirectDeposit == payment.TenderType
                 || TENDERTYPE_MobilePaymentInterbank == payment.TenderType
                 || TENDERTYPE_Zelle == payment.TenderType)
        {
            paymentRule = PAYMENTRULE_DirectDeposit;
        }

        //	Create new PaySelection
        var paySelection = new MPaySelection(ctx, 0, trxName);
        paySelection.SetC_DocType_ID();
        paySelection.Set_ValueOfColumn(X_C_PaySelection.COLUMNNAME_AD_Org_ID, payment.AD_Org_ID);
        paySelection.C_BankAccount_ID = payment.C_BankAccount_ID; //	setC_BankAccount_ID (payment.getC_BankAccount_ID())
        //	FR [ 297 ]
        paySelection.Description = Msg.ParseTranslation(ctx,
            "@CreateFrom@ @C_Payment_ID@ " + payment.DocumentNo);
        paySelection.Description = payment.Description;
        paySelection.PayDate = payment.DateTrx; //	setPayDate (payment.getDateTrx())
        paySelection.TotalAmt = payment.PayAmt; //	setTotalAmt (payment.getPayAmt())
        paySelection.IsApproved = "Y"; //	setIsApproved (true)
        paySelection.SaveEx();

        //	Create new PaySelection Check
        var paySelectionCheck = new MPaySelectionCheck(paySelection, paymentRule);
        paySelectionCheck.C_BPartner_ID = payment.C_BPartner_ID; //	setC_BPartner_ID (payment.getC_BPartner_ID())
        paySelectionCheck.C_Payment_ID = payment.C_Payment_ID; //	setC_Payment_ID(payment.getC_Payment_ID())
        paySelectionCheck.IsReceipt = payment.IsReceipt == "Y" ? "Y" : "N"; //	setIsReceipt(payment.isReceipt())
        paySelectionCheck.PayAmt = payment.PayAmt; //	setPayAmt (payment.getPayAmt())
        paySelectionCheck.DiscountAmt = payment.DiscountAmt; //	setDiscountAmt(payment.getDiscountAmt())
        paySelectionCheck.Qty = 1; //	setQty (1)
        paySelectionCheck.DocumentNo = payment.DocumentNo; //	setDocumentNo(payment.getDocumentNo())
        paySelectionCheck.Processed = "Y"; //	setProcessed(true)
        // afalcone - [ 1871567 ] Wrong value in Payment document
        paySelectionCheck.IsGeneratedDraft = payment.Processed != "Y" ? "Y" : "N"; //	setIsGeneratedDraft( ! payment.isProcessed() )
        //
        paySelectionCheck.SaveEx();

        //	Create new PaySelection Line
        MPaySelectionLine? paySelectionLine = null;
        if (payment.C_Invoice_ID != 0)
        {
            paySelectionLine = new MPaySelectionLine(paySelection, 10, paymentRule);
            //	FR [ 297 ]
            //	For Order
            if (payment.C_Order_ID != 0)
            {
                paySelectionLine.C_Order_ID = payment.C_Order_ID; //	setC_Order_ID (payment.getC_Order_ID())
            }

            //	For Charge
            if (payment.C_Charge_ID != 0)
            {
                paySelectionLine.C_Charge_ID = payment.C_Charge_ID; //	setC_Charge_ID (payment.getC_Charge_ID())
            }

            //	For Conversion Type
            if (payment.C_ConversionType_ID != 0)
            {
                paySelectionLine.C_ConversionType_ID = payment.C_ConversionType_ID; //	setC_ConversionType_ID(payment.getC_ConversionType_ID())
            }

            //	For Invoice
            if (payment.C_Invoice_ID != 0)
            {
                paySelectionLine.C_Invoice_ID = payment.C_Invoice_ID; //	setC_Invoice_ID (payment.getC_Invoice_ID())
            }

            //	For all
            paySelectionLine.IsPrepayment = payment.IsPrepayment == "Y" ? "Y" : "N"; //	setIsPrepayment(payment.isPrepayment())
            //	calculate open amount from payment amount
            var openAmount = 0m; //	BigDecimal openAmount = Env.ZERO;
            if (payment.IsOverUnderPayment == "Y") //	payment.isOverUnderPayment()
            {
                openAmount = (payment.PayAmt ?? 0m) + (payment.DiscountAmt ?? 0m) + (payment.OverUnderAmt ?? 0m);
            }

            paySelectionLine.C_BPartner_ID = payment.C_BPartner_ID; //	setC_BPartner_ID(payment.getC_BPartner_ID())
            paySelectionLine.IsSOTrx = payment.IsReceipt == "Y" ? "Y" : "N"; //	setIsSOTrx (payment.isReceipt())
            paySelectionLine.AmtSource = payment.PayAmt; //	setAmtSource(payment.getPayAmt())
            paySelectionLine.Set_ValueOfColumn(X_C_PaySelectionLine.COLUMNNAME_OpenAmt, openAmount); //	setOpenAmt(openAmount)
            paySelectionLine.PayAmt = payment.PayAmt; //	setPayAmt (payment.getPayAmt())
            paySelectionLine.Set_ValueOfColumn(X_C_PaySelectionLine.COLUMNNAME_DiscountAmt,
                payment.DiscountAmt); //	setDiscountAmt(payment.getDiscountAmt())
            paySelectionLine.Set_ValueOfColumn(X_C_PaySelectionLine.COLUMNNAME_DifferenceAmt,
                0m); //	setDifferenceAmt (Env.ZERO)
            paySelectionLine.C_PaySelectionCheck_ID = paySelectionCheck.C_PaySelectionCheck_ID; //	setC_PaySelectionCheck_ID(paySelectionCheck.getC_PaySelectionCheck_ID())
            paySelectionLine.Processed = "Y"; //	setProcessed(true)
            paySelectionLine.SaveEx();
        }
        else
        {
            // globalqss - CarlosRuiz - fix bug [ 1803054 ] Empty Remittance lines on payments
            // look for existance of C_PaymentAllocate records
            //	Allocate to multiple Payments based on entry
            var paymentRuleFinal = paymentRule;
            var paymentAllocates = MPaymentAllocate.Get(payment);
            if (paymentAllocates.Length != 0)
            {
                var numInv = 0; //	AtomicInteger numInv = new AtomicInteger();
                foreach (var paymentAllocate in paymentAllocates)
                {
                    if (paymentAllocate is null || paymentAllocate.C_Invoice_ID == 0)
                    {
                        continue;
                    }

                    var newPaySelectionLine = new MPaySelectionLine(paySelection, 10 * (numInv + 1), paymentRuleFinal);
                    //	FR [ 297 ]
                    //	For Order
                    if (payment.C_Order_ID != 0)
                    {
                        newPaySelectionLine.C_Order_ID = payment.C_Order_ID; //	setC_Order_ID (payment.getC_Order_ID())
                    }

                    //	For Charge
                    if (payment.C_Charge_ID != 0)
                    {
                        newPaySelectionLine.C_Charge_ID = payment.C_Charge_ID; //	setC_Charge_ID (payment.getC_Charge_ID())
                    }

                    //	For Conversion Type
                    if (payment.C_ConversionType_ID != 0)
                    {
                        newPaySelectionLine.C_ConversionType_ID = payment.C_ConversionType_ID; //	setC_ConversionType_ID(payment.getC_ConversionType_ID())
                    }

                    //	For Invoice
                    if (payment.C_Invoice_ID != 0)
                    {
                        newPaySelectionLine.C_Invoice_ID = payment.C_Invoice_ID; //	setC_Invoice_ID (payment.getC_Invoice_ID())
                    }

                    //	For all
                    newPaySelectionLine.IsPrepayment =
                        payment.IsPrepayment == "Y" ? "Y" : "N"; //	setIsPrepayment(payment.isPrepayment())
                    //
                    newPaySelectionLine.IsSOTrx = payment.IsReceipt == "Y" ? "Y" : "N"; //	setIsSOTrx (payment.isReceipt())
                    newPaySelectionLine.Set_ValueOfColumn(X_C_PaySelectionLine.COLUMNNAME_OpenAmt,
                        (paymentAllocate.Amount ?? 0m) + (paymentAllocate.DiscountAmt ?? 0m)); //	setOpenAmt(paymentAllocate.getAmount().add(paymentAllocate.getDiscountAmt()))
                    newPaySelectionLine.PayAmt = paymentAllocate.Amount; //	setPayAmt (paymentAllocate.getAmount())
                    newPaySelectionLine.Set_ValueOfColumn(X_C_PaySelectionLine.COLUMNNAME_DiscountAmt,
                        paymentAllocate.DiscountAmt); //	setDiscountAmt(paymentAllocate.getDiscountAmt())
                    newPaySelectionLine.Set_ValueOfColumn(X_C_PaySelectionLine.COLUMNNAME_DifferenceAmt,
                        0m); //	setDifferenceAmt (Env.ZERO)
                    newPaySelectionLine.C_PaySelectionCheck_ID =
                        paySelectionCheck.C_PaySelectionCheck_ID; //	setC_PaySelectionCheck_ID(paySelectionCheck.getC_PaySelectionCheck_ID())
                    newPaySelectionLine.Processed = "Y"; //	setProcessed(true)
                    newPaySelectionLine.SaveEx();
                    //	Java: numInv.updateAndGet(line -> line ++) - the post-increment lambda writes the unchanged
                    //	value back, so the counter stays 0 (see the type remarks). Reproduced as-is.
                }

                if (numInv > 0)
                {
                    paySelectionCheck.Qty = numInv; //	setQty (numInv.get())
                    paySelectionCheck.SaveEx();
                }
            }
        }

        //	Indicate Done
        paySelection.ProcessIt(DocActionInterface.ACTION_Complete);
        paySelection.SaveEx();
        return paySelectionCheck;
    }

    /// <summary>Get Checks of Payment Selection.</summary>
    /// <param name="paySelectionId">Payment Selection.</param>
    /// <param name="paymentRule">Payment Rule.</param>
    /// <param name="startDocumentNo">Start document no.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of checks.</returns>
    public static List<MPaySelectionCheck> Get(int paySelectionId,
        string? paymentRule, int startDocumentNo, string? trxName)
    {
        logger.Fine("C_PaySelection_ID=" + paySelectionId
                    + ", PaymentRule=" + paymentRule + ", startDocumentNo=" + startDocumentNo);
        var paySelectionChecks = new List<MPaySelectionCheck>();

        //int docNo = startDocumentNo;
        var docNo = startDocumentNo;
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_C_PaySelection_ID).Append("=? AND ")
            .Append(COLUMNNAME_PaymentRule).Append("=? ")
            .Append("AND (C_PaySelectionCheck.C_Payment_ID IS NULL "
                    + "			OR "
                    + "		EXISTS(SELECT 1 FROM C_Payment p "
                    + "				WHERE p.C_Payment_ID = C_PaySelectionCheck.C_Payment_ID "
                    + "				AND p.DocStatus NOT IN('CO', 'CL'))"
                    + ")");

        var draftPaySelectionChecks = new Query(Env.GetCtx(), Table_Name, whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetParameters(paySelectionId, paymentRule)
            .List<MPaySelectionCheck>();

        foreach (var paySelectionCheck in draftPaySelectionChecks)
        {
            if (paySelectionCheck is null)
            {
                continue;
            }

            paySelectionCheck.DocumentNo = docNo.ToString(CultureInfo.InvariantCulture); //	String.valueOf(docNo.get())
            docNo = docNo + 1;
            paySelectionCheck.SaveEx();
            paySelectionChecks.Add(paySelectionCheck);
        }

        return paySelectionChecks;
    }

    /// <summary>Get all Checks of Payment Selection.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paySelectionId">Payment Selection.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of checks.</returns>
    /// <remarks>FR [ 297 ].</remarks>
    public static List<MPaySelectionCheck> Get(IDictionary<string, object?> ctx, int paySelectionId, string? trxName)
    {
        logger.Fine("C_PaySelection_ID=" + paySelectionId);

        return new Query(ctx,
                I_C_PaySelectionCheck.Table_Name,
                I_C_PaySelectionCheck.COLUMNNAME_C_PaySelection_ID + " = ?", trxName)
            .SetParameters(paySelectionId)
            .List<MPaySelectionCheck>();
    }

    /// <summary>Confirm Print. Create Payments the first time.</summary>
    /// <param name="paySelectionChecks">Checks.</param>
    /// <param name="batch">Batch.</param>
    /// <returns>Last Document number or 0 if nothing printed.</returns>
    /// <remarks>Java's <c>MPaymentBatch</c> is absent; the generated <see cref="X_C_PaymentBatch"/> row is used.</remarks>
    public static int ConfirmPrint(List<MPaySelectionCheck> paySelectionChecks, X_C_PaymentBatch? batch)
    {
        var lastDocumentNo = 0;
        foreach (var paySelectionCheck in paySelectionChecks)
        {
            if (paySelectionCheck is null)
            {
                continue;
            }

            var payment = new MPayment(paySelectionCheck.GetCtx(), paySelectionCheck.C_Payment_ID,
                paySelectionCheck.Get_TrxName());
            //	Existing Payment
            if (paySelectionCheck.C_Payment_ID != 0
                && (payment.DocStatus == DocActionInterface.STATUS_Completed
                    || payment.DocStatus == DocActionInterface.STATUS_Closed))
            {
                //	Update check number
                if (paySelectionCheck.PaymentRule == PAYMENTRULE_Check)
                {
                    payment.SetCheckNo(paySelectionCheck.DocumentNo); //	payment.setCheckNo(paySelectionCheck.getDocumentNo())
                }
                else
                {
                    payment.DocumentNo = paySelectionCheck.DocumentNo; //	payment.setDocumentNo(paySelectionCheck.getDocumentNo())
                }

                payment.SaveEx();
            }
            else
            {
                //	New Payment
                //	Java: I_C_PaySelection paySelection = paySelectionCheck.getC_PaySelection(); only C_DocType_ID is read.
                var paySelection = new X_C_PaySelection(paySelectionCheck.GetCtx(),
                    paySelectionCheck.C_PaySelection_ID, paySelectionCheck.Get_TrxName());
                var documentType = MDocType.Get(paySelectionCheck.GetCtx(), paySelection.C_DocType_ID);
                var docTypeId = documentType.C_DocTypePayment_ID;
                //
                payment = new MPayment(paySelectionCheck.GetCtx(), 0, paySelectionCheck.Get_TrxName());
                payment.SetAD_Org_ID(paySelectionCheck.AD_Org_ID); //	payment.setAD_Org_ID(paySelectionCheck.getAD_Org_ID())
                if (paySelectionCheck.PaymentRule == PAYMENTRULE_Check)
                {
                    payment.SetBankCheck(paySelectionCheck.GetParent().C_BankAccount_ID, false,
                        paySelectionCheck.DocumentNo); //	payment.setBankCheck (paySelectionCheck.getParent().getC_BankAccount_ID(), false, paySelectionCheck.getDocumentNo())
                }
                else if (paySelectionCheck.PaymentRule == PAYMENTRULE_CreditCard)
                {
                    payment.TenderType = TENDERTYPE_CreditCard; //	payment.setTenderType(X_C_Payment.TENDERTYPE_CreditCard)
                }
                else if (paySelectionCheck.PaymentRule == PAYMENTRULE_DirectDeposit
                         || paySelectionCheck.PaymentRule == PAYMENTRULE_DirectDebit)
                {
                    SetBankACH(payment, paySelectionCheck); //	payment.setBankACH(paySelectionCheck)
                }
                else
                {
                    logger.Log(LogLevel.Severe, "Unsupported Payment Rule=" + paySelectionCheck.PaymentRule);
                    throw new AdempiereException("Unsupported Payment Rule=" + paySelectionCheck.PaymentRule);
                    //continue;
                }

                payment.TrxType = TRXTYPE_CreditPayment; //	payment.setTrxType(X_C_Payment.TRXTYPE_CreditPayment)
                if (docTypeId > 0)
                {
                    payment.SetC_DocType_ID(docTypeId); //	payment.setC_DocType_ID(docTypeId)
                }

                payment.SetAmount(paySelectionCheck.GetParent().C_Currency_ID,
                    paySelectionCheck.PayAmt); //	payment.setAmount(paySelectionCheck.getParent().getC_Currency_ID(), paySelectionCheck.getPayAmt())
                payment.SetDiscountAmt(paySelectionCheck.DiscountAmt); //	payment.setDiscountAmt(paySelectionCheck.getDiscountAmt())
                payment.DateTrx = paySelectionCheck.GetParent().PayDate; //	payment.setDateTrx(paySelectionCheck.getParent().getPayDate())
                payment.DateAcct = payment.DateTrx; //	payment.setDateAcct(payment.getDateTrx()) - globalqss [ 2030685 ]
                payment.C_BPartner_ID = paySelectionCheck.C_BPartner_ID; //	payment.setC_BPartner_ID(paySelectionCheck.getC_BPartner_ID())
                if (paySelectionCheck.PaymentRule != PAYMENTRULE_Check)
                {
                    payment.DocumentNo = paySelectionCheck.DocumentNo; //	payment.setDocumentNo(paySelectionCheck.getDocumentNo())
                }

                //	Link to Batch
                if (batch is not null)
                {
                    if (batch.C_PaymentBatch_ID == 0)
                    {
                        batch.SaveEx(); //	new
                    }

                    payment.C_PaymentBatch_ID = batch.C_PaymentBatch_ID; //	payment.setC_PaymentBatch_ID(batch.getC_PaymentBatch_ID())
                }

                var paySelectionLines = paySelectionCheck.GetPaySelectionLinesAsList(false);
                logger.Fine("confirmPrint - " + paySelectionCheck + " (#SelectionLines="
                            + (paySelectionLines is not null ? paySelectionLines.Count : 0) + ")");
                //	For bank Transfer
                if (documentType.IsBankTransfer == "Y") //	documentType.isBankTransfer()
                {
                    payment.C_Invoice_ID = -1; //	payment.setC_Invoice_ID(-1)
                    payment.C_Order_ID = -1; //	payment.setC_Order_ID(-1)
                    payment.TenderType = TENDERTYPE_DirectDeposit; //	payment.setTenderType(MPayment.TENDERTYPE_DirectDeposit)
                    payment.SaveEx();
                    if (paySelectionLines is not null)
                    {
                        foreach (var line in paySelectionLines)
                        {
                            if (line.C_BankAccountTo_ID == 0)
                            {
                                throw new AdempiereException("@C_BankAccountTo_ID@ @NotFound@");
                            }

                            //	For all
                            var receiptAccount = new MPayment(paySelectionCheck.GetCtx(), 0,
                                paySelectionCheck.Get_TrxName());
                            PO.CopyValues(payment, receiptAccount);
                            //	Set default values
                            receiptAccount.SetC_BankAccount_ID(line.C_BankAccountTo_ID); //	receiptAccount.setC_BankAccount_ID(line.getC_BankAccountTo_ID())
                            receiptAccount.IsReceipt =
                                payment.IsReceipt == "Y" ? "N" : "Y"; //	receiptAccount.setIsReceipt(!payment.isReceipt())
                            receiptAccount.SetC_DocType_ID(payment.IsReceipt != "Y"); //	receiptAccount.setC_DocType_ID(!payment.isReceipt())
                            receiptAccount.RelatedPayment_ID =
                                payment.C_Payment_ID; //	receiptAccount.setRelatedPayment_ID(payment.getC_Payment_ID())
                            receiptAccount.TenderType = TENDERTYPE_DirectDeposit; //	receiptAccount.setTenderType(MPayment.TENDERTYPE_DirectDeposit)
                            receiptAccount.C_Charge_ID = line.C_Charge_ID; //	receiptAccount.setC_Charge_ID(line.getC_Charge_ID())
                            receiptAccount.SaveEx();
                            receiptAccount.ProcessIt(DocActionInterface.ACTION_Complete);
                            receiptAccount.SaveEx();
                            payment.RelatedPayment_ID =
                                receiptAccount.C_Payment_ID; //	payment.setRelatedPayment_ID(receiptAccount.getC_Payment_ID())
                            payment.C_Charge_ID =
                                receiptAccount.C_Charge_ID; //	payment.setC_Charge_ID(receiptAccount.getC_Charge_ID())
                            payment.SaveEx();
                        }
                    }
                }
                else
                {
                    //	Link to Invoice
                    if (paySelectionCheck.Qty == 1 && paySelectionLines is not null && paySelectionLines.Count == 1)
                    {
                        var paySelectionLine = paySelectionLines[0];
                        logger.Fine("Map to Invoice " + paySelectionLine);
                        //
                        //	FR [ 297 ]
                        //	For Order
                        if (paySelectionLine.C_Order_ID != 0)
                        {
                            payment.C_Order_ID = paySelectionLine.C_Order_ID; //	payment.setC_Order_ID (paySelectionLine.getC_Order_ID())
                        }

                        //	For Charge
                        if (paySelectionLine.C_Charge_ID != 0)
                        {
                            payment.C_Charge_ID = paySelectionLine.C_Charge_ID; //	payment.setC_Charge_ID(paySelectionLine.getC_Charge_ID())
                            if (paySelectionLine.HR_Movement_ID > 0)
                            {
                                payment.C_Project_ID = paySelectionLine.GetHRMovement()
                                    .C_Project_ID; //	payment.setC_Project_ID(paySelectionLine.getHRMovement().getC_Project_ID())
                            }
                        }

                        //	For Conversion Type
                        if (paySelectionLine.C_ConversionType_ID != 0)
                        {
                            payment.C_ConversionType_ID = paySelectionLine
                                .C_ConversionType_ID; //	payment.setC_ConversionType_ID(paySelectionLine.getC_ConversionType_ID())
                        }

                        //	For Invoice
                        if (paySelectionLine.C_Invoice_ID != 0)
                        {
                            payment.C_Invoice_ID = paySelectionLine.C_Invoice_ID; //	payment.setC_Invoice_ID (paySelectionLine.getC_Invoice_ID())
                        }

                        //	For all
                        payment.IsPrepayment =
                            paySelectionLine.IsPrepayment; //	payment.setIsPrepayment(paySelectionLine.isPrepayment())
                        //
                        var selectionDiscountAmt = GetLineAmount(paySelectionLine,
                            X_C_PaySelectionLine.COLUMNNAME_DiscountAmt);
                        payment.SetDiscountAmt(selectionDiscountAmt); //	payment.setDiscountAmt (paySelectionLine.getDiscountAmt())
                        var selectionDifferenceAmt = GetLineAmount(paySelectionLine,
                            X_C_PaySelectionLine.COLUMNNAME_DifferenceAmt);
                        payment.SetWriteOffAmt(selectionDifferenceAmt); //	payment.setWriteOffAmt(paySelectionLine.getDifferenceAmt())
                        var overUnder = (GetLineAmount(paySelectionLine, X_C_PaySelectionLine.COLUMNNAME_OpenAmt) ?? 0m)
                                        - (paySelectionLine.PayAmt ?? 0m)
                                        - (selectionDiscountAmt ?? 0m)
                                        - (selectionDifferenceAmt ?? 0m);
                        payment.SetOverUnderAmt(overUnder); //	payment.setOverUnderAmt(overUnder)
                    }
                    else
                    {
                        payment.SetDiscountAmt(0m); //	payment.setDiscountAmt(Env.ZERO)
                    }
                }

                payment.SetWriteOffAmt(0m); //	payment.setWriteOffAmt(Env.ZERO)
                payment.SaveEx();
                //
                paySelectionCheck.C_Payment_ID = payment.C_Payment_ID; //	paySelectionCheck.setC_Payment_ID (payment.getC_Payment_ID())
                paySelectionCheck.SaveEx(); //	Payment process needs it
                //	Should start WF
                payment.ProcessIt(DocActionInterface.ACTION_Complete);
                payment.SaveEx();
            } //	new Payment

            //	Get Check Document No
            try
            {
                var no = int.Parse(paySelectionCheck.DocumentNo ?? "", CultureInfo.InvariantCulture);
                if (lastDocumentNo < no)
                {
                    lastDocumentNo = no;
                }
            }
            catch (FormatException ex) //	NumberFormatException
            {
                logger.Log(LogLevel.Severe, "DocumentNo=" + paySelectionCheck.DocumentNo, ex);
            }

            paySelectionCheck.IsPrinted = "Y"; //	setIsPrinted(true)
            paySelectionCheck.Processed = "Y"; //	setProcessed(true)
            paySelectionCheck.SaveEx();
        } //	all checks

        logger.Fine("Last Document No = " + lastDocumentNo);
        return lastDocumentNo;
    }

    /// <summary>
    /// Reproduces Java's <c>MPayment.setBankACH(MPaySelectionCheck)</c>, which the ported <see cref="MPayment"/>
    /// does not carry: own bank account, partner bank account routing/account, description, receipt flag, tender type
    /// and the routing/account validation result (ignored by the caller, exactly as in Java).
    /// </summary>
    /// <param name="payment">Payment to set up.</param>
    /// <param name="preparedPayment">Prepared payment (this check).</param>
    /// <returns>True when the routing and account numbers validate.</returns>
    /// <remarks><c>MBPBankAccount</c> is absent; the generated <see cref="X_C_BP_BankAccount"/> row of the same id is
    /// read for the routing and account numbers. Java's <c>getC_PaySelection()</c> is <see cref="MPaySelectionCheck.GetParent"/>,
    /// which loads the same payment selection.</remarks>
    private static bool SetBankACH(MPayment payment, MPaySelectionCheck preparedPayment)
    {
        //	Our Bank
        payment.SetC_BankAccount_ID(preparedPayment.GetParent().C_BankAccount_ID);
        //	Target Bank
        var C_BP_BankAccount_ID = preparedPayment.C_BP_BankAccount_ID;
        var ba = new X_C_BP_BankAccount(preparedPayment.GetCtx(), C_BP_BankAccount_ID, null);
        payment.SetRoutingNo(ba.RoutingNo);
        payment.SetAccountNo(ba.AccountNo);
        //	FR [ 297 ] Change to Description
        payment.Description = preparedPayment.GetParent().Description;
        payment.IsReceipt = PAYMENTRULE_DirectDebit == preparedPayment.PaymentRule ? "Y" : "N"; //	setIsReceipt (X_C_Order.PAYMENTRULE_DirectDebit.equals(preparedPayment.getPaymentRule()))
        if (PAYMENTRULE_DirectDebit == preparedPayment.PaymentRule)
        {
            payment.TenderType = TENDERTYPE_DirectDebit; //	setTenderType(MPayment.TENDERTYPE_DirectDebit)
        }
        else if (PAYMENTRULE_DirectDeposit == preparedPayment.PaymentRule)
        {
            payment.TenderType = TENDERTYPE_DirectDeposit; //	setTenderType(MPayment.TENDERTYPE_DirectDeposit)
        }

        //
        var check = MPaymentValidate.ValidateRoutingNo(payment.RoutingNo).Length
                    + MPaymentValidate.ValidateAccountNo(payment.AccountNo).Length;
        return check == 0;
    }

    /// <summary>
    /// Reads an amount column that the generated <see cref="X_C_PaySelectionLine"/> exposes getter-only
    /// (<c>OpenAmt</c>, <c>DiscountAmt</c>, <c>DifferenceAmt</c>).
    /// </summary>
    /// <param name="paySelectionLine">Payment selection line.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The amount, or <see langword="null"/>.</returns>
    private static decimal? GetLineAmount(MPaySelectionLine paySelectionLine, string columnName)
        => paySelectionLine.Get_ValueAsDecimal(paySelectionLine.GetColumnIndex(columnName));

    /// <summary>Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paySelectionCheckId">C_PaySelectionCheck_ID.</param>
    /// <param name="trxName">Transaction.</param>
    public MPaySelectionCheck(IDictionary<string, object?> ctx, int paySelectionCheckId, string? trxName)
        : base(ctx, paySelectionCheckId, trxName)
    {
        if (paySelectionCheckId == 0)
        {
            //	setC_PaySelection_ID (0);
            //	setC_BPartner_ID (0);
            //	setPaymentRule (null);
            PayAmt = 0m; //	setPayAmt (Env.ZERO)
            DiscountAmt = 0m; //	setDiscountAmt(Env.ZERO)
            IsPrinted = "N"; //	setIsPrinted (false)
            IsReceipt = "N"; //	setIsReceipt (false)
            Qty = 0; //	setQty (0)
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MPaySelectionCheck(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Create from Line.</summary>
    /// <param name="paySelectionLine">Payment selection line.</param>
    /// <param name="paymentRule">Tender type.</param>
    /// <remarks>FR [ 297 ] Change by Tender Type.</remarks>
    public MPaySelectionCheck(MPaySelectionLine paySelectionLine, string? paymentRule)
        : this(paySelectionLine.GetCtx(), 0, paySelectionLine.Get_TrxName())
    {
        SetClientOrg(paySelectionLine);
        Set_ValueOfColumn(COLUMNNAME_C_PaySelection_ID,
            paySelectionLine.C_PaySelection_ID); //	setC_PaySelection_ID (paySelectionLine.getC_PaySelection_ID())
        //	FR [ 297 ] BP is now in line
        var partnerId = paySelectionLine.C_BPartner_ID; //	int partnerId = paySelectionLine.getC_BPartner_ID()
        C_BPartner_ID = partnerId; //	setC_BPartner_ID (partnerId)
        //	Valid Tender Type
        if (paymentRule is null)
        {
            paymentRule = paySelectionLine.PaymentRule;
        }

        var isPayrollAccount = paySelectionLine.HR_Movement_ID > 0; //	paySelectionLine.getHR_Movement_ID() > 0
        //	Add default account
        //	One rule, shared with the grid callout and the pay selection line: the account
        //	already on the line is kept only when it serves this partner and this tender, and
        //	otherwise the default account for that tender is resolved, or none when the tender
        //	is not a direct one. Before, any non zero account on the line was taken as is and
        //	isValid accepted it, so an account that had never been filtered reached the payment.
        var payableAccountId = MPaySelectionLine.PayableBankAccountId(paySelectionLine.GetCtx(),
            partnerId, paymentRule, isPayrollAccount,
            paySelectionLine.C_BP_BankAccount_ID, paySelectionLine.Get_TrxName());
        if (payableAccountId != 0)
        {
            C_BP_BankAccount_ID = payableAccountId; //	setC_BP_BankAccount_ID(payableAccountId)
            if (payableAccountId != paySelectionLine.C_BP_BankAccount_ID)
            {
                paySelectionLine.C_BP_BankAccount_ID = payableAccountId; //	paySelectionLine.setC_BP_BankAccount_ID(payableAccountId)
                paySelectionLine.SaveEx();
            }
        }

        PaymentRule = paymentRule; //	setPaymentRule (paymentRule)
        //
        IsReceipt = paySelectionLine.IsSOTrx == "Y" ? "Y" : "N"; //	setIsReceipt(paySelectionLine.isSOTrx())
        PayAmt = paySelectionLine.PayAmt; //	setPayAmt (paySelectionLine.getPayAmt())
        DiscountAmt = paySelectionLine.DiscountAmt; //	setDiscountAmt(paySelectionLine.getDiscountAmt())
        Qty = 1; //	setQty (1)
    }

    /// <summary>Create from Pay Selection.</summary>
    /// <param name="paySelection">Payment selection.</param>
    /// <param name="paymentRule">Payment rule.</param>
    public MPaySelectionCheck(MPaySelection paySelection, string? paymentRule)
        : this(paySelection.GetCtx(), 0, paySelection.Get_TrxName())
    {
        SetClientOrg(paySelection);
        Set_ValueOfColumn(COLUMNNAME_C_PaySelection_ID,
            paySelection.C_PaySelection_ID); //	setC_PaySelection_ID (paySelection.getC_PaySelection_ID())
        PaymentRule = paymentRule; //	setPaymentRule (paymentRule)
    }

    /// <summary>Add Payment Selection Line.</summary>
    /// <param name="paySelectionLine">Line.</param>
    /// <remarks>FR [ 297 ] Change to Message.</remarks>
    public void AddLine(MPaySelectionLine paySelectionLine)
    {
        if (C_BPartner_ID != paySelectionLine.C_BPartner_ID)
        {
            throw new ArgumentException("@BPartnerDiff@");
        }

        //
        if ((IsReceipt == "Y") == (paySelectionLine.IsSOTrx == "Y"))
        {
            PayAmt = (PayAmt ?? 0m) + (paySelectionLine.PayAmt ?? 0m); //	setPayAmt (getPayAmt().add(paySelectionLine.getPayAmt()))
            DiscountAmt = (DiscountAmt ?? 0m) + (paySelectionLine.DiscountAmt ?? 0m); //	setDiscountAmt(getDiscountAmt().add(paySelectionLine.getDiscountAmt()))
        }
        else
        {
            PayAmt = (PayAmt ?? 0m) - (paySelectionLine.PayAmt ?? 0m); //	setPayAmt (getPayAmt().subtract(paySelectionLine.getPayAmt()))
            DiscountAmt = (DiscountAmt ?? 0m) - (paySelectionLine.DiscountAmt ?? 0m); //	setDiscountAmt(getDiscountAmt().subtract(paySelectionLine.getDiscountAmt()))
        }

        Qty = Qty + 1; //	setQty (getQty()+1)
    }

    /// <summary>Get Parent.</summary>
    /// <returns>Parent.</returns>
    public MPaySelection GetParent()
    {
        if (parent is null)
        {
            parent = new MPaySelection(GetCtx(), C_PaySelection_ID, Get_TrxName());
        }

        return parent;
    }

    /// <summary>Is this a valid Prepared Payment.</summary>
    /// <returns>True if valid.</returns>
    public bool IsValid()
    {
        if (C_BP_BankAccount_ID != 0)
        {
            return true;
        }

        return !IsDirect();
    }

    /// <summary>Is this a direct Debit or Deposit.</summary>
    /// <returns>True if direct.</returns>
    public bool IsDirect()
        => PAYMENTRULE_DirectDeposit == PaymentRule
           || PAYMENTRULE_DirectDebit == PaymentRule; //	(X_C_Order.PAYMENTRULE_DirectDeposit.equals(getPaymentRule()) || X_C_Order.PAYMENTRULE_DirectDebit.equals(getPaymentRule()))

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MPaymentCheck[");
        sb.Append(GetID()).Append("-").Append(DocumentNo)
            .Append("-").Append(PayAmt)
            .Append(",PaymetRule=").Append(PaymentRule)
            .Append(",Qty=").Append(Qty)
            .Append("]");
        return sb.ToString();
    }

    /// <summary>Get Payment Selection Lines of this check.</summary>
    /// <param name="reQuery">Requery.</param>
    /// <returns>Array of payment selection lines.</returns>
    public MPaySelectionLine[] GetPaySelectionLines(bool reQuery)
    {
        var paySelectionLinesAsList = GetPaySelectionLinesAsList(reQuery);
        return [.. paySelectionLinesAsList]; // fill the array
    }

    /// <summary>Get Payment Selection Lines of this check.</summary>
    /// <param name="reQuery">Requery.</param>
    /// <returns>List of payment selection lines.</returns>
    public List<MPaySelectionLine> GetPaySelectionLinesAsList(bool reQuery)
    {
        var cached = paySelectionLines;
        if (cached is not null && !reQuery)
        {
            foreach (var paySelectionLine in cached)
            {
                if (paySelectionLine is not null)
                {
                    paySelectionLine.Set_TrxName(Get_TrxName());
                }
            }

            return cached;
        }

        var list = new Query(GetCtx(), MPaySelectionLine.Table_Name,
                MPaySelectionLine.COLUMNNAME_C_PaySelectionCheck_ID + "=?", Get_TrxName())
            .SetClient_ID()
            .SetOrderBy(MPaySelectionLine.COLUMNNAME_Line)
            .SetParameters(C_PaySelectionCheck_ID)
            .List<MPaySelectionLine>();
        paySelectionLines = list;
        return list;
    }

    /// <summary>Delete Payment Selection when generated as Draft (Print Preview).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_Payment_ID">Id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>True when deleted or nothing to delete.</returns>
    public static bool DeleteGeneratedDraft(IDictionary<string, object?> ctx, int C_Payment_ID, string? trxName)
    {
        var paySelectionCheck = GetOfPayment(ctx, C_Payment_ID, trxName);

        if (paySelectionCheck is not null && paySelectionCheck.IsGeneratedDraft == "Y")
        {
            var paySelection = new MPaySelection(ctx, paySelectionCheck.C_PaySelection_ID, trxName);
            var paySelectionLines = paySelection.GetLines(true);

            foreach (var paySelectionLine in paySelectionLines)
            {
                if (paySelectionLine is not null)
                {
                    paySelectionLine.DeleteEx(true, trxName);
                }
            }

            // Delete Pay Selection Check
            if (!paySelectionCheck.Delete(true, trxName))
            {
                return false;
            }

            // Delete Pay Selection
            if (!paySelection.Delete(true, trxName))
            {
                return false;
            }
        }

        return true;
    }
}
