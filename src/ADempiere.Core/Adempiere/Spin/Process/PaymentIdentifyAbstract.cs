using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Identify Payment).
/// Port of <c>org.spin.process.PaymentIdentifyAbstract</c> (158 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>prepare()</c> → <see cref="Prepare"/> and
/// <c>getParameterAsString/Int/Timestamp</c> → the ported <c>SvrProcess.GetParameterAs*</c> members.</para>
/// <para>The Java class declares the parameter-name constants as <c>public static final String</c>; they are kept as
/// <see langword="public"/> constants. The process id/value/name accessors are Java's static getters over the private
/// constants.</para>
/// </remarks>
public abstract class PaymentIdentifyAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_Payment Identify";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Identify Payment";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54306;

    /// <summary>Parameter Name for Transaction Type.</summary>
    public const string TRXTYPE = "TrxType";

    /// <summary>Parameter Name for Business Partner.</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for Order.</summary>
    public const string C_ORDER_ID = "C_Order_ID";

    /// <summary>Parameter Name for Invoice.</summary>
    public const string C_INVOICE_ID = "C_Invoice_ID";

    /// <summary>Parameter Name for Payment Related.</summary>
    public const string RELATEDPAYMENT_ID = "RelatedPayment_ID";

    /// <summary>Parameter Name for Transaction Date.</summary>
    public const string DATETRX = "DateTrx";

    /// <summary>Parameter Name for Collecting Agent.</summary>
    public const string COLLECTINGAGENT_ID = "CollectingAgent_ID";

    /// <summary>Parameter Value for Transaction Type.</summary>
    private string? trxType;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Order.</summary>
    private int orderId;

    /// <summary>Parameter Value for Invoice.</summary>
    private int invoiceId;

    /// <summary>Parameter Value for Payment Related.</summary>
    private int relatedPaymentId;

    /// <summary>Parameter Value for Transaction Date.</summary>
    private DateTime? dateTrx;

    /// <summary>Parameter Value for Collecting Agent.</summary>
    private int collectingAgentId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        trxType = GetParameterAsString(TRXTYPE);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        orderId = GetParameterAsInt(C_ORDER_ID);
        invoiceId = GetParameterAsInt(C_INVOICE_ID);
        relatedPaymentId = GetParameterAsInt(RELATEDPAYMENT_ID);
        dateTrx = GetParameterAsTimestamp(DATETRX);
        collectingAgentId = GetParameterAsInt(COLLECTINGAGENT_ID);
    }

    /// <summary>Getter Parameter Value for Transaction Type.</summary>
    protected string? GetTrxType() => trxType;

    /// <summary>Setter Parameter Value for Transaction Type.</summary>
    protected void SetTrxType(string? trxType) => this.trxType = trxType;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    protected int GetBPartnerId() => bPartnerId;

    /// <summary>Setter Parameter Value for Business Partner.</summary>
    protected void SetBPartnerId(int bPartnerId) => this.bPartnerId = bPartnerId;

    /// <summary>Getter Parameter Value for Order.</summary>
    protected int GetOrderId() => orderId;

    /// <summary>Setter Parameter Value for Order.</summary>
    protected void SetOrderId(int orderId) => this.orderId = orderId;

    /// <summary>Getter Parameter Value for Invoice.</summary>
    protected int GetInvoiceId() => invoiceId;

    /// <summary>Setter Parameter Value for Invoice.</summary>
    protected void SetInvoiceId(int invoiceId) => this.invoiceId = invoiceId;

    /// <summary>Getter Parameter Value for Payment Related.</summary>
    protected int GetRelatedPaymentId() => relatedPaymentId;

    /// <summary>Setter Parameter Value for Payment Related.</summary>
    protected void SetRelatedPaymentId(int relatedPaymentId) => this.relatedPaymentId = relatedPaymentId;

    /// <summary>Getter Parameter Value for Transaction Date.</summary>
    protected DateTime? GetDateTrx() => dateTrx;

    /// <summary>Setter Parameter Value for Transaction Date.</summary>
    protected void SetDateTrx(DateTime? dateTrx) => this.dateTrx = dateTrx;

    /// <summary>Getter Parameter Value for Collecting Agent.</summary>
    protected int GetCollectingAgentId() => collectingAgentId;

    /// <summary>Setter Parameter Value for Collecting Agent.</summary>
    protected void SetCollectingAgentId(int collectingAgentId) => this.collectingAgentId = collectingAgentId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
