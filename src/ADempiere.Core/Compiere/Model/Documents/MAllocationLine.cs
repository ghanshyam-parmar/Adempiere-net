using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Allocation Line Model.
/// Port of <c>org.compiere.model.MAllocationLine</c> (347 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -> C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -> <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -> <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -> <c>0m</c>.</description></item>
/// <item><description>The generated C# base exposes most columns of <c>C_AllocationLine</c> as getter-only properties,
/// so the Java generated setters (<c>setAmount</c>, <c>setC_Invoice_ID</c>, ...) become
/// <c>SetAmount</c>/<c>SetC_Invoice_ID</c>/-methods that write the column directly
/// (<c>set_ValueNoCheck</c> semantics). <c>setC_AllocationHdr_ID</c> keeps its Java meaning.</description></item>
/// <item><description>Java's <c>protected</c> members are package-visible there; the C# port makes the ones called by
/// <see cref="MAllocationHdr"/> <c>internal</c> (<see cref="SetParent"/> and <see cref="ProcessIt"/>), the closest
/// equivalent of Java's package/protected access.</description></item>
/// <item><description>Java overrides the generated <c>getDateTrx()</c> to return the parent's transaction date; a
/// property cannot be overridden by a method, so it becomes <see cref="GetDateTrx"/>.</description></item>
/// <item><description><c>MInvoice</c> is being ported in parallel; the peer file (<c>MInvoice.PartB.cs</c>) provides
/// the allocation members this class calls - <c>testAllocation()</c>/<c>getAllocatedAmt(boolean)</c> - and the generated
/// properties used here are <c>C_BPartner_ID</c>, <c>C_Order_ID</c>, <c>C_Payment_ID</c> (setter),
/// <c>C_CashLine_ID</c> (setter), <c>IsPaid</c> (setter) and <c>Save()</c>.</description></item>
/// <item><description>The generated <c>getC_Invoice()</c>/<c>getC_Payment()</c> navigation getters become
/// <see cref="GetC_Invoice"/> / <see cref="GetC_Payment"/> (typed model loads instead of the
/// <c>MTable.getPO</c> lookup). <c>serialVersionUID</c> is omitted.</description></item>
/// </list>
/// </remarks>
public class MAllocationLine : X_C_AllocationLine, DocumentReversalLineEnable
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cAllocationLineId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MAllocationLine(IDictionary<string, object?> ctx, int cAllocationLineId, string? trxName)
        : base(ctx, cAllocationLineId, trxName)
    {
        if (cAllocationLineId == 0)
        {
            //	setC_AllocationHdr_ID (0);
            SetAmount(0m); //	Env.ZERO
            SetDiscountAmt(0m); //	Env.ZERO
            SetWriteOffAmt(0m); //	Env.ZERO
            SetOverUnderAmt(0m); //	Env.ZERO
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MAllocationLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">Parent.</param>
    public MAllocationLine(MAllocationHdr parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        SetC_AllocationHdr_ID(parent.C_AllocationHdr_ID);
        m_parent = parent;
        Set_TrxName(parent.Get_TrxName());
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">Parent.</param>
    /// <param name="amount">Amount.</param>
    /// <param name="discountAmt">Optional discount.</param>
    /// <param name="writeOffAmt">Optional write off.</param>
    /// <param name="overUnderAmt">Over/underpayment.</param>
    public MAllocationLine(MAllocationHdr parent, decimal? amount,
        decimal? discountAmt, decimal? writeOffAmt, decimal? overUnderAmt)
        : this(parent)
    {
        SetAmount(amount);
        SetDiscountAmt(discountAmt ?? 0m); //	Env.ZERO
        SetWriteOffAmt(writeOffAmt ?? 0m); //	Env.ZERO
        SetOverUnderAmt(overUnderAmt ?? 0m); //	Env.ZERO
    }

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MAllocationLine));

    /// <summary>Invoice info.</summary>
    private MInvoice? m_invoice;

    /// <summary>Allocation Header.</summary>
    private MAllocationHdr? m_parent;

    /// <summary>Get Parent.</summary>
    /// <returns>Parent.</returns>
    public MAllocationHdr GetParent()
    {
        if (m_parent is null)
        {
            m_parent = new MAllocationHdr(GetCtx(), C_AllocationHdr_ID, Get_TrxName());
        }

        return m_parent;
    }

    /// <summary>Set Parent.</summary>
    /// <param name="parent">Parent.</param>
    /// <remarks>Java's <c>protected</c> member is package-visible; the port makes it <c>internal</c> so
    /// <see cref="MAllocationHdr"/> can set it, exactly as the Java package access allows.</remarks>
    internal void SetParent(MAllocationHdr parent)
    {
        m_parent = parent;
    }

    /// <summary>Get Parent Trx Date.</summary>
    /// <returns>Transaction date.</returns>
    public DateTime? GetDateTrx()
    {
        return GetParent().DateTrx;
    }

    /// <summary>Set Document Info.</summary>
    /// <param name="cBPartnerId">Partner.</param>
    /// <param name="cOrderId">Order.</param>
    /// <param name="cInvoiceId">Invoice.</param>
    public void SetDocInfo(int cBPartnerId, int cOrderId, int cInvoiceId)
    {
        SetC_BPartner_ID(cBPartnerId);
        SetC_Order_ID(cOrderId);
        SetC_Invoice_ID(cInvoiceId);
    }

    /// <summary>Set Payment Info.</summary>
    /// <param name="cPaymentId">Payment.</param>
    /// <param name="cCashLineId">Cash line.</param>
    public void SetPaymentInfo(int cPaymentId, int cCashLineId)
    {
        if (cPaymentId != 0)
        {
            SetC_Payment_ID(cPaymentId);
        }

        if (cCashLineId != 0)
        {
            SetC_CashLine_ID(cCashLineId);
        }
    }

    /// <summary>Get Invoice.</summary>
    /// <returns>Invoice, or <see langword="null"/>.</returns>
    public MInvoice? GetInvoice()
    {
        if (m_invoice is null && C_Invoice_ID != 0)
        {
            m_invoice = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
        }

        return m_invoice;
    }

    /// <summary>Get the invoice of the line (Java generated <c>getC_Invoice()</c>).</summary>
    /// <returns>Invoice, or <see langword="null"/> when no invoice is set.</returns>
    public MInvoice? GetC_Invoice()
    {
        return C_Invoice_ID <= 0 ? null : new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
    }

    /// <summary>Get the payment of the line (Java generated <c>getC_Payment()</c>).</summary>
    /// <returns>Payment, or <see langword="null"/> when no payment is set.</returns>
    public MPayment? GetC_Payment()
    {
        return C_Payment_ID <= 0 ? null : new MPayment(GetCtx(), C_Payment_ID, Get_TrxName());
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>Whether the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            s_log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "C_AllocationLine"));
            return false;
        }

        if (!newRecord
            && (Is_ValueChanged(COLUMNNAME_C_BPartner_ID) || Is_ValueChanged(COLUMNNAME_C_Invoice_ID)))
        {
            s_log.Severe("Cannot Change Business Partner or Invoice");
            return false;
        }

        //	Set BPartner/Order from Invoice
        var invoiceOfLine = GetInvoice();
        if (C_BPartner_ID == 0 && invoiceOfLine is not null)
        {
            SetC_BPartner_ID(invoiceOfLine.C_BPartner_ID);
        }

        if (C_Order_ID == 0 && invoiceOfLine is not null)
        {
            SetC_Order_ID(invoiceOfLine.C_Order_ID);
        }

        //
        return true;
    }

    /// <summary>Before Delete.</summary>
    /// <returns><see langword="true"/> after the line was reversed.</returns>
    protected override bool BeforeDelete()
    {
        SetIsActive(false);
        ProcessIt(true);
        return true;
    }

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MAllocationLine[");
        sb.Append(GetID());
        if (C_Payment_ID != 0)
        {
            sb.Append(",C_Payment_ID=").Append(C_Payment_ID);
        }

        if (C_CashLine_ID != 0)
        {
            sb.Append(",C_CashLine_ID=").Append(C_CashLine_ID);
        }

        if (C_Invoice_ID != 0)
        {
            sb.Append(",C_Invoice_ID=").Append(C_Invoice_ID);
        }

        if (C_BPartner_ID != 0)
        {
            sb.Append(",C_BPartner_ID=").Append(C_BPartner_ID);
        }

        sb.Append(", Amount=").Append(Amount)
            .Append(",Discount=").Append(DiscountAmt)
            .Append(",WriteOff=").Append(WriteOffAmt)
            .Append(",OverUnder=").Append(OverUnderAmt);
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Process Allocation (does not update line).
    /// - Update and Link Invoice/Payment/Cash.
    /// </summary>
    /// <param name="isReverse">If true the allocation is reversed.</param>
    /// <returns>BPartner id.</returns>
    /// <remarks>Java's <c>protected</c> member is package-visible; the port makes it <c>internal</c> for
    /// <see cref="MAllocationHdr"/>.</remarks>
    internal int ProcessIt(bool isReverse)
    {
        s_log.Fine("Reverse=" + isReverse + " - " + ToString());
        var invoiceId = C_Invoice_ID;
        var invoice = GetInvoice();
        if (invoice is not null
            && C_BPartner_ID != invoice.C_BPartner_ID)
        {
            SetC_BPartner_ID(invoice.C_BPartner_ID);
        }

        //
        var paymentId = C_Payment_ID;
        var cashLineId = C_CashLine_ID;

        //	Update Payment
        if (paymentId != 0)
        {
            var payment = new MPayment(GetCtx(), paymentId, Get_TrxName());
            if (C_BPartner_ID != payment.C_BPartner_ID)
            {
                s_log.Warning("C_BPartner_ID different - Invoice=" + C_BPartner_ID + " - Payment=" + payment.C_BPartner_ID);
            }

            if (isReverse)
            {
                payment.IsAllocated = "N";
                payment.SaveEx();
            }
            else
            {
                if (payment.TestAllocation())
                {
                    payment.SaveEx();
                }
            }
        }

        //	Payment - Invoice
        if (paymentId != 0 && invoice is not null)
        {
            //	Link to Invoice
            if (isReverse)
            {
                invoice.C_Payment_ID = 0;
                s_log.Fine("C_Payment_ID=" + paymentId
                           + " Unlinked from C_Invoice_ID=" + invoiceId);
            }
            else if (invoice.IsPaid == "Y")
            {
                invoice.C_Payment_ID = paymentId;
                s_log.Fine("C_Payment_ID=" + paymentId
                           + " Linked to C_Invoice_ID=" + invoiceId);
            }

            //	Link to Order
            var update = "UPDATE C_Order o "
                         + "SET C_Payment_ID="
                         + (isReverse ? "NULL " : "(SELECT C_Payment_ID FROM C_Invoice WHERE C_Invoice_ID=" + invoiceId + ") ")
                         + "WHERE o.C_Order_ID = (SELECT i.C_Order_ID FROM C_Invoice i "
                         + "WHERE i.C_Invoice_ID=" + invoiceId + ")";
            if (DB.ExecuteUpdate(update, parameters: null, Get_TrxName()) > 0)
            {
                s_log.Fine("C_Payment_ID=" + paymentId
                           + (isReverse ? " UnLinked from" : " Linked to")
                           + " order of C_Invoice_ID=" + invoiceId);
            }
        }

        //	Cash - Invoice
        if (cashLineId != 0 && invoice is not null)
        {
            //	Link to Invoice
            if (isReverse)
            {
                invoice.C_CashLine_ID = 0;
                s_log.Fine("C_CashLine_ID=" + cashLineId
                           + " Unlinked from C_Invoice_ID=" + invoiceId);
            }
            else
            {
                invoice.C_CashLine_ID = cashLineId;
                s_log.Fine("C_CashLine_ID=" + cashLineId
                           + " Linked to C_Invoice_ID=" + invoiceId);
            }

            //	Link to Order
            var update = "UPDATE C_Order o "
                         + "SET C_CashLine_ID="
                         + (isReverse ? "NULL " : "(SELECT C_CashLine_ID FROM C_Invoice WHERE C_Invoice_ID=" + invoiceId + ") ")
                         + "WHERE o.C_Order_ID = (SELECT i.C_Order_ID FROM C_Invoice i "
                         + "WHERE i.C_Invoice_ID=" + invoiceId + ")";
            if (DB.ExecuteUpdate(update, parameters: null, Get_TrxName()) > 0)
            {
                s_log.Fine("C_CashLine_ID=" + cashLineId
                           + (isReverse ? " UnLinked from" : " Linked to")
                           + " order of C_Invoice_ID=" + invoiceId);
            }
        }

        //	Update Balance / Credit used - Counterpart of MInvoice.completeIt
        if (invoice is not null)
        {
            if (invoice.testAllocation()
                && !invoice.Save())
            {
                s_log.Log(LogLevel.Severe, "Invoice not updated - " + invoice);
            }
        }

        return C_BPartner_ID;
    }

    // ---------------------------------------------------------------- generated-setter equivalents
    // The generated C# base exposes these columns as getter-only properties; Java's generated setters write the column
    // directly, so the equivalents below use set_ValueNoCheck on this instance.

    /// <summary>Sets the amount (Java generated <c>setAmount</c>).</summary>
    /// <param name="amount">Amount.</param>
    public void SetAmount(decimal? amount) => Set_ValueNoCheck(COLUMNNAME_Amount, amount);

    /// <summary>Sets the discount amount (Java generated <c>setDiscountAmt</c>).</summary>
    /// <param name="discountAmt">Discount amount.</param>
    public void SetDiscountAmt(decimal? discountAmt) => Set_ValueNoCheck(COLUMNNAME_DiscountAmt, discountAmt);

    /// <summary>Sets the write-off amount (Java generated <c>setWriteOffAmt</c>).</summary>
    /// <param name="writeOffAmt">Write-off amount.</param>
    public void SetWriteOffAmt(decimal? writeOffAmt) => Set_ValueNoCheck(COLUMNNAME_WriteOffAmt, writeOffAmt);

    /// <summary>Sets the over/under amount (Java generated <c>setOverUnderAmt</c>).</summary>
    /// <param name="overUnderAmt">Over/under amount.</param>
    public void SetOverUnderAmt(decimal? overUnderAmt) => Set_ValueNoCheck(COLUMNNAME_OverUnderAmt, overUnderAmt);

    /// <summary>Sets the allocation header (Java generated <c>setC_AllocationHdr_ID</c>).</summary>
    /// <param name="cAllocationHdrId">Allocation header id.</param>
    public void SetC_AllocationHdr_ID(int cAllocationHdrId) => Set_ValueNoCheck(COLUMNNAME_C_AllocationHdr_ID, cAllocationHdrId);

    /// <summary>Sets the business partner (Java generated <c>setC_BPartner_ID</c>).</summary>
    /// <param name="cBPartnerId">Business partner id.</param>
    public void SetC_BPartner_ID(int cBPartnerId) => Set_ValueNoCheck(COLUMNNAME_C_BPartner_ID, cBPartnerId);

    /// <summary>Sets the order (Java generated <c>setC_Order_ID</c>).</summary>
    /// <param name="cOrderId">Order id.</param>
    public void SetC_Order_ID(int cOrderId) => Set_ValueNoCheck(COLUMNNAME_C_Order_ID, cOrderId);

    /// <summary>Sets the invoice (Java generated <c>setC_Invoice_ID</c>).</summary>
    /// <param name="cInvoiceId">Invoice id.</param>
    public void SetC_Invoice_ID(int cInvoiceId)
    {
        Set_ValueNoCheck(COLUMNNAME_C_Invoice_ID, cInvoiceId);
        m_invoice = null;
    }

    /// <summary>Sets the payment (Java generated <c>setC_Payment_ID</c>).</summary>
    /// <param name="cPaymentId">Payment id.</param>
    public void SetC_Payment_ID(int cPaymentId) => Set_ValueNoCheck(COLUMNNAME_C_Payment_ID, cPaymentId);

    /// <summary>Sets the cash line (Java generated <c>setC_CashLine_ID</c>).</summary>
    /// <param name="cCashLineId">Cash line id.</param>
    public void SetC_CashLine_ID(int cCashLineId) => Set_ValueNoCheck(COLUMNNAME_C_CashLine_ID, cCashLineId);

    /// <summary>Sets the reversal line id (<see cref="DocumentReversalLineEnable"/> contract).</summary>
    /// <param name="reversalLineId">Reversal line id.</param>
    public void SetReversalLine_ID(int reversalLineId) => ReversalLine_ID = reversalLineId;

    /// <summary>Returns the reversal line id (<see cref="DocumentReversalLineEnable"/> contract).</summary>
    /// <returns>Reversal line id.</returns>
    public int GetReversalLine_ID() => ReversalLine_ID;
}
