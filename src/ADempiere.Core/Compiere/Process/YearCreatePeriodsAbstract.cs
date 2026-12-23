namespace Compiere.Process;

/// <summary>
/// Generated Process for (Create Periods).
/// Port of <c>org.compiere.process.YearCreatePeriodsAbstract</c> (77 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (Java allows <see langword="null"/>);
/// <c>String</c> → <see cref="string"/>? because the Java parameter value is unset until <c>prepare()</c> reads it.</item>
/// <item><c>SvrProcess.getParameterAsTimestamp/String(name)</c> →
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/> / <see cref="SvrProcess.GetParameterAsString(string)"/>.</item>
/// <item>Java names the process identity constants <c>VALUE</c>, <c>NAME</c> and <c>ID</c> (not the newer
/// <c>..._FOR_PROCESS</c> form); they are ported to the context's <c>VALUE_FOR_PROCESS</c>/<c>NAME_FOR_PROCESS</c>/
/// <c>ID_FOR_PROCESS</c> names with the Java values unchanged. The Java <c>public static final</c> identity getters
/// become static methods with the same (Pascal-cased) names.</item>
/// <item>The Java parameter-name constants are declared <c>StartDate</c> and <c>DateFormat</c> (capitalised in the Java
/// source); both are kept verbatim as public <c>const</c> fields because the parameter names are the generated Java
/// strings <c>"StartDate"</c> / <c>"DateFormat"</c>.</item>
/// </list>
/// <para>This generated parent (unlike the newer ones) has getters only - the Java source declares no setters - so no
/// setters are added here.</para>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class YearCreatePeriodsAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_Year Create Periods";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create Periods";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 100;

    /// <summary>Parameter Name for StartDate.</summary>
    public const string StartDate = "StartDate";

    /// <summary>Parameter Name for DateFormat.</summary>
    public const string DateFormat = "DateFormat";

    /// <summary>Parameter Value for startDate.</summary>
    private DateTime? startDate;

    /// <summary>Parameter Value for dateFormat.</summary>
    private string? dateFormat;

    /// <inheritdoc />
    protected override void Prepare()
    {
        startDate = GetParameterAsTimestamp(StartDate);
        dateFormat = GetParameterAsString(DateFormat);
    }

    /// <summary>Getter Parameter Value for startDate.</summary>
    /// <returns>Start date.</returns>
    protected DateTime? GetStartDate() => startDate;

    /// <summary>Getter Parameter Value for dateFormat.</summary>
    /// <returns>Date format.</returns>
    protected string? GetDateFormat() => dateFormat;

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
