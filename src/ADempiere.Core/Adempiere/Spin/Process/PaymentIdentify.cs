using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Identify Payment, used for Smart Browse (Identify Payment).
/// Port of <c>org.spin.process.PaymentIdentify</c> (218 lines) plus its generated parent
/// <c>org.spin.process.PaymentIdentifyAbstract</c> (158 lines, ported in
/// <see cref="PaymentIdentifyAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/>
/// declares no arithmetic constants); <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>PreparedStatement</c>/<c>ResultSet</c> are hidden behind the ported <see cref="Query"/>.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item>The Java generated <c>MPayment.DOCSTATUS_*</c>/<c>MPayment.DOCACTION_*</c>/<c>MPayment.STATUS_*</c> constants are
/// not emitted by the C# generator, so the identical <see cref="DocAction"/> values are used
/// (<c>DOCSTATUS_Completed</c>/<c>STATUS_Completed</c> → <see cref="DocAction.STATUS_Completed"/>,
/// <c>DOCSTATUS_Closed</c> → <see cref="DocAction.STATUS_Closed"/>, <c>DOCSTATUS_Drafted</c> →
/// <see cref="DocAction.STATUS_Drafted"/>, <c>DOCACTION_Complete</c> → <see cref="DocAction.ACTION_Complete"/>).</item>
/// <item>The generated boolean properties are <c>string?</c> holding <c>"Y"</c>/<c>"N"</c>; Java's
/// <c>isUnidentifiedPayment()</c>/<c>isReceipt()</c>/<c>isReconciled()</c> become the flag comparisons shown in the
/// code, and the setters assign <c>"Y"</c>/<c>"N"</c>.</item>
/// <item>Java's <c>String.equals</c> chains on document status/type are written as ordinal comparisons
/// (<c>==</c>/<c>!=</c>), which keep the same result for the <c>"CO"</c>/<c>"CL"</c>/<c>"DR"</c> values and do not
/// dereference a null status where a mandatory status is always loaded.</item>
/// <item><c>getPayAmt().setScale(precision, RoundingMode.HALF_DOWN)</c> → <see cref="Math.Round(decimal, int, MidpointRounding)"/>
/// with <see cref="MidpointRounding.ToZero"/> (the CLR midpoint rule closest to HALF_DOWN); Java would throw a
/// <see cref="NullReferenceException"/> on an unset amount, the port reads <c>?? 0m</c>.</item>
/// <item><c>MCurrency.get(ctx, id).getStdPrecision()</c> → <see cref="MCurrency.Get(IDictionary{string,object?},int)"/>
/// plus the generated <c>StdPrecision</c> column property (the ported <see cref="MCurrency"/> exposes no instance
/// <c>getStdPrecision()</c>).</item>
/// <item><c>MOrgInfo.get(...)</c> → <see cref="MOrgInfo.Get(IDictionary{string,object?},int,string?)"/>; Java would
/// dereference a missing organization, so the port uses the null-forgiving operator at that one call.</item>
/// <item><c>allocationHdr.setAD_Org_ID(...)</c>: the generated <c>AD_Org_ID</c> column property is read-only and the
/// ported <see cref="MAllocationHdr"/> has no setter, so the public <see cref="Compiere.Model.PO.Set_ValueOfColumn"/>
/// is used (never the protected <c>Set_ValueNoCheck</c> of another instance), exactly as the ported
/// <c>MPayment.PartB</c> does for the same column.</item>
/// <item>The local <c>StringBuffer info</c> of <c>createAllocation</c> is never read by Java (the method returns
/// <c>void</c> and the buffer is discarded); it is omitted because an unused local is not allowed in the port.</item>
/// </list>
/// </remarks>
public class PaymentIdentify : PaymentIdentifyAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@Record_ID@ @NotFound@");
        }

        //	Validate transaction date
        if (GetDateTrx() is null)
        {
            SetDateTrx(DateTime.Now);
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Unidentified payment
        var unidentifiedPayment = new MPayment(GetCtx(), GetRecord_ID(), Get_TrxName());
        var isUnidentifiedPayment = unidentifiedPayment.IsUnidentifiedPayment == "Y";
        if (!isUnidentifiedPayment
            || unidentifiedPayment.C_Charge_ID != 0
            || (isUnidentifiedPayment && unidentifiedPayment.Ref_Payment_ID != 0))
        {
            throw new AdempiereException("@IsUnidentifiedPayment@ @Invalid@");
        }

        if (unidentifiedPayment.DocStatus != DocAction.STATUS_Completed
            && unidentifiedPayment.DocStatus != DocAction.STATUS_Closed)
        {
            throw new AdempiereException("@C_Payment_ID@ @NoCompleted@");
        }

        var relatedPayment = new Query(GetCtx(), I_C_Payment.Table_Name,
                "Ref_Payment_ID = ? AND DocStatus IN('CO', 'CL') AND IsUnidentifiedPayment = 'Y'", Get_TrxName())
            .SetParameters(unidentifiedPayment.C_Payment_ID)
            .First<MPayment>();
        if (relatedPayment is not null
            && relatedPayment.C_Payment_ID != 0)
        {
            throw new AdempiereException("@UnidentifiedReverseCreated@");
        }

        //	Validate the collecting agent before any write: an invalid agent must reject the whole
        //	process before a new payment is created or completed, so a workflow cannot commit it.
        if (GetCollectingAgentId() > 0)
        {
            var collectingAgent = new Query(GetCtx(), I_AD_User.Table_Name,
                    "AD_User_ID = ? AND AD_Client_ID = ? AND IsActive = 'Y'", Get_TrxName())
                .SetParameters(GetCollectingAgentId(), unidentifiedPayment.AD_Client_ID)
                .First<MUser>();
            if (collectingAgent is null)
            {
                throw new AdempiereException("@CollectingAgent_ID@ @NotFound@");
            }
        }

        MPayment identifiedPayment;
        //	Validate selected payment
        if (GetTrxType()!.Equals("S"))
        {
            identifiedPayment = new MPayment(GetCtx(), GetRelatedPaymentId(), Get_TrxName());
            //	Receipt
            if ((identifiedPayment.IsReceipt == "Y") != (unidentifiedPayment.IsReceipt == "Y"))
            {
                throw new AdempiereException("@IsReceipt@ @Mismatched@");
            }

            //	Bank Account
            if (identifiedPayment.C_BankAccount_ID != unidentifiedPayment.C_BankAccount_ID)
            {
                throw new AdempiereException("@C_BankAccount_ID@ @Mismatched@");
            }

            //	Currency
            if (identifiedPayment.C_Currency_ID != unidentifiedPayment.C_Currency_ID)
            {
                throw new AdempiereException("@C_Currency_ID@ @Mismatched@");
            }

            var precision = MCurrency.Get(GetCtx(), identifiedPayment.C_Currency_ID).StdPrecision;
            //	Amount
            if (Math.Round(identifiedPayment.PayAmt ?? 0m, precision, MidpointRounding.ToZero)
                != Math.Round(unidentifiedPayment.PayAmt ?? 0m, precision, MidpointRounding.ToZero))
            {
                throw new AdempiereException("@PayAmt@ @Mismatched@");
            }

            //	Document Status
            if (identifiedPayment.DocStatus != DocAction.STATUS_Completed)
            {
                throw new AdempiereException("@DocStatus@ @Mismatched@");
            }
        }
        else
        {
            identifiedPayment = new MPayment(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(unidentifiedPayment, identifiedPayment);
            identifiedPayment.DateTrx = GetDateTrx();
            identifiedPayment.DateAcct = GetDateTrx();
            identifiedPayment.C_BPartner_ID = GetBPartnerId();
            identifiedPayment.IsUnidentifiedPayment = "N";
            identifiedPayment.C_Charge_ID = -1;
            identifiedPayment.C_Invoice_ID = -1;
            identifiedPayment.C_Order_ID = -1;
            //	Order
            if (GetOrderId() != 0)
            {
                identifiedPayment.C_Order_ID = GetOrderId();
            }

            //	Invoice
            if (GetInvoiceId() != 0)
            {
                identifiedPayment.C_Invoice_ID = GetInvoiceId();
            }

            identifiedPayment.SetDocStatus(DocAction.STATUS_Drafted);
            identifiedPayment.SaveEx();
            identifiedPayment.ProcessIt(DocAction.ACTION_Complete);
            identifiedPayment.SaveEx();
        }

        identifiedPayment.IsReconciled = "Y";
        identifiedPayment.SetRef_Payment_ID(unidentifiedPayment.C_Payment_ID);
        //	Collecting agent already validated at the start of doIt
        if (GetCollectingAgentId() > 0)
        {
            identifiedPayment.CollectingAgent_ID = GetCollectingAgentId();
        }

        identifiedPayment.SaveEx();
        //	Create reversed for Unidentified
        var reversePayment = new MPayment(GetCtx(), 0, Get_TrxName());
        PO.CopyValues(unidentifiedPayment, reversePayment);
        //
        reversePayment.SetRef_Payment_ID(unidentifiedPayment.C_Payment_ID);
        reversePayment.IsReconciled = unidentifiedPayment.IsReconciled == "Y" ? "Y" : "N";
        reversePayment.IsUnidentifiedPayment = "Y";
        reversePayment.IsReceipt = unidentifiedPayment.IsReceipt == "Y" ? "N" : "Y";
        reversePayment.SetPayAmt(reversePayment.PayAmt);
        reversePayment.DateTrx = GetDateTrx();
        reversePayment.DateAcct = GetDateTrx();
        //	Get from organization
        var organizationInfo = MOrgInfo.Get(GetCtx(), reversePayment.AD_Org_ID, Get_TrxName());
        var unidentifiedDocumentType = organizationInfo!.GetUnidentifiedDocumentType(reversePayment.IsReceipt == "Y");
        if (unidentifiedDocumentType != 0)
        {
            reversePayment.SetC_DocType_ID(unidentifiedDocumentType);
        }
        else
        {
            reversePayment.SetC_DocType_ID(reversePayment.IsReceipt == "Y");
        }

        reversePayment.SetDocStatus(DocAction.STATUS_Drafted);
        reversePayment.SaveEx();
        reversePayment.ProcessIt(DocAction.ACTION_Complete);
        reversePayment.SaveEx();
        //	Create Allocation
        CreateAllocation(unidentifiedPayment, reversePayment);
        return "@Created@";
    }

    /// <summary>
    /// Create allocation.
    /// </summary>
    /// <param name="identifiedPayment">Identified payment.</param>
    /// <param name="unidentifiedPayment">Unidentified payment.</param>
    private void CreateAllocation(MPayment identifiedPayment, MPayment unidentifiedPayment)
    {
        //	Create automatic Allocation
        var allocationHdr = new MAllocationHdr(GetCtx(), false, GetDateTrx(), identifiedPayment.C_Currency_ID,
            Msg.Translate(GetCtx(), "C_Payment_ID") + ": " + unidentifiedPayment.DocumentNo, Get_TrxName());
        allocationHdr.Set_ValueOfColumn(X_C_AllocationHdr.COLUMNNAME_AD_Org_ID, identifiedPayment.AD_Org_ID);
        allocationHdr.DateAcct = GetDateTrx();
        allocationHdr.SaveEx(Get_TrxName());

        //	Original Allocation
        var allocationLine = new MAllocationLine(allocationHdr, identifiedPayment.GetPayAmt(true), 0m, 0m, 0m);
        allocationLine.SetDocInfo(identifiedPayment.C_BPartner_ID, 0, 0);
        allocationLine.SetPaymentInfo(identifiedPayment.C_Payment_ID, 0);
        allocationLine.SaveEx(Get_TrxName());

        //	Reversal Allocation
        allocationLine = new MAllocationLine(allocationHdr, unidentifiedPayment.GetPayAmt(true), 0m, 0m, 0m);
        allocationLine.SetDocInfo(unidentifiedPayment.C_BPartner_ID, 0, 0);
        allocationLine.SetPaymentInfo(unidentifiedPayment.C_Payment_ID, 0);
        allocationLine.SaveEx(Get_TrxName());

        if (!allocationHdr.ProcessIt(DocAction.ACTION_Complete))
        {
            throw new AdempiereException(allocationHdr.GetProcessMsg());
        }

        allocationHdr.SaveEx(Get_TrxName());

        //	Update BPartner
        if (identifiedPayment.C_BPartner_ID != 0)
        {
            var partner = new MBPartner(GetCtx(), identifiedPayment.C_BPartner_ID, Get_TrxName());
            partner.SetTotalOpenBalance();
            partner.Save(Get_TrxName());
        }

        identifiedPayment.IsAllocated = "Y";
        identifiedPayment.SaveEx();
        unidentifiedPayment.IsAllocated = "Y";
        unidentifiedPayment.SaveEx();
    }
}
