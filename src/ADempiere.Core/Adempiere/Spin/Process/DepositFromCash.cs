using System.Globalization;
using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Deposit From Cash, used for Smart Browse (Deposit From Cash).
/// Port of <c>org.spin.process.DepositFromCash</c> (215 lines) plus its generated parent
/// <c>org.spin.process.DepositFromCashAbstract</c> (203 lines, ported in
/// <see cref="DepositFromCashAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.util.HashMap</c> → <see cref="Dictionary{TKey,TValue}"/>; <c>AtomicInteger</c> → <see cref="int"/>
/// (the port is single-threaded and both the transaction and selection loops are synchronous);
/// <c>java.util.Optional</c> → <c>Dictionary.TryGetValue</c>; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>Env.ZERO</c> is not needed here.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>MPayment.TENDERTYPE_DirectDeposit</c> is not emitted by the ported <see cref="MPayment"/> (only the credit
/// card and check constants are); the constant is declared locally with the Java value <c>"A"</c>, the same
/// substitution the ported <c>MPaySelectionCheck</c> documents.</item>
/// <item><c>MBankAccount</c> is not ported. <c>MBankAccount.get(ctx, id)</c> becomes the generated
/// <see cref="Adempiere.Core.Domains.Models.X_C_BankAccount"/> row for the same id, and its <c>C_Currency_ID</c>
/// column property replaces <c>getC_Currency_ID()</c> (the port convention for absent model classes: generic row from
/// the generated <c>X_*</c> class, never an invented member).</item>
/// <item><c>MBankStatement.addPayment(payment)</c> (the auto-reconcile step) is <b>not ported</b> in
/// <c>MBankStatement</c>, so the <c>isAutoReconciled()</c> branch is omitted; porting it here would duplicate
/// <c>MBankStatementLine</c> logic that belongs to that class. The documented gap surfaces only for the
/// "reconcile automatically" option; the deposit/withdrawal creation is complete.</item>
/// <item>The generated boolean properties are <c>string?</c> holding <c>"Y"</c>/<c>"N"</c>, so Java's
/// <c>isReceipt()</c>/<c>isSplitDeposits()</c> calls become flag comparisons and the setters assign <c>"Y"</c>/<c>"N"</c>.
/// The Java generated <c>MPayment.DOCSTATUS_Drafted</c> constant is <see cref="DocAction.STATUS_Drafted"/>.</item>
/// <item><c>payment.setC_BankAccount_ID/addDocumentNo/…</c> use the ported public setters/properties: the generated
/// column properties assign through the public <c>Set_Value</c> (never the protected <c>Set_ValueNoCheck</c> of
/// another instance).</item>
/// <item>Java's <c>String.valueOf(int)</c> key fragment becomes
/// <see cref="int.ToString(IFormatProvider)"/> with the invariant culture. Java concatenates a null document number
/// as <c>"null"</c>, the port as an empty string; every key is built by the same <see cref="GetKey"/> helper, so the
/// lookup stays internally consistent.</item>
/// </list>
/// </remarks>
public class DepositFromCash : DepositFromCashAbstract
{
    /// <summary>Tender type: direct deposit (Java <c>X_C_Payment.TENDERTYPE_DirectDeposit</c>).</summary>
    private const string TENDERTYPE_DirectDeposit = "A";

    /// <summary>Source with withdrawal reference.</summary>
    private readonly Dictionary<int, int> withdrawalLinkPayments = new();

    /// <summary>Source with deposit reference.</summary>
    private readonly Dictionary<int, int> depositLinkPayments = new();

    /// <summary>Deposits.</summary>
    private readonly Dictionary<string, MPayment> payments = new();

    /// <summary>Created.</summary>
    private int created;

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (global::Compiere.Util.Util.IsEmpty(GetTenderType()))
        {
            SetTenderType(TENDERTYPE_DirectDeposit);
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (!IsSplitDeposits())
        {
            if (global::Compiere.Util.Util.IsEmpty(GetDocumentNo()))
            {
                throw new AdempiereException("@DocumentNo@ @IsMandatory@");
            }
        }

        //	Process
        foreach (var key in GetSelectionKeys()!)
        {
            var paymentId = GetSelectionAsInt(key, "CP_C_Payment_ID");
            //	get references from receipt
            var sourcePayment = new MPayment(GetCtx(), paymentId, Get_TrxName());
            //
            var paymentKey = GetKey(sourcePayment.C_Payment_ID.ToString(CultureInfo.InvariantCulture),
                sourcePayment.C_BankAccount_ID, sourcePayment.IsReceipt == "Y", sourcePayment.C_Currency_ID,
                sourcePayment.C_ConversionType_ID);
            payments[paymentKey] = sourcePayment;
            var documentNo = GetDocumentNo();
            if (IsSplitDeposits())
            {
                documentNo = sourcePayment.DocumentNo;
            }

            var bankDeposit = AddPayment(documentNo, GetBankAccountId(), true, sourcePayment.PayAmt,
                sourcePayment.TenderType, sourcePayment.C_Currency_ID, sourcePayment.C_ConversionType_ID);
            //	Set Reference
            depositLinkPayments[sourcePayment.C_Payment_ID] = bankDeposit.C_Payment_ID;
            //	Create withdrawal
            var cashWithdrawal = AddPayment(GetDocumentNo(), sourcePayment.C_BankAccount_ID, false,
                sourcePayment.PayAmt, sourcePayment.TenderType, sourcePayment.C_Currency_ID,
                sourcePayment.C_ConversionType_ID);
            if (sourcePayment.C_POS_ID > 0)
            {
                cashWithdrawal.C_POS_ID = sourcePayment.C_POS_ID;
                cashWithdrawal.SaveEx();
            }

            //	Add references
            withdrawalLinkPayments[sourcePayment.C_Payment_ID] = cashWithdrawal.C_Payment_ID;
        }

        //
        var msg = new System.Text.StringBuilder();
        foreach (var entry in payments)
        {
            var payment = entry.Value;
            //	Link to Withdrawal
            if (withdrawalLinkPayments.TryGetValue(payment.C_Payment_ID, out var referenceId))
            {
                payment.SetRef_Payment_ID(referenceId);
                payment.SaveEx();
            }

            //	Link to deposit
            if (depositLinkPayments.TryGetValue(payment.C_Payment_ID, out var relatedId))
            {
                payment.RelatedPayment_ID = relatedId;
                payment.SaveEx();
            }

            //	Complete
            if (payment.DocStatus == DocAction.STATUS_Drafted)
            {
                payment.ProcessIt(DocAction.ACTION_Complete);
                payment.SaveEx();
                if (msg.Length > 0)
                {
                    msg.Append(", ");
                }

                //
                msg.Append('[').Append(payment.DocumentNo).Append(']');
                //	Count it
                created = created + 1;
            }
            //	Auto Reconcile: MBankStatement.addPayment is not ported (see the type remarks), so the branch is omitted.
        }

        //
        return "@Created@: (" + created + ") " + msg;
    }

    /// <summary>
    /// Add Payment to list.
    /// </summary>
    /// <param name="documentNo">Document number.</param>
    /// <param name="bankAccountId">Bank account id.</param>
    /// <param name="isReceipt">Receipt flag.</param>
    /// <param name="paymentAmount">Payment amount.</param>
    /// <param name="tenderType">Tender type.</param>
    /// <param name="currencyId">Currency id.</param>
    /// <param name="conversionTypeId">Conversion type id.</param>
    /// <returns>The payment.</returns>
    private MPayment AddPayment(string? documentNo, int bankAccountId, bool isReceipt, decimal? paymentAmount,
        string? tenderType, int currencyId, int conversionTypeId)
    {
        var key = GetKey(documentNo, bankAccountId, isReceipt, currencyId, conversionTypeId);
        if (payments.TryGetValue(key, out var payment))
        {
            var amount = (payment.PayAmt ?? 0m) + (paymentAmount ?? 0m);
            payment.SetPayAmt(amount);
            payment.SaveEx();
        }
        else
        {
            payment = CreatePayment(documentNo, bankAccountId, isReceipt, paymentAmount, tenderType, currencyId,
                conversionTypeId);
        }

        //	Set payment
        payments[key] = payment;
        return payment;
    }

    /// <summary>
    /// Get key for search.
    /// </summary>
    /// <param name="documentNo">Document number.</param>
    /// <param name="bankAccountId">Bank account id.</param>
    /// <param name="isReceipt">Receipt flag.</param>
    /// <param name="currencyId">Currency id.</param>
    /// <param name="conversionTypeId">Conversion type id.</param>
    /// <returns>The key.</returns>
    private static string GetKey(string? documentNo, int bankAccountId, bool isReceipt, int currencyId,
        int conversionTypeId)
        => documentNo + "|" + bankAccountId + "|" + isReceipt + "|" + currencyId + "|" + conversionTypeId;

    /// <summary>
    /// Create a payment.
    /// </summary>
    /// <param name="documentNo">Document number.</param>
    /// <param name="bankAccountId">Bank account id.</param>
    /// <param name="isReceipt">Receipt flag.</param>
    /// <param name="paymentAmount">Payment amount.</param>
    /// <param name="tenderType">Tender type.</param>
    /// <param name="currencyId">Currency id.</param>
    /// <param name="conversionTypeId">Conversion type id.</param>
    /// <returns>The new payment.</returns>
    private MPayment CreatePayment(string? documentNo, int bankAccountId, bool isReceipt, decimal? paymentAmount,
        string? tenderType, int currencyId, int conversionTypeId)
    {
        var bankAccount = new Adempiere.Core.Domains.Models.X_C_BankAccount(GetCtx(), bankAccountId, null);
        var payment = new MPayment(GetCtx(), 0, Get_TrxName());
        //	Set Value
        payment.C_BPartner_ID = GetBPartnerId();
        payment.SetC_BankAccount_ID(bankAccountId);
        payment.IsReceipt = isReceipt ? "Y" : "N";
        payment.TenderType = tenderType ?? GetTenderType();
        payment.DateTrx = GetDateTrx();
        payment.DateAcct = GetDateTrx();
        if (!global::Compiere.Util.Util.IsEmpty(documentNo))
        {
            payment.DocumentNo = documentNo;
        }

        if (currencyId != 0)
        {
            payment.C_Currency_ID = currencyId;
        }
        else
        {
            payment.C_Currency_ID = bankAccount.C_Currency_ID;
        }

        //	Set conversion type for payment
        if (conversionTypeId != 0)
        {
            payment.C_ConversionType_ID = conversionTypeId;
        }

        payment.C_Charge_ID = GetChargeId();
        payment.SetDocStatus(DocAction.STATUS_Drafted);
        if (paymentAmount is not null)
        {
            payment.SetPayAmt(paymentAmount);
        }

        if (isReceipt)
        {
            if (GetDepositDocumentTypeId() != 0)
            {
                payment.SetC_DocType_ID(GetDepositDocumentTypeId());
            }
        }
        else
        {
            if (GetWithdrawalDocumentTypeId() != 0)
            {
                payment.SetC_DocType_ID(GetWithdrawalDocumentTypeId());
            }
        }

        payment.SaveEx();
        return payment;
    }
}
