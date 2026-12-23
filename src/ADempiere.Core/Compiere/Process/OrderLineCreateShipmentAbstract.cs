namespace Compiere.Process;

/// <summary>
/// Generated Process for (Create Shipment).
/// Port of <c>org.compiere.process.OrderLineCreateShipmentAbstract</c> (97 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (the parameter
/// value is unset until <c>prepare()</c> reads it); <c>String</c> → <see cref="string"/>? for the same reason.</item>
/// <item><c>SvrProcess.getParameterAsInt/Timestamp/String(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> /
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/> /
/// <see cref="SvrProcess.GetParameterAsString(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> and the <c>import java.sql.Timestamp</c> line (no Java
/// serialization). None else in this class.</para>
/// </remarks>
public abstract class OrderLineCreateShipmentAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "CreateShipment";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create Shipment";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53501;

    /// <summary>Parameter Name for Document Type.</summary>
    public const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>Parameter Name for Movement Date.</summary>
    public const string MOVEMENTDATE = "MovementDate";

    /// <summary>Parameter Name for Document Action.</summary>
    public const string DOCACTION = "DocAction";

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <summary>Parameter Value for Movement Date.</summary>
    private DateTime? movementDate;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <inheritdoc />
    protected override void Prepare()
    {
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);
        movementDate = GetParameterAsTimestamp(MOVEMENTDATE);
        docAction = GetParameterAsString(DOCACTION);
    }

    /// <summary>Getter Parameter Value for Document Type.</summary>
    /// <returns>Document type id.</returns>
    protected int GetDocTypeId() => docTypeId;

    /// <summary>Setter Parameter Value for Document Type.</summary>
    /// <param name="docTypeId">Document type id.</param>
    protected void SetDocTypeId(int docTypeId) => this.docTypeId = docTypeId;

    /// <summary>Getter Parameter Value for Movement Date.</summary>
    /// <returns>Movement date.</returns>
    protected DateTime? GetMovementDate() => movementDate;

    /// <summary>Setter Parameter Value for Movement Date.</summary>
    /// <param name="movementDate">Movement date.</param>
    protected void SetMovementDate(DateTime? movementDate) => this.movementDate = movementDate;

    /// <summary>Getter Parameter Value for Document Action.</summary>
    /// <returns>Document action.</returns>
    protected string? GetDocAction() => docAction;

    /// <summary>Setter Parameter Value for Document Action.</summary>
    /// <param name="docAction">Document action.</param>
    protected void SetDocAction(string? docAction) => this.docAction = docAction;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    /// <returns>Process id.</returns>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    /// <returns>Process value.</returns>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    /// <returns>Process name.</returns>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
