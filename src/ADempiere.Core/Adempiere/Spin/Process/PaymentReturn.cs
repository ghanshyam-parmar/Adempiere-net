using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Return Payment, used for the (Return Payment) process.
/// Port of <c>org.spin.process.PaymentReturn</c> (174 lines) plus its generated parent
/// <c>org.spin.process.PaymentReturnAbstract</c> (98 lines, ported in <see cref="PaymentReturnAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>Optional&lt;MPayment&gt;</c>/<c>Optional&lt;MAllocationHdr&gt;</c> → nullable references;
/// <c>AtomicReference&lt;String&gt;</c> → plain <see cref="string"/> locals (the Java streams run sequentially, the
/// references only exist to be mutated from lambdas, which the port's loops do not need);
/// <c>ArrayList&lt;Optional&lt;MPayment&gt;&gt;</c> → <see cref="List{T}"/> of nullable payments;
/// <c>foreach</c> streams keep Java's order of effects.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item>The Java generated <c>MPayment.DOCSTATUS_*</c>/<c>MAllocationHdr.DOCSTATUS_*</c> constants are not emitted by
/// the C# generator, so the identical <see cref="DocAction"/> values are used
/// (<c>DOCSTATUS_Completed</c> → <see cref="DocAction.STATUS_Completed"/>, <c>DOCSTATUS_Closed</c> →
/// <see cref="DocAction.STATUS_Closed"/>), the same substitution the ported <c>PaymentIdentify</c> documents.</item>
/// <item><c>parentPayment.get_C_DocType()</c> (the generated navigation getter) is not emitted by the C# generator; the
/// document type is loaded from <c>C_DocType_ID</c> with <see cref="MDocType.Get"/> — the same lookup the Java getter
/// performs. <c>getDocBaseType()</c> becomes the generated <c>DocBaseType</c> property.</item>
/// <item><c>MPayment.copyValues(parentPayment, paymentReturn)</c> is the inherited Java static
/// <c>PO.copyValues</c>; the port calls <see cref="PO.CopyValues(PO,PO)"/> (the same substitution as
/// <c>PaymentIdentify</c>).</item>
/// <item><c>paymentReturn.setC_DocType_ID(...)</c> is the ported <see cref="MPayment.SetC_DocType_ID(int)"/> (the Java
/// override, which assigns the column). <c>setDocumentNo/setDateTrx/setDateAcct</c> are the generated column
/// properties; <c>setRef_Payment_ID</c> is the ported <see cref="MPayment.SetRef_Payment_ID"/>.</item>
/// <item><c>payment.getPayAmt(true)</c>/<c>getC_Currency_ID()</c>/<c>getC_Payment_ID()</c>/<c>getC_BPartner_ID()</c> are
/// the ported <see cref="MPayment"/> members; <c>getDocumentNo()</c> is <see cref="MPayment.GetDocumentNo"/>.
/// <c>allocation.getDocumentNo()</c> is <see cref="MAllocationHdr.GetDocumentNo"/>.</item>
/// <item><c>MAllocationHdr.getOfPayment(...)</c> returns an array; Java wraps it with <c>Arrays.asList</c> for the
/// <c>forEach</c>, the port iterates the array directly.
/// <c>new MAllocationHdr(ctx, false, payDate, currency, "", trx)</c> is the ported mandatory-new constructor.</item>
/// </list>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class PaymentReturn : PaymentReturnAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var result = "";
        if (GetRecord_ID() != 0)
        {
            var payment = new MPayment(GetCtx(), GetRecord_ID(), Get_TrxName());
            result = GenerateReturn(payment, GetDocTypeId(), GetDocumentNo(), GetPayDate());
        }

        return result;
    }

    /// <summary>
    /// Generate Payment Returned.
    /// </summary>
    /// <param name="parentPayment">Parent payment.</param>
    /// <param name="documentType_ID">Document type id.</param>
    /// <param name="documentNo">Document no.</param>
    /// <param name="payDate">Payment date.</param>
    /// <returns>Result message.</returns>
    private string GenerateReturn(MPayment parentPayment, int documentType_ID, string? documentNo, DateTime? payDate)
    {
        MPayment? paymentReturn = null;
        MAllocationHdr? paymentAllocation = null;
        var payments = new List<MPayment?>();
        var result = "";
        var msg = "";

        result = "";
        msg = "";

        if (parentPayment.GetDocStatus() != DocAction.STATUS_Completed
            && parentPayment.GetDocStatus() != DocAction.STATUS_Closed)
        {
            return "@Invalid@ @DocStatus@ -> @C_Payment_ID@ " + parentPayment.GetDocumentNo();
        }

        var parentDocType = MDocType.Get(GetCtx(), parentPayment.C_DocType_ID);
        var returnDocType = MDocType.Get(GetCtx(), documentType_ID);

        if (parentDocType.DocBaseType == returnDocType.DocBaseType)
        {
            return "@PaymentDocTypeInvoiceInconsistent@";
        }

        var paymentReference = parentPayment.GetPaymentReference();
        if (paymentReference is not null)
        {
            return "@Invalid@ @C_Payment_ID@ -> @Ref_Payment_ID@  = " + paymentReference.GetDocumentNo();
        }

        // Payment Return
        if (parentPayment.C_Charge_ID != 0)
        {
            paymentReturn = GetPayment(parentPayment, documentType_ID, documentNo, payDate);
        }
        else
        {
            // Payment Return
            paymentReturn = GetPayment(parentPayment, documentType_ID, documentNo, payDate);

            // Unallocated Parent Payment
            foreach (var mAllocationHdr in MAllocationHdr.GetOfPayment(GetCtx(), parentPayment.C_Payment_ID, Get_TrxName()))
            {
                if (mAllocationHdr.GetDocStatus() == DocAction.STATUS_Completed)
                {
                    mAllocationHdr.ReverseAccrualIt();
                    mAllocationHdr.SaveEx();
                }
            }

            payments.Add(paymentReturn);
            payments.Add(parentPayment);
            paymentAllocation = GetAllocation(payments, payDate);
        }

        if (paymentReturn is not null)
        {
            msg = "@Created@ @C_Payment_ID@ " + paymentReturn.GetDocumentNo();
            AddLog(msg);
            result = result + msg + "\n";
        }

        if (paymentAllocation is not null)
        {
            msg = "@Created@ @C_AllocationHdr_ID@ " + paymentAllocation.GetDocumentNo();
            AddLog(msg);
            result = result + msg + "\n";
        }

        return result;
    }

    /// <summary>
    /// Get / Create Payment.
    /// </summary>
    /// <param name="parentPayment">Parent payment.</param>
    /// <param name="documentType_ID">Document type id.</param>
    /// <param name="documentNo">Document no.</param>
    /// <param name="payDate">Payment date.</param>
    /// <returns>Payment return.</returns>
    private MPayment GetPayment(MPayment parentPayment, int documentType_ID, string? documentNo, DateTime? payDate)
    {
        var paymentReturn = new MPayment(GetCtx(), 0, Get_TrxName());
        PO.CopyValues(parentPayment, paymentReturn);
        paymentReturn.SetC_DocType_ID(documentType_ID);
        paymentReturn.DocumentNo = documentNo;
        paymentReturn.DateTrx = payDate;
        paymentReturn.DateAcct = payDate;
        paymentReturn.SetRef_Payment_ID(parentPayment.C_Payment_ID);
        paymentReturn.SaveEx();
        return paymentReturn;
    }

    /// <summary>
    /// Get / Create Payment Allocation.
    /// </summary>
    /// <param name="payments">Payments to allocate.</param>
    /// <param name="payDate">Payment date.</param>
    /// <returns>Allocation header, or <see langword="null"/>.</returns>
    private MAllocationHdr? GetAllocation(List<MPayment?> payments, DateTime? payDate)
    {
        MAllocationHdr? currentAlloc = null;
        foreach (var payment in payments)
        {
            if (payment is not null)
            {
                if (currentAlloc is null)
                {
                    currentAlloc = new MAllocationHdr(GetCtx(), false, payDate, payment.GetC_Currency_ID(), "",
                        Get_TrxName());
                    currentAlloc.Save();
                }

                var parentLine = new MAllocationLine(currentAlloc);
                parentLine.SetAmount(payment.GetPayAmt(true));
                parentLine.SetC_Payment_ID(payment.C_Payment_ID);
                parentLine.SetC_BPartner_ID(payment.C_BPartner_ID);
                parentLine.SaveEx();
            }
        }

        if (currentAlloc is not null)
        {
            currentAlloc.ProcessIt(DocAction.STATUS_Completed);
            currentAlloc.SaveEx();
        }

        return currentAlloc;
    }
}
