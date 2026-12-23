namespace Adempiere.Controller.Ed;

/// <summary>
/// Contract of the payment editor used by the payment form controllers: it resolves the payment-rule-specific values
/// (bank account, cash book, credit card, check, term) and drives the mandatory/error state of the editor fields. Port of
/// the <c>org.adempiere.controller.ed.CPaymentEditor</c> interface.
/// </summary>
/// <remarks>
/// <para>The Java type is an interface, so it is ported as a C# interface; the field-name constants are the identifiers the
/// implementing form assigns to its editors, so they are kept verbatim.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>.</item>
/// <item><c>java.lang.String</c> → <see cref="string"/>. Java has no nullability annotations and these getters read the
/// current editor selection, which can be empty: the port marks every <see cref="string"/> return, the amount and the
/// accounting date nullable instead of inventing a default, and the <c>paymentRule</c> parameter nullable for the same
/// reason (callers pass the value they got from <see cref="GetPaymentRule"/>).</item>
/// <item>The <c>FIELD_*</c> constants keep their Java values (the Swing component names); they are the keys the
/// implementation uses to find its editors, not localised text.</item>
/// </list>
/// </remarks>
public interface CPaymentEditor
{
    /// <summary>Field name of the payment-rule combo (Java <c>FIELD_payment</c>).</summary>
    public const string FIELD_payment = "paymentCombo";

    /// <summary>Field name of the credit-card type combo (Java <c>FIELD_kType</c>).</summary>
    public const string FIELD_kType = "kTypeCombo";

    /// <summary>Field name of the credit-card number field (Java <c>FIELD_kNumber</c>).</summary>
    public const string FIELD_kNumber = "kNumberField";

    /// <summary>Field name of the credit-card name field (Java <c>FIELD_kName</c>).</summary>
    public const string FIELD_kName = "kNameField";

    /// <summary>Field name of the credit-card expiry field (Java <c>FIELD_kExp</c>).</summary>
    public const string FIELD_kExp = "kExpField";

    /// <summary>Field name of the credit-card approval field (Java <c>FIELD_kApproval</c>).</summary>
    public const string FIELD_kApproval = "kApprovalField";

    /// <summary>Field name of the credit-card amount field (Java <c>FIELD_kAmount</c>).</summary>
    public const string FIELD_kAmount = "kAmountField";

    /// <summary>Field name of the bank-account combo (Java <c>FIELD_tAccount</c>).</summary>
    public const string FIELD_tAccount = "tAccountCombo";

    /// <summary>Field name of the check number field (Java <c>FIELD_sCheckNumber</c>).</summary>
    public const string FIELD_sCheckNumber = "sCheckNumberField";

    /// <summary>Field name of the check account-number field (Java <c>FIELD_sAccountNumber</c>).</summary>
    public const string FIELD_sAccountNumber = "sAccountNumberField";

    /// <summary>Field name of the check routing field (Java <c>FIELD_sRouting</c>).</summary>
    public const string FIELD_sRouting = "sRoutingField";

    /// <summary>Field name of the check currency combo (Java <c>FIELD_sCurrency</c>).</summary>
    public const string FIELD_sCurrency = "sCurrencyCombo";

    /// <summary>Field name of the bank currency combo (Java <c>FIELD_bCurrency</c>).</summary>
    public const string FIELD_bCurrency = "bCurrencyCombo";

    /// <summary>Field name of the payment-term combo (Java <c>FIELD_pTerm</c>).</summary>
    public const string FIELD_pTerm = "pTermCombo";

    /// <summary>Field name of the bank amount field (Java <c>FIELD_bAmount</c>).</summary>
    public const string FIELD_bAmount = "bAmountField";

    /// <summary>Field name of the check amount field (Java <c>FIELD_sAmount</c>).</summary>
    public const string FIELD_sAmount = "sAmountField";

    /// <summary>Field name of the bank date field (Java <c>FIELD_bDate</c>).</summary>
    public const string FIELD_bDate = "bDateField";

    /// <summary>Field name of the check field (Java <c>FIELD_sCheck</c>).</summary>
    public const string FIELD_sCheck = "sCheckField";

    /// <summary>Field name of the bank-account combo (Java <c>FIELD_sBankAccount</c>).</summary>
    public const string FIELD_sBankAccount = "sBankAccountCombo";

    /// <summary>Field name of the cash-book combo (Java <c>FIELD_bCashBook</c>).</summary>
    public const string FIELD_bCashBook = "bCashBookCombo";

    /// <summary>Field name of the transfer amount field (Java <c>FIELD_tAmount</c>).</summary>
    public const string FIELD_tAmount = "tAmountField";

    /// <summary>The selected payment rule (Java <c>getPaymentRule</c>).</summary>
    /// <returns>the payment rule, or <see langword="null"/> when nothing is selected.</returns>
    string? GetPaymentRule();

    /// <summary>The bank account of the payment rule (Java <c>getBankAccount</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the <c>C_BankAccount_ID</c>, or <c>0</c>.</returns>
    int GetBankAccount(string? paymentRule);

    /// <summary>The cash book of the payment rule (Java <c>getCashBook</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the <c>C_CashBook_ID</c>, or <c>0</c>.</returns>
    int GetCashBook(string? paymentRule);

    /// <summary>The accounting date of the payment rule (Java <c>getDateAcct</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the accounting date, or <see langword="null"/>.</returns>
    DateTime? GetDateAcct(string? paymentRule);

    /// <summary>The amount of the payment rule (Java <c>getPaymentAmount</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the amount, or <see langword="null"/>.</returns>
    decimal? GetPaymentAmount(string? paymentRule);

    /// <summary>The credit-card type of the payment rule (Java <c>getCreditCardType</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the credit card type, or <see langword="null"/>.</returns>
    string? GetCreditCardType(string? paymentRule);

    /// <summary>The business-partner bank account of the payment rule (Java <c>getBPBankAccount</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the <c>C_BP_BankAccount_ID</c>, or <c>0</c>.</returns>
    int GetBPBankAccount(string? paymentRule);

    /// <summary>The payment term of the payment rule (Java <c>getPaymentTerm</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the <c>C_PaymentTerm_ID</c>, or <c>0</c>.</returns>
    int GetPaymentTerm(string? paymentRule);

    /// <summary>The credit-card number of the payment rule (Java <c>getCreditCardNumber</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the number, or <see langword="null"/>.</returns>
    string? GetCreditCardNumber(string? paymentRule);

    /// <summary>The credit-card expiry of the payment rule (Java <c>getCreditCardExpiry</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the expiry, or <see langword="null"/>.</returns>
    string? GetCreditCardExpiry(string? paymentRule);

    /// <summary>The credit-card holder of the payment rule (Java <c>getCreditCardName</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the name, or <see langword="null"/>.</returns>
    string? GetCreditCardName(string? paymentRule);

    /// <summary>The check account number of the payment rule (Java <c>getCheckAccountNumber</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the account number, or <see langword="null"/>.</returns>
    string? GetCheckAccountNumber(string? paymentRule);

    /// <summary>The check routing number of the payment rule (Java <c>getCheckRoutingNumber</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the routing number, or <see langword="null"/>.</returns>
    string? GetCheckRoutingNumber(string? paymentRule);

    /// <summary>The check number of the payment rule (Java <c>getCheckNumber</c>).</summary>
    /// <param name="paymentRule">the payment rule.</param>
    /// <returns>the check number, or <see langword="null"/>.</returns>
    string? GetCheckNumber(string? paymentRule);

    /// <summary>Sets the mandatory state of one editor field (Java <c>setMandatory</c>).</summary>
    /// <param name="field">the field name, one of the <c>FIELD_*</c> constants.</param>
    /// <param name="mandatory">whether a value is required.</param>
    void SetMandatory(string field, bool mandatory);

    /// <summary>Sets the error state of one editor field (Java <c>setError</c>).</summary>
    /// <param name="field">the field name, one of the <c>FIELD_*</c> constants.</param>
    /// <param name="error">whether the field value is in error.</param>
    void SetError(string field, bool error);
}
