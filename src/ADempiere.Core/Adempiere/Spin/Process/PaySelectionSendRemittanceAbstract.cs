using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process parameters for (Remittance Advice Send Mail).
/// Port of <c>org.spin.process.PaySelectionSendRemittanceAbstract</c> (82 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties</c> is inherited from
/// <see cref="SvrProcess"/>; <c>getParameterAsInt</c> → the ported <c>SvrProcess.GetParameterAsInt</c>.</para>
/// <para>The Java parameter-name constants are <c>public static final String</c> and are kept; the process
/// id/value/name accessors are Java's static getters over the private constants.</para>
/// </remarks>
public abstract class PaySelectionSendRemittanceAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_PaySelection SendRemittance";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Remittance Advice Send Mail";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 54303;

    /// <summary>Parameter Name for Mail Template.</summary>
    public const string R_MAILTEXT_ID = "R_MailText_ID";

    /// <summary>Parameter Name for Business Partner.</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Value for Mail Template.</summary>
    private int mailTextId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        mailTextId = GetParameterAsInt(R_MAILTEXT_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
    }

    /// <summary>Getter Parameter Value for Mail Template.</summary>
    protected int GetMailTextId() => mailTextId;

    /// <summary>Setter Parameter Value for Mail Template.</summary>
    protected void SetMailTextId(int mailTextId) => this.mailTextId = mailTextId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    protected int GetBPartnerId() => bPartnerId;

    /// <summary>Setter Parameter Value for Business Partner.</summary>
    protected void SetBPartnerId(int bPartnerId) => this.bPartnerId = bPartnerId;

    /// <summary>Getter Parameter Value for Process ID.</summary>
    public static int GetProcessId() => ID_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Value.</summary>
    public static string GetProcessValue() => VALUE_FOR_PROCESS;

    /// <summary>Getter Parameter Value for Process Name.</summary>
    public static string GetProcessName() => NAME_FOR_PROCESS;
}
