using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Payment Create From Invoice, used for Smart Browse (Create Payment From Invoice).
/// Port of <c>org.spin.process.PaymentCreateFromInvoice</c> (281 lines) plus its generated parent
/// <c>org.spin.process.PaymentCreateFromInvoiceAbstract</c> (504 lines, ported in
/// <see cref="PaymentCreateFromInvoiceAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>BigDecimal</c> → <see cref="decimal"/>/<see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/>
/// declares no arithmetic constants); <c>BigDecimal.compareTo(x) &gt; 0</c> → <c>&gt; 0m</c>;
/// <c>getSelectionKeys()</c>/<c>getSelectionAsBigDecimal(...)</c> → the ported <c>SvrProcess</c> members;
/// <c>AdempiereException</c> is <see cref="AdempiereException"/>.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>MPaySelection.DOCACTION_Complete</c>: the Java generated <c>DOCACTION_*</c> constants are not emitted by the
/// C# generator, so <see cref="DocAction.ACTION_Complete"/> is used (the same <c>"CO"</c> value; the same substitution
/// the ported <c>MPaySelection</c> documents).</item>
/// <item><c>payment.getDescription()</c>, <c>getC_Payment_ID()</c>, <c>getDateTrx()</c>, <c>getDocumentNo()</c>,
/// <c>getPayAmt()</c> are the generated column properties of the ported <see cref="MPayment"/>;
/// <c>payment.load/getProcessMsg/getDocumentInfo</c> are <see cref="MPayment.Load"/>,
/// <see cref="MPayment.GetProcessMsg"/> and <see cref="MPayment.GetDocumentInfo"/>.</item>
/// <item><c>MUser.getName()</c> → the generated <c>Name</c> property (the ported <c>MUser</c> has no <c>getName</c>).</item>
/// <item><c>DisplayType.getDateFormat(DisplayType.Date).format(...)</c> →
/// <see cref="DisplayType.GetDateFormat(int)"/> plus <see cref="SimpleDateFormat.Format"/>; Java throws a
/// NullPointerException when the date parameter is missing, the port formats <see cref="DateTime"/>'s default value
/// instead.</item>
/// <item>Selections that Java would dereference without a null check (<c>getSelectionKeys()</c>,
/// <c>getSelectionAsBigDecimal(...)</c>) keep that failure mode: the list is null-forgiven where Java NPEs, and the
/// amounts use <c>?? 0m</c> (Java's explicit discount null check is folded into the same coalesce).</item>
/// </list>
/// </remarks>
public class PaymentCreateFromInvoice : PaymentCreateFromInvoiceAbstract
{
    /// <summary>Is New.</summary>
    private bool isNew;

    /// <summary>Payment Selection.</summary>
    /// <remarks>Java initializes the field with <see langword="null"/> and assigns it in <see cref="CreatePayment"/>.</remarks>
    private MPayment payment = null!;

    /// <summary>Remaining.</summary>
    private decimal remaining = 0m; //	Env.ZERO

    /// <summary>Total Amount.</summary>
    private decimal totalPayAmt = 0m; //	Env.ZERO

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        //	Valid Record Identifier
        if (GetRecord_ID() <= 0
            && GetBankAccountId() == 0
            && GetPayDate() is null)
        {
            throw new AdempiereException("@C_Payment_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Sum all
        //	Java iterates getSelectionKeys() and would NPE on an absent selection; the null-forgiving operator keeps that.
        foreach (var invoiceId in GetSelectionKeys()!)
        {
            var payAmt = GetSelectionAsBigDecimal(invoiceId, "INV_PayAmt") ?? 0m;
            var discountAmt = GetSelectionAsBigDecimal(invoiceId, "INV_DiscountAmt") ?? 0m;
            totalPayAmt = totalPayAmt + (payAmt - discountAmt);
        }
        //	Verify remaining
        if (!IsOverUnderPayment()
            && GetPayAmt() is decimal requestedPayAmt
            && requestedPayAmt > 0m)
        {
            //	Validate
            if (totalPayAmt != requestedPayAmt)
            {
                throw new AdempiereException("@PaymentAllocateSumInconsistent@");
            }
        }
        //	Set Total Payment
        var currentPayAmt = GetPayAmt();
        if (currentPayAmt is null
            || currentPayAmt <= 0m)
        {
            SetPayAmt(totalPayAmt);
        }
        //	Loop for keys
        foreach (var invoiceId in GetSelectionKeys()!)
        {
            if (payment is null)
            {
                var invoice = new MInvoice(GetCtx(), invoiceId, Get_TrxName());
                //	Create and fill payment
                CreatePayment(invoice.C_BPartner_ID, invoice.C_Currency_ID);
            }
            //	get values from result set
            var openAmt = GetSelectionAsBigDecimal(invoiceId, "INV_OpenAmt") ?? 0m;
            var payAmt = GetSelectionAsBigDecimal(invoiceId, "INV_PayAmt") ?? 0m;
            var discountAmt = GetSelectionAsBigDecimal(invoiceId, "INV_DiscountAmt") ?? 0m;
            //	Add invoice to invoice pay
            var invoicePayAllocate = new MPaymentAllocate(GetCtx(), 0, Get_TrxName());
            //
            invoicePayAllocate.C_Payment_ID = payment!.C_Payment_ID;
            invoicePayAllocate.SetC_Invoice_ID(invoiceId);
            //	For Pay amount
            payAmt = payAmt - discountAmt;
            var overUnderAmt = openAmt - payAmt;
            //	Set Remaining
            if (remaining > 0m)
            {
                remaining = remaining - payAmt;
                if (remaining < 0m)
                {
                    overUnderAmt = payAmt;
                    payAmt = payAmt + remaining;
                    overUnderAmt = overUnderAmt - payAmt;
                }
            }
            invoicePayAllocate.InvoiceAmt = openAmt;
            invoicePayAllocate.Amount = payAmt;
            invoicePayAllocate.DiscountAmt = discountAmt;
            invoicePayAllocate.OverUnderAmt = overUnderAmt;
            //	Save
            invoicePayAllocate.SaveEx();
            //	Last invoice
            if (overUnderAmt > 0m)
            {
                break;
            }
        }
        //	For new
        if (isNew)
        {
            //	Load Record
            payment.Load(Get_TrxName());
            //	Process Selection
            if (!payment.ProcessIt(DocAction.ACTION_Complete))
            {
                throw new AdempiereException("@Error@ " + payment.GetProcessMsg());
            }
            //
            payment.SaveEx();
            //	Notify
            return payment.Description;
        }
        //	Add log
        AddLog(payment.C_Payment_ID, payment.DateTrx, null, payment.DocumentNo);
        //	Default Ok
        return "@Created@ @C_Payment_ID@ " + payment.GetDocumentInfo();
    }

    /// <summary>
    /// Create and fill Payment from parameters.
    /// </summary>
    /// <param name="businessPartnerId">Business partner id.</param>
    /// <param name="currencyId">Currency id.</param>
    private void CreatePayment(int businessPartnerId, int currencyId)
    {
        if (GetRecord_ID() > 0)  //	Already exists
        {
            payment = new MPayment(GetCtx(), GetRecord_ID(), Get_TrxName());
            remaining = payment.PayAmt ?? 0m;
            return;
        }
        else
        {
            payment = new MPayment(GetCtx(), 0, Get_TrxName());
            //
            isNew = true;
        }
        //
        payment.C_BPartner_ID = businessPartnerId;
        payment.SetC_BankAccount_ID(GetBankAccountId());
        payment.DateTrx = GetPayDate();
        payment.DateAcct = GetDateDoc();
        if (GetDocTypeTargetId() > 0)
        {
            payment.SetC_DocType_ID(GetDocTypeTargetId());
        }
        //	Add data for payment amount
        payment.SetPayAmt(GetPayAmt());
        remaining = GetPayAmt() ?? 0m;
        var user = MUser.Get(GetCtx(), GetAD_User_ID());
        var userName = "";
        if (user is not null)
        {
            userName = user.Name ?? "";
        }
        //	Set description
        payment.Description = Msg.ParseTranslation(Env.GetCtx(), "@Created@ @from@")
                              + " - " + userName
                              + " - " + DisplayType.GetDateFormat(DisplayType.Date).Format(GetPayDate() ?? default);
        //	Tender Type
        payment.TenderType = GetTenderType();
        //	Currency
        payment.C_Currency_ID = currencyId;
        //
        if (!global::Compiere.Util.Util.IsEmpty(GetAccountNo()))
        {
            payment.SetAccountNo(GetAccountNo());
        }
        //	Routing No
        if (!global::Compiere.Util.Util.IsEmpty(GetRoutingNo()))
        {
            payment.SetRoutingNo(GetRoutingNo());
        }
        //	Check No
        if (!global::Compiere.Util.Util.IsEmpty(GetCheckNo()))
        {
            payment.SetCheckNo(GetCheckNo());
        }
        //	Micr
        if (!global::Compiere.Util.Util.IsEmpty(GetMicr()))
        {
            payment.SetMicr(GetMicr());
        }
        //	Credit Card Type
        if (!global::Compiere.Util.Util.IsEmpty(GetCreditCardType()))
        {
            payment.SetCreditCardType(GetCreditCardType());
        }
        //	Trx Type
        if (!global::Compiere.Util.Util.IsEmpty(GetTrxType()))
        {
            payment.TrxType = GetTrxType();
        }
        //	Credit Card Number
        if (!global::Compiere.Util.Util.IsEmpty(GetCreditCardNumber()))
        {
            payment.SetCreditCardNumber(GetCreditCardNumber());
        }
        //	Credit Card VV
        if (!global::Compiere.Util.Util.IsEmpty(GetCreditCardVV()))
        {
            payment.SetCreditCardVV(GetCreditCardVV());
        }
        //	Credit Card Exp MM
        if (GetCreditCardExpMM() != 0)
        {
            payment.SetCreditCardExpMM(GetCreditCardExpMM());
        }
        //	Credit Card Exp YY
        if (GetCreditCardExpYY() != 0)
        {
            payment.SetCreditCardExpYY(GetCreditCardExpYY());
        }
        //	Name
        if (!global::Compiere.Util.Util.IsEmpty(GetName()))
        {
            payment.A_Name = GetName();
        }
        //	Street
        if (!global::Compiere.Util.Util.IsEmpty(GetStreet()))
        {
            payment.A_Street = GetStreet();
        }
        //	City
        if (!global::Compiere.Util.Util.IsEmpty(GetCity()))
        {
            payment.A_City = GetCity();
        }
        //	Zip
        if (!global::Compiere.Util.Util.IsEmpty(GetZip()))
        {
            payment.A_Zip = GetZip();
        }
        //	State
        if (!global::Compiere.Util.Util.IsEmpty(GetState()))
        {
            payment.A_State = GetState();
        }
        //	Country
        if (!global::Compiere.Util.Util.IsEmpty(GetCountry()))
        {
            payment.A_Country = GetCountry();
        }
        //	IdentDL
        if (!global::Compiere.Util.Util.IsEmpty(GetIdentDL()))
        {
            payment.A_Ident_DL = GetIdentDL();
        }
        //	IdentSSN
        if (!global::Compiere.Util.Util.IsEmpty(GetIdentSSN()))
        {
            payment.A_Ident_SSN = GetIdentSSN();
        }
        //	EMail
        if (!global::Compiere.Util.Util.IsEmpty(GetEMail()))
        {
            payment.A_EMail = GetEMail();
        }
        //	Tax Amt
        if (GetTaxAmt() is not null)
        {
            payment.SetTaxAmt(GetTaxAmt());
        }
        //	PO Num
        if (!global::Compiere.Util.Util.IsEmpty(GetPONum()))
        {
            payment.PONum = GetPONum();
        }
        //	Voice Auth Code
        if (!global::Compiere.Util.Util.IsEmpty(GetVoiceAuthCode()))
        {
            payment.VoiceAuthCode = GetVoiceAuthCode();
        }
        //	trx ID
        if (!global::Compiere.Util.Util.IsEmpty(GetTrxID()))
        {
            payment.Orig_TrxID = GetTrxID();
        }
        //	Save
        payment.SaveEx();
    }
}
