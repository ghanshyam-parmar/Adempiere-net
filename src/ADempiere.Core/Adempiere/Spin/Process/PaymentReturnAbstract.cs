using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Return Payment).
/// Port of <c>org.spin.process.PaymentReturnAbstract</c> (98 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>prepare()</c> → <see cref="Prepare"/> and
/// <c>getParameterAsInt/String/Timestamp</c> → the ported <c>SvrProcess.GetParameterAs*</c> members.</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class PaymentReturnAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_Payment Return";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Return Payment";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54311;

    /// <summary>Parameter Name for Document Type.</summary>
    public const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>Parameter Name for Document No.</summary>
    public const string DOCUMENTNO = "DocumentNo";

    /// <summary>Parameter Name for Payment date.</summary>
    public const string PAYDATE = "PayDate";

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <summary>Parameter Value for Document No.</summary>
    private string? documentNo;

    /// <summary>Parameter Value for Payment date.</summary>
    private DateTime? payDate;

    /// <inheritdoc />
    protected override void Prepare()
    {
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);
        documentNo = GetParameterAsString(DOCUMENTNO);
        payDate = GetParameterAsTimestamp(PAYDATE);
    }

    /// <summary>Getter Parameter Value for Document Type.</summary>
    protected int GetDocTypeId() => docTypeId;

    /// <summary>Setter Parameter Value for Document Type.</summary>
    protected void SetDocTypeId(int docTypeId) => this.docTypeId = docTypeId;

    /// <summary>Getter Parameter Value for Document No.</summary>
    protected string? GetDocumentNo() => documentNo;

    /// <summary>Setter Parameter Value for Document No.</summary>
    protected void SetDocumentNo(string? documentNo) => this.documentNo = documentNo;

    /// <summary>Getter Parameter Value for Payment date.</summary>
    protected DateTime? GetPayDate() => payDate;

    /// <summary>Setter Parameter Value for Payment date.</summary>
    protected void SetPayDate(DateTime? payDate) => this.payDate = payDate;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
