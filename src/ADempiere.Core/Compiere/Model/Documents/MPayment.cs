using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Process;
using Compiere.Util;

// The generated X_C_Payment exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Adempiere.Exceptions;

namespace Compiere.Model.Documents;

/// <summary>
/// Payment Model. Retrieve and create payments for invoices.
/// Port of <c>org.compiere.model.MPayment</c> (2,663 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> (split into <c>MPayment.cs</c> + <c>MPayment.PartB.cs</c>) and
/// <c>ADempiere.Core.csproj</c> currently excludes <c>Compiere/Model/Documents/**</c> from compilation, so these
/// files are staged rather than built.</para>
/// <para>Java -> C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>;
/// <c>PreparedStatement</c> -> <c>DB.PrepareStatement(sql, parameters, trxName)</c>;
/// <c>java.math.BigDecimal</c> -> <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -> <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -> <c>0m</c>; <c>System.currentTimeMillis()</c> -> <see cref="DateTime.Now"/>.</description></item>
/// <item><description>The Java generated <c>X_C_Payment</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are not
/// emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used. The <c>TENDERTYPE_*</c>/<c>TRXTYPE_*</c>/<c>CREDITCARDTYPE_*</c>/<c>R_AVSZIP_*</c> reference-list constants
/// are declared here with the Java values (only the ones this port references).</description></item>
/// <item><description>Flag columns are <c>"Y"</c>/<c>"N"</c> strings. The generated base exposes several columns as
/// getter-only properties (<c>C_Payment_ID</c>, <c>AD_Org_ID</c>, <c>IsApproved</c>, <c>R_PnRef</c>, <c>R_Result</c>,
/// <c>R_RespMsg</c>, <c>R_AuthCode</c>, <c>R_Info</c>, <c>R_AvsAddr</c>, <c>R_AvsZip</c>), so the corresponding Java
/// setters become <c>SetXxx</c> methods; those used on <em>other</em> instances are public, writes on other records use
/// the public <see cref="PO.Set_ValueOfColumn"/> (never the protected <c>Set_ValueNoCheck</c> on another instance).</description></item>
/// <item><description><c>Obscure.obscure(value)</c> is not ported (<c>org.compiere.model.Obscure</c> is not on disk);
/// <see cref="Obscure"/> reproduces the default "obscure digits but last 4" behaviour (clear value shorter than the
/// kept tail is returned unchanged, as Java does).</description></item>
/// <item><description><c>Env.getContextAsDate(ctx, "#Date")</c> has no counterpart in the ported <see cref="Env"/>;
/// <see cref="GetContextAsDate"/> reproduces it (today when the context value is missing, as Java does).</description></item>
/// <item><description><c>MConversionRate</c> lives in <c>Compiere.Model.Cost</c>; <c>MClient.getC_Currency_ID()</c> has
/// no equivalent on the ported <see cref="MClient"/>, the accounting-schema currency is read from
/// <see cref="MClientInfo.GetC_Currency_ID"/> (what Java's method resolves to).</description></item>
/// <item><description><c>MOrder.getInvoices()</c> is not available on the ported <see cref="MOrder"/> (it does not
/// reference <c>MInvoice</c>), so the invoice ids of a waiting-payment order are read from <c>C_Invoice</c> with the
/// same where clause. <c>MOrder.processIt(...)</c> is not ported either (no DocAction implementation on the order
/// model): the "WaitComplete" action resolves to the complete action in <see cref="DocumentEngine"/>, so
/// <see cref="MOrder.CompleteIt"/> is called for the same effect.</description></item>
/// <item><description><c>MInvoice</c> is being ported in parallel: this file assumes its
/// <c>MInvoice(IDictionary&lt;string, object?&gt;, int, string?)</c> constructor and the generated properties it
/// inherits (<c>C_BPartner_ID</c>, <c>C_Payment_ID</c> with setter, <c>C_Order_ID</c>, <c>DateAcct</c>,
/// <c>C_Currency_ID</c>, <c>C_ConversionType_ID</c>) plus <c>SaveEx()</c>. MPayment does not use any of the invoice's
/// allocation helpers (its own allocation work is in <c>MAllocationHdr</c>/<c>MAllocationLine</c>).</description></item>
/// <item><description>The generated navigation getters <c>getRelatedPayment()</c>/<c>getReversal()</c> become
/// <see cref="GetRelatedPayment"/> / <see cref="GetReversal"/> (typed model loads; <see langword="null"/> when the id
/// is 0, where Java returns an empty PO). <c>serialVersionUID</c> is omitted.</description></item>
/// </list>
/// <para>Gaps (unported dependencies):</para>
/// <list type="bullet">
/// <item><description>The online-payment processor stack (<c>MPaymentProcessor</c>, <c>PaymentProcessor</c>,
/// <c>PaymentProcessorCreate</c>) is not ported. <see cref="ProcessOnline"/> keeps Java's structure and takes Java's
/// "No Payment Processor Model" path (Java finds no model when the table lookup returns nothing, so the observable
/// result is the same); <c>setPaymentProcessor</c>/<c>getCreditCards</c> are omitted with reason.</description></item>
/// <item><description><c>MBPBankAccount</c> is not ported, so <c>setBP_BankAccount</c>/<c>saveToBP_BankAccount</c> are
/// omitted.</description></item>
/// <item><description><c>MPaySelectionCheck</c> is not ported, so <c>setBankACH(MPaySelectionCheck)</c> and
/// <c>MPaySelectionCheck.deleteGeneratedDraft(...)</c> are omitted.</description></item>
/// <item><description><c>MBankAccount</c> is not ported: the same <c>C_BankAccount</c> row is read with the generated
/// <see cref="X_C_BankAccount"/> class, and its bank type is read through <see cref="MBank"/>. <c>MBankStatement</c> is
/// not ported, so the cash-journal booking (<c>MBankStatement.addPayment</c>) is omitted (its bank-type check is
/// kept).</description></item>
/// <item><description><c>org.compiere.acct.Doc</c> (the posting engine) is not ported: the ported
/// <see cref="DocumentEngine"/> performs the <c>Post</c> pre-checks and cannot create the posting document, so
/// <c>processIt("PO")</c> keeps the validation path only. Statuses are stored exactly as Java stores them.</description></item>
/// <item><description><c>DB.getDocumentNo(...)</c> is not ported, so <see cref="SetDefiniteDocumentNo"/> keeps Java's
/// overwrite-date behaviour but cannot assign the definite document number when <c>IsOverwriteSeqOnComplete</c> is
/// set (a warning is logged instead).</description></item>
/// </list>
/// </remarks>
public sealed partial class MPayment : X_C_Payment, DocActionInterface, DocumentReversalEnabled, ProcessCall
{
    /// <summary>Tender type: credit card.</summary>
    public const string TENDERTYPE_CreditCard = "C";

    /// <summary>Tender type: check.</summary>
    public const string TENDERTYPE_Check = "K";

    /// <summary>Transaction type: sales.</summary>
    public const string TRXTYPE_Sales = "S";

    /// <summary>Transaction type: credit payment.</summary>
    public const string TRXTYPE_CreditPayment = "C";

    /// <summary>Transaction type: void.</summary>
    public const string TRXTYPE_Void = "V";

    /// <summary>Credit card type: Amex.</summary>
    public const string CREDITCARDTYPE_Amex = "A";

    /// <summary>Credit card type: MasterCard.</summary>
    public const string CREDITCARDTYPE_MasterCard = "M";

    /// <summary>Credit card type: Visa.</summary>
    public const string CREDITCARDTYPE_Visa = "V";

    /// <summary>Credit card type: ATM.</summary>
    public const string CREDITCARDTYPE_ATM = "C";

    /// <summary>Credit card type: Diners.</summary>
    public const string CREDITCARDTYPE_Diners = "D";

    /// <summary>Credit card type: Discover.</summary>
    public const string CREDITCARDTYPE_Discover = "N";

    /// <summary>Credit card type: PurchaseCard.</summary>
    public const string CREDITCARDTYPE_PurchaseCard = "P";

    /// <summary>Address verification: unavailable.</summary>
    public const string R_AVSZIP_Unavailable = "X";

    /// <summary>Reversal Indicator.</summary>
    public const string REVERSE_INDICATOR = "^";

    /// <summary>Bank type: bank (Java <c>MBank.BANKTYPE_Bank</c>).</summary>
    private const string BANKTYPE_Bank = "B";

    /// <summary>Bank type: cash journal (Java <c>MBank.BANKTYPE_CashJournal</c>).</summary>
    private const string BANKTYPE_CashJournal = "C";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPayment));

    /// <summary>Get payment for order.</summary>
    /// <param name="order">Order.</param>
    /// <returns>Payments list.</returns>
    public static List<MPayment> GetOfOrder(MOrder order)
    {
        return GetOfOrder(order.GetCtx(), order.C_Order_ID, order.Get_TrxName());
    }

    /// <summary>Get payment for order ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cOrderId">Order.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Payments list.</returns>
    public static List<MPayment> GetOfOrder(IDictionary<string, object?> ctx, int cOrderId, string? trxName)
    {
        return new Query(ctx, Table_Name, X_C_Order.COLUMNNAME_C_Order_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(cOrderId)
            .List<MPayment>();
    }

    /// <summary>Get Payments Of BPartner.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBPartnerId">Business partner.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array.</returns>
    public static MPayment[] GetOfBPartner(IDictionary<string, object?> ctx, int cBPartnerId, string? trxName)
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string whereClause = "C_BPartner_ID=?";
        var list = new Query(ctx, I_C_Payment.Table_Name, whereClause, trxName)
            .SetParameters(cBPartnerId)
            .List<MPayment>();

        //
        return [.. list];
    }

    /// <summary>Default Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cPaymentId">Payment to load (0 creates a new payment).</param>
    /// <param name="trxName">Transaction.</param>
    public MPayment(IDictionary<string, object?> ctx, int cPaymentId, string? trxName)
        : base(ctx, cPaymentId, trxName)
    {
        //  New
        if (cPaymentId == 0)
        {
            DocAction = DocActionInterface.ACTION_Complete;
            DocStatus = DocActionInterface.STATUS_Drafted;
            TrxType = TRXTYPE_Sales;
            //
            SetR_AvsAddr(R_AVSZIP_Unavailable);
            SetR_AvsZip(R_AVSZIP_Unavailable);
            //
            IsReceipt = "Y";
            SetIsApproved(false);
            IsReconciled = "N";
            IsAllocated = "N";
            IsOnline = "N";
            IsSelfService = "N";
            IsDelayedCapture = "N";
            IsPrepayment = "N";
            Processed = "N";
            Processing = "N";
            Posted = "N";
            //
            SetPayAmt(0m); //	Env.ZERO
            SetDiscountAmt(0m); //	Env.ZERO
            SetTaxAmt(0m); //	Env.ZERO
            SetWriteOffAmt(0m); //	Env.ZERO
            IsOverUnderPayment = "Y";
            SetOverUnderAmt(0m); //	Env.ZERO
            //
            DateTrx = DateTime.Now;
            DateAcct = DateTrx;
            TenderType = TENDERTYPE_Check;
        }
    }

    /// <summary>Validate if a bank statement with this payment exists.</summary>
    /// <returns>The bank statement line (generated row class) or <see langword="null"/>.</returns>
    /// <remarks>Java returns <c>MBankStatementLine</c>, which is not ported; the same row is returned as the generated
    /// <see cref="X_C_BankStatementLine"/>.</remarks>
    public X_C_BankStatementLine? GetBankStatementLine()
    {
        return new Query(GetCtx(), I_C_BankStatementLine.Table_Name,
                "C_Payment_ID = ? "
                + "AND EXISTS(SELECT 1 FROM C_BankStatement bs "
                + "		WHERE bs.C_BankStatement_ID = C_BankStatementLine.C_BankStatement_ID "
                + "		AND bs.DocStatus NOT IN('VO', 'RE'))", Get_TrxName())
            .SetParameters(C_Payment_ID)
            .First<X_C_BankStatementLine>();
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set record.</param>
    /// <param name="trxName">Transaction.</param>
    public MPayment(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Reset Payment to new status.</summary>
    public void ResetNew()
    {
        Set_ValueNoCheck(COLUMNNAME_C_Payment_ID, 0); //	forces new Record
        Set_ValueNoCheck(COLUMNNAME_DocumentNo, null);
        DocAction = DocActionInterface.ACTION_Prepare;
        DocStatus = DocActionInterface.STATUS_Drafted;
        Processed = "N";
        Posted = "N";
        IsReconciled = "N";
        IsAllocated = "N";
        IsOnline = "N";
        IsDelayedCapture = "N";
        //	setC_BPartner_ID(0);
        C_Invoice_ID = 0;
        C_Order_ID = 0;
        C_Charge_ID = 0;
        C_Project_ID = 0;
        IsPrepayment = "N";
    }

    /// <summary>Is Cashbook Transfer Trx.</summary>
    /// <returns>True if Cash Trx.</returns>
    public bool IsCashTrx()
    {
        return "X".Equals(TenderType);
    }

    /// <summary>
    /// Set Credit Card.
    /// Need to set PaymentProcessor after Amount/Currency Set.
    /// </summary>
    /// <param name="trxType">Transaction Type see TRX_.</param>
    /// <param name="creditCardType">CC type.</param>
    /// <param name="creditCardNumber">CC number.</param>
    /// <param name="creditCardVV">CC verification.</param>
    /// <param name="creditCardExpMM">CC Exp MM.</param>
    /// <param name="creditCardExpYY">CC Exp YY.</param>
    /// <returns>True if valid.</returns>
    public bool SetCreditCard(string? trxType, string? creditCardType, string creditCardNumber,
        string? creditCardVV, int creditCardExpMM, int creditCardExpYY)
    {
        TenderType = TENDERTYPE_CreditCard;
        TrxType = trxType;
        //
        SetCreditCardType(creditCardType);
        SetCreditCardNumber(creditCardNumber);
        SetCreditCardVV(creditCardVV);
        SetCreditCardExpMM(creditCardExpMM);
        SetCreditCardExpYY(creditCardExpYY);
        //
        var check = MPaymentValidate.ValidateCreditCardNumber(creditCardNumber, creditCardType).Length
                    + MPaymentValidate.ValidateCreditCardExp(creditCardExpMM, creditCardExpYY).Length;
        if (!global::Compiere.Util.Util.IsEmpty(creditCardVV))
        {
            check += MPaymentValidate.ValidateCreditCardVV(creditCardVV, creditCardType).Length;
        }

        return check == 0;
    }

    /// <summary>
    /// Set Credit Card - Exp.
    /// Need to set PaymentProcessor after Amount/Currency Set.
    /// </summary>
    /// <param name="trxType">Transaction Type see TRX_.</param>
    /// <param name="creditCardType">CC type.</param>
    /// <param name="creditCardNumber">CC number.</param>
    /// <param name="creditCardVV">CC verification.</param>
    /// <param name="creditCardExp">CC Exp.</param>
    /// <returns>True if valid.</returns>
    public bool SetCreditCard(string? trxType, string? creditCardType, string creditCardNumber,
        string? creditCardVV, string? creditCardExp)
    {
        return SetCreditCard(trxType, creditCardType, creditCardNumber,
            creditCardVV, MPaymentValidate.GetCreditCardExpMM(creditCardExp),
            MPaymentValidate.GetCreditCardExpYY(creditCardExp));
    }

    /// <summary>
    /// Set ACH BankAccount Info.
    /// </summary>
    /// <param name="cBankAccountId">Bank account.</param>
    /// <param name="isReceipt">True if receipt.</param>
    /// <param name="tenderType">Direct Debit or Direct Deposit.</param>
    /// <param name="routingNo">Routing.</param>
    /// <param name="accountNo">Account.</param>
    /// <returns>True if valid.</returns>
    public bool SetBankACH(int cBankAccountId, bool isReceipt, string? tenderType,
        string? routingNo, string? accountNo)
    {
        TenderType = tenderType;
        IsReceipt = isReceipt ? "Y" : "N";
        //
        if (cBankAccountId > 0
            && (global::Compiere.Util.Util.IsEmpty(routingNo) || global::Compiere.Util.Util.IsEmpty(accountNo)))
        {
            SetBankAccountDetails(cBankAccountId);
        }
        else
        {
            SetC_BankAccount_ID(cBankAccountId);
            SetRoutingNo(routingNo);
            SetAccountNo(accountNo);
        }

        SetCheckNo("");
        //
        var check = MPaymentValidate.ValidateRoutingNo(routingNo).Length
                    + MPaymentValidate.ValidateAccountNo(accountNo).Length;
        return check == 0;
    }

    /// <summary>
    /// Set Cash BankAccount Info.
    /// </summary>
    /// <param name="cBankAccountId">Bank account.</param>
    /// <param name="isReceipt">True if receipt.</param>
    /// <param name="tenderType">Cash (Payment).</param>
    /// <returns>True if valid.</returns>
    public bool SetBankCash(int cBankAccountId, bool isReceipt, string? tenderType)
    {
        TenderType = tenderType;
        IsReceipt = isReceipt ? "Y" : "N";
        //
        if (cBankAccountId > 0)
        {
            SetBankAccountDetails(cBankAccountId);
        }
        else
        {
            SetC_BankAccount_ID(cBankAccountId);
        }

        //
        return true;
    }

    /// <summary>
    /// Set Check BankAccount Info.
    /// </summary>
    /// <param name="cBankAccountId">Bank account.</param>
    /// <param name="isReceipt">True if receipt.</param>
    /// <param name="checkNo">Check no.</param>
    /// <returns>True if valid.</returns>
    public bool SetBankCheck(int cBankAccountId, bool isReceipt, string? checkNo)
    {
        return SetBankCheck(cBankAccountId, isReceipt, null, null, checkNo);
    }

    /// <summary>
    /// Set Check BankAccount Info.
    /// </summary>
    /// <param name="cBankAccountId">Bank account.</param>
    /// <param name="isReceipt">True if receipt.</param>
    /// <param name="routingNo">Routing no.</param>
    /// <param name="accountNo">Account no.</param>
    /// <param name="checkNo">Check no.</param>
    /// <returns>True if valid.</returns>
    public bool SetBankCheck(int cBankAccountId, bool isReceipt,
        string? routingNo, string? accountNo, string? checkNo)
    {
        TenderType = TENDERTYPE_Check;
        IsReceipt = isReceipt ? "Y" : "N";
        //
        if (cBankAccountId > 0
            && (global::Compiere.Util.Util.IsEmpty(routingNo) || global::Compiere.Util.Util.IsEmpty(accountNo)))
        {
            SetBankAccountDetails(cBankAccountId);
        }
        else
        {
            SetC_BankAccount_ID(cBankAccountId);
            SetRoutingNo(routingNo);
            SetAccountNo(accountNo);
        }

        SetCheckNo(checkNo);
        //
        var check = MPaymentValidate.ValidateRoutingNo(routingNo).Length
                    + MPaymentValidate.ValidateAccountNo(accountNo).Length
                    + MPaymentValidate.ValidateCheckNo(checkNo).Length;
        return check == 0; //  no error message
    }

    /// <summary>
    /// Set Bank Account Details.
    /// Look up Routing No &amp; Bank Acct No.
    /// </summary>
    /// <param name="cBankAccountId">Bank account.</param>
    public void SetBankAccountDetails(int cBankAccountId)
    {
        if (cBankAccountId == 0)
        {
            return;
        }

        SetC_BankAccount_ID(cBankAccountId);
        //
        const string sql = "SELECT b.RoutingNo, ba.AccountNo "
                           + "FROM C_BankAccount ba"
                           + " INNER JOIN C_Bank b ON (ba.C_Bank_ID=b.C_Bank_ID) "
                           + "WHERE C_BankAccount_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [cBankAccountId], Get_TrxName());
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                SetRoutingNo(reader.IsDBNull(0) ? null : reader.GetString(0));
                SetAccountNo(reader.IsDBNull(1) ? null : reader.GetString(1));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }
    }

    /// <summary>
    /// Set Account Address.
    /// </summary>
    /// <param name="name">Name.</param>
    /// <param name="street">Street.</param>
    /// <param name="city">City.</param>
    /// <param name="state">State.</param>
    /// <param name="zip">Zip.</param>
    /// <param name="country">Country.</param>
    public void SetAccountAddress(string? name, string? street,
        string? city, string? state, string? zip, string? country)
    {
        A_Name = name;
        A_Street = street;
        A_City = city;
        A_State = state;
        A_Zip = zip;
        A_Country = country;
    }

    /// <summary>
    /// Process Payment.
    /// </summary>
    /// <returns>True if approved.</returns>
    /// <remarks>
    /// Java creates a <c>PaymentProcessor</c> for the resolved <c>MPaymentProcessor</c> row. Neither class is ported, so
    /// the port takes the same path Java takes when no processor model is found: warn, set
    /// "No Payment Processor Model" and return <see langword="false"/> (every call site behaves identically because
    /// Java would fail at the same lookup until a processor row for the client exists).
    /// </remarks>
    public bool ProcessOnline()
    {
        Log.Info("Amt=" + PayAmt);
        //
        IsOnline = "Y";
        SetErrorMessage(null);
        //	prevent charging twice
        if (IsApproved == "Y")
        {
            Log.Info("Already processed - " + R_Result + " - " + R_RespMsg);
            SetErrorMessage("Payment already Processed");
            return true;
        }

        //	GAP: setPaymentProcessor() (MPaymentProcessor.find/PaymentProcessor.create) is not ported.
        Log.Log(LogLevel.Warning, "No Payment Processor Model");
        SetErrorMessage("No Payment Processor Model");
        return false;
    }

    /// <summary>
    /// Process Online Payment.
    /// Implements ProcessCall after the standard constructor.
    /// Called when pressing the Process_Online button in C_Payment.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process Info.</param>
    /// <param name="trx">Transaction.</param>
    /// <returns>True if the next process should be performed.</returns>
    public bool StartProcess(IDictionary<string, object?> ctx, ProcessInfo pi, Trx trx)
    {
        Log.Info("startProcess - " + pi.GetRecord_ID());
        var retValue = false;
        //
        if (pi.GetRecord_ID() != GetID())
        {
            Log.Log(LogLevel.Severe, "startProcess - Not same Payment - " + pi.GetRecord_ID());
            return false;
        }

        //  Process it
        retValue = ProcessOnline();
        Save();
        return retValue; //  Payment processed
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>Whether the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        // @Trifon - CashPayments
        //	Java comments out the cash-book branch (MSysConfig CASH_AS_PAYMENT); the bank-account validation is kept.
        if (C_BankAccount_ID <= 0)
        {
            m_errorMessage = Msg.ParseTranslation(GetCtx(), "@Mandatory@: @C_BankAccount_ID@");
            Log.SaveError("Error", m_errorMessage);
            return false;
        }
        // end @Trifon - CashPayments

        //	We have a charge
        if (C_Charge_ID != 0)
        {
            if (newRecord || Is_ValueChanged(COLUMNNAME_C_Charge_ID))
            {
                C_Order_ID = 0;
                C_Invoice_ID = 0;
                SetWriteOffAmt(0m); //	Env.ZERO
                SetDiscountAmt(0m); //	Env.ZERO
                IsOverUnderPayment = "N";
                SetOverUnderAmt(0m); //	Env.ZERO
                IsPrepayment = "N";
                IsUnidentifiedPayment = "N";
            }
        }
        //	We need a BPartner
        else if (C_BPartner_ID == 0 && !IsCashTrx())
        {
            if (C_Invoice_ID != 0)
            {
                //	Nothing to do
            }
            else if (C_Order_ID != 0)
            {
                //	Nothing to do
            }
            else
            {
                m_errorMessage = Msg.ParseTranslation(GetCtx(), "@NotFound@: @C_BPartner_ID@");
                Log.SaveError("Error", m_errorMessage);
                return false;
            }
        }

        //	Prepayment: No charge and order or project (not as acct dimension)
        if (newRecord
            || Is_ValueChanged(COLUMNNAME_C_Charge_ID) || Is_ValueChanged(COLUMNNAME_C_Invoice_ID)
            || Is_ValueChanged(COLUMNNAME_C_Order_ID) || Is_ValueChanged(COLUMNNAME_C_Project_ID))
        {
            IsPrepayment = (C_Charge_ID == 0
                            && C_BPartner_ID != 0
                            && (C_Order_ID != 0
                                || (C_Project_ID != 0 && C_Invoice_ID == 0)))
                ? "Y"
                : "N";
        }

        if (IsPrepayment == "Y")
        {
            if (newRecord
                || Is_ValueChanged(COLUMNNAME_C_Order_ID) || Is_ValueChanged(COLUMNNAME_C_Project_ID))
            {
                SetWriteOffAmt(0m); //	Env.ZERO
                SetDiscountAmt(0m); //	Env.ZERO
                IsOverUnderPayment = "N";
                SetOverUnderAmt(0m); //	Env.ZERO
                IsUnidentifiedPayment = "N";
            }
        }

        //	Document Type/Receipt
        if (C_DocType_ID == 0)
        {
            SetC_DocType_ID();
        }
        else
        {
            var dt = MDocType.Get(GetCtx(), C_DocType_ID);
            IsReceipt = dt.IsSOTrx == "Y" ? "Y" : "N";
        }

        SetDocumentNo();
        //
        if (DateAcct is null)
        {
            DateAcct = DateTrx;
        }

        //
        if (IsOverUnderPayment != "Y")
        {
            SetOverUnderAmt(0m); //	Env.ZERO
        }

        //	Organization
        if ((newRecord || Is_ValueChanged(COLUMNNAME_C_BankAccount_ID))
            && C_Charge_ID == 0) //	allow different org for charge
        {
            //	MBankAccount is not ported; the same C_BankAccount row is loaded with the generated class.
            var ba = new X_C_BankAccount(GetCtx(), C_BankAccount_ID, Get_TrxName());
            if (ba.AD_Org_ID != 0)
            {
                SetAD_Org_ID(ba.AD_Org_ID);
            }
        }

        // [ adempiere-Bugs-1885417 ] Validate BP on Payment Prepare or BeforeSave
        // there is bp and (invoice or order)
        if (C_BPartner_ID != 0 && (C_Invoice_ID != 0 || C_Order_ID != 0))
        {
            if (C_Invoice_ID != 0)
            {
                var inv = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
                if (inv.C_BPartner_ID != C_BPartner_ID)
                {
                    m_errorMessage = Msg.ParseTranslation(GetCtx(), "BP different from BP Invoice");
                    Log.SaveError("Error", m_errorMessage);
                    return false;
                }
            }

            if (C_Order_ID != 0)
            {
                var ord = new MOrder(GetCtx(), C_Order_ID, Get_TrxName());
                if (ord.C_BPartner_ID != C_BPartner_ID)
                {
                    m_errorMessage = Msg.ParseTranslation(GetCtx(), "BP different from BP Order");
                    Log.SaveError("Error", m_errorMessage);
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Get Allocated Amt in Payment Currency.</summary>
    /// <returns>Amount or <see langword="null"/>.</returns>
    public decimal? GetAllocatedAmt()
    {
        decimal? retValue = null;
        if (C_Charge_ID != 0)
        {
            return PayAmt;
        }

        //
        const string sql = "SELECT SUM(currencyConvert(al.Amount,"
                           + "ah.C_Currency_ID, p.C_Currency_ID,ah.DateTrx,p.C_ConversionType_ID, al.AD_Client_ID,al.AD_Org_ID)) "
                           + "FROM C_AllocationLine al"
                           + " INNER JOIN C_AllocationHdr ah ON (al.C_AllocationHdr_ID=ah.C_AllocationHdr_ID) "
                           + " INNER JOIN C_Payment p ON (al.C_Payment_ID=p.C_Payment_ID) "
                           + "WHERE al.C_Payment_ID=?"
                           + " AND ah.IsActive='Y'  AND ah.DocStatus IN ('CO','CL') AND al.IsActive='Y'";
        //	+ " AND al.C_Invoice_ID IS NOT NULL";
        try
        {
            using var statement = DB.PrepareStatement(sql, [C_Payment_ID], Get_TrxName());
            using var reader = statement.ExecuteReader();
            if (reader.Read() && !reader.IsDBNull(0))
            {
                retValue = reader.GetDecimal(0);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "getAllocatedAmt", e);
        }

        //	? ROUND(NVL(v_AllocatedAmt,0), 2);
        if (retValue is null)
        {
            retValue = 0m; //	BigDecimal.ZERO
        }

        return retValue;
    }

    /// <summary>Test Allocation (and set allocated flag).</summary>
    /// <returns>True if updated.</returns>
    public bool TestAllocation()
    {
        //	Cash Trx always allocated!!! WHY??? (Java keeps the block commented out - see @Trifon - CashPayments)
        //
        var alloc = GetAllocatedAmt() ?? 0m; //	Env.ZERO
        var total = PayAmt ?? 0m;
        if (IsReceipt != "Y")
        {
            total = -total;
        }

        var test = total == alloc;
        var change = test != (IsAllocated == "Y");
        if (change)
        {
            IsAllocated = test ? "Y" : "N";
        }

        Log.Fine("Allocated=" + test
                 + " (" + alloc + "=" + total + ")");
        return change;
    }

    /// <summary>Set Allocated Flag for payments.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBPartnerId">If 0 all.</param>
    /// <param name="trxName">Transaction.</param>
    public static void SetIsAllocated(IDictionary<string, object?> ctx, int cBPartnerId, string? trxName)
    {
        var counter = 0;
        var sql = "SELECT * FROM C_Payment "
                  + "WHERE IsAllocated='N' AND DocStatus IN ('CO','CL')";
        object?[]? parameters;
        if (cBPartnerId > 1)
        {
            sql += " AND C_BPartner_ID=?";
            parameters = [cBPartnerId];
        }
        else
        {
            sql += " AND AD_Client_ID=" + Env.GetAD_Client_ID(ctx);
            parameters = null;
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var pay = new MPayment(ctx, reader, trxName);
                if (pay.TestAllocation())
                {
                    if (pay.Save())
                    {
                        counter++;
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Config("#" + counter);
    }

    /// <summary>Set Error Message.</summary>
    /// <param name="errorMessage">Error message.</param>
    public void SetErrorMessage(string? errorMessage)
    {
        m_errorMessage = errorMessage;
    }

    /// <summary>Get Error Message.</summary>
    /// <returns>Error message.</returns>
    public string? GetErrorMessage()
    {
        return m_errorMessage;
    }

    /// <summary>Set Bank Account for Payment.</summary>
    /// <param name="cBankAccountId">Bank account id.</param>
    public void SetC_BankAccount_ID(int cBankAccountId)
    {
        if (cBankAccountId == 0)
        {
            //	GAP: setPaymentProcessor() (MPaymentProcessor/PaymentProcessor) is not ported.
            if (C_BankAccount_ID == 0)
            {
                throw new ArgumentException("Can't find Bank Account");
            }
        }
        else
        {
            C_BankAccount_ID = cBankAccountId;
        }
    }

    /// <summary>Credit Card Number.</summary>
    /// <param name="creditCardNumber">Credit Card Number.</param>
    public void SetCreditCardNumber(string? creditCardNumber)
    {
        CreditCardNumber = MPaymentValidate.CheckNumeric(creditCardNumber);
    }

    /// <summary>Verification Code.</summary>
    /// <param name="newCreditCardVv">CC verification.</param>
    public void SetCreditCardVV(string? newCreditCardVv)
    {
        CreditCardVV = MPaymentValidate.CheckNumeric(newCreditCardVv);
    }

    /// <summary>Two Digit CreditCard MM.</summary>
    /// <param name="creditCardExpMm">Exp month.</param>
    public void SetCreditCardExpMM(int creditCardExpMm)
    {
        if (creditCardExpMm < 1 || creditCardExpMm > 12)
        {
            //	Java ignores invalid months
        }
        else
        {
            CreditCardExpMM = creditCardExpMm;
        }
    }

    /// <summary>Two digit CreditCard YY (til 2020).</summary>
    /// <param name="newCreditCardExpYy">2 or 4 digit year.</param>
    public void SetCreditCardExpYY(int newCreditCardExpYy)
    {
        var creditCardExpYy = newCreditCardExpYy;
        if (newCreditCardExpYy > 1999)
        {
            creditCardExpYy = newCreditCardExpYy - 2000;
        }

        CreditCardExpYY = creditCardExpYy;
    }

    /// <summary>CreditCard Exp MMYY.</summary>
    /// <param name="mmyy">Exp in form of mmyy.</param>
    /// <returns>True if valid.</returns>
    public bool SetCreditCardExp(string? mmyy)
    {
        if (MPaymentValidate.ValidateCreditCardExp(mmyy).Length != 0)
        {
            return false;
        }

        //
        var exp = MPaymentValidate.CheckNumeric(mmyy);
        var mmStr = exp.Substring(0, 2);
        var yyStr = exp.Substring(2, 4);
        SetCreditCardExpMM(int.Parse(mmStr, CultureInfo.InvariantCulture));
        SetCreditCardExpYY(int.Parse(yyStr, CultureInfo.InvariantCulture));
        return true;
    }

    /// <summary>CreditCard Exp MMYY.</summary>
    /// <param name="delimiter">/ - or null.</param>
    /// <returns>Exp.</returns>
    public string GetCreditCardExp(string? delimiter)
    {
        var mm = CreditCardExpMM.ToString(CultureInfo.InvariantCulture);
        var yy = CreditCardExpYY.ToString(CultureInfo.InvariantCulture);

        var retValue = new StringBuilder();
        if (mm.Length == 1)
        {
            retValue.Append('0');
        }

        retValue.Append(mm);
        //
        if (delimiter is not null)
        {
            retValue.Append(delimiter);
        }

        //
        if (yy.Length == 1)
        {
            retValue.Append('0');
        }

        retValue.Append(yy);
        //
        return retValue.ToString();
    }

    /// <summary>MICR.</summary>
    /// <param name="micr">MICR.</param>
    public void SetMicr(string? micr)
    {
        Micr = MPaymentValidate.CheckNumeric(micr);
    }

    /// <summary>Routing No.</summary>
    /// <param name="routingNo">Routing No.</param>
    public void SetRoutingNo(string? routingNo)
    {
        // Java: super.setRoutingNo (MPaymentValidate.checkNumeric(RoutingNo)); is commented out.
        RoutingNo = routingNo;
    }

    /// <summary>Bank Account No.</summary>
    /// <param name="accountNo">Account No.</param>
    public void SetAccountNo(string? accountNo)
    {
        AccountNo = MPaymentValidate.CheckNumeric(accountNo);
    }

    /// <summary>Check No.</summary>
    /// <param name="checkNo">Check No.</param>
    public void SetCheckNo(string? checkNo)
    {
        CheckNo = MPaymentValidate.CheckNumeric(checkNo);
    }

    /// <summary>
    /// Set DocumentNo to Payment info.
    /// If there is an R_PnRef that is set automatically.
    /// </summary>
    private void SetDocumentNo()
    {
        //	Cash Transfer
        if ("X".Equals(TenderType))
        {
            return;
        }

        //	Current Document No
        var documentNo = DocumentNo;
        //	Existing reversal
        if (documentNo is not null
            && documentNo.IndexOf(REVERSE_INDICATOR, StringComparison.Ordinal) >= 0)
        {
            return;
        }

        //	If external number exists - enforce it
        var rPnRef = R_PnRef;
        if (!global::Compiere.Util.Util.IsEmpty(rPnRef))
        {
            if (!string.Equals(rPnRef, documentNo, StringComparison.Ordinal))
            {
                DocumentNo = rPnRef;
            }

            return;
        }

        documentNo = "";
        // globalqss - read configuration to assign credit card or check number number for Payments
        //	Credit Card
        if (TENDERTYPE_CreditCard.Equals(TenderType))
        {
            if (MSysConfig.GetBooleanValue("PAYMENT_OVERWRITE_DOCUMENTNO_WITH_CREDIT_CARD", true, GetAD_Client_ID()))
            {
                documentNo = CreditCardType
                             + " " + Obscure(CreditCardNumber)
                             + " " + CreditCardExpMM
                             + "/" + CreditCardExpYY;
            }
        }
        //	Own Check No
        else if (TENDERTYPE_Check.Equals(TenderType)
                 && IsReceipt != "Y"
                 && !global::Compiere.Util.Util.IsEmpty(CheckNo))
        {
            if (MSysConfig.GetBooleanValue("PAYMENT_OVERWRITE_DOCUMENTNO_WITH_CHECK_ON_PAYMENT", true, GetAD_Client_ID()))
            {
                documentNo = CheckNo;
            }
        }
        //	Customer Check: Routing: Account #Check
        else if (TENDERTYPE_Check.Equals(TenderType)
                 && IsReceipt == "Y")
        {
            if (MSysConfig.GetBooleanValue("PAYMENT_OVERWRITE_DOCUMENTNO_WITH_CHECK_ON_RECEIPT", true, GetAD_Client_ID()))
            {
                if (RoutingNo is not null)
                {
                    documentNo = RoutingNo + ": ";
                }

                if (AccountNo is not null)
                {
                    documentNo += AccountNo;
                }

                if (CheckNo is not null)
                {
                    if (documentNo.Length > 0)
                    {
                        documentNo += " ";
                    }

                    documentNo += "#" + CheckNo;
                }
            }
        }

        //	Set Document No
        documentNo = documentNo?.Trim() ?? "";
        if (documentNo.Length > 0)
        {
            DocumentNo = documentNo;
        }
    }

    /// <summary>Set Reference No (and Document No).</summary>
    /// <param name="rPnRef">Reference.</param>
    public void SetR_PnRef(string? rPnRef)
    {
        Set_ValueNoCheck(COLUMNNAME_R_PnRef, rPnRef);
        if (rPnRef is not null)
        {
            DocumentNo = rPnRef;
        }
    }

    //	---------------

    /// <summary>Set Payment Amount.</summary>
    /// <param name="payAmt">Pay Amt.</param>
    public void SetPayAmt(decimal? payAmt)
    {
        PayAmt = payAmt ?? 0m; //	Env.ZERO
    }

    /// <summary>Set Payment Amount.</summary>
    /// <param name="cCurrencyId">Currency.</param>
    /// <param name="payAmt">Amount.</param>
    public void SetAmount(int cCurrencyId, decimal? payAmt)
    {
        if (cCurrencyId == 0)
        {
            //	Java: MClient.get(getCtx()).getC_Currency_ID(); the ported MClient has no currency member.
            cCurrencyId = MClientInfo.Get(GetCtx()).GetC_Currency_ID();
        }

        C_Currency_ID = cCurrencyId;
        SetPayAmt(payAmt);
    }

    /// <summary>Discount Amt.</summary>
    /// <param name="discountAmt">Discount.</param>
    public void SetDiscountAmt(decimal? discountAmt)
    {
        DiscountAmt = discountAmt ?? 0m; //	Env.ZERO
    }

    /// <summary>WriteOff Amt.</summary>
    /// <param name="writeOffAmt">WriteOff.</param>
    public void SetWriteOffAmt(decimal? writeOffAmt)
    {
        WriteOffAmt = writeOffAmt ?? 0m; //	Env.ZERO
    }

    /// <summary>OverUnder Amt.</summary>
    /// <param name="overUnderAmt">OverUnder.</param>
    public void SetOverUnderAmt(decimal? overUnderAmt)
    {
        OverUnderAmt = overUnderAmt ?? 0m; //	Env.ZERO
        IsOverUnderPayment = (OverUnderAmt ?? 0m) != 0m ? "Y" : "N"; //	compareTo(Env.ZERO) != 0
    }

    /// <summary>Tax Amt.</summary>
    /// <param name="taxAmt">Tax.</param>
    public void SetTaxAmt(decimal? taxAmt)
    {
        TaxAmt = taxAmt ?? 0m; //	Env.ZERO
    }

    /// <summary>Set Doc Type bases on IsReceipt.</summary>
    private void SetC_DocType_ID()
    {
        SetC_DocType_ID(IsReceipt == "Y");
    }

    /// <summary>Set Doc Type.</summary>
    /// <param name="isReceipt">Is receipt.</param>
    public void SetC_DocType_ID(bool isReceipt)
    {
        IsReceipt = isReceipt ? "Y" : "N";
        const string sql = "SELECT C_DocType_ID FROM C_DocType WHERE IsActive='Y' AND AD_Client_ID=? AND DocBaseType=? ORDER BY IsDefault DESC";
        try
        {
            using var statement = DB.PrepareStatement(sql,
                [GetAD_Client_ID(), isReceipt ? MDocType.DOCBASETYPE_ARReceipt : MDocType.DOCBASETYPE_APPayment],
                Get_TrxName());
            using var reader = statement.ExecuteReader();
            if (reader.Read() && !reader.IsDBNull(0))
            {
                C_DocType_ID = reader.GetInt32(0);
            }
            else
            {
                Log.Warning("setDocType - NOT found - isReceipt=" + isReceipt);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }
    }

    /// <summary>Set Document Type.</summary>
    /// <param name="cDocTypeId">Doc type.</param>
    public void SetC_DocType_ID(int cDocTypeId)
    {
        //	if (getDocumentNo() != null && getC_DocType_ID() != C_DocType_ID)
        //		setDocumentNo(null);
        C_DocType_ID = cDocTypeId;
    }

    /// <summary>
    /// Verify Payment Allocate is ignored (must not exists) if the payment header has charge/invoice/order.
    /// </summary>
    /// <param name="pAllocs">Payment allocations.</param>
    /// <returns>True if ok.</returns>
    private bool VerifyPaymentAllocateVsHeader(MPaymentAllocate[] pAllocs)
    {
        if (pAllocs.Length > 0)
        {
            if (C_Charge_ID > 0 || C_Invoice_ID > 0 || C_Order_ID > 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Verify Payment Allocate Sum must be equal to the Payment Amount.</summary>
    /// <param name="pAllocs">Payment allocations.</param>
    /// <returns>True if ok.</returns>
    private bool VerifyPaymentAllocateSum(MPaymentAllocate[] pAllocs)
    {
        var sumPaymentAllocates = 0m; //	Env.ZERO
        if (pAllocs.Length > 0)
        {
            foreach (var pAlloc in pAllocs)
            {
                sumPaymentAllocates += pAlloc.Amount ?? 0m;
            }

            if ((PayAmt ?? 0m) != sumPaymentAllocates)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Get ISO Code of Currency.</summary>
    /// <returns>Currency ISO.</returns>
    public string? GetCurrencyISO()
    {
        return MCurrency.GetISO_Code(GetCtx(), C_Currency_ID);
    }

    /// <summary>Get Document Status.</summary>
    /// <returns>Document Status Clear Text.</returns>
    public string GetDocStatusName()
    {
        return MRefList.GetListName(GetCtx(), 131, DocStatus);
    }

    /// <summary>Get Name of Credit Card.</summary>
    /// <returns>Name.</returns>
    public string GetCreditCardName()
    {
        return GetCreditCardName(CreditCardType);
    }

    /// <summary>Get Name of Credit Card.</summary>
    /// <param name="creditCardType">Credit card type.</param>
    /// <returns>Name.</returns>
    public string GetCreditCardName(string? creditCardType)
    {
        if (creditCardType is null)
        {
            return "--";
        }

        if (CREDITCARDTYPE_MasterCard.Equals(creditCardType))
        {
            return "MasterCard";
        }

        if (CREDITCARDTYPE_Visa.Equals(creditCardType))
        {
            return "Visa";
        }

        if (CREDITCARDTYPE_Amex.Equals(creditCardType))
        {
            return "Amex";
        }

        if (CREDITCARDTYPE_ATM.Equals(creditCardType))
        {
            return "ATM";
        }

        if (CREDITCARDTYPE_Diners.Equals(creditCardType))
        {
            return "Diners";
        }

        if (CREDITCARDTYPE_Discover.Equals(creditCardType))
        {
            return "Discover";
        }

        if (CREDITCARDTYPE_PurchaseCard.Equals(creditCardType))
        {
            return "PurchaseCard";
        }

        return "?" + creditCardType + "?";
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

    /// <summary>Get Pay Amt.</summary>
    /// <param name="absolute">If true the absolute amount (i.e. negative if payment).</param>
    /// <returns>Amount.</returns>
    public decimal? GetPayAmt(bool absolute)
    {
        if (IsReceipt == "Y")
        {
            return PayAmt;
        }

        return -(PayAmt ?? 0m);
    }

    /// <summary>Prepare Document.</summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        Log.Info(ToString());
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	GAP: MPaySelectionCheck.deleteGeneratedDraft(getCtx(), getC_Payment_ID(), get_TrxName()) is not ported
        //	(MPaySelectionCheck is not on disk).

        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), DateAcct,
                IsReceipt == "Y" ? MDocType.DOCBASETYPE_ARReceipt : MDocType.DOCBASETYPE_APPayment, AD_Org_ID))
        {
            m_processMessage = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Unsuccessful Online Payment
        if (IsOnline == "Y" && IsApproved != "Y")
        {
            m_processMessage = R_Result is not null ? "@OnlinePaymentFailed@" : "@PaymentNotProcessed@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Waiting Payment - Need to create Invoice & Shipment
        if (C_Order_ID != 0 && C_Invoice_ID == 0)
        { //	see WebOrder.process
            var order = new MOrder(GetCtx(), C_Order_ID, Get_TrxName());
            if (DocActionInterface.STATUS_WaitingPayment.Equals(order.DocStatus))
            {
                order.C_Payment_ID = C_Payment_ID;
                order.setDocAction(DocActionInterface.ACTION_WaitComplete);
                order.Set_TrxName(Get_TrxName());
                //	Java: order.processIt(X_C_Order.DOCACTION_WaitComplete); the ported MOrder has no processIt (see its
                //	remarks) - WaitComplete runs the complete action, which is what completes the waiting order.
                order.completeIt();
                m_processMessage = order.getProcessMsg();
                order.SaveEx(Get_TrxName());
                //	Set Invoice
                //	Java: MInvoice[] invoices = order.getInvoices(); getInvoices is not ported on MOrder.
                var invoiceIds = GetOrderInvoiceIds(C_Order_ID);
                if (invoiceIds.Count > 0) //	get last invoice
                {
                    C_Invoice_ID = invoiceIds[^1];
                }

                //
                if (C_Invoice_ID == 0)
                {
                    m_processMessage = "@NotFound@ @C_Invoice_ID@";
                    return DocActionInterface.STATUS_Invalid;
                }
            } //	WaitingPayment
        }

        var pAllocs = MPaymentAllocate.Get(this);

        //	Payment Allocate is ignored if charge/invoice/order exists in header
        if (!VerifyPaymentAllocateVsHeader(pAllocs))
        {
            m_processMessage = "@PaymentAllocateIgnored@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Payment Amount must be equal to sum of Allocate amounts
        if (!VerifyPaymentAllocateSum(pAllocs))
        {
            m_processMessage = "@PaymentAllocateSumInconsistent@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Do not pay when Credit Stop/Hold
        if (IsReceipt != "Y")
        {
            var bp = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
            if (MBPartner.SOCREDITSTATUS_CreditStop.Equals(bp.SOCreditStatus))
            {
                m_processMessage = "@BPartnerCreditStop@ - @TotalOpenBalance@="
                                   + bp.TotalOpenBalance
                                   + ", @SO_CreditLimit@=" + bp.SO_CreditLimit;
                return DocActionInterface.STATUS_Invalid;
            }

            if (MBPartner.SOCREDITSTATUS_CreditHold.Equals(bp.SOCreditStatus))
            {
                m_processMessage = "@BPartnerCreditHold@ - @TotalOpenBalance@="
                                   + bp.TotalOpenBalance
                                   + ", @SO_CreditLimit@=" + bp.SO_CreditLimit;
                return DocActionInterface.STATUS_Invalid;
            }
        }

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

}

// The generated X_C_Payment exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.


/// <summary>
/// Payment model - document processing part.
/// Second half of the port of <c>org.compiere.model.MPayment</c> (2,663 lines); the data-access and validation half is
/// in <c>MPayment.cs</c>. See the remarks of that file for the substitution and gap overview.
/// </summary>
/// <remarks>
/// This part carries Java's DocAction implementation (<c>processIt</c> is in the first file), the allocation creation,
/// the reversal/void/counter-document logic and the small accessors. The same documented gaps apply:
/// the online payment processor stack, the payment-selection model, <c>MBankStatement</c>/<c>MBankAccount</c>,
/// <c>MBPBankAccount</c>, the posting engine (<c>acct.Doc</c>) and <c>DB.getDocumentNo</c> are not ported.
/// </remarks>
public sealed partial class MPayment
{
    /// <summary>Reversal Flag.</summary>
    private bool m_isReversal;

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

        Log.Info(ToString());

        //	Charge Handling
        if (C_Charge_ID != 0)
        {
            IsAllocated = "Y";
        }
        else
        {
            AllocateIt(); //	Create Allocation Records
            TestAllocation();
        }

        //	Project update
        if (C_Project_ID != 0)
        {
            //	MProject project = new MProject(getCtx(), getC_Project_ID()); - MProject is not ported and the Java
            //	body is empty.
        }

        //	Update BP for Prepayments
        if (C_BPartner_ID != 0 && C_Invoice_ID == 0 && C_Charge_ID == 0 && MPaymentAllocate.Get(this).Length == 0)
        {
            var bp = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
            //	Update total balance to include this payment
            var payAmt = MConversionRate.ConvertBase(GetCtx(), PayAmt,
                C_Currency_ID, DateAcct, C_ConversionType_ID, GetAD_Client_ID(), AD_Org_ID);
            if (payAmt is null)
            {
                m_processMessage = "Could not convert C_Currency_ID=" + C_Currency_ID
                                   + " to base C_Currency_ID=" + MClientInfo.Get(Env.GetCtx()).GetC_Currency_ID();
                return DocActionInterface.STATUS_Invalid;
            }

            //	Total Balance
            var newBalance = bp.GetTotalOpenBalance(false) ?? 0m; //	Env.ZERO
            if (IsReceipt == "Y")
            {
                newBalance -= payAmt ?? 0m;
            }
            else
            {
                newBalance += payAmt ?? 0m;
            }

            bp.SetTotalOpenBalance(newBalance);
            bp.SetSOCreditStatus();
            bp.SaveEx();
        }

        //	Counter Doc
        var counter = CreateCounterDoc();
        if (counter is not null)
        {
            m_processMessage += " @CounterDoc@: @C_Payment_ID@=" + counter.DocumentNo;
        }

        // @Trifon - CashPayments
        if (IsCashTrx() && C_POS_ID == 0)
        {
            // Create Cash Book entry - check that the bank is a cash bank
            //	MBankAccount is not ported; the same C_BankAccount row is loaded with the generated class.
            var bankAccount = new X_C_BankAccount(GetCtx(), C_BankAccount_ID, Get_TrxName());
            if (!BANKTYPE_CashJournal.Equals(GetBankType(bankAccount.C_Bank_ID)))
            {
                m_errorMessage = Msg.ParseTranslation(GetCtx(), "@Mandatory@: @C_CashBook_ID@");
                Log.SaveError("Error", m_errorMessage);
                m_processMessage = "@NoCashBook@";
                return DocActionInterface.STATUS_Invalid;
            }

            // Find or create a suitable bank statement which is or will become the Cash Journal of this day
            //	GAP: MBankStatement.addPayment(this) is not ported (MBankStatement is not on disk).
        }
        // End Trifon - CashPayments

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMessage = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        // Set the definite document number after completed (if needed)
        SetDefiniteDocumentNo();

        //
        Processed = "Y";
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Set the definite document number after completed.</summary>
    private void SetDefiniteDocumentNo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        if (dt.IsOverwriteDateOnComplete == "Y")
        {
            DateTrx = DateTime.Now;
        }

        if (dt.IsOverwriteSeqOnComplete == "Y")
        {
            var isOverwrite = !IsReversal() || (IsReversal() && dt.IsCopyDocNoOnReversal != "Y");
            if (isOverwrite)
            {
                // Gap: DB.getDocumentNo(C_DocType_ID, trxName, true, this) is not ported; Java assigns the document
                // number value here.
                Log.Warning("SetDefiniteDocumentNo - document number assignment is not ported");
            }
        }
    }

    /// <summary>Create Counter Document.</summary>
    /// <returns>Payment.</returns>
    private MPayment? CreateCounterDoc()
    {
        //	Is this a counter doc ?
        if (Ref_Payment_ID != 0)
        {
            return null;
        }

        //	Org Must be linked to BPartner
        var org = MOrg.Get(GetCtx(), AD_Org_ID);
        var counterC_BPartnerId = org.GetLinkedC_BPartner_ID(Get_TrxName());
        if (counterC_BPartnerId == 0)
        {
            return null;
        }

        //	Business Partner needs to be linked to Org
        var bp = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
        var counterAD_OrgId = bp.GetAD_OrgBP_ID_Int();
        if (counterAD_OrgId == 0)
        {
            return null;
        }

        var counterBP = new MBPartner(GetCtx(), counterC_BPartnerId, Get_TrxName());
        //	MOrgInfo counterOrgInfo = MOrgInfo.get(getCtx(), counterAD_Org_ID); - not used by Java either.
        Log.Info("Counter BP=" + counterBP.Name);

        //	Document Type
        var cDocTypeTargetId = 0;
        var counterDT = MDocTypeCounter.GetCounterDocType(GetCtx(), C_DocType_ID);
        if (counterDT is not null)
        {
            Log.Fine(counterDT.ToString());
            if (counterDT.IsCreateCounter != "Y" || counterDT.IsValid != "Y")
            {
                return null;
            }

            cDocTypeTargetId = counterDT.Counter_C_DocType_ID;
        }
        else //	indirect
        {
            cDocTypeTargetId = MDocTypeCounter.GetCounterDocType_ID(GetCtx(), C_DocType_ID);
            Log.Fine("Indirect C_DocTypeTarget_ID=" + cDocTypeTargetId);
            if (cDocTypeTargetId <= 0)
            {
                return null;
            }
        }

        //	Deep Copy
        var counter = new MPayment(GetCtx(), 0, Get_TrxName());
        counter.SetAD_Org_ID(counterAD_OrgId);
        counter.C_BPartner_ID = counterBP.C_BPartner_ID;
        counter.IsReceipt = IsReceipt != "Y" ? "Y" : "N";
        counter.SetC_DocType_ID(cDocTypeTargetId);
        counter.TrxType = TrxType;
        counter.TenderType = TenderType;
        //
        counter.SetPayAmt(PayAmt);
        counter.SetDiscountAmt(DiscountAmt);
        counter.SetTaxAmt(TaxAmt);
        counter.SetWriteOffAmt(WriteOffAmt);
        counter.IsOverUnderPayment = IsOverUnderPayment;
        counter.SetOverUnderAmt(OverUnderAmt);
        counter.C_Currency_ID = C_Currency_ID;
        counter.C_ConversionType_ID = C_ConversionType_ID;
        //
        counter.DateTrx = DateTrx;
        counter.DateAcct = DateAcct;
        counter.Ref_Payment_ID = C_Payment_ID;
        //
        const string sql = "SELECT C_BankAccount_ID FROM C_BankAccount "
                           + "WHERE C_Currency_ID=? AND AD_Org_ID IN (0,?) AND IsActive='Y' "
                           + "ORDER BY IsDefault DESC";
        var cBankAccountId = DB.GetSQLValue(Get_TrxName(), sql, C_Currency_ID, counterAD_OrgId);
        counter.SetC_BankAccount_ID(cBankAccountId);

        //	References
        counter.C_Activity_ID = C_Activity_ID;
        counter.C_Campaign_ID = C_Campaign_ID;
        counter.C_Project_ID = C_Project_ID;
        counter.User1_ID = User1_ID;
        counter.User2_ID = User2_ID;
        counter.User3_ID = User3_ID;
        counter.User4_ID = User4_ID;
        counter.SaveEx(Get_TrxName());
        Log.Fine(counter.ToString());
        SetRef_Payment_ID(counter.C_Payment_ID);

        //	Document Action
        if (counterDT is not null)
        {
            if (counterDT.DocAction is string counterDocAction)
            {
                counter.SetDocAction(counterDocAction);
                counter.ProcessIt(counterDocAction);
                counter.SaveEx(Get_TrxName());
            }
        }

        return counter;
    }

    /// <summary>
    /// Allocate It.
    /// Only call when there is NO allocation as it will create duplicates.
    /// If an invoice exists, it allocates that; otherwise it allocates Payment Selection.
    /// </summary>
    /// <returns>True if allocated.</returns>
    public bool AllocateIt()
    {
        //	Create invoice Allocation -	See also MCash.completeIt
        if (C_Invoice_ID != 0)
        {
            return AllocateInvoice();
        }

        //	FR [ 297 ]
        if (C_Order_ID != 0)
        {
            return false;
        }

        //	Invoices of a AP Payment Selection
        if (AllocatePaySelection())
        {
            return true;
        }

        //	Allocate to multiple Payments based on entry
        var pAllocs = MPaymentAllocate.Get(this);
        if (pAllocs.Length == 0)
        {
            return false;
        }

        var alloc = new MAllocationHdr(GetCtx(), false,
            DateTrx, C_Currency_ID,
            Msg.Translate(GetCtx(), "C_Payment_ID") + ": " + DocumentNo,
            Get_TrxName());
        alloc.Set_ValueOfColumn(X_C_AllocationHdr.COLUMNNAME_AD_Org_ID, AD_Org_ID);
        if (!alloc.Save())
        {
            Log.Severe("P.Allocations not created");
            return false;
        }

        //	Lines
        foreach (var pa in pAllocs)
        {
            MAllocationLine aLine;
            if (IsReceipt == "Y")
            {
                aLine = new MAllocationLine(alloc, pa.Amount,
                    pa.DiscountAmt, pa.WriteOffAmt, pa.OverUnderAmt);
            }
            else
            {
                aLine = new MAllocationLine(alloc, -(pa.Amount ?? 0m),
                    -(pa.DiscountAmt ?? 0m), -(pa.WriteOffAmt ?? 0m), -(pa.OverUnderAmt ?? 0m));
            }

            aLine.SetDocInfo(pa.GetC_BPartner_ID(), 0, pa.C_Invoice_ID);
            aLine.SetPaymentInfo(C_Payment_ID, 0);
            if (!aLine.Save(Get_TrxName()))
            {
                Log.Warning("P.Allocations - line not saved");
            }
            else
            {
                pa.C_AllocationLine_ID = aLine.C_AllocationLine_ID;
                pa.SaveEx();
            }
        }

        //	Should start WF
        alloc.ProcessIt(DocActionInterface.ACTION_Complete);
        m_processMessage = "@C_AllocationHdr_ID@: " + alloc.DocumentNo;
        return alloc.Save(Get_TrxName());
    }

    /// <summary>Allocate single AP/AR Invoice.</summary>
    /// <returns>True if allocated.</returns>
    private bool AllocateInvoice()
    {
        //	calculate actual allocation
        var allocationAmt = PayAmt ?? 0m; //	underpayment
        if ((OverUnderAmt ?? 0m) < 0m && (PayAmt ?? 0m) > 0m)
        {
            allocationAmt += OverUnderAmt ?? 0m; //	overpayment (negative)
        }

        var alloc = new MAllocationHdr(GetCtx(), false,
            DateTrx, C_Currency_ID,
            Msg.Translate(GetCtx(), "C_Payment_ID") + ": " + DocumentNo + " [1]", Get_TrxName());
        alloc.Set_ValueOfColumn(X_C_AllocationHdr.COLUMNNAME_AD_Org_ID, AD_Org_ID);
        alloc.DateAcct = DateAcct; // in case date acct is different from datetrx in payment
        alloc.SaveEx();
        MAllocationLine aLine;
        if (IsReceipt == "Y")
        {
            aLine = new MAllocationLine(alloc, allocationAmt,
                DiscountAmt, WriteOffAmt, OverUnderAmt);
        }
        else
        {
            aLine = new MAllocationLine(alloc, -allocationAmt,
                -(DiscountAmt ?? 0m), -(WriteOffAmt ?? 0m), -(OverUnderAmt ?? 0m));
        }

        aLine.SetDocInfo(C_BPartner_ID, 0, C_Invoice_ID);
        aLine.SetC_Payment_ID(C_Payment_ID);
        aLine.SaveEx(Get_TrxName());
        //	Should start WF
        alloc.ProcessIt(DocActionInterface.ACTION_Complete);
        alloc.SaveEx(Get_TrxName());
        m_processMessage = "@C_AllocationHdr_ID@: " + alloc.DocumentNo;

        //	Get Project from Invoice
        var cProjectId = DB.GetSQLValue(Get_TrxName(),
            "SELECT MAX(C_Project_ID) FROM C_Invoice WHERE C_Invoice_ID=?", C_Invoice_ID);
        if (cProjectId > 0 && C_Project_ID == 0)
        {
            C_Project_ID = cProjectId;
        }
        else if (cProjectId > 0 && C_Project_ID > 0 && cProjectId != C_Project_ID)
        {
            Log.Warning("Invoice C_Project_ID=" + cProjectId
                        + " <> Payment C_Project_ID=" + C_Project_ID);
        }

        return true;
    }

    /// <summary>Allocate Payment Selection.</summary>
    /// <returns>True if allocated.</returns>
    private bool AllocatePaySelection()
    {
        var alloc = new MAllocationHdr(GetCtx(), false,
            DateTrx, C_Currency_ID,
            Msg.Translate(GetCtx(), "C_Payment_ID") + ": " + DocumentNo + " [n]", Get_TrxName());
        alloc.Set_ValueOfColumn(X_C_AllocationHdr.COLUMNNAME_AD_Org_ID, AD_Org_ID);
        alloc.DateAcct = DateAcct; // in case date acct is different from datetrx in payment

        const string sql = "SELECT psc.C_BPartner_ID, psl.C_Invoice_ID, psl.IsSOTrx, " //	1..3
                           + " psl.PayAmt, psl.DiscountAmt, psl.DifferenceAmt, psl.OpenAmt "
                           + "FROM C_PaySelectionLine psl"
                           + " INNER JOIN C_PaySelectionCheck psc ON (psl.C_PaySelectionCheck_ID=psc.C_PaySelectionCheck_ID) "
                           //	Validate if have invoice
                           + "WHERE psc.C_Payment_ID=? AND psl.C_Invoice_ID IS NOT NULL";
        try
        {
            using var statement = DB.PrepareStatement(sql, [C_Payment_ID], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var cBPartnerId = reader.GetInt32(0);
                var cInvoiceId = reader.GetInt32(1);
                if (cBPartnerId == 0 && cInvoiceId == 0)
                {
                    continue;
                }

                var isSOTrx = !reader.IsDBNull(2) && "Y".Equals(reader.GetString(2));
                var payAmt = reader.IsDBNull(3) ? 0m : reader.GetDecimal(3);
                var discountAmt = reader.IsDBNull(4) ? 0m : reader.GetDecimal(4);
                var writeOffAmt = 0m; //	Env.ZERO
                var openAmt = reader.IsDBNull(6) ? 0m : reader.GetDecimal(6);
                var overUnderAmt = openAmt - payAmt
                                              - discountAmt - writeOffAmt;
                //
                if (alloc.GetID() == 0 && !alloc.Save(Get_TrxName()))
                {
                    Log.Log(LogLevel.Severe, "Could not create Allocation Hdr");
                    return false;
                }

                MAllocationLine aLine;
                if (isSOTrx)
                {
                    aLine = new MAllocationLine(alloc, payAmt,
                        discountAmt, writeOffAmt, overUnderAmt);
                }
                else
                {
                    aLine = new MAllocationLine(alloc, -payAmt,
                        -discountAmt, -writeOffAmt, -overUnderAmt);
                }

                aLine.SetDocInfo(cBPartnerId, 0, cInvoiceId);
                aLine.SetC_Payment_ID(C_Payment_ID);
                if (!aLine.Save(Get_TrxName()))
                {
                    Log.Log(LogLevel.Severe, "Could not create Allocation Line");
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "allocatePaySelection", e);
        }

        //	Should start WF
        var ok = true;
        if (alloc.GetID() == 0)
        {
            Log.Fine("No Allocation created - C_Payment_ID="
                     + C_Payment_ID);
            ok = false;
        }
        else
        {
            alloc.ProcessIt(DocActionInterface.ACTION_Complete);
            ok = alloc.Save(Get_TrxName());
            m_processMessage = "@C_AllocationHdr_ID@: " + alloc.DocumentNo;
        }

        return ok;
    }

    /// <summary>De-allocate Payment. Unlink Invoices and Orders and delete Allocations.</summary>
    /// <param name="isAccrual">Accrual reversal.</param>
    private void DeAllocate(bool isAccrual)
    {
        //	De-Allocate all
        var allocations = MAllocationHdr.GetOfPayment(GetCtx(), C_Payment_ID, Get_TrxName());
        Log.Fine("#" + allocations.Length);
        foreach (var allocationHdr in allocations)
        {
            if (!DocActionInterface.STATUS_Completed.Equals(allocationHdr.DocStatus))
            {
                continue;
            }

            allocationHdr.Set_TrxName(Get_TrxName());
            if (isAccrual)
            {
                allocationHdr.SetDocAction(DocActionInterface.ACTION_Reverse_Accrual);
                if (!allocationHdr.ProcessIt(DocActionInterface.ACTION_Reverse_Accrual))
                {
                    throw new AdempiereException(allocationHdr.GetProcessMsg());
                }
            }
            else
            {
                allocationHdr.SetDocAction(DocActionInterface.ACTION_Reverse_Correct);
                if (!allocationHdr.ProcessIt(DocActionInterface.ACTION_Reverse_Correct))
                {
                    throw new AdempiereException(allocationHdr.GetProcessMsg());
                }
            }

            allocationHdr.SaveEx();
        }

        // 	Unlink (in case allocation did not get it)
        if (C_Invoice_ID != 0)
        {
            //	Invoice
            var sql = "UPDATE C_Invoice "
                      + "SET C_Payment_ID = NULL, IsPaid='N' "
                      + "WHERE C_Invoice_ID=" + C_Invoice_ID
                      + " AND C_Payment_ID=" + C_Payment_ID;
            var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            if (no != 0)
            {
                Log.Fine("Unlink Invoice #" + no);
            }

            //	Order
            sql = "UPDATE C_Order o "
                  + "SET C_Payment_ID = NULL "
                  + "WHERE EXISTS (SELECT * FROM C_Invoice i "
                  + "WHERE o.C_Order_ID=i.C_Order_ID AND i.C_Invoice_ID=" + C_Invoice_ID + ")"
                  + " AND C_Payment_ID=" + C_Payment_ID;
            no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            if (no != 0)
            {
                Log.Fine("Unlink Order #" + no);
            }
        }

        //
        C_Invoice_ID = 0;
        IsAllocated = "N";
    }

    /// <summary>Void Document.</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        Log.Info(ToString());
        // Before Void
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMessage is not null)
        {
            return false;
        }

        if (DocActionInterface.STATUS_Closed.Equals(DocStatus)
            || DocActionInterface.STATUS_Reversed.Equals(DocStatus)
            || DocActionInterface.STATUS_Voided.Equals(DocStatus))
        {
            m_processMessage = "Document Closed: " + DocStatus;
            DocAction = DocActionInterface.ACTION_None;
            return false;
        }

        //	If on Bank Statement, don't void it - reverse it
        if (GetC_BankStatementLine_ID() > 0)
        {
            return ReverseCorrectIt();
        }

        //	Not Processed
        if (DocActionInterface.STATUS_Drafted.Equals(DocStatus)
            || DocActionInterface.STATUS_Invalid.Equals(DocStatus)
            || DocActionInterface.STATUS_InProgress.Equals(DocStatus)
            || DocActionInterface.STATUS_Approved.Equals(DocStatus)
            || DocActionInterface.STATUS_NotApproved.Equals(DocStatus))
        {
            // Before Void
            m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
            if (m_processMessage is not null)
            {
                return false;
            }

            if (!VoidOnlinePayment())
            {
                return false;
            }

            AddDescription(Msg.GetMsg(GetCtx(), "Voided") + " (" + PayAmt + ")");
            SetPayAmt(0m); //	Env.ZERO
            SetDiscountAmt(0m); //	Env.ZERO
            SetWriteOffAmt(0m); //	Env.ZERO
            SetOverUnderAmt(0m); //	Env.ZERO
            IsAllocated = "N";
            //	Unlink & De-Allocate
            DeAllocate(false);
        }
        else
        {
            var isAccrual = false;
            try
            {
                MPeriod.TestPeriodOpen(GetCtx(), DateAcct, C_DocType_ID, AD_Org_ID);
            }
            catch (AdempiereException e) when (e.Message is not null
                                              && e.Message.StartsWith("@PeriodClosed@", StringComparison.Ordinal))
            {
                //	Java catches PeriodClosedException; the ported MPeriod throws AdempiereException with the same marker.
                isAccrual = true;
            }

            if (isAccrual)
            {
                return ReverseAccrualIt();
            }

            return ReverseCorrectIt();
        }

        //
        // After Void
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMessage is not null)
        {
            return false;
        }

        Processed = "Y";
        DocAction = DocActionInterface.ACTION_None;
        return true;
    }

    /// <summary>Close Document.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        Log.Info(ToString());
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

    /// <summary>Reverse It.</summary>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <returns>The reversal payment, or <see langword="null"/>.</returns>
    public PO? ReverseIt(bool isAccrual)
    {
        if (!VoidOnlinePayment())
        {
            return null;
        }

        //	Java's Optional.of(Env.getContextAsDate(...)).orElseGet(() -> currentDate) fallback cannot be reached here.
        var loginDate = GetContextAsDate(GetCtx(), "#Date");
        var reversalDate = isAccrual ? loginDate : DateAcct;
        MPeriod.TestPeriodOpen(GetCtx(), reversalDate, C_DocType_ID, AD_Org_ID);

        //	Auto Reconcile if not on Bank Statement
        var reconciled = GetC_BankStatementLine_ID() > 0; //AZ Goodwill

        //	Create Reversal
        var reversal = new MPayment(GetCtx(), 0, Get_TrxName());
        //	Java: copyValues(this, reversal); the ported PO.CopyValues does not copy client/org, so they are set afterwards
        //	like Java's overload does.
        PO.CopyValues(this, reversal);
        reversal.SetReversal(true);
        reversal.SetClientOrg(this);
        reversal.C_Invoice_ID = 0;
        reversal.DateAcct = reversalDate;
        //
        reversal.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
        //	Set Document No from flag
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        if (docType.IsCopyDocNoOnReversal == "Y")
        {
            reversal.DocumentNo = DocumentNo + Msg.GetMsg(GetCtx(), "^");
        }

        reversal.DocStatus = DocActionInterface.STATUS_Drafted;
        reversal.DocAction = DocActionInterface.ACTION_Complete;
        //
        reversal.SetPayAmt(-(PayAmt ?? 0m));
        reversal.SetDiscountAmt(-(DiscountAmt ?? 0m));
        reversal.SetWriteOffAmt(-(WriteOffAmt ?? 0m));
        reversal.SetOverUnderAmt(-(OverUnderAmt ?? 0m));
        //
        reversal.IsAllocated = "Y";
        reversal.IsReconciled = !reconciled ? "Y" : "N"; //	to put on bank statement
        reversal.IsOnline = "N";
        reversal.SetIsApproved(true);
        reversal.SetR_PnRef(null);
        reversal.SetR_Result(null);
        reversal.SetR_RespMsg(null);
        reversal.SetR_AuthCode(null);
        reversal.SetR_Info(null);
        reversal.Processing = "N";
        reversal.OProcessing = "N";
        reversal.Processed = "N";
        reversal.Posted = "N";
        reversal.Description = Description;
        reversal.AddDescription("{->" + DocumentNo + ")");
        //FR [ 1948157  ]
        reversal.Reversal_ID = C_Payment_ID;
        reversal.SaveEx(Get_TrxName());
        //	Post Reversal
        if (!reversal.ProcessIt(DocActionInterface.ACTION_Complete))
        {
            m_processMessage = "@Error@ " + reversal.GetProcessMsg();
            return null;
        }

        reversal.CloseIt();
        reversal.DocStatus = DocActionInterface.STATUS_Reversed;
        reversal.DocAction = DocActionInterface.ACTION_None;
        reversal.SaveEx(Get_TrxName());

        //	Unlink & De-Allocate
        DeAllocate(isAccrual);
        if (!reconciled)
        {
            IsReconciled = "Y";
        }

        IsAllocated = "Y"; //	the allocation below is overwritten
        //	Set Status
        AddDescription("(" + reversal.DocumentNo + "<-)");
        DocStatus = DocActionInterface.STATUS_Reversed;
        DocAction = DocActionInterface.ACTION_None;
        Processed = "Y";
        //FR [ 1948157  ]
        Reversal_ID = reversal.C_Payment_ID;

        //	Create automatic Allocation
        var allocationHdr = new MAllocationHdr(GetCtx(), false, DateTrx, C_Currency_ID,
            Msg.Translate(GetCtx(), "C_Payment_ID") + ": " + reversal.DocumentNo, Get_TrxName());
        allocationHdr.Set_ValueOfColumn(X_C_AllocationHdr.COLUMNNAME_AD_Org_ID, AD_Org_ID);
        allocationHdr.DateAcct = reversalDate;
        allocationHdr.SaveEx(Get_TrxName());

        //	Original Allocation
        var allocationLine = new MAllocationLine(allocationHdr, GetPayAmt(true), 0m, 0m, 0m); //	Env.ZERO
        allocationLine.SetDocInfo(C_BPartner_ID, 0, 0);
        allocationLine.SetPaymentInfo(C_Payment_ID, 0);
        allocationLine.SaveEx(Get_TrxName());

        //	Reversal Allocation
        allocationLine = new MAllocationLine(allocationHdr, reversal.GetPayAmt(true), 0m, 0m, 0m); //	Env.ZERO
        allocationLine.SetDocInfo(reversal.C_BPartner_ID, 0, 0);
        allocationLine.SetPaymentInfo(reversal.C_Payment_ID, 0);
        allocationLine.SaveEx(Get_TrxName());

        if (!allocationHdr.ProcessIt(DocActionInterface.ACTION_Complete))
        {
            throw new AdempiereException("@Error@ " + allocationHdr.GetProcessMsg());
        }

        allocationHdr.SaveEx(Get_TrxName());
        var info = new StringBuilder(reversal.DocumentNo);
        info.Append(" - @C_AllocationHdr_ID@: ").Append(allocationHdr.DocumentNo);
        //	Set is Allocated manually
        reversal.IsAllocated = "Y";
        reversal.SaveEx(Get_TrxName());
        IsAllocated = "Y";
        SaveEx(Get_TrxName());
        //	Update BPartner
        if (C_BPartner_ID != 0)
        {
            var partner = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
            partner.SetTotalOpenBalance();
            partner.SaveEx(Get_TrxName());
        }

        m_processMessage = info.ToString();
        return reversal;
    }

    /// <summary>Reverse Correction.</summary>
    /// <returns>True if success.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info(ToString());
        var docActionValue = DocAction;
        // Before reverseCorrect
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMessage is not null)
        {
            return false;
        }

        if (ReverseIt(false) is null)
        {
            return false;
        }

        //	Reverse all deposit from cash
        ReverseGeneratedPayments();
        ReverseRelatedPayments(docActionValue);
        //
        var info = new StringBuilder(m_processMessage ?? string.Empty);
        // After reverseCorrect
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMessage is not null)
        {
            return false;
        }

        m_processMessage = info.ToString();
        return true;
    }

    /// <summary>Reverse all deposit generated from cash.</summary>
    private void ReverseGeneratedPayments()
    {
        //	For Cash Payment
        //	MBankAccount is not ported; the same C_BankAccount row is loaded with the generated class.
        var bankAccount = new X_C_BankAccount(GetCtx(), C_BankAccount_ID, Get_TrxName());
        var bank = MBank.Get(GetCtx(), bankAccount.C_Bank_ID);
        if (Ref_Payment_ID != 0
            && RelatedPayment_ID != 0
            && !global::Compiere.Util.Util.IsEmpty(bank.BankType)
            && BANKTYPE_CashJournal.Equals(bank.BankType))
        {
            var deposit = new MPayment(GetCtx(), RelatedPayment_ID, Get_TrxName());
            var depositBankAccount = new X_C_BankAccount(GetCtx(), deposit.C_BankAccount_ID, Get_TrxName());
            var depositBank = MBank.Get(GetCtx(), depositBankAccount.C_Bank_ID);
            if (!global::Compiere.Util.Util.IsEmpty(depositBank.BankType)
                && BANKTYPE_Bank.Equals(depositBank.BankType)
                && (DocActionInterface.STATUS_Completed.Equals(deposit.DocStatus)
                    || DocActionInterface.STATUS_Closed.Equals(deposit.DocStatus)))
            {
                throw new AdempiereException("@DepositAlreadyExistsForCash@");
            }
        }

        if (!global::Compiere.Util.Util.IsEmpty(bank.BankType)
            && BANKTYPE_CashJournal.Equals(bank.BankType)
            && IsReceipt != "Y")
        {
            var deposits = new Query(GetCtx(), Table_Name,
                    "DocStatus = ? "
                    + "AND IsReceipt = 'Y' "
                    + "AND EXISTS(SELECT 1 FROM C_Payment p WHERE p.RelatedPayment_ID = C_Payment.C_Payment_ID AND p.Ref_Payment_ID = ?)",
                    Get_TrxName())
                .SetParameters(DocActionInterface.STATUS_Completed, C_Payment_ID)
                .List<MPayment>();
            foreach (var deposit in deposits)
            {
                deposit.ProcessIt(DocActionInterface.ACTION_Reverse_Correct);
                deposit.SaveEx();
            }
        }
    }

    /// <summary>Reverse all payments generated by bank transfer.</summary>
    /// <param name="docActionValue">Document action to perform on the related payment.</param>
    private void ReverseRelatedPayments(string? docActionValue)
    {
        if (RelatedPayment_ID != 0)
        {
            var relatedPayment = GetRelatedPayment();
            if (relatedPayment is null)
            {
                return;
            }

            if (relatedPayment.Processing == "Y") // to avoid endless loop
            {
                return;
            }

            if (DocActionInterface.STATUS_Completed.Equals(relatedPayment.DocStatus))
            {
                relatedPayment.ProcessIt(docActionValue ?? DocActionInterface.ACTION_None);
                relatedPayment.SaveEx();
            }
            else
            {
                m_processMessage = Msg.GetMsg(Env.GetAD_Language(GetCtx()), "The related document is not completed");
            }
        }
    }

    /// <summary>Reverse Accrual - none.</summary>
    /// <returns>True if success.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info(ToString());

        // Before reverseAccrual
        const string docActionValue = DocActionInterface.ACTION_Reverse_Accrual;
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMessage is not null)
        {
            return false;
        }

        if (ReverseIt(true) is null)
        {
            return false;
        }

        // After reverseAccrual
        ReverseRelatedPayments(docActionValue);
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Get Bank Statement Line of payment, return -1 if not exists.</summary>
    /// <returns>Id or -1.</returns>
    private int GetC_BankStatementLine_ID()
    {
        const string sql = "SELECT bsl.C_BankStatementLine_ID FROM C_BankStatementLine bsl WHERE bsl.C_Payment_ID=? "
                           + "AND EXISTS(SELECT 1 FROM C_BankStatement bs "
                           + "					WHERE bs.C_BankStatement_ID = bsl.C_BankStatement_ID )";
        return DB.GetSQLValue(Get_TrxName(), sql, C_Payment_ID);
    }

    /// <summary>Re-activate.</summary>
    /// <returns>True if success.</returns>
    public bool ReActivateIt()
    {
        Log.Info(ToString());
        // Before reActivate
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMessage is not null)
        {
            return false;
        }

        if (!ReverseCorrectIt())
        {
            return false;
        }

        // After reActivate
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (m_processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MPayment[");
        sb.Append(GetID()).Append('-').Append(DocumentNo)
            .Append(",Receipt=").Append(IsReceipt)
            .Append(",PayAmt=").Append(PayAmt)
            .Append(",Discount=").Append(DiscountAmt)
            .Append(",WriteOff=").Append(WriteOffAmt)
            .Append(",OverUnder=").Append(OverUnderAmt);
        return sb.ToString();
    }

    /// <summary>Get Document Info.</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        return dt.Name + " " + DocumentNo;
    }

    /// <summary>Create PDF.</summary>
    /// <returns>File or null.</returns>
    /// <remarks>Java creates a temp file and then calls <c>createPDF(File)</c>, whose body is commented out and
    /// returns <see langword="null"/>. Neither <c>java.io.File</c> nor <c>ReportEngine</c> is ported, so the same
    /// <see langword="null"/> result is returned directly.</remarks>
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
            .Append(Msg.Translate(GetCtx(), "PayAmt")).Append('=').Append(PayAmt)
            .Append(',').Append(Msg.Translate(GetCtx(), "WriteOffAmt")).Append('=').Append(WriteOffAmt);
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

    /// <summary>Get Document Approval Amount.</summary>
    /// <returns>Amount payment(AP) or write-off(AR).</returns>
    public decimal? GetApprovalAmt()
    {
        if (IsReceipt == "Y")
        {
            return WriteOffAmt;
        }

        return PayAmt;
    }

    /// <summary>Void the online payment (when applicable) and unlink the invoice/order.</summary>
    /// <returns>True if the payment is voidable.</returns>
    private bool VoidOnlinePayment()
    {
        if (TENDERTYPE_CreditCard.Equals(TenderType) && IsOnline == "Y")
        {
            Orig_TrxID = R_PnRef;
            TrxType = TRXTYPE_Void;
            if (!ProcessOnline())
            {
                TrxType = TRXTYPE_CreditPayment;
                if (!ProcessOnline())
                {
                    Log.Log(LogLevel.Severe, "Failed to cancel payment online");
                    m_processMessage = Msg.GetMsg(GetCtx(), "PaymentNotCancelled");
                    return false;
                }
            }
        }

        if (C_Invoice_ID != 0)
        {
            var invoice = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
            invoice.C_Payment_ID = 0;
            invoice.SaveEx();
        }

        if (C_Order_ID != 0)
        {
            var order = new MOrder(GetCtx(), C_Order_ID, Get_TrxName());
            order.C_Payment_ID = 0;
            order.SaveEx();
        }

        return true;
    }

    /// <summary>Set Reversal.</summary>
    /// <param name="isReversal">Reversal.</param>
    public void SetReversal(bool isReversal)
    {
        m_isReversal = isReversal;
    }

    /// <summary>Is Reversal.</summary>
    /// <returns>Reversal.</returns>
    public bool IsReversal()
    {
        return m_isReversal;
    }

    /// <summary>Get Payment Reference.</summary>
    /// <returns>The referencing payment, or <see langword="null"/>.</returns>
    public MPayment? GetPaymentReference()
    {
        return new Query(GetCtx(), Table_Name, "Ref_Payment_ID=? AND DocStatus IN (?,?)", Get_TrxName())
            .SetParameters(GetID(),
                DocActionInterface.STATUS_Completed,
                DocActionInterface.STATUS_Closed)
            .First<MPayment>();
    }

    // ---------------------------------------------------------------- generated navigation getters
    // Java's generated getRelatedPayment()/getReversal() load the referenced record through MTable; the port returns the
    // typed model (or null for id 0, where Java returns an empty PO).

    /// <summary>Returns the related payment (Java generated <c>getRelatedPayment()</c>).</summary>
    /// <returns>Related payment, or <see langword="null"/>.</returns>
    public MPayment? GetRelatedPayment()
    {
        return RelatedPayment_ID == 0
            ? null
            : new MPayment(GetCtx(), RelatedPayment_ID, Get_TrxName());
    }

    /// <summary>Returns the reversal payment (Java generated <c>getReversal()</c>).</summary>
    /// <returns>Reversal payment, or <see langword="null"/>.</returns>
    public MPayment? GetReversal()
    {
        return Reversal_ID == 0
            ? null
            : new MPayment(GetCtx(), Reversal_ID, Get_TrxName());
    }

    // ---------------------------------------------------------------- DocAction / DocumentReversalEnabled members
    // The generated Java base supplies these through PO/X_C_Payment; the ported bases do not, so they are provided
    // here (same block as the MJournal/MInOut ports).

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>PO.setDocAction</c>).</summary>
    /// <param name="docActionValue">Document action.</param>
    public void SetDocAction(string? docActionValue) => DocAction = docActionValue;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Document action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the currency (DocAction contract).</summary>
    /// <returns>Currency.</returns>
    public int GetC_Currency_ID() => C_Currency_ID;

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

    /// <summary>Error Message.</summary>
    private string? m_errorMessage;
    /// <summary>Get Pay Amt in cents.</summary>
    /// <returns>Amount in cents.</returns>
    public int GetPayAmtInCents()
    {
        var bd = (PayAmt ?? 0m) * 100m; //	Env.ONEHUNDRED
        return (int)bd;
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
        Log.Info(ToString());
        Processing = "N";
        return true;
    }

    /// <summary>Invalidate Document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        Log.Info(ToString());
        DocAction = DocActionInterface.ACTION_Prepare;
        return true;
    }
    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        Log.Info(ToString());
        SetIsApproved(true);
        return true;
    }

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        Log.Info(ToString());
        SetIsApproved(false);
        return true;
    }

    // ---------------------------------------------------------------- generated-setter equivalents
    // The generated C# base exposes these columns as getter-only properties; Java's generated setters write the column
    // directly, so the equivalents below use set_ValueNoCheck on this instance.

    /// <summary>Sets the approved flag (Java generated <c>setIsApproved</c>).</summary>
    /// <param name="isApproved">Approved.</param>
    public void SetIsApproved(bool isApproved)
        => Set_ValueNoCheck(COLUMNNAME_IsApproved, isApproved ? "Y" : "N");

    /// <summary>Sets the AVS address result (Java generated <c>setR_AvsAddr</c>).</summary>
    /// <param name="rAvsAddr">AVS address result.</param>
    public void SetR_AvsAddr(string? rAvsAddr) => Set_ValueNoCheck(COLUMNNAME_R_AvsAddr, rAvsAddr);

    /// <summary>Sets the AVS zip result (Java generated <c>setR_AvsZip</c>).</summary>
    /// <param name="rAvsZip">AVS zip result.</param>
    public void SetR_AvsZip(string? rAvsZip) => Set_ValueNoCheck(COLUMNNAME_R_AvsZip, rAvsZip);

    /// <summary>Sets the result (Java generated <c>setR_Result</c>).</summary>
    /// <param name="rResult">Result.</param>
    public void SetR_Result(string? rResult) => Set_ValueNoCheck(COLUMNNAME_R_Result, rResult);

    /// <summary>Sets the response message (Java generated <c>setR_RespMsg</c>).</summary>
    /// <param name="rRespMsg">Response message.</param>
    public void SetR_RespMsg(string? rRespMsg) => Set_ValueNoCheck(COLUMNNAME_R_RespMsg, rRespMsg);

    /// <summary>Sets the authorization code (Java generated <c>setR_AuthCode</c>).</summary>
    /// <param name="rAuthCode">Authorization code.</param>
    public void SetR_AuthCode(string? rAuthCode) => Set_ValueNoCheck(COLUMNNAME_R_AuthCode, rAuthCode);

    /// <summary>Sets the info (Java generated <c>setR_Info</c>).</summary>
    /// <param name="rInfo">Info.</param>
    public void SetR_Info(string? rInfo) => Set_ValueNoCheck(COLUMNNAME_R_Info, rInfo);

    /// <summary>Sets the organization (Java generated <c>setAD_Org_ID</c>; the property is getter-only).</summary>
    /// <param name="adOrgId">Organization.</param>
    public void SetAD_Org_ID(int adOrgId) => Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, adOrgId);

    /// <summary>Sets the credit card type (Java generated <c>setCreditCardType</c>).</summary>
    /// <param name="creditCardType">Credit card type.</param>
    public void SetCreditCardType(string? creditCardType) => CreditCardType = creditCardType;

    /// <summary>Sets the payment reference (Java generated <c>setRef_Payment_ID</c>).</summary>
    /// <param name="refPaymentId">Referenced payment id.</param>
    public void SetRef_Payment_ID(int refPaymentId) => Ref_Payment_ID = refPaymentId;

    // ---------------------------------------------------------------- private helpers

    /// <summary>
    /// Reads the ids of the invoices linked to an order (substitution for Java
    /// <c>MOrder.getInvoices()</c>, which the ported <see cref="MOrder"/> does not provide).
    /// </summary>
    /// <param name="cOrderId">Order.</param>
    /// <returns>Invoice ids ordered by invoice id.</returns>
    private List<int> GetOrderInvoiceIds(int cOrderId)
    {
        var ids = new List<int>();
        const string sql = "SELECT C_Invoice_ID FROM C_Invoice WHERE C_Order_ID=? ORDER BY C_Invoice_ID";
        try
        {
            using var statement = DB.PrepareStatement(sql, [cOrderId], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                {
                    ids.Add(reader.GetInt32(0));
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        return ids;
    }

    /// <summary>Returns the bank type of a bank (Java <c>MBankAccount.getC_Bank().getBankType()</c>).</summary>
    /// <param name="cBankId">Bank.</param>
    /// <returns>Bank type.</returns>
    private string? GetBankType(int cBankId)
    {
        return MBank.Get(GetCtx(), cBankId).BankType;
    }

    /// <summary>
    /// Reproduces <c>Obscure.obscure(String)</c> with the default type "904" (obscure digits but the last 4; other
    /// characters are kept). Java returns "-" for a null/empty value.
    /// </summary>
    /// <param name="clearValue">Clear value.</param>
    /// <returns>Obscured value, or "-".</returns>
    private static string Obscure(string? clearValue)
    {
        if (global::Compiere.Util.Util.IsEmpty(clearValue))
        {
            return "-";
        }

        const int clearStart = 9; //	first digit of "904" = 9 (no leading characters kept)
        const int clearEnd = 4; //	last digit of "904" = 4 (keep the last 4 characters)
        var clear = clearValue ?? "";
        var chars = clear.ToCharArray();
        var length = chars.Length;
        var sb = new StringBuilder(length);
        for (var i = 0; i < length; i++)
        {
            var c = chars[i];
            if (i < clearStart)
            {
                sb.Append(c);
            }
            else if (i >= length - clearEnd)
            {
                sb.Append(c);
            }
            else if (!char.IsDigit(c))
            {
                sb.Append(c);
            }
            else
            {
                sb.Append('*');
            }
        }

        return sb.ToString();
    }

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
            Log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : DateTime.Now;
    }
}
