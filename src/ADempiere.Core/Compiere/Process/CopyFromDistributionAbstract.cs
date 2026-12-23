namespace Compiere.Process;

/// <summary>
/// Generated Process for (GL Distribution Copy From).
/// Port of <c>org.compiere.process.CopyFromDistributionAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constant, the
/// same parameter field, the same <c>prepare()</c> body and the same getter/setter, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/> (Java <c>int</c>).</item>
/// <item><c>SvrProcess.getParameterAsInt(name)</c> → <see cref="SvrProcess.GetParameterAsInt(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants become <c>const</c> fields with the Java values
/// unchanged; the Java <c>public static final</c> identity getters become static methods with the same (Pascal-cased)
/// names.</item>
/// <item>The Java parameter-name constant <c>GL_DISTRIBUTION_ID</c> is <c>private static final</c> there; it becomes a
/// private <c>const</c> here, with the Java value unchanged (the ported siblings make parameter-name constants public
/// only where Java declares them public).</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class CopyFromDistributionAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "GL_Distribution_CopyFrom";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "GL Distribution Copy From";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53949;

    /// <summary>Parameter Name for GL Distribution.</summary>
    private const string GL_DISTRIBUTION_ID = "GL_Distribution_ID";

    /// <summary>Parameter Value for GL Distribution.</summary>
    private int distributionId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        distributionId = GetParameterAsInt(GL_DISTRIBUTION_ID);
    }

    /// <summary>Getter Parameter Value for GL Distribution.</summary>
    /// <returns>Distribution id.</returns>
    protected int GetDistributionId() => distributionId;

    /// <summary>Setter Parameter Value for GL Distribution.</summary>
    /// <param name="distributionId">Distribution id.</param>
    protected void SetDistributionId(int distributionId) => this.distributionId = distributionId;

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
