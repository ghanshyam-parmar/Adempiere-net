namespace Compiere.Process;

/// <summary>
/// Generated Process for (In Out Create From).
/// Port of <c>org.compiere.process.InOutCreateFromAbstract</c> (67 Java lines).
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
/// <item>The Java parameter-name constant <c>M_LOCATOR_ID</c> is <c>private static final</c> there; it becomes a private
/// <c>const</c> here, with the Java value unchanged (the ported siblings make parameter-name constants public only where
/// Java declares them public).</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class InOutCreateFromAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_InOutCreateFrom";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "In Out Create From";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53851;

    /// <summary>Parameter Name for Receipt all in inbound location.</summary>
    private const string M_LOCATOR_ID = "M_Locator_ID";

    /// <summary>Parameter Value for Receipt all in inbound location.</summary>
    private int locatorId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        locatorId = GetParameterAsInt(M_LOCATOR_ID);
    }

    /// <summary>Getter Parameter Value for Receipt all in inbound location.</summary>
    /// <returns>Locator id.</returns>
    protected int GetLocatorId() => locatorId;

    /// <summary>Setter Parameter Value for Receipt all in inbound location.</summary>
    /// <param name="locatorId">Locator id.</param>
    protected void SetLocatorId(int locatorId) => this.locatorId = locatorId;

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
