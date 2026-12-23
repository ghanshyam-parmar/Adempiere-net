using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Create Order From Return Order).
/// Port of <c>org.spin.process.CreateOrderFromReturnOrderAbstract</c> (98 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>String</c> → <see cref="string"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>prepare()</c> → <see cref="Prepare"/> and
/// <c>getParameterAsTimestamp/Int/String</c> → the ported <c>SvrProcess.GetParameterAs*</c> members.</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class CreateOrderFromReturnOrderAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_C_Order_Return_CreateOrder";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create Order From Return Order";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54323;

    /// <summary>Parameter Name for Date Ordered.</summary>
    public const string DATEORDERED = "DateOrdered";

    /// <summary>Parameter Name for Target Document Type.</summary>
    public const string C_DOCTYPETARGET_ID = "C_DocTypeTarget_ID";

    /// <summary>Parameter Name for Document Action.</summary>
    public const string DOCACTION = "DocAction";

    /// <summary>Parameter Value for Date Ordered.</summary>
    private DateTime? dateOrdered;

    /// <summary>Parameter Value for Target Document Type.</summary>
    private int docTypeTargetId;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <inheritdoc />
    protected override void Prepare()
    {
        dateOrdered = GetParameterAsTimestamp(DATEORDERED);
        docTypeTargetId = GetParameterAsInt(C_DOCTYPETARGET_ID);
        docAction = GetParameterAsString(DOCACTION);
    }

    /// <summary>Getter Parameter Value for Date Ordered.</summary>
    protected DateTime? GetDateOrdered() => dateOrdered;

    /// <summary>Setter Parameter Value for Date Ordered.</summary>
    protected void SetDateOrdered(DateTime? dateOrdered) => this.dateOrdered = dateOrdered;

    /// <summary>Getter Parameter Value for Target Document Type.</summary>
    protected int GetDocTypeTargetId() => docTypeTargetId;

    /// <summary>Setter Parameter Value for Target Document Type.</summary>
    protected void SetDocTypeTargetId(int docTypeTargetId) => this.docTypeTargetId = docTypeTargetId;

    /// <summary>Getter Parameter Value for Document Action.</summary>
    protected string? GetDocAction() => docAction;

    /// <summary>Setter Parameter Value for Document Action.</summary>
    protected void SetDocAction(string? docAction) => this.docAction = docAction;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
