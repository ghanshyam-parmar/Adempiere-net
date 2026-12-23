namespace Compiere.Process;

/// <summary>
/// Generated Process for (Synchronize Terminology).
/// Port of <c>org.compiere.process.SynchronizeTerminologyAbstract</c> (82 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>boolean</c> stays <see cref="bool"/> (Y/N parameter flags are read as booleans by the Java helper).</item>
/// <item><c>SvrProcess.getParameterAsBoolean(name)</c> → <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class SynchronizeTerminologyAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "AD_Synchronize";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Synchronize Terminology";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 172;

    /// <summary>Parameter Name for Create Elements from Column or Parameters.</summary>
    public const string ISCREATEELEMENT = "IsCreateElement";

    /// <summary>Parameter Name for Is Deleting unused Elements.</summary>
    public const string ISDELETINGUNUSEDELEMENT = "IsDeletingUnusedElement";

    /// <summary>Parameter Value for Create Elements from Column or Parameters.</summary>
    private bool isCreateElement;

    /// <summary>Parameter Value for Is Deleting unused Elements.</summary>
    private bool isDeletingUnusedElement;

    /// <inheritdoc />
    protected override void Prepare()
    {
        isCreateElement = GetParameterAsBoolean(ISCREATEELEMENT);
        isDeletingUnusedElement = GetParameterAsBoolean(ISDELETINGUNUSEDELEMENT);
    }

    /// <summary>Getter Parameter Value for Create Elements from Column or Parameters.</summary>
    /// <returns>Whether elements are created from columns or parameters.</returns>
    protected bool IsCreateElement() => isCreateElement;

    /// <summary>Setter Parameter Value for Create Elements from Column or Parameters.</summary>
    /// <param name="isCreateElement">Whether elements are created from columns or parameters.</param>
    protected void SetIsCreateElement(bool isCreateElement) => this.isCreateElement = isCreateElement;

    /// <summary>Getter Parameter Value for Is Deleting unused Elements.</summary>
    /// <returns>Whether unused elements are deleted.</returns>
    protected bool IsDeletingUnusedElement() => isDeletingUnusedElement;

    /// <summary>Setter Parameter Value for Is Deleting unused Elements.</summary>
    /// <param name="isDeletingUnusedElement">Whether unused elements are deleted.</param>
    protected void SetIsDeletingUnusedElement(bool isDeletingUnusedElement)
        => this.isDeletingUnusedElement = isDeletingUnusedElement;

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
