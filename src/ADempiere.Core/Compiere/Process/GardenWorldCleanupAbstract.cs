namespace Compiere.Process;

/// <summary>
/// Generated Process for (Garden World Cleanup).
/// Port of <c>org.compiere.process.GardenWorldCleanupAbstract</c> (52 Java lines).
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
/// <c>doIt()</c> is supplied by the concrete <c>GardenWorldCleanup</c> process. The already-ported
/// <c>Compiere.Process.GardenWorldCleanup</c> carries this parent's (empty) <c>prepare()</c> inline, since this type was
/// not on disk when it was ported; the behaviour is identical.</item>
/// <item>Java's <c>serialVersionUID</c> does not exist (no Java serialization).</item>
/// </list>
/// <para>Omitted Java members: none (the class has no others).</para>
/// </remarks>
public abstract class GardenWorldCleanupAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "GardenWorldCleanup";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Garden World Cleanup";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53733;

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
