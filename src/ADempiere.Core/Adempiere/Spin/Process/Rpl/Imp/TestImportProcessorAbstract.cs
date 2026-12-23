using Compiere.Process;

namespace Adempiere.Spin.Process.Rpl.Imp;

/// <summary>
/// Generated process parameters for (Test Import Processor).
/// Port of <c>org.spin.process.rpl.imp.TestImportProcessorAbstract</c> (67 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process.rpl.imp</c> → C# namespace <see cref="Adempiere.Spin.Process.Rpl.Imp"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>prepare()</c> → <see cref="Prepare"/>;
/// <c>getParameterAsInt(String)</c> → <see cref="SvrProcess.GetParameterAsInt"/>. The generated
/// <c>private static final</c> constants become <see langword="const"/>, the parameter-name constant stays
/// <see langword="public"/> <see langword="const"/> and the Java static getters become
/// <see cref="GetProcessId"/>/<see cref="GetProcessValue"/>/<see cref="GetProcessName"/>.</para>
/// </remarks>
public abstract class TestImportProcessorAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "IMP_ProcessorTest";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Test Import Processor";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54420;

    /// <summary>Parameter Name for Import Processor.</summary>
    public const string IMP_PROCESSOR_ID = "IMP_Processor_ID";

    /// <summary>Parameter Value for Import Processor.</summary>
    private int processorId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        processorId = GetParameterAsInt(IMP_PROCESSOR_ID);
    }

    /// <summary>Getter Parameter Value for Import Processor.</summary>
    protected int GetProcessorId() => processorId;

    /// <summary>Setter Parameter Value for Import Processor.</summary>
    protected void SetProcessorId(int processorId) => this.processorId = processorId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
