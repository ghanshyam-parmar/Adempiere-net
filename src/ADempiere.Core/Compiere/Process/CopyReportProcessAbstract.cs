namespace Compiere.Process;

/// <summary>
/// Generated Process for (Copy From Report and Process).
/// Port of <c>org.compiere.process.CopyReportProcessAbstract</c> (52 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same empty <c>prepare()</c> body and
/// the same static process-id/value/name accessors, in the same order.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item>Java's <c>private static final</c> identity constants become <c>const</c> fields with the values unchanged;
/// the <c>public static final</c> getter methods become static methods of the same (Pascal-cased) names.</item>
/// <item><c>SvrProcess.prepare()</c> → <see cref="SvrProcess.Prepare"/>; the class stays abstract because the Java
/// <c>doIt()</c> is supplied by the concrete <c>CopyReportProcess</c> process.</item>
/// <item>Java's <c>serialVersionUID</c> does not exist (no Java serialization).</item>
/// </list>
/// <para>Omitted Java members: none (the class has no others).</para>
/// </remarks>
public abstract class CopyReportProcessAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "CopyFromProcess";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Copy From Report and Process";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53179;

    /// <inheritdoc />
    protected override void Prepare()
    {
    }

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
