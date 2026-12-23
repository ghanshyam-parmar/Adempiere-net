namespace Compiere.Process;

/// <summary>
/// Generated Process for (PackOut).
/// Port of <c>org.adempiere.pipo.PackOutAbstract</c> (52 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>) and the same three static identity
/// accessors, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item>The Java <c>private static final</c> process identity constants become <c>const</c> fields with the Java values
/// unchanged; the Java <c>public static final</c> identity getters become static methods of the same (Pascal-cased)
/// names.</item>
/// <item>The Java <c>prepare()</c> body is empty - the generated process declares no parameters - so the override is
/// empty too. The Java class still overrides it, so this port does as well.</item>
/// </list>
/// <para>Namespace: the Java class lives in <c>org.adempiere.pipo</c> but only extends <c>org.compiere.process.SvrProcess</c>;
/// per the port's staging convention it is emitted in the <c>Compiere.Process</c> namespace alongside every other
/// generated process parent.</para>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). No parameter-name
/// constants or parameter fields exist in the Java source, so none are added.</para>
/// </remarks>
public abstract class PackOutAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "PackOut";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "PackOut";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 50004;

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
