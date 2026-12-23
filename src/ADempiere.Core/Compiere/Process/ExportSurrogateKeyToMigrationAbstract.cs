namespace Compiere.Process;

/// <summary>
/// Generated Process for (Export Surrogate Key To Migration).
/// Port of <c>org.spin.process.ExportSurrogateKeyToMigrationAbstract</c> (97 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para><b>Staged provenance</b>: the Java source lives in package <c>org.spin.process</c>; this batch stages every
/// generated abstract class under <c>Compiere.Process</c> / <c>Compiere\Process\Staging</c> as instructed.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>String</c> → <see cref="string"/>? (the parameter value is unset
/// until <c>prepare()</c> reads it); <c>boolean</c> stays <see cref="bool"/> (Y/N parameter flag).</item>
/// <item><c>SvrProcess.getParameterAsInt/String/Boolean(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> /
/// <see cref="SvrProcess.GetParameterAsString(string)"/> /
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> and the <c>import org.compiere.process.SvrProcess</c> line (no
/// Java serialization; <see cref="SvrProcess"/> is in the same namespace). None else in this class.</para>
/// </remarks>
public abstract class ExportSurrogateKeyToMigrationAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "ExportSurrogateKeyToMigration";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Export Surrogate Key To Migration";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54170;

    /// <summary>Parameter Name for Table.</summary>
    public const string AD_TABLE_ID = "AD_Table_ID";

    /// <summary>Parameter Name for Entity Type.</summary>
    public const string ENTITYTYPE = "EntityType";

    /// <summary>Parameter Name for Only UUID Missing.</summary>
    public const string ISONLYUUIDMISSING = "IsOnlyUUIDMissing";

    /// <summary>Parameter Value for Table.</summary>
    private int tableId;

    /// <summary>Parameter Value for Entity Type.</summary>
    private string? entityType;

    /// <summary>Parameter Value for Only UUID Missing.</summary>
    private bool isOnlyUUIDMissing;

    /// <inheritdoc />
    protected override void Prepare()
    {
        tableId = GetParameterAsInt(AD_TABLE_ID);
        entityType = GetParameterAsString(ENTITYTYPE);
        isOnlyUUIDMissing = GetParameterAsBoolean(ISONLYUUIDMISSING);
    }

    /// <summary>Getter Parameter Value for Table.</summary>
    /// <returns>Table id.</returns>
    protected int GetTableId() => tableId;

    /// <summary>Setter Parameter Value for Table.</summary>
    /// <param name="tableId">Table id.</param>
    protected void SetTableId(int tableId) => this.tableId = tableId;

    /// <summary>Getter Parameter Value for Entity Type.</summary>
    /// <returns>Entity type.</returns>
    protected string? GetEntityType() => entityType;

    /// <summary>Setter Parameter Value for Entity Type.</summary>
    /// <param name="entityType">Entity type.</param>
    protected void SetEntityType(string? entityType) => this.entityType = entityType;

    /// <summary>Getter Parameter Value for Only UUID Missing.</summary>
    /// <returns>Whether only rows with a missing UUID are exported.</returns>
    protected bool IsOnlyUUIDMissing() => isOnlyUUIDMissing;

    /// <summary>Setter Parameter Value for Only UUID Missing.</summary>
    /// <param name="isOnlyUUIDMissing">Whether only rows with a missing UUID are exported.</param>
    protected void SetIsOnlyUUIDMissing(bool isOnlyUUIDMissing) => this.isOnlyUUIDMissing = isOnlyUUIDMissing;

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
