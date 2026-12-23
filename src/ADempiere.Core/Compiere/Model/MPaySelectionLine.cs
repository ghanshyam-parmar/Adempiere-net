using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment Selection Line Model.
/// Port of <c>org.compiere.model.MPaySelectionLine</c> (758 lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage3</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage3/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>System.currentTimeMillis()</c> -&gt; <see cref="DateTime.Now"/>.</description></item>
/// <item><description>The generated Java <c>X_C_PaySelectionLine</c> reference-list constants
/// <c>PAYMENTRULE_*</c> are not emitted by the C# generator, so they are declared here with the Java values
/// (<c>S</c>/<c>K</c>/<c>T</c>/<c>D</c>). The same reason applies to <c>BPBANKACCTUSE_*</c> used by the bank-account
/// lookup.</description></item>
/// <item><description>The generated <c>OpenAmt</c>/<c>DiscountAmt</c>/<c>DifferenceAmt</c> properties are read-only in
/// the C# base (the dictionary marks those columns non-updateable), so every Java <c>setOpenAmt</c>/<c>setDiscountAmt</c>/
/// <c>setDifferenceAmt</c> is written as <c>Set_Value(...)</c>, which is exactly what the generated Java setter does
/// (Java's <c>PO.set_Value</c> applies the same updateability check).</description></item>
/// <item><description><c>setPaymentRule(String)</c> is an override in Java; C# properties cannot be overridden, so the
/// same logic is exposed as <see cref="SetPaymentRule"/> and every internal call site uses it.</description></item>
/// <item><description><c>I_HR_Movement</c> parameters are typed as the generated <see cref="X_HR_Movement"/> row (same
/// getters). <c>MPaySelection</c> is <c>sealed</c> in this port; it is only read here.</description></item>
/// </list>
/// <para>Gaps (unported dependencies):</para>
/// <list type="bullet">
/// <item><description><c>MBPBankAccount</c> is not ported. <c>payableBankAccountId</c> keeps Java's documented rule but
/// reads the generated <see cref="X_C_BP_BankAccount"/> rows: the same partner, <c>IsActive</c>,
/// <c>IsACH</c>/<c>BPBankAcctUse</c> (<c>isDirectDeposit</c>/<c>isDirectDebit</c>) and <c>IsPayrollAccount</c>
/// predicates, and the same lowest-id tie break, since <c>MBPBankAccount.getByPartner</c> sets no <c>ORDER BY</c>.</description></item>
/// <item><description><c>MConversionRate</c> is ported in <c>Compiere.Model.Cost</c> and is used as-is by
/// <c>isValidConversion</c>.</description></item>
/// </list>
/// <para><c>serialVersionUID</c> is omitted.</para>
/// </remarks>
public class MPaySelectionLine : X_C_PaySelectionLine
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

    /// <summary>Bank account use: none.</summary>
    public const string BPBANKACCTUSE_None = "N";

    /// <summary>Bank account use: both direct deposit and direct debit.</summary>
    public const string BPBANKACCTUSE_Both = "B";

    /// <summary>Bank account use: direct debit.</summary>
    public const string BPBANKACCTUSE_DirectDebit = "D";

    /// <summary>Bank account use: direct deposit.</summary>
    public const string BPBANKACCTUSE_DirectDeposit = "T";

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="payselectionlineId">Id (0 creates a new line).</param>
    /// <param name="trxName">Transaction.</param>
    public MPaySelectionLine(IDictionary<string, object?> ctx, int payselectionlineId, string? trxName)
        : base(ctx, payselectionlineId, trxName)
    {
        if (payselectionlineId == 0)
        {
            //	setC_PaySelection_ID (0);
            //	setPaymentRule (null);	// S
            //	setLine (0);	// @SQL=SELECT NVL(MAX(Line),0)+10 AS DefaultValue FROM C_PaySelectionLine WHERE C_PaySelection_ID=@C_PaySelection_ID@
            //	setC_Invoice_ID (0);
            IsSOTrx = "N"; //	setIsSOTrx (false);
            Set_Value("OpenAmt", 0m); //	setOpenAmt(Env.ZERO);
            PayAmt = 0m; //	setPayAmt (Env.ZERO);
            Set_Value("DiscountAmt", 0m); //	setDiscountAmt(Env.ZERO);
            Set_Value("DifferenceAmt", 0m); //	setDifferenceAmt (Env.ZERO);
            IsManual = "N"; //	setIsManual (false);
        }
    }	//	MPaySelectionLine

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MPaySelectionLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MPaySelectionLine

    /// <summary>Parent Constructor.</summary>
    /// <param name="paySelection">Parent.</param>
    /// <param name="line">Line.</param>
    /// <param name="paymentRule">Payment rule.</param>
    public MPaySelectionLine(MPaySelection paySelection, int line, string? paymentRule)
        : this(paySelection.GetCtx(), 0, paySelection.Get_TrxName())
    {
        SetClientOrg(paySelection);
        Set_Value("C_PaySelection_ID", paySelection.C_PaySelection_ID); //	setC_PaySelection_ID(paySelection.getC_PaySelection_ID());
        Line = line;
        //	FR [ 297 ]
        if (paymentRule is not null)
        {
            SetPaymentRule(paymentRule);
        }
    }	//	MPaySelectionLine

    /// <summary>Invoice.</summary>
    private MInvoice? invoice;

    /// <summary>Order.</summary>
    private MOrder? order;

    /// <summary>HR Movement.</summary>
    private X_HR_Movement? movement;

    /// <summary>Parent.</summary>
    private MPaySelection? parent;

    /// <summary>Set Invoice Info.</summary>
    /// <param name="invoiceId">Invoice.</param>
    /// <param name="invoicepayscheduleId">Invoice pay schedule.</param>
    /// <param name="isSOTrx">Sales trx.</param>
    /// <param name="openAmt">Open.</param>
    /// <param name="payAmt">Payment.</param>
    /// <param name="discountAmt">Discount.</param>
    public void SetInvoice(int invoiceId, int invoicepayscheduleId, bool isSOTrx,
        decimal? openAmt, decimal? payAmt, decimal? discountAmt)
    {
        C_Invoice_ID = invoiceId;
        Set_ValueOfColumn("C_InvoicePaySchedule_ID", invoicepayscheduleId);
        IsSOTrx = isSOTrx ? "Y" : "N";
        var invoiceDoc = new MInvoice(GetCtx(), invoiceId, Get_TrxName());
        C_BPartner_ID = invoiceDoc.C_BPartner_ID;
        Set_Value("OpenAmt", openAmt);
        PayAmt = payAmt;
        if (invoiceDoc.C_ConversionType_ID > 0)
        {
            C_ConversionType_ID = invoiceDoc.C_ConversionType_ID;
        }

        Set_Value("DiscountAmt", discountAmt);
        Set_Value("DifferenceAmt", (openAmt ?? 0m) - (payAmt ?? 0m) - (discountAmt ?? 0m));
        Description = invoiceDoc.Description;
        if (PaymentRule is null && invoiceDoc.PaymentRule is not null)
        {
            SetPaymentRule(invoiceDoc.PaymentRule);
        }

        //	Only a direct deposit or a direct debit pays through a partner bank account, and
        //	then only through one whose IsACH flag and BPBankAcctUse purpose serve that tender.
        C_BP_BankAccount_ID = PayableBankAccountId(PaymentRule, invoiceDoc.C_BPartner_ID);
    }	//	setInvoive

    /// <summary>Account the payment rule may pay through, or 0 when none may.</summary>
    /// <remarks>
    /// The rule decides, with the predicate the product already has on <c>MBPBankAccount</c>:
    /// <c>isDirectDeposit</c> and <c>isDirectDebit</c>. Only a direct deposit and a direct debit are paid
    /// through a bank account, so any other rule takes none, and a payroll account is only
    /// used by a payroll line. This is the same rule <c>MPaySelectionCheck</c> applies under its own
    /// "Add default account" comment; applying it here too is what keeps the account written
    /// onto the grid row one that the generated payment would accept, instead of the first
    /// active account whatever its IsACH flag or its BPBankAcctUse purpose.
    /// <para>The candidate, when one is given, is kept only if it really serves the partner and the
    /// rule. Otherwise it is re-resolved rather than trusted.</para>
    /// <para>Payroll is matched in both directions. Among the eligible accounts the lowest id wins:
    /// <c>MBPBankAccount.getByPartner</c> sets no ORDER BY, so without an explicit tie break the same
    /// input could pay a different account every time.</para>
    /// </remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="partnerId">Partner to pay.</param>
    /// <param name="paymentRule">Payment rule of the document being paid.</param>
    /// <param name="isPayrollLine">True when the line is a payroll line (HR_Movement_ID set).</param>
    /// <param name="candidateId">Account already on the line, 0 when there is none.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Account to pay through, 0 when the rule pays through none.</returns>
    public static int PayableBankAccountId(IDictionary<string, object?> ctx, int partnerId, string? paymentRule,
        bool isPayrollLine, int candidateId, string? trxName)
    {
        var isDirectDeposit = PAYMENTRULE_DirectDeposit.Equals(paymentRule);
        var isDirectDebit = PAYMENTRULE_DirectDebit.Equals(paymentRule);
        //	A check, a wire outside ACH, cash, credit card, on credit or a mixed tender is not
        //	paid through a partner bank account.
        if (!isDirectDeposit && !isDirectDebit)
        {
            return 0;
        }

        if (partnerId <= 0)
        {
            return 0;
        }

        if (candidateId > 0)
        {
            var candidate = new X_C_BP_BankAccount(ctx, candidateId, trxName);
            if (candidate.C_BPartner_ID == partnerId
                && candidate.IsActive == "Y"
                && ServesRule(candidate, isDirectDeposit, isDirectDebit)
                && IsPayrollAccount(candidate) == isPayrollLine)
            {
                return candidateId;
            }
        }

        var selected = 0;
        //	MBPBankAccount.getByPartner is not ported; the generated rows carry the same columns.
        foreach (var bank in new Query(ctx, X_C_BP_BankAccount.Table_Name, "C_BPartner_ID=? AND IsActive='Y'", trxName)
                     .SetParameters(partnerId)
                     .SetOrderBy(X_C_BP_BankAccount.COLUMNNAME_C_BP_BankAccount_ID)
                     .List<X_C_BP_BankAccount>())
        {
            if (bank is null || bank.C_BP_BankAccount_ID <= 0)
            {
                continue;
            }

            if (!ServesRule(bank, isDirectDeposit, isDirectDebit))
            {
                continue;
            }

            //	A payroll account pays a payroll line, an ordinary account an ordinary line.
            if (IsPayrollAccount(bank) != isPayrollLine)
            {
                continue;
            }

            if (selected == 0 || bank.C_BP_BankAccount_ID < selected)
            {
                selected = bank.C_BP_BankAccount_ID;
            }
        }

        return selected;
    }	//	payableBankAccountId

    /// <summary>True when the account serves the direct rule asked for.</summary>
    /// <param name="account">Bank account.</param>
    /// <param name="isDirectDeposit">The tender is a direct deposit.</param>
    /// <param name="isDirectDebit">The tender is a direct debit.</param>
    /// <returns>True when the account may be paid through that tender.</returns>
    private static bool ServesRule(X_C_BP_BankAccount account, bool isDirectDeposit, bool isDirectDebit)
    {
        if (isDirectDeposit)
        {
            return IsDirectDeposit(account);
        }

        if (isDirectDebit)
        {
            return IsDirectDebit(account);
        }

        return false;
    }	//	servesRule

    /// <summary>Is ACH enabled on the account.</summary>
    /// <param name="account">Bank account.</param>
    /// <returns>True when <c>IsACH</c> is set.</returns>
    private static bool IsACH(X_C_BP_BankAccount account) => account.IsACH == "Y";

    /// <summary>Is the account a payroll account (<c>X_C_BP_BankAccount.isPayrollAccount</c>).</summary>
    /// <param name="account">Bank account.</param>
    /// <returns>True when <c>IsPayrollAccount</c> is set.</returns>
    private static bool IsPayrollAccount(X_C_BP_BankAccount account) => account.IsPayrollAccount == "Y";

    /// <summary>Is Direct Deposit (Java <c>MBPBankAccount.isDirectDeposit</c>).</summary>
    /// <param name="account">Bank account.</param>
    /// <returns>True when the account serves direct deposits.</returns>
    private static bool IsDirectDeposit(X_C_BP_BankAccount account)
    {
        if (!IsACH(account))
        {
            return false;
        }

        var use = account.BPBankAcctUse;
        if (use is null)
        {
            return true;
        }

        return BPBANKACCTUSE_Both.Equals(use) || BPBANKACCTUSE_DirectDeposit.Equals(use);
    }	//	isDirectDeposit

    /// <summary>Is Direct Debit (Java <c>MBPBankAccount.isDirectDebit</c>).</summary>
    /// <param name="account">Bank account.</param>
    /// <returns>True when the account serves direct debits.</returns>
    private static bool IsDirectDebit(X_C_BP_BankAccount account)
    {
        if (!IsACH(account))
        {
            return false;
        }

        var use = account.BPBankAcctUse;
        if (use is null)
        {
            return true;
        }

        return BPBANKACCTUSE_Both.Equals(use) || BPBANKACCTUSE_DirectDebit.Equals(use);
    }	//	isDirectDebit

    /// <summary>Account the payment rule of this line may pay through, keeping an account already set.</summary>
    /// <param name="paymentRule">Payment rule.</param>
    /// <param name="partnerId">Partner id.</param>
    /// <returns>Account id, 0 when the rule pays through none.</returns>
    private int PayableBankAccountId(string? paymentRule, int partnerId)
    {
        return PayableBankAccountId(GetCtx(), partnerId, paymentRule,
            HR_Movement_ID > 0, C_BP_BankAccount_ID, Get_TrxName());
    }	//	payableBankAccountId

    /// <summary>Set Invoice Info.</summary>
    /// <param name="invoiceId">Invoice id.</param>
    /// <param name="invoicePayScheduleId">Invoice pay schedule id.</param>
    /// <param name="amtSource">Source amount.</param>
    /// <param name="openAmt">Open amount.</param>
    /// <param name="payAmt">Payment amount.</param>
    /// <param name="discountAmt">Discount amount.</param>
    public void SetInvoice(int invoiceId, int invoicePayScheduleId, decimal? amtSource,
        decimal? openAmt, decimal? payAmt, decimal? discountAmt)
    {
        var invoiceDoc = new MInvoice(GetCtx(), invoiceId, Get_TrxName());
        C_Invoice_ID = invoiceId;
        IsSOTrx = invoiceDoc.IsSOTrx; //	setIsSOTrx(invoice.isSOTrx());
        C_BPartner_ID = invoiceDoc.C_BPartner_ID;
        //	Set Payment Rule
        if (PaymentRule is null
            && invoiceDoc.PaymentRule is not null)
        {
            SetPaymentRule(invoiceDoc.PaymentRule);
        }

        AmtSource = amtSource;
        Set_Value("OpenAmt", openAmt);
        PayAmt = payAmt;
        if (invoiceDoc.C_ConversionType_ID > 0)
        {
            C_ConversionType_ID = invoiceDoc.C_ConversionType_ID;
        }

        Set_Value("DiscountAmt", discountAmt);
        Set_Value("DifferenceAmt", (openAmt ?? 0m) - (payAmt ?? 0m) - (discountAmt ?? 0m));
        Description = invoiceDoc.Description;
        //	Resolved in the current transaction, so an account saved earlier in the same
        //	transaction is visible, and on every call: an account that cannot serve this
        //	payment rule, or that belongs to the partner of a previous document, is cleared
        //	rather than carried into the generated payment.
        C_BP_BankAccount_ID = PayableBankAccountId(PaymentRule, invoiceDoc.C_BPartner_ID);
    }	//	setInvoice

    /// <summary>Set Order Info.</summary>
    /// <param name="orderId">Order id.</param>
    /// <param name="amtSource">Source amount.</param>
    /// <param name="openAmt">Open amount.</param>
    /// <param name="payAmt">Payment amount.</param>
    /// <param name="discountAmt">Discount amount.</param>
    public void SetOrder(int orderId, decimal? amtSource,
        decimal? openAmt, decimal? payAmt, decimal? discountAmt)
    {
        C_Order_ID = orderId;
        var orderDoc = new MOrder(GetCtx(), orderId, Get_TrxName());
        IsSOTrx = orderDoc.IsSOTrx;
        C_BPartner_ID = orderDoc.C_BPartner_ID;
        IsPrepayment = "Y"; //	setIsPrepayment(true);
        //	Set Payment Rule
        if (PaymentRule is null
            && orderDoc.PaymentRule is not null)
        {
            SetPaymentRule(orderDoc.PaymentRule);
        }

        //
        AmtSource = amtSource;
        Set_Value("OpenAmt", openAmt);
        PayAmt = payAmt;
        if (orderDoc.C_ConversionType_ID > 0)
        {
            C_ConversionType_ID = orderDoc.C_ConversionType_ID;
        }

        Set_Value("DiscountAmt", discountAmt);
        Set_Value("DifferenceAmt", (openAmt ?? 0m) - (payAmt ?? 0m) - (discountAmt ?? 0m));
        Description = orderDoc.Description;
        //	The partner comes from the order, so any account already on the line belongs to
        //	the previous document. It is kept only when it serves this order partner and this
        //	payment rule, and the lookup runs in the current transaction so an account saved
        //	earlier in the same transaction is seen.
        C_BP_BankAccount_ID = PayableBankAccountId(PaymentRule, orderDoc.C_BPartner_ID);
    }	//	setOrder

    /// <summary>Based on movement.</summary>
    /// <param name="movement">Payroll movement.</param>
    /// <param name="sourceAmount">Source amount.</param>
    /// <param name="convertedAmount">Converted amount.</param>
    public void SetHRMovement(X_HR_Movement movement, decimal? sourceAmount, decimal? convertedAmount)
    {
        var payrollProcess = new X_HR_Process(GetCtx(), movement.HR_Process_ID, Get_TrxName());
        SetHRMovement(movement, payrollProcess.C_ConversionType_ID, sourceAmount, convertedAmount);
    }

    /// <summary>Set Payroll Movement Info.</summary>
    /// <param name="movement">Payroll movement.</param>
    /// <param name="conversionTypeId">Conversion type id.</param>
    /// <param name="sourceAmount">Source amount.</param>
    /// <param name="convertedAmount">Converted amount.</param>
    public void SetHRMovement(X_HR_Movement movement, int conversionTypeId, decimal? sourceAmount, decimal? convertedAmount)
    {
        HR_Movement_ID = movement.HR_Movement_ID;
        C_BPartner_ID = movement.C_BPartner_ID;
        //	Set Payment Rule
        var employee = new X_HR_Employee(GetCtx(), movement.HR_Employee_ID, Get_TrxName());
        if (employee is not null
            && employee.PaymentRule is not null)
        {
            SetPaymentRule(employee.PaymentRule);
        }

        //	From Payroll
        if (PaymentRule is null)
        {
            var payroll = new X_HR_Payroll(GetCtx(), movement.HR_Payroll_ID, Get_TableName());
            if (payroll.PaymentRule is not null)
            {
                SetPaymentRule(payroll.PaymentRule);
            }
        }

        //	From BPartner
        if (PaymentRule is null)
        {
            var partner = MBPartner.Get(GetCtx(), movement.C_BPartner_ID);
            if (partner is not null
                && partner.PaymentRulePO is not null)
            {
                SetPaymentRule(partner.PaymentRulePO);
            }
        }

        //	Default
        if (PaymentRule is null)
        {
            SetPaymentRule(PAYMENTRULE_Check);
        }

        //	Get Conversion Type
        IsSOTrx = "N"; //	setIsSOTrx(false);
        AmtSource = sourceAmount;
        Set_Value("OpenAmt", convertedAmount ?? sourceAmount); //	setOpenAmt(Optional.ofNullable(convertedAmount).orElseGet(() -> sourceAmount));
        PayAmt = convertedAmount ?? sourceAmount;
        C_ConversionType_ID = conversionTypeId;
        Set_Value("DiscountAmt", 0m); //	setDiscountAmt(Env.ZERO);
        Set_Value("DifferenceAmt", 0m); //	setDifferenceAmt(Env.ZERO);
    }	//	setHRMovement

    /// <summary>Set Payment Selection Line from parent line.</summary>
    /// <param name="payselectionlineId">Parent line id.</param>
    /// <param name="payAmt">Payment amount.</param>
    /// <param name="discountAmt">Discount amount.</param>
    public void SetPaySelectionLineParent(int payselectionlineId, decimal? payAmt, decimal? discountAmt)
    {
        C_PaySelectionLine_Parent_ID = payselectionlineId;
        //	Get values
        var paySelectionLine = new MPaySelectionLine(GetCtx(), payselectionlineId, Get_TrxName());
        //	Set Reference
        C_BPartner_ID = paySelectionLine.C_BPartner_ID;
        C_BP_BankAccount_ID = paySelectionLine.C_BP_BankAccount_ID;
        C_Order_ID = paySelectionLine.C_Order_ID;
        C_Invoice_ID = paySelectionLine.C_Invoice_ID;
        C_InvoicePaySchedule_ID = paySelectionLine.C_InvoicePaySchedule_ID;
        HR_Movement_ID = paySelectionLine.HR_Movement_ID;
        C_Charge_ID = paySelectionLine.C_Charge_ID;
        C_ConversionType_ID = paySelectionLine.C_ConversionType_ID;
        C_Conversion_Rate_ID = paySelectionLine.C_Conversion_Rate_ID;
        IsPrepayment = paySelectionLine.IsPrepayment;
        //	Set Payment Rule
        SetPaymentRule(paySelectionLine.PaymentRule);
        IsSOTrx = paySelectionLine.IsSOTrx;
        AmtSource = paySelectionLine.AmtSource;
        Set_Value("OpenAmt", paySelectionLine.OpenAmt); //	setOpenAmt(paySelectionLine.getOpenAmt());
        PayAmt = payAmt;
        Set_Value("DiscountAmt", discountAmt);
        Set_Value("DifferenceAmt",
            (paySelectionLine.OpenAmt ?? 0m) - (payAmt ?? 0m) - (discountAmt ?? 0m));
    }	//	setPaySelectionLineParent

    /// <summary>Set Charge Info.</summary>
    /// <param name="chargeId">Charge id.</param>
    /// <param name="partnerId">Partner id.</param>
    /// <param name="paymentRule">Payment rule.</param>
    /// <param name="payAmt">Payment amount.</param>
    /// <param name="isSOTrx">Sales trx.</param>
    public void SetCharge(int chargeId, int partnerId,
        string? paymentRule, decimal? payAmt, bool isSOTrx)
    {
        C_Charge_ID = chargeId;
        var charge = MCharge.Get(GetCtx(), chargeId);
        //	Set BPartner
        if (partnerId == 0 && charge is not null)
        {
            partnerId = charge.C_BPartner_ID;
        }

        //
        C_BPartner_ID = partnerId;
        SetPaymentRule(paymentRule);
        IsSOTrx = isSOTrx ? "Y" : "N";
        AmtSource = payAmt;
        Set_Value("OpenAmt", payAmt);
        PayAmt = payAmt;
        Set_Value("DiscountAmt", 0m);
        Set_Value("DifferenceAmt", 0m);
    }	//	setCharge

    /// <summary>Get Invoice.</summary>
    /// <returns>Invoice.</returns>
    public MInvoice GetInvoice()
    {
        if (invoice is null)
        {
            invoice = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
        }

        return invoice;
    }	//	getInvoice

    /// <summary>Get Order.</summary>
    /// <returns>Order.</returns>
    public MOrder GetOrder()
    {
        if (order is null)
        {
            order = new MOrder(GetCtx(), C_Order_ID, Get_TrxName());
        }

        return order;
    }	//	getOrder

    /// <summary>Get Movement of payroll.</summary>
    /// <returns>Payroll movement.</returns>
    public X_HR_Movement GetHRMovement()
    {
        if (movement is null)
        {
            movement = new X_HR_Movement(GetCtx(), HR_Movement_ID, Get_TrxName());
        }

        return movement;
    }	//	getHRMovement

    /// <summary>Get Parent.</summary>
    /// <returns>Parent payment selection.</returns>
    public MPaySelection GetParent()
    {
        if (parent is null)
        {
            parent = new MPaySelection(GetCtx(), C_PaySelection_ID, Get_TrxName());
        }

        return parent;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        ValidateBPartner();
        //	Set values from type
        SetDocumentValues();
        //	FR [ 297 ]
        if (C_BPartner_ID == 0)
        {
            throw new AdempiereException("@C_BPartner_ID@ @NotFound@");
        }

        if (C_Invoice_ID > 0
            && (Get_ValueAsDecimal(GetColumnIndex("OpenAmt")) ?? 0m)
            - (PayAmt ?? 0m)
            - (Get_ValueAsDecimal(GetColumnIndex("DiscountAmt")) ?? 0m) < 0m)
        {
            throw new AdempiereException("@PayAmt@ > @C_Invoice_ID@ @Amount@ @OpenAmt@ ");
        }

        return true;
    }	//	beforeSave

    /// <summary>Set values from references. FR [ 297 ].</summary>
    private void SetDocumentValues()
    {
        var resetConversion = false;
        var difference = 0m; //	BigDecimal difference = Env.ZERO;
        var discountAmt = Get_ValueAsDecimal(GetColumnIndex("DiscountAmt")) ?? 0m; //	getDiscountAmt();
        var openAmt = Get_ValueAsDecimal(GetColumnIndex("OpenAmt")) ?? 0m; //	getOpenAmt();
        //	Only set difference amount when is from a document
        if ((Is_ValueChanged("C_Invoice_ID")
             || Is_ValueChanged("C_Order_ID")
             || Is_ValueChanged("HR_Movement_ID"))
            && (C_Invoice_ID != 0
                || C_Order_ID != 0
                || HR_Movement_ID != 0))
        {
            difference = openAmt - (PayAmt ?? 0m) - discountAmt;
            //	Set pre-payment
            IsPrepayment = C_Order_ID != 0 ? "Y" : "N";
            resetConversion = HR_Movement_ID != 0;
            //	For same currency
            if (C_Order_ID != 0)
            {
                resetConversion = GetOrder().C_Currency_ID == GetParent().GetC_Currency_ID();
                C_BPartner_ID = GetOrder().C_BPartner_ID;
            }
            else if (C_Invoice_ID != 0)
            {
                resetConversion = GetInvoice().C_Currency_ID == GetParent().GetC_Currency_ID();
                C_BPartner_ID = GetInvoice().C_BPartner_ID;
            }
            else if (HR_Movement_ID != 0
                     && C_Charge_ID == 0)
            {
                var movementRow = new X_HR_Movement(GetCtx(), HR_Movement_ID, Get_TrxName());
                var payroll = new X_HR_Payroll(GetCtx(), movementRow.HR_Payroll_ID, Get_TrxName());
                //	MHRPayroll payroll = MHRPayroll.get(getCtx(), movement.getHR_Payroll_ID());
                if (payroll.HR_Payroll_ID == 0)
                {
                    throw new AdempiereException("@HR_Payroll_ID@ @NotFound@");
                }

                if (payroll.C_Charge_ID == 0)
                {
                    throw new AdempiereException("@C_Charge_ID@ @NotFound@");
                }

                //	Set charge
                C_Charge_ID = payroll.C_Charge_ID;
                C_BPartner_ID = movementRow.C_BPartner_ID;
            }
        }
        else if (Is_ValueChanged("C_Charge_ID")
                 && C_Charge_ID != 0)
        {
            discountAmt = 0m;
            openAmt = 0m;
            IsPrepayment = "N";
        }
        else if (C_Invoice_ID == 0
                 && C_Order_ID == 0
                 && HR_Movement_ID == 0)
        {
            discountAmt = 0m;
            openAmt = 0m;
        }

        //	For changes
        Set_Value("DifferenceAmt", difference);
        Set_Value("OpenAmt", openAmt);
        //	Set null when is not from document
        if (resetConversion)
        {
            C_ConversionType_ID = 0;
            C_Conversion_Rate_ID = 0;
        }

        //	Set default payment rule
        if (Is_ValueChanged("PaymentRule"))
        {
            var paymentRule = PaymentRule;
            //	For payment rule unsupported
            if (paymentRule is not null
                && !PAYMENTRULE_Check.Equals(paymentRule)
                && !PAYMENTRULE_CreditCard.Equals(paymentRule)
                && !PAYMENTRULE_DirectDeposit.Equals(paymentRule)
                && !PAYMENTRULE_DirectDebit.Equals(paymentRule))
            {
                //	Set
                SetPaymentRule(PAYMENTRULE_DirectDeposit);
            }
        }
    }

    /// <summary>Validate if the BP is the same for Document and record.</summary>
    private void ValidateBPartner()
    {
        //	Validate when BP is changed
        if (Is_ValueChanged("C_BPartner_ID"))
        {
            var partnerId = C_BPartner_ID;
            //	For invoice
            if (C_Invoice_ID != 0)
            {
                partnerId = GetInvoice().C_BPartner_ID;
            }
            else if (C_Order_ID != 0)
            {
                partnerId = GetOrder().C_BPartner_ID;
            }
            else if (HR_Movement_ID != 0)
            {
                partnerId = GetHRMovement().C_BPartner_ID;
            }

            //	Validate BP
            if (partnerId != C_BPartner_ID)
            {
                throw new AdempiereException("@BPartnerDiff@");	//	TODO translate it "business partner different"
            }
        }
        else if (C_Invoice_ID != 0)	//	else then set from document
        {
            C_BPartner_ID = GetInvoice().C_BPartner_ID;
        }
        else if (C_Order_ID != 0)
        {
            C_BPartner_ID = GetOrder().C_BPartner_ID;
        }
        else if (HR_Movement_ID != 0)
        {
            C_BPartner_ID = GetHRMovement().C_BPartner_ID;
        }
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        SetHeader();
        return success;
    }	//	afterSave

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        SetHeader();
        return success;
    }	//	afterDelete

    /// <summary>Recalculate Header Sum.</summary>
    private void SetHeader()
    {
        //	Update Header
        var sql = "UPDATE C_PaySelection ps "
                  + "SET TotalAmt = (SELECT COALESCE(SUM(psl.PayAmt),0) "
                  + "FROM C_PaySelectionLine psl "
                  + "WHERE ps.C_PaySelection_ID=psl.C_PaySelection_ID AND psl.IsActive='Y') "
                  + "WHERE C_PaySelection_ID=" + C_PaySelection_ID;
        DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
    }	//	setHeader

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MPaySelectionLine[");
        sb.Append(GetID()).Append(",C_Invoice_ID=").Append(C_Invoice_ID)
            .Append(",PayAmt=").Append(PayAmt)
            .Append(",DifferenceAmt=").Append(Get_ValueAsDecimal(GetColumnIndex("DifferenceAmt")))
            .Append(']');
        return sb.ToString();
    }	//	toString

    /// <summary>Verify if is paid.</summary>
    /// <returns>True when a generated payment exists.</returns>
    public bool IsPaid()
    {
        var noGeneratedPayments = DB.GetSQLValue(Get_TrxName(),
            "SELECT 1 "
            + "FROM C_PaySelectionCheck psc "
            + "WHERE psc.C_PaySelectionCheck_ID = ? "
            + "AND EXISTS(SELECT 1 FROM C_Payment p "
            + "			WHERE p.C_Payment_ID = psc.C_Payment_ID"
            + "			AND p.DocStatus NOT IN('VO', 'RE'))", C_PaySelectionCheck_ID);
        //	Valid
        return noGeneratedPayments > 0;
    }

    /// <summary>Verify if is used.</summary>
    /// <returns>True when another selection line references this line.</returns>
    public bool IsUsed()
    {
        var noGeneratedSelections = DB.GetSQLValue(Get_TrxName(),
            "SELECT 1 "
            + "FROM C_PaySelection cps "
            + "INNER JOIN C_PaySelectionLine cpsl ON(cpsl.C_PaySelection_ID = cps.C_PaySelection_ID)"
            + "WHERE cps.DocStatus NOT IN('VO', 'RE') "
            + "AND cpsl.C_PaySelectionLine_Parent_ID = ?", C_PaySelectionLine_ID);
        //	Valid
        return noGeneratedSelections > 0;
    }

    /// <summary>Validate conversion.</summary>
    /// <returns>True when the conversion is valid.</returns>
    public bool IsValidConversion()
    {
        //	Don't need conversion, it are in same currency
        if (C_Invoice_ID == 0
            && C_Order_ID == 0)
        {
            return true;
        }

        //
        var currencyDocumentId = 0;
        var currencyId = GetC_Currency_ID();
        //	Valid currency
        if (C_Invoice_ID != 0)
        {		//	For Invoice
            currencyDocumentId = DB.GetSQLValue(Get_TrxName(),
                "SELECT i.C_Currency_ID FROM C_Invoice i WHERE i.C_Invoice_ID = ?",
                C_Invoice_ID);
        }
        else if (C_Order_ID != 0)
        {	//	For Order
            currencyDocumentId = DB.GetSQLValue(Get_TrxName(),
                "SELECT o.C_Currency_ID FROM C_Order o WHERE o.C_Order_ID = ?",
                C_Order_ID);
        }

        //	For same currency
        if (currencyDocumentId == currencyId)
        {
            return true;
        }

        //	For custom rate
        if (C_Conversion_Rate_ID != 0)
        {
            var conversionRate = global::Compiere.Model.Cost.MConversionRate.Get(GetCtx(), C_Conversion_Rate_ID);
            //	Valid
            if (conversionRate is null)
            {
                return false;
            }

            //	For when no exists conversion
            if (conversionRate.C_Currency_ID == currencyDocumentId
                && conversionRate.C_Currency_ID_To == currencyId)
            {
                return true;
            }

            return false;
        }

        //	For all
        var currencyRate = global::Compiere.Model.Cost.MConversionRate.GetRate(currencyDocumentId,
            currencyId, GetPayDate(), C_ConversionType_ID, GetAD_Client_ID(),
            GetAD_Org_ID());
        //	Return
        return currencyRate is not null;
    }

    /// <summary>Get Parent currency.</summary>
    /// <returns>Parent currency id.</returns>
    private int GetC_Currency_ID()
    {
        return GetParent().GetC_Currency_ID();
    }

    /// <summary>Get Parent payment date.</summary>
    /// <returns>Payment date.</returns>
    private DateTime? GetPayDate()
    {
        return GetParent().PayDate;
    }

    /// <summary>Set Payment Rule.</summary>
    /// <remarks>Java overrides the generated setter; C# properties cannot be overridden, so the override logic lives
    /// here and every call site uses this method.</remarks>
    /// <param name="paymentRule">Payment rule.</param>
    public void SetPaymentRule(string? paymentRule)
    {
        var current = PaymentRule;
        if (paymentRule is null
            || (current is not null
                && !PAYMENTRULE_Check.Equals(current)
                && !PAYMENTRULE_CreditCard.Equals(current)
                && !PAYMENTRULE_DirectDeposit.Equals(current)
                && !PAYMENTRULE_DirectDebit.Equals(current)))
        {
            //	Set from Standard
            paymentRule = PAYMENTRULE_DirectDeposit;
        }

        //	Set
        Set_Value("PaymentRule", paymentRule);
    }
}
