namespace Compiere.Process;

/// <summary>
/// Generated Process for (Payment Selection Generate (From Invoice)).
/// Port of <c>org.compiere.process.PSCreateFromInvoiceAbstract</c> (112 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (the parameter
/// values are unset until <c>prepare()</c> reads them).</item>
/// <item><c>SvrProcess.getParameterAsInt/Timestamp(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> /
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and parameter-name constants become
/// <c>const</c> fields with the Java values unchanged (this generated class declares all four parameter names private,
/// so they stay private); the Java <c>public static final</c> identity getters become static methods with the same
/// (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> and the <c>import java.sql.Timestamp</c> line (no Java
/// serialization). None else in this class.</para>
/// </remarks>
public abstract class PSCreateFromInvoiceAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "SBP_PaySelectionGenerateFromInvoice";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Payment Selection Generate (From Invoice)";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53890;

    /// <summary>Parameter Name for Bank Account.</summary>
    private const string C_BANKACCOUNT_ID = "C_BankAccount_ID";

    /// <summary>Parameter Name for Target Document Type.</summary>
    private const string C_DOCTYPETARGET_ID = "C_DocTypeTarget_ID";

    /// <summary>Parameter Name for Document Date.</summary>
    private const string DATEDOC = "DateDoc";

    /// <summary>Parameter Name for Payment date.</summary>
    private const string PAYDATE = "PayDate";

    /// <summary>Parameter Value for Bank Account.</summary>
    private int bankAccountId;

    /// <summary>Parameter Value for Target Document Type.</summary>
    private int docTypeTargetId;

    /// <summary>Parameter Value for Document Date.</summary>
    private DateTime? dateDoc;

    /// <summary>Parameter Value for Payment date.</summary>
    private DateTime? payDate;

    /// <inheritdoc />
    protected override void Prepare()
    {
        bankAccountId = GetParameterAsInt(C_BANKACCOUNT_ID);
        docTypeTargetId = GetParameterAsInt(C_DOCTYPETARGET_ID);
        dateDoc = GetParameterAsTimestamp(DATEDOC);
        payDate = GetParameterAsTimestamp(PAYDATE);
    }

    /// <summary>Getter Parameter Value for Bank Account.</summary>
    /// <returns>Bank account id.</returns>
    protected int GetBankAccountId() => bankAccountId;

    /// <summary>Setter Parameter Value for Bank Account.</summary>
    /// <param name="bankAccountId">Bank account id.</param>
    protected void SetBankAccountId(int bankAccountId) => this.bankAccountId = bankAccountId;

    /// <summary>Getter Parameter Value for Target Document Type.</summary>
    /// <returns>Target document type id.</returns>
    protected int GetDocTypeTargetId() => docTypeTargetId;

    /// <summary>Setter Parameter Value for Target Document Type.</summary>
    /// <param name="docTypeTargetId">Target document type id.</param>
    protected void SetDocTypeTargetId(int docTypeTargetId) => this.docTypeTargetId = docTypeTargetId;

    /// <summary>Getter Parameter Value for Document Date.</summary>
    /// <returns>Document date.</returns>
    protected DateTime? GetDateDoc() => dateDoc;

    /// <summary>Setter Parameter Value for Document Date.</summary>
    /// <param name="dateDoc">Document date.</param>
    protected void SetDateDoc(DateTime? dateDoc) => this.dateDoc = dateDoc;

    /// <summary>Getter Parameter Value for Payment date.</summary>
    /// <returns>Payment date.</returns>
    protected DateTime? GetPayDate() => payDate;

    /// <summary>Setter Parameter Value for Payment date.</summary>
    /// <param name="payDate">Payment date.</param>
    protected void SetPayDate(DateTime? payDate) => this.payDate = payDate;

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
