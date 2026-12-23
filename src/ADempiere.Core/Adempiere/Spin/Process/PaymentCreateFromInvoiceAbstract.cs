using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Payment Generate (From Invoice Customer)).
/// Port of <c>org.spin.process.PaymentCreateFromInvoiceAbstract</c> (504 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>prepare()</c> → <see cref="Prepare"/>;
/// <c>getParameterAsInt/String/BigDecimal/Boolean/Timestamp</c> → the ported
/// <c>SvrProcess.GetParameterAs*</c> members.</para>
/// <para>The generated Java class declares <c>protected String getName()</c>, which overrides
/// <c>SvrProcess.getName()</c>; the port keeps that relationship with <see cref="GetName"/> so the parameter value is
/// returned, exactly as the generated class does in Java.</para>
/// <para>The parameter-name constants are public API in Java and are kept; the process id/value/name accessors are
/// static getters over the private constants (Java declares them <c>public static final</c>).</para>
/// </remarks>
public abstract class PaymentCreateFromInvoiceAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_PaymentGenerateFromInvoice";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Payment Generate (From Invoice Customer)";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54062;

    /// <summary>Parameter Name for Target Document Type.</summary>
    public const string C_DOCTYPETARGET_ID = "C_DocTypeTarget_ID";

    /// <summary>Parameter Name for Document Date.</summary>
    public const string DATEDOC = "DateDoc";

    /// <summary>Parameter Name for Bank Account.</summary>
    public const string C_BANKACCOUNT_ID = "C_BankAccount_ID";

    /// <summary>Parameter Name for Payment date.</summary>
    public const string PAYDATE = "PayDate";

    /// <summary>Parameter Name for Tender type.</summary>
    public const string TENDERTYPE = "TenderType";

    /// <summary>Parameter Name for Payment amount.</summary>
    public const string PAYAMT = "PayAmt";

    /// <summary>Parameter Name for Over/Under Payment.</summary>
    public const string ISOVERUNDERPAYMENT = "IsOverUnderPayment";

    /// <summary>Parameter Name for Routing No.</summary>
    public const string ROUTINGNO = "RoutingNo";

    /// <summary>Parameter Name for Account No.</summary>
    public const string ACCOUNTNO = "AccountNo";

    /// <summary>Parameter Name for Check No.</summary>
    public const string CHECKNO = "CheckNo";

    /// <summary>Parameter Name for Micr.</summary>
    public const string MICR = "Micr";

    /// <summary>Parameter Name for Credit Card.</summary>
    public const string CREDITCARDTYPE = "CreditCardType";

    /// <summary>Parameter Name for Transaction Type.</summary>
    public const string TRXTYPE = "TrxType";

    /// <summary>Parameter Name for Number.</summary>
    public const string CREDITCARDNUMBER = "CreditCardNumber";

    /// <summary>Parameter Name for Verification Code.</summary>
    public const string CREDITCARDVV = "CreditCardVV";

    /// <summary>Parameter Name for Exp. Month.</summary>
    public const string CREDITCARDEXPMM = "CreditCardExpMM";

    /// <summary>Parameter Name for Exp. Year.</summary>
    public const string CREDITCARDEXPYY = "CreditCardExpYY";

    /// <summary>Parameter Name for Account Name.</summary>
    public const string A_NAME = "A_Name";

    /// <summary>Parameter Name for Account Street.</summary>
    public const string A_STREET = "A_Street";

    /// <summary>Parameter Name for Account City.</summary>
    public const string A_CITY = "A_City";

    /// <summary>Parameter Name for Account Zip/Postal.</summary>
    public const string A_ZIP = "A_Zip";

    /// <summary>Parameter Name for Account State.</summary>
    public const string A_STATE = "A_State";

    /// <summary>Parameter Name for Account Country.</summary>
    public const string A_COUNTRY = "A_Country";

    /// <summary>Parameter Name for Driver License.</summary>
    public const string A_IDENT_DL = "A_Ident_DL";

    /// <summary>Parameter Name for Social Security No.</summary>
    public const string A_IDENT_SSN = "A_Ident_SSN";

    /// <summary>Parameter Name for Account EMail.</summary>
    public const string A_EMAIL = "A_EMail";

    /// <summary>Parameter Name for Tax Amount.</summary>
    public const string TAXAMT = "TaxAmt";

    /// <summary>Parameter Name for PO Number.</summary>
    public const string PONUM = "PONum";

    /// <summary>Parameter Name for Voice authorization code.</summary>
    public const string VOICEAUTHCODE = "VoiceAuthCode";

    /// <summary>Parameter Name for Original Transaction ID.</summary>
    public const string ORIG_TRXID = "Orig_TrxID";

    /// <summary>Parameter Value for Target Document Type.</summary>
    private int docTypeTargetId;

    /// <summary>Parameter Value for Document Date.</summary>
    private DateTime? dateDoc;

    /// <summary>Parameter Value for Bank Account.</summary>
    private int bankAccountId;

    /// <summary>Parameter Value for Payment date.</summary>
    private DateTime? payDate;

    /// <summary>Parameter Value for Tender type.</summary>
    private string? tenderType;

    /// <summary>Parameter Value for Payment amount.</summary>
    private decimal? payAmt;

    /// <summary>Parameter Value for Over/Under Payment.</summary>
    private bool isOverUnderPayment;

    /// <summary>Parameter Value for Routing No.</summary>
    private string? routingNo;

    /// <summary>Parameter Value for Account No.</summary>
    private string? accountNo;

    /// <summary>Parameter Value for Check No.</summary>
    private string? checkNo;

    /// <summary>Parameter Value for Micr.</summary>
    private string? micr;

    /// <summary>Parameter Value for Credit Card.</summary>
    private string? creditCardType;

    /// <summary>Parameter Value for Transaction Type.</summary>
    private string? trxType;

    /// <summary>Parameter Value for Number.</summary>
    private string? creditCardNumber;

    /// <summary>Parameter Value for Verification Code.</summary>
    private string? creditCardVV;

    /// <summary>Parameter Value for Exp. Month.</summary>
    private int creditCardExpMM;

    /// <summary>Parameter Value for Exp. Year.</summary>
    private int creditCardExpYY;

    /// <summary>Parameter Value for Account Name.</summary>
    private string? name;

    /// <summary>Parameter Value for Account Street.</summary>
    private string? street;

    /// <summary>Parameter Value for Account City.</summary>
    private string? city;

    /// <summary>Parameter Value for Account Zip/Postal.</summary>
    private string? zip;

    /// <summary>Parameter Value for Account State.</summary>
    private string? state;

    /// <summary>Parameter Value for Account Country.</summary>
    private string? country;

    /// <summary>Parameter Value for Driver License.</summary>
    private string? identDL;

    /// <summary>Parameter Value for Social Security No.</summary>
    private string? identSSN;

    /// <summary>Parameter Value for Account EMail.</summary>
    private string? eMail;

    /// <summary>Parameter Value for Tax Amount.</summary>
    private decimal? taxAmt;

    /// <summary>Parameter Value for PO Number.</summary>
    private string? pONum;

    /// <summary>Parameter Value for Voice authorization code.</summary>
    private string? voiceAuthCode;

    /// <summary>Parameter Value for Original Transaction ID.</summary>
    private string? trxID;

    /// <inheritdoc />
    protected override void Prepare()
    {
        docTypeTargetId = GetParameterAsInt(C_DOCTYPETARGET_ID);
        dateDoc = GetParameterAsTimestamp(DATEDOC);
        bankAccountId = GetParameterAsInt(C_BANKACCOUNT_ID);
        payDate = GetParameterAsTimestamp(PAYDATE);
        tenderType = GetParameterAsString(TENDERTYPE);
        payAmt = GetParameterAsBigDecimal(PAYAMT);
        isOverUnderPayment = GetParameterAsBoolean(ISOVERUNDERPAYMENT);
        routingNo = GetParameterAsString(ROUTINGNO);
        accountNo = GetParameterAsString(ACCOUNTNO);
        checkNo = GetParameterAsString(CHECKNO);
        micr = GetParameterAsString(MICR);
        creditCardType = GetParameterAsString(CREDITCARDTYPE);
        trxType = GetParameterAsString(TRXTYPE);
        creditCardNumber = GetParameterAsString(CREDITCARDNUMBER);
        creditCardVV = GetParameterAsString(CREDITCARDVV);
        creditCardExpMM = GetParameterAsInt(CREDITCARDEXPMM);
        creditCardExpYY = GetParameterAsInt(CREDITCARDEXPYY);
        name = GetParameterAsString(A_NAME);
        street = GetParameterAsString(A_STREET);
        city = GetParameterAsString(A_CITY);
        zip = GetParameterAsString(A_ZIP);
        state = GetParameterAsString(A_STATE);
        country = GetParameterAsString(A_COUNTRY);
        identDL = GetParameterAsString(A_IDENT_DL);
        identSSN = GetParameterAsString(A_IDENT_SSN);
        eMail = GetParameterAsString(A_EMAIL);
        taxAmt = GetParameterAsBigDecimal(TAXAMT);
        pONum = GetParameterAsString(PONUM);
        voiceAuthCode = GetParameterAsString(VOICEAUTHCODE);
        trxID = GetParameterAsString(ORIG_TRXID);
    }

    /// <summary>Getter Parameter Value for Target Document Type.</summary>
    protected int GetDocTypeTargetId() => docTypeTargetId;

    /// <summary>Setter Parameter Value for Target Document Type.</summary>
    protected void SetDocTypeTargetId(int docTypeTargetId) => this.docTypeTargetId = docTypeTargetId;

    /// <summary>Getter Parameter Value for Document Date.</summary>
    protected DateTime? GetDateDoc() => dateDoc;

    /// <summary>Setter Parameter Value for Document Date.</summary>
    protected void SetDateDoc(DateTime? dateDoc) => this.dateDoc = dateDoc;

    /// <summary>Getter Parameter Value for Bank Account.</summary>
    protected int GetBankAccountId() => bankAccountId;

    /// <summary>Setter Parameter Value for Bank Account.</summary>
    protected void SetBankAccountId(int bankAccountId) => this.bankAccountId = bankAccountId;

    /// <summary>Getter Parameter Value for Payment date.</summary>
    protected DateTime? GetPayDate() => payDate;

    /// <summary>Setter Parameter Value for Payment date.</summary>
    protected void SetPayDate(DateTime? payDate) => this.payDate = payDate;

    /// <summary>Getter Parameter Value for Tender type.</summary>
    protected string? GetTenderType() => tenderType;

    /// <summary>Setter Parameter Value for Tender type.</summary>
    protected void SetTenderType(string? tenderType) => this.tenderType = tenderType;

    /// <summary>Getter Parameter Value for Payment amount.</summary>
    protected decimal? GetPayAmt() => payAmt;

    /// <summary>Setter Parameter Value for Payment amount.</summary>
    protected void SetPayAmt(decimal? payAmt) => this.payAmt = payAmt;

    /// <summary>Getter Parameter Value for Over/Under Payment.</summary>
    protected bool IsOverUnderPayment() => isOverUnderPayment;

    /// <summary>Setter Parameter Value for Over/Under Payment.</summary>
    protected void SetIsOverUnderPayment(bool isOverUnderPayment) => this.isOverUnderPayment = isOverUnderPayment;

    /// <summary>Getter Parameter Value for Routing No.</summary>
    protected string? GetRoutingNo() => routingNo;

    /// <summary>Setter Parameter Value for Routing No.</summary>
    protected void SetRoutingNo(string? routingNo) => this.routingNo = routingNo;

    /// <summary>Getter Parameter Value for Account No.</summary>
    protected string? GetAccountNo() => accountNo;

    /// <summary>Setter Parameter Value for Account No.</summary>
    protected void SetAccountNo(string? accountNo) => this.accountNo = accountNo;

    /// <summary>Getter Parameter Value for Check No.</summary>
    protected string? GetCheckNo() => checkNo;

    /// <summary>Setter Parameter Value for Check No.</summary>
    protected void SetCheckNo(string? checkNo) => this.checkNo = checkNo;

    /// <summary>Getter Parameter Value for Micr.</summary>
    protected string? GetMicr() => micr;

    /// <summary>Setter Parameter Value for Micr.</summary>
    protected void SetMicr(string? micr) => this.micr = micr;

    /// <summary>Getter Parameter Value for Credit Card.</summary>
    protected string? GetCreditCardType() => creditCardType;

    /// <summary>Setter Parameter Value for Credit Card.</summary>
    protected void SetCreditCardType(string? creditCardType) => this.creditCardType = creditCardType;

    /// <summary>Getter Parameter Value for Transaction Type.</summary>
    protected string? GetTrxType() => trxType;

    /// <summary>Setter Parameter Value for Transaction Type.</summary>
    protected void SetTrxType(string? trxType) => this.trxType = trxType;

    /// <summary>Getter Parameter Value for Number.</summary>
    protected string? GetCreditCardNumber() => creditCardNumber;

    /// <summary>Setter Parameter Value for Number.</summary>
    protected void SetCreditCardNumber(string? creditCardNumber) => this.creditCardNumber = creditCardNumber;

    /// <summary>Getter Parameter Value for Verification Code.</summary>
    protected string? GetCreditCardVV() => creditCardVV;

    /// <summary>Setter Parameter Value for Verification Code.</summary>
    protected void SetCreditCardVV(string? creditCardVV) => this.creditCardVV = creditCardVV;

    /// <summary>Getter Parameter Value for Exp. Month.</summary>
    protected int GetCreditCardExpMM() => creditCardExpMM;

    /// <summary>Setter Parameter Value for Exp. Month.</summary>
    protected void SetCreditCardExpMM(int creditCardExpMM) => this.creditCardExpMM = creditCardExpMM;

    /// <summary>Getter Parameter Value for Exp. Year.</summary>
    protected int GetCreditCardExpYY() => creditCardExpYY;

    /// <summary>Setter Parameter Value for Exp. Year.</summary>
    protected void SetCreditCardExpYY(int creditCardExpYY) => this.creditCardExpYY = creditCardExpYY;

    /// <inheritdoc />
    /// <remarks>
    /// Java's generated class declares <c>protected String getName()</c>, which overrides
    /// <c>SvrProcess.getName()</c>; the override is kept here.
    /// </remarks>
    protected override string? GetName() => name;

    /// <summary>Setter Parameter Value for Account Name.</summary>
    protected void SetName(string? name) => this.name = name;

    /// <summary>Getter Parameter Value for Account Street.</summary>
    protected string? GetStreet() => street;

    /// <summary>Setter Parameter Value for Account Street.</summary>
    protected void SetStreet(string? street) => this.street = street;

    /// <summary>Getter Parameter Value for Account City.</summary>
    protected string? GetCity() => city;

    /// <summary>Setter Parameter Value for Account City.</summary>
    protected void SetCity(string? city) => this.city = city;

    /// <summary>Getter Parameter Value for Account Zip/Postal.</summary>
    protected string? GetZip() => zip;

    /// <summary>Setter Parameter Value for Account Zip/Postal.</summary>
    protected void SetZip(string? zip) => this.zip = zip;

    /// <summary>Getter Parameter Value for Account State.</summary>
    protected string? GetState() => state;

    /// <summary>Setter Parameter Value for Account State.</summary>
    protected void SetState(string? state) => this.state = state;

    /// <summary>Getter Parameter Value for Account Country.</summary>
    protected string? GetCountry() => country;

    /// <summary>Setter Parameter Value for Account Country.</summary>
    protected void SetCountry(string? country) => this.country = country;

    /// <summary>Getter Parameter Value for Driver License.</summary>
    protected string? GetIdentDL() => identDL;

    /// <summary>Setter Parameter Value for Driver License.</summary>
    protected void SetIdentDL(string? identDL) => this.identDL = identDL;

    /// <summary>Getter Parameter Value for Social Security No.</summary>
    protected string? GetIdentSSN() => identSSN;

    /// <summary>Setter Parameter Value for Social Security No.</summary>
    protected void SetIdentSSN(string? identSSN) => this.identSSN = identSSN;

    /// <summary>Getter Parameter Value for Account EMail.</summary>
    protected string? GetEMail() => eMail;

    /// <summary>Setter Parameter Value for Account EMail.</summary>
    protected void SetEMail(string? eMail) => this.eMail = eMail;

    /// <summary>Getter Parameter Value for Tax Amount.</summary>
    protected decimal? GetTaxAmt() => taxAmt;

    /// <summary>Setter Parameter Value for Tax Amount.</summary>
    protected void SetTaxAmt(decimal? taxAmt) => this.taxAmt = taxAmt;

    /// <summary>Getter Parameter Value for PO Number.</summary>
    protected string? GetPONum() => pONum;

    /// <summary>Setter Parameter Value for PO Number.</summary>
    protected void SetPONum(string? pONum) => this.pONum = pONum;

    /// <summary>Getter Parameter Value for Voice authorization code.</summary>
    protected string? GetVoiceAuthCode() => voiceAuthCode;

    /// <summary>Setter Parameter Value for Voice authorization code.</summary>
    protected void SetVoiceAuthCode(string? voiceAuthCode) => this.voiceAuthCode = voiceAuthCode;

    /// <summary>Getter Parameter Value for Original Transaction ID.</summary>
    protected string? GetTrxID() => trxID;

    /// <summary>Setter Parameter Value for Original Transaction ID.</summary>
    protected void SetTrxID(string? trxID) => this.trxID = trxID;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
