using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Deposit From Cash Process).
/// Port of <c>org.spin.process.DepositFromCashAbstract</c> (203 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>prepare()</c> → <see cref="Prepare"/> and
/// <c>getParameterAsString/Int/Boolean/Timestamp</c> → the ported <c>SvrProcess.GetParameterAs*</c> members.</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class DepositFromCashAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBPDepositFromCash";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Deposit From Cash Process";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54014;

    /// <summary>Parameter Name for Transaction Date.</summary>
    public const string DATETRX = "DateTrx";

    /// <summary>Parameter Name for Bank Account.</summary>
    public const string C_BANKACCOUNT_ID = "C_BankAccount_ID";

    /// <summary>Parameter Name for Business Partner.</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for Document No.</summary>
    public const string DOCUMENTNO = "DocumentNo";

    /// <summary>Parameter Name for Split Deposits.</summary>
    public const string ISSPLITDEPOSITS = "IsSplitDeposits";

    /// <summary>Parameter Name for Charge.</summary>
    public const string C_CHARGE_ID = "C_Charge_ID";

    /// <summary>Parameter Name for Withdrawal Document Type.</summary>
    public const string WITHDRAWALDOCUMENTTYPE_ID = "WithdrawalDocumentType_ID";

    /// <summary>Parameter Name for Deposit Document Type.</summary>
    public const string DEPOSITDOCUMENTTYPE_ID = "DepositDocumentType_ID";

    /// <summary>Parameter Name for Tender type.</summary>
    public const string TENDERTYPE = "TenderType";

    /// <summary>Parameter Name for Reconcile Automatically.</summary>
    public const string ISAUTORECONCILED = "IsAutoReconciled";

    /// <summary>Parameter Value for Transaction Date.</summary>
    private DateTime? dateTrx;

    /// <summary>Parameter Value for Bank Account.</summary>
    private int bankAccountId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Document No.</summary>
    private string? documentNo;

    /// <summary>Parameter Value for Split Deposits.</summary>
    private bool isSplitDeposits;

    /// <summary>Parameter Value for Charge.</summary>
    private int chargeId;

    /// <summary>Parameter Value for Withdrawal Document Type.</summary>
    private int withdrawalDocumentTypeId;

    /// <summary>Parameter Value for Deposit Document Type.</summary>
    private int depositDocumentTypeId;

    /// <summary>Parameter Value for Tender type.</summary>
    private string? tenderType;

    /// <summary>Parameter Value for Reconcile Automatically.</summary>
    private bool isAutoReconciled;

    /// <inheritdoc />
    protected override void Prepare()
    {
        dateTrx = GetParameterAsTimestamp(DATETRX);
        bankAccountId = GetParameterAsInt(C_BANKACCOUNT_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        documentNo = GetParameterAsString(DOCUMENTNO);
        isSplitDeposits = GetParameterAsBoolean(ISSPLITDEPOSITS);
        chargeId = GetParameterAsInt(C_CHARGE_ID);
        withdrawalDocumentTypeId = GetParameterAsInt(WITHDRAWALDOCUMENTTYPE_ID);
        depositDocumentTypeId = GetParameterAsInt(DEPOSITDOCUMENTTYPE_ID);
        tenderType = GetParameterAsString(TENDERTYPE);
        isAutoReconciled = GetParameterAsBoolean(ISAUTORECONCILED);
    }

    /// <summary>Getter Parameter Value for Transaction Date.</summary>
    protected DateTime? GetDateTrx() => dateTrx;

    /// <summary>Setter Parameter Value for Transaction Date.</summary>
    protected void SetDateTrx(DateTime? dateTrx) => this.dateTrx = dateTrx;

    /// <summary>Getter Parameter Value for Bank Account.</summary>
    protected int GetBankAccountId() => bankAccountId;

    /// <summary>Setter Parameter Value for Bank Account.</summary>
    protected void SetBankAccountId(int bankAccountId) => this.bankAccountId = bankAccountId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    protected int GetBPartnerId() => bPartnerId;

    /// <summary>Setter Parameter Value for Business Partner.</summary>
    protected void SetBPartnerId(int bPartnerId) => this.bPartnerId = bPartnerId;

    /// <summary>Getter Parameter Value for Document No.</summary>
    protected string? GetDocumentNo() => documentNo;

    /// <summary>Setter Parameter Value for Document No.</summary>
    protected void SetDocumentNo(string? documentNo) => this.documentNo = documentNo;

    /// <summary>Getter Parameter Value for Split Deposits.</summary>
    protected bool IsSplitDeposits() => isSplitDeposits;

    /// <summary>Setter Parameter Value for Split Deposits.</summary>
    protected void SetIsSplitDeposits(bool isSplitDeposits) => this.isSplitDeposits = isSplitDeposits;

    /// <summary>Getter Parameter Value for Charge.</summary>
    protected int GetChargeId() => chargeId;

    /// <summary>Setter Parameter Value for Charge.</summary>
    protected void SetChargeId(int chargeId) => this.chargeId = chargeId;

    /// <summary>Getter Parameter Value for Withdrawal Document Type.</summary>
    protected int GetWithdrawalDocumentTypeId() => withdrawalDocumentTypeId;

    /// <summary>Setter Parameter Value for Withdrawal Document Type.</summary>
    protected void SetWithdrawalDocumentTypeId(int withdrawalDocumentTypeId)
        => this.withdrawalDocumentTypeId = withdrawalDocumentTypeId;

    /// <summary>Getter Parameter Value for Deposit Document Type.</summary>
    protected int GetDepositDocumentTypeId() => depositDocumentTypeId;

    /// <summary>Setter Parameter Value for Deposit Document Type.</summary>
    protected void SetDepositDocumentTypeId(int depositDocumentTypeId)
        => this.depositDocumentTypeId = depositDocumentTypeId;

    /// <summary>Getter Parameter Value for Tender type.</summary>
    protected string? GetTenderType() => tenderType;

    /// <summary>Setter Parameter Value for Tender type.</summary>
    protected void SetTenderType(string? tenderType) => this.tenderType = tenderType;

    /// <summary>Getter Parameter Value for Reconcile Automatically.</summary>
    protected bool IsAutoReconciled() => isAutoReconciled;

    /// <summary>Setter Parameter Value for Reconcile Automatically.</summary>
    protected void SetIsAutoReconciled(bool isAutoReconciled) => this.isAutoReconciled = isAutoReconciled;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
