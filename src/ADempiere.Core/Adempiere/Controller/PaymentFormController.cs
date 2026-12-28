using Adempiere.Controller.Ed;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Controller;

/// <summary>
/// Controller of the <c>VPayment</c>/<c>WPayment</c> dialogs: the helper logic that lets a user take a payment for the
/// document shown in a window instead of opening the full Payment window. Port of
/// <c>org.adempiere.controller.PaymentFormController</c>.
/// </summary>
/// <remarks>
/// <para>The controller identifies the orders, invoices and payments related to the calling document and proposes the open
/// amount as the payment amount, exactly as the Java class does. The view (<c>VPayment</c>/<c>WPayment</c>) is only seen
/// through the <see cref="CPaymentEditor"/> contract.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> Ã¢â€ â€™ <see cref="decimal"/>; <c>java.sql.Timestamp</c> Ã¢â€ â€™ <see cref="DateTime"/>?;
/// <c>new Timestamp(System.currentTimeMillis())</c> Ã¢â€ â€™ <see cref="DateTime.Now"/> (house convention).</item>
/// <item><c>Env.ZERO</c>/<c>Env.ONE</c> are not declared by the ported <see cref="Env"/>; the same values are written as
/// the <c>0m</c>/<c>1m</c> literals (house rule, as on <c>MPayment</c> and most ported models).</item>
/// <item><c>java.util.HashMap&lt;String,String&gt;</c> (the button values) Ã¢â€ â€™ <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>Ã¢â€ â€™<see cref="string"/>?; <c>java.util.Hashtable&lt;Integer,KeyNamePair&gt;</c> (the EMU currency
/// cache) Ã¢â€ â€™ <see cref="Dictionary{TKey,TValue}"/> of <see cref="int"/>Ã¢â€ â€™<see cref="KeyNamePair"/>; the lists Ã¢â€ â€™
/// <see cref="List{T}"/>.</item>
/// <item><c>DB.runResultSetFunction.apply(null, sql, List.of(...), lambda).onFailure(...)</c> Ã¢â€ â€™ the ported
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/> plus
/// <see cref="SqlStatement.ExecuteReader"/> and <c>try</c>/<c>catch</c> logging, the same collapse the ported controllers
/// use. Java's lambdas test <c>resultSet.next()</c> (not a <c>while</c>), so only the first row is read; the port keeps
/// that behaviour (<c>if (reader.Read())</c>) instead of fixing it.</item>
/// <item>Boolean SQL parameters: Java's <c>DB.setParameter</c> binds a <see cref="bool"/> as a boolean; the port's binder
/// has no such conversion and ADempiere's <c>IsActive</c>/<c>IsACH</c> columns are <c>CHAR(1)</c>, so the equivalent
/// <c>"Y"</c>/<c>"N"</c> strings are bound (the rule documented on <c>MBrowse</c>).</item>
/// <item><c>org.compiere.model.MOrder.PAYMENTRULE_*</c>/<c>X_C_Order.PAYMENTRULE_*</c>: the generated class does not emit
/// the reference-list constants and <c>MOrder</c> keeps its own copies private, so the six values this class needs are
/// declared here (<see cref="PAYMENTRULE_Cash"/> Ã¢â‚¬Â¦ <see cref="PAYMENTRULE_DirectDeposit"/>) with the Java values; the same
/// applies to <c>X_C_Bank.BANKTYPE_*</c> and to <c>MPayment.TENDERTYPE_Cash</c>.</item>
/// <item><c>MPayment.getCreditCards()</c> is documented as omitted by the ported <see cref="MPayment"/> (the online
/// processor stack is not ported). It is re-implemented locally in <see cref="LoadCreditCards"/> over the ported
/// <see cref="MPaymentProcessor.Find"/> and <see cref="MPayment.GetCreditCardName(string?)"/>, which is exactly what the
/// Java body does once the processor list is known.</item>
/// <item><c>editor.getXxx()</c> getters that Java declares as possibly <see langword="null"/> are normalized to
/// <see cref="string.Empty"/> for the strings and <c>0m</c> for the amount: Java would have thrown a
/// <see cref="NullReferenceException"/> on the following <c>isEmpty()</c>/<c>equals(Env.ZERO)</c> call, and the port's
/// house rule is to keep the intended "no value" meaning instead.</item>
/// <item><c>Trx.run(TrxRunnable)</c> Ã¢â€ â€™ <see cref="Trx.Run(Action{string})"/> with the success flag captured by the
/// closure; the Java anonymous <c>TrxRunnable</c> has no separate class in the port.</item>
/// <item><c>IllegalArgumentException</c> Ã¢â€ â€™ <see cref="ArgumentException"/>; <c>e.getLocalizedMessage()</c> Ã¢â€ â€™
/// <see cref="Exception.Message"/>. <c>log.config/info/warning/severe</c> Ã¢â€ â€™ the ported <see cref="CLogger"/> methods.</item>
/// <item><c>PO.deleteEx(true)</c>/<c>delete(true)</c>/<c>save()</c>/<c>saveEx()</c>/<c>set_TrxName(null)</c> Ã¢â€ â€™
/// <see cref="PO.DeleteEx(bool,string?)"/>/<see cref="PO.Delete(bool)"/>/<see cref="PO.Save()"/>/
/// <see cref="PO.SaveEx()"/>/<see cref="PO.Set_TrxName"/>.</item>
/// </list>
/// </remarks>
public class PaymentFormController
{
    /// <summary>Message key of the "create confirmation" question (Java <c>MSG_PaymentCreateConfirmation</c>).</summary>
    public const string MSG_PaymentCreateConfirmation = "PaymentFormController: PaymentCreateConfirmation";

    /// <summary>Message key of the generic payment error (Java <c>MSG_PaymentError</c>).</summary>
    public const string MSG_PaymentError = "PaymentError";

    /// <summary>Message key of "payment created" (Java <c>MSG_PaymentCreated</c>).</summary>
    public const string MSG_PaymentCreated = "PaymentCreated";

    /// <summary>Message key of "payment processed" (Java <c>MSG_PaymentProcessed</c>).</summary>
    public const string MSG_PaymentProcessed = "PaymentProcessed";

    /// <summary>Message key of the cash-journal label (Java <c>MSG_CashJournal</c>).</summary>
    public const string MSG_CashJournal = "PaymentFormController: CashJournal";

    /// <summary>Message key of the cash-journal tooltip (Java <c>MSG_CashJournalTip</c>).</summary>
    public const string MSG_CashJournalTip = "PaymentFormController: CashJournalTip";

    /// <summary>Payment rule <c>Cash</c> (Java <c>X_C_Order.PAYMENTRULE_Cash</c> / <c>MOrder.PAYMENTRULE_Cash</c>).</summary>
    private const string PAYMENTRULE_Cash = "B";

    /// <summary>Payment rule <c>Check</c> (Java <c>X_C_Order.PAYMENTRULE_Check</c>).</summary>
    private const string PAYMENTRULE_Check = "S";

    /// <summary>Payment rule <c>CreditCard</c> (Java <c>X_C_Order.PAYMENTRULE_CreditCard</c>).</summary>
    private const string PAYMENTRULE_CreditCard = "K";

    /// <summary>Payment rule <c>DirectDeposit</c> (Java <c>X_C_Order.PAYMENTRULE_DirectDeposit</c>).</summary>
    private const string PAYMENTRULE_DirectDeposit = "T";

    /// <summary>Payment rule <c>DirectDebit</c> (Java <c>X_C_Order.PAYMENTRULE_DirectDebit</c>).</summary>
    private const string PAYMENTRULE_DirectDebit = "D";

    /// <summary>Payment rule <c>OnCredit</c> (Java <c>MOrder.PAYMENTRULE_OnCredit</c>).</summary>
    private const string PAYMENTRULE_OnCredit = "P";

    /// <summary>Bank type <c>Bank</c> (Java <c>X_C_Bank.BANKTYPE_Bank</c>).</summary>
    private const string BANKTYPE_Bank = "B";

    /// <summary>Bank type <c>CashJournal</c> (Java <c>X_C_Bank.BANKTYPE_CashJournal</c>).</summary>
    private const string BANKTYPE_CashJournal = "C";

    /// <summary>Payment tender type <c>Cash</c> (Java <c>MPayment.TENDERTYPE_Cash</c>).</summary>
    private const string TENDERTYPE_Cash = "X";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(PaymentFormController));

    /// <summary>Window number (Java <c>windowNo</c>).</summary>
    private int windowNo;

    /// <summary>The tab of the calling document (Java <c>gridTab</c>).</summary>
    private readonly GridTab gridTab;

    /// <summary>Is a sales transaction (Java <c>isSOTrx</c>).</summary>
    private bool isSOTrx = true;

    /// <summary>Document status (Java <c>docStatus</c>).</summary>
    private string docStatus = "";

    /// <summary>Only change the payment rule - don't accept payments (Java <c>onlyChangePaymentRule</c>).</summary>
    private bool onlyChangePaymentRule;

    /// <summary>Invoice currency (Java <c>c_currency_id</c>).</summary>
    private int c_currency_id;

    /// <summary>Client (Java <c>ad_client_id</c>).</summary>
    private int ad_client_id;

    /// <summary>Organization (Java <c>ad_org_id</c>).</summary>
    private int ad_org_id;

    /// <summary>Business partner (Java <c>c_bpartner_id</c>).</summary>
    private int c_bpartner_id;

    /// <summary>Amount of payment (Java <c>paymentAmount</c>).</summary>
    private decimal paymentAmount;

    /// <summary>Start payment rule (Java <c>paymentRule</c>).</summary>
    private string paymentRule = "";

    /// <summary>Start payment term (Java <c>c_paymentTerm_id</c>).</summary>
    private int c_paymentTerm_id;

    /// <summary>Start accounting date (Java <c>dateAcct</c>).</summary>
    private DateTime? dateAcct;

    /// <summary>Placeholder payment used to find the available credit cards (Java <c>payment</c>).</summary>
    private MPayment? payment;

    /// <summary>Start credit card type (Java <c>ccType</c>).</summary>
    private string ccType = "";

    /// <summary>Start bank account (Java <c>c_bankAccount_id</c>).</summary>
    private int c_bankAccount_id = 0;

    /// <summary>Starting cash book (Java <c>cashBook_id</c>, a <c>C_BankAccount_ID</c> whose bank type is cash).</summary>
    private int cashBook_id = 0;

    /// <summary>User-entered payment rule (Java <c>new_paymentRule</c>).</summary>
    private string new_paymentRule = "";

    /// <summary>User-entered accounting date (Java <c>new_dateAcct</c>).</summary>
    private DateTime? new_dateAcct;

    /// <summary>User-entered payment term (Java <c>new_c_paymentTerm_id</c>).</summary>
    private int new_c_paymentTerm_id;

    /// <summary>User-entered cash book (Java <c>new_cashBook_id</c>).</summary>
    private int new_cashBook_id;

    /// <summary>User-entered credit card type (Java <c>new_ccType</c>).</summary>
    private string new_ccType = "";

    /// <summary>User-entered credit card number (Java <c>new_ccNumber</c>).</summary>
    private string new_ccNumber = "";

    /// <summary>User-entered credit card expiry (Java <c>new_ccExpDate</c>).</summary>
    private string new_ccExpDate = "";

    /// <summary>User-entered bank account (Java <c>new_c_bankAccount_id</c>).</summary>
    private int new_c_bankAccount_id;

    /// <summary>User-entered partner bank account (Java <c>new_c_bp_bankAccount_id</c>).</summary>
    private int new_c_bp_bankAccount_id;

    /// <summary>User-entered payment amount (Java <c>new_paymentAmount</c>).</summary>
    private decimal new_paymentAmount;

    /// <summary>User-entered check routing number (Java <c>new_checkRoutingNumber</c>).</summary>
    private string new_checkRoutingNumber = "";

    /// <summary>User-entered check account number (Java <c>new_checkAccountNumber</c>).</summary>
    private string new_checkAccountNumber = "";

    /// <summary>User-entered check number (Java <c>new_checkNumber</c>).</summary>
    private string new_checkNumber = "";

    /// <summary>User-entered credit card holder (Java <c>new_ccName</c>).</summary>
    private string new_ccName = "";

    /// <summary>EMU currencies (Java <c>currencies</c>, a static cache).</summary>
    private static Dictionary<int, KeyNamePair>? currencies;

    /// <summary>Controller error message key (Java <c>errorMsg</c>).</summary>
    private string errorMsg = "";

    /// <summary>Additional online/process information (Java <c>onlineInfo</c>).</summary>
    private string onlineInfo = "";

    /// <summary>Payment rule values supplied by the view (Java <c>paymentRuleValues</c>).</summary>
    private readonly IDictionary<string, string?> paymentRuleValues;

    /// <summary>The currently selected payment rule (Java <c>selectedPaymentRule</c>).</summary>
    private ValueNamePair? selectedPaymentRule;

    /// <summary>The currently selected payment term (Java <c>selectedPaymentTerm</c>).</summary>
    private KeyNamePair? selectedPaymentTerm;

    /// <summary>The currently selected credit card type (Java <c>selectedCreditCard</c>).</summary>
    private ValueNamePair? selectedCreditCard;

    /// <summary>The currently selected bank account (Java <c>selectedBankAccount</c>).</summary>
    private KeyNamePair? selectedBankAccount;

    /// <summary>The currently selected cash book (Java <c>selectedCashBook</c>).</summary>
    private KeyNamePair? selectedCashBook;

    /// <summary>The editor calling this controller (Java <c>editor</c>).</summary>
    private readonly CPaymentEditor editor;

    /// <summary>The document number of the payment generated when it is saved (Java <c>paymentDocNumber</c>).</summary>
    private string? paymentDocNumber;

    /// <summary>The order this payment refers to (Java <c>c_order_id</c>).</summary>
    private int c_order_id;

    /// <summary>The invoice this payment refers to (Java <c>c_invoice_id</c>).</summary>
    private int c_invoice_id;

    /// <summary>The invoices that may be associated with the order (Java <c>invoices</c>).</summary>
    private List<MInvoice> invoices = [];

    /// <summary>The payments that may be associated with the order (Java <c>payments</c>).</summary>
    private List<MPayment> payments = [];

    /// <summary>The total amount open on all the invoices (Java <c>invoiceAmountOpen</c>).</summary>
    private decimal invoiceAmountOpen;

    /// <summary>The grand total on the document (Java <c>grandTotal</c>).</summary>
    private decimal grandTotal;

    /// <summary>The total amount paid on the document (Java <c>paidAmount</c>).</summary>
    private decimal paidAmount;

    /// <summary>The paid amount that has been allocated (Java <c>paidAmountAllocated</c>).</summary>
    private decimal paidAmountAllocated;

    /// <summary>The paid amount that remains unallocated (Java <c>paidAmountUnallocated</c>).</summary>
    private decimal paidAmountUnallocated;

    /// <summary>The total amount of the invoices related to this document (Java <c>invoiceAmount</c>).</summary>
    private decimal invoiceAmount;

    /// <summary>Whether the document is an order (Java <c>isOrder</c>).</summary>
    private bool isOrder;

    /// <summary>Whether the document is an invoice (Java <c>isInvoice</c>).</summary>
    private bool isInvoice;

    /// <summary>Whether the payment must be processed online (Java <c>processOnline</c>).</summary>
    private bool processOnline;

    /// <summary>Additional error information, or <see langword="null"/> (Java <c>errorInfo</c>).</summary>
    private string? errorInfo;

    /// <summary>
    /// Creates the controller for the given editor, window and tab (Java
    /// <c>PaymentFormController(CPaymentEditor, int, GridTab, HashMap)</c>).
    /// </summary>
    /// <param name="editor">the editor calling this controller.</param>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="tab">the tab of the calling document.</param>
    /// <param name="buttonValues">the payment-rule values of the view (rule Ã¢â€ â€™ label).</param>
    public PaymentFormController(CPaymentEditor editor, int WindowNo, GridTab tab,
        IDictionary<string, string?> buttonValues)
    {
        this.editor = editor;
        windowNo = WindowNo;
        gridTab = tab;
        paymentRuleValues = buttonValues;
    }

    /// <summary>
    /// Loads the calling document data and computes the proposed payment amount (Java <c>init</c>).
    /// </summary>
    /// <returns><see langword="false"/> when the caller must not proceed (see <see cref="GetErrorMsg"/>).</returns>
    public bool Init()
    {
        //  Check the restrictions.
        //  We need a business partner - the payment, if any, will be made to
        //  the same business partner.  If the BP can't be identified, its
        //  a problem.
        if (gridTab.GetValue("C_BPartner_ID") is null)
        {
            errorMsg = MSG_NoBusinessPartnerFound;
            return false;
        }

        // Set the dateAcct to today/now
        dateAcct = GetDate();

        //  DocStatus
        docStatus = gridTab.GetValue("DocStatus") as string ?? "";
        Log.Config(docStatus);
        if (docStatus is null)
        {
            docStatus = "";
        }

        //	Is the Trx Reversed / Voided ?  Don't accept payments referencing it.
        // SHouldn't be able to click the button but incase
        if (docStatus.Equals("RE", StringComparison.Ordinal) || docStatus.Equals("VO", StringComparison.Ordinal))
        {
            errorMsg = MSG_DocumentReverserdOrVoided;
            return false;
        }

        paymentRule = gridTab.GetValue("PaymentRule") as string ?? "";
        var payTypes = "KTSDBP";
        if (!payTypes.Contains(paymentRule, StringComparison.Ordinal) || paymentRule.Length == 0)
        {
            // The payment rule is not allowed or unknown
            // Don't flag an error - allow the user to correct it
            paymentRule = PAYMENTRULE_Check;
        }

        //  Sales transaction?
        isSOTrx = "Y".Equals(Env.GetContext(Env.GetCtx(), windowNo, "IsSOTrx"), StringComparison.Ordinal);
        grandTotal = gridTab.GetValue("GrandTotal") is decimal total ? total : 0m;

        //  Document is not complete - allow a change to the Payment Rule only
        //  OR a PO  OR the total is zero
        onlyChangePaymentRule = false;
        if (!docStatus.Equals("CO", StringComparison.Ordinal) && !docStatus.Equals("WP", StringComparison.Ordinal)
            || !isSOTrx && (gridTab.GetTableName() ?? "").Equals(X_C_Order.Table_Name, StringComparison.Ordinal)
            || grandTotal == 0m)
        {
            onlyChangePaymentRule = true;
        }

        //	Get Data from Grid
        ad_client_id = gridTab.GetValue("AD_Client_ID") is int client ? client : 0;
        ad_org_id = gridTab.GetValue("AD_Org_ID") is int org ? org : 0;
        c_bpartner_id = gridTab.GetValue("C_BPartner_ID") is int bpartner ? bpartner : 0;
        c_currency_id = gridTab.GetValue("C_Currency_ID") is int currency ? currency : 0;

        if (gridTab.GetValue("C_PaymentTerm_ID") is int paymentTerm)
        {
            c_paymentTerm_id = paymentTerm;
        }

        //  Since we are taking a payment, set the dateAcct to the current time
        dateAcct = DateTime.Now;

        currencies ??= LoadCurrencies();

        //  Try to figure out what is owing based on incomplete info
        //  We are only looking at this document, not the Business Partner's
        //  credit status and balance owing.

        //  Get Order and optionally Invoice
        var tableName = gridTab.GetTableName() ?? "";
        isOrder = tableName.Equals(X_C_Order.Table_Name, StringComparison.Ordinal);
        isInvoice = tableName.Equals(X_C_Invoice.Table_Name, StringComparison.Ordinal);

        //  If this is an order or invoice, try to find the associated invoices and payments
        //  to determine the amounts yet to pay.
        if (isOrder)
        {
            // One order, many invoices and payments
            c_order_id = gridTab.GetValue("C_Order_ID") is int orderId ? orderId : 0;

            // Invoices
            c_invoice_id = 0;
            foreach (var inv in MInvoice.getOfOrder(Env.GetCtx(), c_order_id, null))
            {
                if (inv.IsPaid != "Y")
                {
                    invoices.Add(inv);
                }

                // Adjust for credit memos
                invoiceAmountOpen += inv.getOpenAmt(true, null);
                invoiceAmount += inv.getGrandTotal(true);
            }

            if (invoices.Count == 1)
            {
                c_invoice_id = invoices[0].C_Invoice_ID;
            }
        }
        else if (isInvoice)
        {
            //  One invoice, one or no orders and possibly many payments
            //  The only connection between unallocated payments and the invoice
            //  is the order, otherwise, there is no way of knowing without
            //  involving the entire business partner account activity.  In the
            //  payment dialog, we are just focused on this one document.
            c_invoice_id = gridTab.GetValue("C_Invoice_ID") is int invoiceId ? invoiceId : 0;
            var invoice = new MInvoice(Env.GetCtx(), c_invoice_id, null);
            invoices.Add(invoice);
            invoiceAmount = invoice.getGrandTotal(true);
            invoiceAmountOpen = invoice.getOpenAmt(true, null);

            c_order_id = invoice.C_Order_ID;
        }

        payments = [];
        paidAmount = 0m;
        paidAmountAllocated = 0m;
        paidAmountUnallocated = 0m;

        if (c_order_id > 0)
        {
            // Payments
            foreach (var pmt in MPayment.GetOfOrder(Env.GetCtx(), c_order_id, null))
            {
                payments.Add(pmt);
                paidAmount += pmt.PayAmt ?? 0m;
                if (pmt.IsAllocated == "Y")
                {
                    paidAmountAllocated += pmt.PayAmt ?? 0m;
                }
                else
                {
                    paidAmountUnallocated += pmt.PayAmt ?? 0m;
                }
            }
        }

        // Order with no invoice - prepayment
        if (c_order_id > 0 && invoiceAmount == 0m)
        {
            paymentAmount = grandTotal - paidAmount;
        }
        else // No order or a non-zero invoice amount.
        {
            paymentAmount = invoiceAmountOpen - paidAmountUnallocated;
        }

        //  Create a dummy payment which is required to determine the payment processor
        //  and possible credit card types available.
        var placeholderPayment = new MPayment(Env.GetCtx(), 0, null);
        payment = placeholderPayment;
        placeholderPayment.SetAmount(c_currency_id, paymentAmount);

        return true;
    }

    /// <summary>The controller error message, translated, or empty (Java <c>getErrorMsg</c>).</summary>
    /// <returns>the translated error, or <see cref="string.Empty"/>.</returns>
    public string GetErrorMsg()
    {
        if (string.IsNullOrEmpty(errorMsg))
        {
            return "";
        }

        var message = Msg.Translate(Env.GetCtx(), errorMsg);
        if (!string.IsNullOrEmpty(errorInfo))
        {
            message += " " + errorInfo;
        }

        return message;
    }

    /// <summary>Loads the EMU currencies into the static cache (Java <c>loadCurrencies</c>).</summary>
    /// <returns>the loaded cache.</returns>
    private static Dictionary<int, KeyNamePair> LoadCurrencies()
    {
        var loaded = new Dictionary<int, KeyNamePair>(12); //	Currenly only 10+1
        const string sql = "SELECT C_Currency_ID, ISO_Code FROM C_Currency "
                           + "WHERE (IsEMUMember = ? AND EMUEntryDate<SysDate) OR IsEuro = ? "
                           + "ORDER BY 2";
        try
        {
            using var statement = DB.PrepareStatement(sql, ["Y", "Y"], null);
            using var reader = statement.ExecuteReader();
            //	Java's lambda tests next() rather than looping: only the first row is read.
            if (reader.Read())
            {
                var id = JdbcRead.GetInt(reader, "C_Currency_ID");
                var name = JdbcRead.GetString(reader, "ISO_Code");
                loaded[id] = new KeyNamePair(id, name);
            }
        }
        catch (Exception e)
        {
            Log.Severe(e.Message);
        }

        return loaded;
    }

    /// <summary>Whether the document currency is an EMU currency (Java <c>isEMUCurrency</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsEMUCurrency()
    {
        currencies ??= LoadCurrencies();

        //	Is the currency an EMU currency?
        return currencies.ContainsKey(c_currency_id);
    }

    /// <summary>The EMU currencies, keyed by <c>C_Currency_ID</c> (Java <c>getCurrencies</c>).</summary>
    /// <returns>the currency cache.</returns>
    public Dictionary<int, KeyNamePair> GetCurrencies()
    {
        currencies ??= LoadCurrencies();

        return currencies;
    }

    /// <summary>The currency of the document when it is an EMU currency (Java <c>getCurrentCurrency</c>).</summary>
    /// <returns>the pair, or <see langword="null"/>.</returns>
    public KeyNamePair? GetCurrentCurrency()
    {
        if (currencies is not null)
        {
            return currencies.TryGetValue(c_currency_id, out var pair) ? pair : null;
        }

        return null;
    }

    /// <summary>
    /// The payment rules offered by the view, with the current one marked (Java <c>getPaymentRules</c>).
    /// </summary>
    /// <returns>the rules.</returns>
    public List<ValueNamePair> GetPaymentRules()
    {
        var rules = new List<ValueNamePair>();
        selectedPaymentRule = null;

        foreach (var rule in paymentRuleValues.Keys)
        {
            //	used for Panel selection
            var pp = new ValueNamePair(rule, paymentRuleValues[rule]);
            rules.Add(pp);
            if (rule.Equals(paymentRule, StringComparison.Ordinal)) //	to select
            {
                selectedPaymentRule = pp;
            }
        }

        return rules;
    }

    /// <summary>The currently selected payment rule (Java <c>getSelectedPaymentRule</c>).</summary>
    /// <returns>the pair, or <see langword="null"/>.</returns>
    public ValueNamePair? GetSelectedPaymentRule() => selectedPaymentRule;

    /// <summary>The name of the panel shown for a payment rule (Java <c>whichPanel</c>).</summary>
    /// <param name="pp">the payment rule pair.</param>
    /// <returns>the panel name.</returns>
    public string WhichPanel(ValueNamePair pp)
    {
        var s = pp.Value.ToLowerInvariant();
        if (PAYMENTRULE_DirectDebit.Equals(s, StringComparison.OrdinalIgnoreCase))
        {
            s = PAYMENTRULE_DirectDeposit.ToLowerInvariant();
        }

        return s + "Panel";
    }

    /// <summary>The available payment terms (Java <c>getPaymentTerms</c>).</summary>
    /// <returns>the payment terms.</returns>
    public List<KeyNamePair> GetPaymentTerms()
    {
        var paymentTerms = new List<KeyNamePair>();
        selectedPaymentTerm = null;

        // 	Load Payment Terms
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT C_PaymentTerm_ID, Name FROM C_PaymentTerm WHERE IsActive = ? ORDER BY Name",
            "C_PaymentTerm", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        try
        {
            using var statement = DB.PrepareStatement(sql, ["Y"], null);
            using var reader = statement.ExecuteReader();
            //	Java's lambda tests next() rather than looping: only the first row is read.
            if (reader.Read())
            {
                var key = JdbcRead.GetInt(reader, "C_PaymentTerm_ID");
                var name = JdbcRead.GetString(reader, "Name");
                var pp = new KeyNamePair(key, name);
                paymentTerms.Add(pp);
                if (key == c_paymentTerm_id)
                {
                    selectedPaymentTerm = pp;
                }
            }
        }
        catch (Exception e)
        {
            Log.Severe(e.Message);
        }

        return paymentTerms;
    }

    /// <summary>The currently selected payment term (Java <c>getSelectedPaymentTerm</c>).</summary>
    /// <returns>the pair, or <see langword="null"/>.</returns>
    public KeyNamePair? GetSelectedPaymentTerm() => selectedPaymentTerm;

    /// <summary>
    /// The business partner bank accounts that can be used for ACH payments (Java <c>getBPAccounts</c>).
    /// </summary>
    /// <returns>the accounts.</returns>
    /// <remarks>The Java query has three placeholders but binds only two parameters, so it always fails and returns the
    /// empty list; the port keeps the same bindings so the same (logged) failure occurs instead of silently fixing the
    /// SQL.</remarks>
    public List<KeyNamePair> GetBPAccounts()
    {
        var accounts = new List<KeyNamePair>();

        // 	Load Accounts
        const string sql = "SELECT a.C_BP_BankAccount_ID, NVL(b.Name, ' ')||'_'||NVL(a.AccountNo, ' ') AS Acct "
                           + "FROM C_BP_BankAccount a"
                           + " LEFT OUTER JOIN C_Bank b ON (a.C_Bank_ID=b.C_Bank_ID) "
                           + "WHERE a.C_BPartner_ID=?"
                           + "AND a.IsActive = ? AND a.IsACH = ?";
        try
        {
            using var statement = DB.PrepareStatement(sql, ["Y", "Y"], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                var key = JdbcRead.GetInt(reader, "C_BP_BankAccount_ID");
                var name = JdbcRead.GetString(reader, "Acct");
                accounts.Add(new KeyNamePair(key, name));
            }
        }
        catch (Exception e)
        {
            Log.Severe(e.Message);
        }

        return accounts;
    }

    /// <summary>
    /// The available credit cards, resolved through the payment processors of the dummy payment (Java
    /// <c>getCreditCards</c>).
    /// </summary>
    /// <returns>the credit cards.</returns>
    public List<ValueNamePair> GetCreditCards()
    {
        var cards = new List<ValueNamePair>();

        var currentPayment = payment;
        if (currentPayment is null)
        {
            return cards;
        }

        selectedCreditCard = null;
        //	Load Credit Cards
        foreach (var card in LoadCreditCards(currentPayment))
        {
            cards.Add(card);
            if (card.Value.Equals(ccType, StringComparison.Ordinal))
            {
                selectedCreditCard = card;
            }
        }

        return cards;
    }

    /// <summary>
    /// The accepted credit cards of a payment, re-implemented locally because the ported <see cref="MPayment"/> omits
    /// <c>getCreditCards</c> (Java <c>MPayment.getCreditCards()</c>).
    /// </summary>
    /// <param name="payment">the payment whose processors are asked.</param>
    /// <returns>the accepted credit cards, never <see langword="null"/>.</returns>
    private static ValueNamePair[] LoadCreditCards(MPayment payment)
    {
        try
        {
            var processors = MPaymentProcessor.Find(Env.GetCtx(), null, null,
                payment.AD_Client_ID, payment.AD_Org_ID, payment.C_Currency_ID, payment.PayAmt, payment.Get_TrxName());
            //	to eliminate duplicates
            var map = new Dictionary<string, ValueNamePair>(StringComparer.Ordinal);
            if (processors is not null)
            {
                foreach (var processor in processors)
                {
                    if (processor.AcceptAMEX == "Y")
                    {
                        map[MPayment.CREDITCARDTYPE_Amex] = CreditCardPair(payment, MPayment.CREDITCARDTYPE_Amex);
                    }

                    if (processor.AcceptDiners == "Y")
                    {
                        map[MPayment.CREDITCARDTYPE_Diners] = CreditCardPair(payment, MPayment.CREDITCARDTYPE_Diners);
                    }

                    if (processor.AcceptDiscover == "Y")
                    {
                        map[MPayment.CREDITCARDTYPE_Discover] =
                            CreditCardPair(payment, MPayment.CREDITCARDTYPE_Discover);
                    }

                    if (processor.AcceptMC == "Y")
                    {
                        map[MPayment.CREDITCARDTYPE_MasterCard] =
                            CreditCardPair(payment, MPayment.CREDITCARDTYPE_MasterCard);
                    }

                    if (processor.AcceptCorporate == "Y")
                    {
                        map[MPayment.CREDITCARDTYPE_PurchaseCard] =
                            CreditCardPair(payment, MPayment.CREDITCARDTYPE_PurchaseCard);
                    }

                    if (processor.AcceptVisa == "Y")
                    {
                        map[MPayment.CREDITCARDTYPE_Visa] = CreditCardPair(payment, MPayment.CREDITCARDTYPE_Visa);
                    }
                }
            }

            return map.Count == 0 ? Array.Empty<ValueNamePair>() : map.Values.ToArray();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
            return [];
        }
    }

    /// <summary>Builds the pair of a credit card type (Java <c>MPayment.getCreditCardPair</c>).</summary>
    /// <param name="payment">the payment.</param>
    /// <param name="creditCardType">the credit card type value.</param>
    /// <returns>the pair.</returns>
    private static ValueNamePair CreditCardPair(MPayment payment, string creditCardType)
        => new(creditCardType, payment.GetCreditCardName(creditCardType));

    /// <summary>The currently selected credit card type (Java <c>getSelecteCreditCard</c>).</summary>
    /// <returns>the pair, or <see langword="null"/>.</returns>
    public ValueNamePair? GetSelecteCreditCard() => selectedCreditCard;

    /// <summary>The regular bank accounts (Java <c>getBankAccounts()</c>).</summary>
    /// <returns>the accounts.</returns>
    public List<KeyNamePair> GetBankAccounts() => GetBankAccounts(false);

    /// <summary>
    /// The bank accounts or cash journals of the client (Java <c>getBankAccounts(boolean)</c>).
    /// </summary>
    /// <param name="cashJournal">set to <see langword="true"/> for cash journals, <see langword="false"/> for bank accounts.</param>
    /// <returns>the accounts.</returns>
    private List<KeyNamePair> GetBankAccounts(bool cashJournal)
    {
        var accounts = new List<KeyNamePair>();
        var bankType = cashJournal ? BANKTYPE_CashJournal : BANKTYPE_Bank;

        //  Load Bank Accounts
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT C_BankAccount_ID, ba.AccountNo, IsDefault "
            + "FROM C_BankAccount ba"
            + " INNER JOIN C_Bank b ON (ba.C_Bank_ID=b.C_Bank_ID) "
            + "WHERE b.IsActive = ?"
            + " AND b.BankType=?",
            "ba", MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        selectedBankAccount = null;
        try
        {
            using var statement = DB.PrepareStatement(sql, ["Y", bankType], null);
            using var reader = statement.ExecuteReader();
            //	Java's lambda tests next() rather than looping: only the first row is read.
            if (reader.Read())
            {
                var key = JdbcRead.GetInt(reader, "C_BankAccount_ID");
                var name = JdbcRead.GetString(reader, "AccountNo");
                var pp = new KeyNamePair(key, name);
                accounts.Add(pp);
                if (cashJournal)
                {
                    if (key == c_bankAccount_id)
                    {
                        selectedCashBook = pp;
                    }

                    if (selectedCashBook is null && JdbcRead.GetString(reader, "IsDefault") == "Y") //  Default
                    {
                        selectedCashBook = pp;
                    }
                }
                else
                {
                    if (key == c_bankAccount_id)
                    {
                        selectedBankAccount = pp;
                    }

                    if (selectedBankAccount is null && JdbcRead.GetString(reader, "IsDefault") == "Y") //  Default
                    {
                        selectedBankAccount = pp;
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Severe(e.Message);
        }

        return accounts;
    }

    /// <summary>The currently selected bank account (Java <c>getSelectedBankAccount</c>).</summary>
    /// <returns>the pair, or <see langword="null"/>.</returns>
    public KeyNamePair? GetSelectedBankAccount() => selectedBankAccount;

    /// <summary>The cash books/cash journals (Java <c>getCashBooks</c>).</summary>
    /// <returns>the accounts.</returns>
    public List<KeyNamePair> GetCashBooks() => GetBankAccounts(true);

    /// <summary>The currently selected cash book (Java <c>getSelectedCashBook</c>).</summary>
    /// <returns>the pair, or <see langword="null"/>.</returns>
    public KeyNamePair? GetSelectedCashBook() => selectedCashBook;

    /// <summary>
    /// Converts the current payment amount to a different currency (Java <c>getConvertedAmount</c>).
    /// </summary>
    /// <param name="currencyTo_id">the currency target.</param>
    /// <returns>the converted amount, or <see langword="null"/> when no rate is available.</returns>
    public decimal? GetConvertedAmount(int currencyTo_id)
        => MConversionRate.Convert(Env.GetCtx(), paymentAmount, c_currency_id, currencyTo_id, ad_client_id, ad_org_id);

    /// <summary>
    /// Uses the changes made in the editor to create a new payment and completes it (Java <c>saveChanges</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the payment was created and completed.</returns>
    public bool SaveChanges()
    {
        errorMsg = "";
        errorInfo = "";

        if (!CheckMandatory()) // Also updates all values
        {
            return false;
        }

        // BF [ 1920179 ] perform the save in a trx's context.
        var success = false;
        try
        {
            Trx.Run((string trxName) => { success = SaveChangesInTrx(trxName); });
        }
        catch (Exception e)
        {
            success = false;
            errorMsg = e.Message;
        }

        payment?.Set_TrxName(null);
        return success;
    }

    /// <summary>
    /// Saves the editor changes in the transaction scope and creates/completes the payment (Java
    /// <c>saveChangesInTrx</c>).
    /// </summary>
    /// <param name="trxName">the transaction name.</param>
    /// <returns><see langword="true"/> when the changes can be committed.</returns>
    private bool SaveChangesInTrx(string? trxName)
    {
        var newPaymentRule = editor.GetPaymentRule() ?? "";
        Log.Info("Payment Rule: " + newPaymentRule);

        const string payTypes = "KTSDBP";
        if (!payTypes.Contains(newPaymentRule, StringComparison.Ordinal) || newPaymentRule.Length == 0)
        {
            throw new ArgumentException("Payment Rule is null, empty or not recognized.");
        }

        /**********************
         *	Save Values to mTab
         */
        Log.Config("Saving changes");

        //  Payment Rule
        if (!newPaymentRule.Equals(paymentRule, StringComparison.Ordinal))
        {
            _ = gridTab.SetValue("PaymentRule", newPaymentRule);
        }

        if (onlyChangePaymentRule)
        {
            return true;
        }

        // On Credit - update the payment term
        if (newPaymentRule.Equals(PAYMENTRULE_OnCredit, StringComparison.Ordinal))
        {
            if (!newPaymentRule.Equals(paymentRule, StringComparison.Ordinal))
            {
                _ = gridTab.SetValue("PaymentRule", newPaymentRule);
            }

            if (new_c_paymentTerm_id != c_paymentTerm_id)
            {
                _ = gridTab.SetValue("C_PaymentTerm_ID", new_c_paymentTerm_id);
            }

            return true;
        }

        //  Create a payment
        var payAmount = new_paymentAmount;

        // Check the date
        new_dateAcct ??= dateAcct;

        if (isInvoice)
        {
            var invoice = invoices[0];
            if (invoice.isCreditMemo())
            {
                payAmount = -payAmount;
            }
        }

        // Info
        Log.Config("C_Order_ID=" + c_order_id + ", C_Invoice_ID=" + c_invoice_id + ", Amt=" + payAmount);

        /***********************
         *  Create Payments
         */

        Log.Fine("Creating new Payment - " + newPaymentRule);

        //  Set Amount
        var createdPayment = new MPayment(Env.GetCtx(), 0, trxName);
        payment = createdPayment;

        createdPayment.C_BPartner_ID = c_bpartner_id;
        createdPayment.C_Invoice_ID = c_invoice_id;
        createdPayment.C_Order_ID = c_order_id;
        createdPayment.DateTrx = new_dateAcct;
        createdPayment.DateAcct = new_dateAcct;
        createdPayment.SetAmount(c_currency_id, payAmount);

        if (newPaymentRule.Equals(PAYMENTRULE_CreditCard, StringComparison.Ordinal))
        {
            createdPayment.SetCreditCard(MPayment.TRXTYPE_Sales, new_ccType,
                new_ccNumber, "", new_ccExpDate);
            createdPayment.A_Name = new_ccName;
        }
        else if (newPaymentRule.Equals(PAYMENTRULE_DirectDeposit, StringComparison.Ordinal)
                 || newPaymentRule.Equals(PAYMENTRULE_DirectDebit, StringComparison.Ordinal))
        {
            var bpBankAccount = new MBankAccount(Env.GetCtx(), new_c_bp_bankAccount_id, null);
            createdPayment.SetBankACH(new_c_bp_bankAccount_id, isSOTrx, newPaymentRule,
                bpBankAccount.GetBank().RoutingNo, bpBankAccount.AccountNo);
        }
        else if (newPaymentRule.Equals(PAYMENTRULE_Check, StringComparison.Ordinal))
        {
            createdPayment.SetBankCheck(new_c_bankAccount_id, isSOTrx, new_checkRoutingNumber,
                new_checkAccountNumber, new_checkNumber);
        }
        else if (newPaymentRule.Equals(PAYMENTRULE_Cash, StringComparison.Ordinal))
        {
            // Get changes to cash amount
            createdPayment.SetBankCash(new_cashBook_id, isSOTrx, TENDERTYPE_Cash);
        }

        if (!createdPayment.Save())
        {
            Log.Warning("Unable to save draft payment! Payment deleted.");
            errorMsg = MSG_PaymentNotCreated;
            errorInfo = createdPayment.GetErrorMessage();
            createdPayment.DeleteEx(true, null);
            payment = null;
            return false;
        }

        var approved = false;
        if (processOnline)
        {
            Log.Config("Processing payment on-line");
            approved = createdPayment.ProcessOnline();
            onlineInfo = createdPayment.R_RespMsg + " (" + createdPayment.R_AuthCode
                + ") ID=" + createdPayment.R_PnRef;
            processOnline = false;

            if (!approved)
            {
                Log.Warning("Unable to save process payment online! Payment (deleted): " + createdPayment);
                errorMsg = MSG_PaymentNotProcessed;
                errorInfo = createdPayment.GetErrorMessage();
                createdPayment.Delete(true);
                payment = null;
                return false;
            }
        }

        var ok = createdPayment.ProcessIt(DocAction.ACTION_Complete);

        if (!ok)
        {
            if (approved)
            {
                //  This is a problem that will need human intervention
                //  The payment was processed through an online processor
                //  and approved, but the payment could not be completed.
                //  Save the payment, as it has a record of the online
                //  process and let the user figure out what when wrong.
                errorMsg = MSG_PaymentNotCompletedAfterProcessApproval;
                createdPayment.SaveEx();
                Log.Severe("Payment approved online but not completed! Payment exists: " + createdPayment);
            }
            else
            {
                //  No online process but something went wrong.  Delete the payment.
                //  Check the logs or any exceptions for info.
                Log.Warning("Unable to complete payment! Payment (deleted): " + createdPayment);
                errorMsg = MSG_PaymentNotCreated;
                errorInfo = createdPayment.GetErrorMessage();
                createdPayment.Delete(true);
                payment = null;
            }

            return false;
        }

        createdPayment.SaveEx();
        paymentDocNumber = createdPayment.GetDocumentNo();
        Log.Config("Payment completed: " + createdPayment);

        //	Set Payment
        _ = gridTab.SetValue("C_Payment_ID", createdPayment.C_Payment_ID);

        return errorMsg.Length == 0;
    }

    /// <summary>The document number of the generated payment (Java <c>getPaymentDocNumber</c>).</summary>
    /// <returns>the document number, or <see langword="null"/>.</returns>
    public string? GetPaymentDocNumber() => paymentDocNumber;

    /// <summary>
    /// Validates the mandatory data of the selected payment rule and updates the editor error flags (Java
    /// <c>checkMandatory</c>).
    /// </summary>
    /// <returns><see langword="true"/> when all mandatory items are OK.</returns>
    public bool CheckMandatory()
    {
        Log.Config("");

        //  only Payment Rule
        if (onlyChangePaymentRule)
        {
            return true;
        }

        GetValues();

        /***********************
         *	Mandatory Data Check
         */
        var dataOK = true;
        // paymentAmount
        editor.SetMandatory(CPaymentEditor.FIELD_bAmount, true);
        editor.SetMandatory(CPaymentEditor.FIELD_kAmount, true);
        editor.SetMandatory(CPaymentEditor.FIELD_sAmount, true);
        editor.SetMandatory(CPaymentEditor.FIELD_tAmount, true);
        if (new_paymentAmount == 0m)
        {
            editor.SetError(CPaymentEditor.FIELD_bAmount, true);
            editor.SetError(CPaymentEditor.FIELD_kAmount, true);
            editor.SetError(CPaymentEditor.FIELD_sAmount, true);
            editor.SetError(CPaymentEditor.FIELD_tAmount, true);
            errorMsg = MSG_ZeroPaymentAmount;
            dataOK = false;
        }

        //	B (Cash)		(Currency)
        if (new_paymentRule.Equals(PAYMENTRULE_Cash, StringComparison.Ordinal))
        {
            editor.SetMandatory(CPaymentEditor.FIELD_bCashBook, true);
            if (new_cashBook_id == 0)
            {
                editor.SetError(CPaymentEditor.FIELD_bCashBook, true);
                errorMsg = Msg_NoCashJournalSelected;
                dataOK = false;
            }
            else
            {
                editor.SetError(CPaymentEditor.FIELD_bCashBook, false);
            }
        }

        //	K (CreditCard)  Type, Number, Exp, Approval
        else if (new_paymentRule.Equals(PAYMENTRULE_CreditCard, StringComparison.Ordinal))
        {
            editor.SetMandatory(CPaymentEditor.FIELD_kType, true);
            if (new_ccType.Length == 0)
            {
                errorMsg = MSG_NoCreditCardTypeSelected;
                editor.SetError(CPaymentEditor.FIELD_kType, true);
                dataOK = false;
            }
            // Validation of the credit card number is moved to the payment processor.
            // Different payment processors can have different validation rules.
        }

        //	T (Transfer)	BPartner_Bank
        else if (new_paymentRule.Equals(PAYMENTRULE_DirectDeposit, StringComparison.Ordinal)
                 || new_paymentRule.Equals(PAYMENTRULE_DirectDebit, StringComparison.Ordinal))
        {
            editor.SetMandatory(CPaymentEditor.FIELD_tAccount, true);
            if (new_c_bp_bankAccount_id == 0)
            {
                errorMsg = MSG_NoBPBankAccountSelected;
                editor.SetError(CPaymentEditor.FIELD_tAccount, true);
                dataOK = false;
            }
        } //	Direct
        //      P (PaymentTerm) PaymentTerm
        else if (new_paymentRule.Equals(PAYMENTRULE_OnCredit, StringComparison.Ordinal))
        {
            // ok
            editor.SetMandatory(CPaymentEditor.FIELD_pTerm, true);
        }
        //	S (Check)		(Currency) CheckNo, Routing
        else if (new_paymentRule.Equals(PAYMENTRULE_Check, StringComparison.Ordinal))
        {
            editor.SetMandatory(CPaymentEditor.FIELD_sBankAccount, true);
            editor.SetMandatory(CPaymentEditor.FIELD_sRouting, true);
            editor.SetMandatory(CPaymentEditor.FIELD_sAccountNumber, true);
            editor.SetMandatory(CPaymentEditor.FIELD_sCheckNumber, true);
            if (new_c_bankAccount_id == 0)
            {
                editor.SetError(CPaymentEditor.FIELD_sBankAccount, true);
                errorMsg = "PaymentNoProcessor";
                dataOK = false;
            }

            errorMsg = MPaymentValidate.ValidateRoutingNo(new_checkRoutingNumber);
            if (errorMsg.Length > 0)
            {
                editor.SetError(CPaymentEditor.FIELD_sRouting, true);
                dataOK = false;
            }

            errorMsg = MPaymentValidate.ValidateAccountNo(new_checkAccountNumber);
            if (errorMsg.Length > 0)
            {
                editor.SetError(CPaymentEditor.FIELD_sAccountNumber, true);
                dataOK = false;
            }

            errorMsg = MPaymentValidate.ValidateCheckNo(new_checkNumber);
            if (errorMsg.Length > 0)
            {
                editor.SetError(CPaymentEditor.FIELD_sCheckNumber, true);
                dataOK = false;
            }
        }
        else
        {
            Log.Log(LogLevel.Severe, "Unknown PaymentRule " + new_paymentRule);
            errorMsg = "Unknown PaymentRule " + new_paymentRule;
            return false;
        }

        //
        Log.Config("OK=" + dataOK);
        return dataOK;
    }

    /// <summary>
    /// Processes the payment online; the result can be read through <see cref="GetOnlineInfo"/> (Java
    /// <c>processOnline</c>).
    /// </summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool ProcessOnline()
    {
        processOnline = true;

        return SaveChanges();
    }

    /// <summary>The information returned by the online payment processor (Java <c>getOnlineInfo</c>).</summary>
    /// <returns>the online info, or <see cref="string.Empty"/>.</returns>
    public string GetOnlineInfo() => onlineInfo;

    /// <summary>Reads the user-entered values from the editor (Java <c>getValues</c>).</summary>
    private void GetValues()
    {
        //	New Values
        new_dateAcct = dateAcct;
        new_c_paymentTerm_id = c_paymentTerm_id;
        new_cashBook_id = cashBook_id;
        new_ccType = ccType;
        new_ccName = "";
        new_ccNumber = "";
        new_ccExpDate = "";
        new_c_bankAccount_id = 0;
        new_c_bp_bankAccount_id = 0;
        new_paymentAmount = 0m;
        new_checkRoutingNumber = "";
        new_checkAccountNumber = "";
        new_checkNumber = "";

        new_paymentRule = editor.GetPaymentRule() ?? "";
        new_dateAcct = editor.GetDateAcct(new_paymentRule);
        new_c_bankAccount_id = editor.GetBankAccount(new_paymentRule);
        new_cashBook_id = editor.GetCashBook(new_paymentRule);
        new_dateAcct = editor.GetDateAcct(new_paymentRule);
        new_paymentAmount = editor.GetPaymentAmount(new_paymentRule) ?? 0m;
        new_ccType = editor.GetCreditCardType(new_paymentRule) ?? "";
        new_ccName = editor.GetCreditCardName(new_paymentRule) ?? "";
        new_ccNumber = editor.GetCreditCardNumber(new_paymentRule) ?? "";
        new_ccExpDate = editor.GetCreditCardExpiry(new_paymentRule) ?? "";
        new_c_bp_bankAccount_id = editor.GetBPBankAccount(new_paymentRule);
        new_c_paymentTerm_id = editor.GetPaymentTerm(new_paymentRule);
        new_checkAccountNumber = editor.GetCheckAccountNumber(new_paymentRule) ?? "";
        new_checkRoutingNumber = editor.GetCheckRoutingNumber(new_paymentRule) ?? "";
        new_checkNumber = editor.GetCheckNumber(new_paymentRule) ?? "";
    }

    /// <summary>The current date/time (Java <c>getDate</c>).</summary>
    /// <returns>the current date/time.</returns>
    public DateTime GetDate() => DateTime.Now;

    /// <summary>The payment amount proposed by the controller (Java <c>getPaymentAmount</c>).</summary>
    /// <returns>the amount.</returns>
    public decimal GetPaymentAmount() => paymentAmount;

    /// <summary>Whether only the payment rule may change (Java <c>isOnlyChangePaymentRule</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsOnlyChangePaymentRule() => onlyChangePaymentRule;

    /// <summary>Message key of "no business partner found" (Java <c>MSG_NoBusinessPartnerFound</c>).</summary>
    private const string MSG_NoBusinessPartnerFound = "PaymentFormController: NoBusinessPartnerFound";

    /// <summary>Message key of "document reversed or voided" (Java <c>MSG_DocumentReverserdOrVoided</c>).</summary>
    private const string MSG_DocumentReverserdOrVoided = "PaymentFormController: DocumentReversedOrVoided";

    /// <summary>Message key of "payment not created" (Java <c>MSG_PaymentNotCreated</c>).</summary>
    private const string MSG_PaymentNotCreated = "PaymentFormController: PaymentNotCreated";

    /// <summary>
    /// Message key of "payment not completed after process approval" (Java
    /// <c>MSG_PaymentNotCompletedAfterProcessApproval</c>).
    /// </summary>
    private const string MSG_PaymentNotCompletedAfterProcessApproval =
        "PaymentFormController: PaymentNotCompletedAfterProcessApproval";

    /// <summary>Message key of "payment not processed" (Java <c>MSG_PaymentNotProcessed</c>).</summary>
    private const string MSG_PaymentNotProcessed = "PaymentFormController: PaymentNotProcessed";

    /// <summary>Message key of "no cash journal selected" (Java <c>Msg_NoCashJournalSelected</c>).</summary>
    private const string Msg_NoCashJournalSelected = "PaymentFormController: NoCashJournalSelected";

    /// <summary>Message key of "no credit card type selected" (Java <c>MSG_NoCreditCardTypeSelected</c>).</summary>
    private const string MSG_NoCreditCardTypeSelected = "PaymentFormController: NoCreditCardTypeSelected";

    /// <summary>Message key of "no BP bank account selected" (Java <c>MSG_NoBPBankAccountSelected</c>).</summary>
    private const string MSG_NoBPBankAccountSelected = "PaymentFormController: NoBPBankAccountSelected";

    /// <summary>Message key of "zero payment amount" (Java <c>MSG_ZeroPaymentAmount</c>).</summary>
    private const string MSG_ZeroPaymentAmount = "PaymentFormController: ZeroPaymentAmount";
}
