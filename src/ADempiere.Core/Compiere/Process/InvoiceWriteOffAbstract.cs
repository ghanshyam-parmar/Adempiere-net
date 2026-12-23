namespace Compiere.Process;

/// <summary>
/// Generated Process for (Receivables Write-Off).
/// Port of <c>org.compiere.process.InvoiceWriteOffAbstract</c> (261 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the same
/// parameter fields in the same order, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>? (<c>maxInvWriteOffAmt</c>);
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (<c>dateInvoiced</c>, <c>dateInvoicedTo</c>, <c>dateAcct</c>);
/// <c>java.lang.String</c> → <see cref="string"/>? for the two text parameters; <c>int</c>/<c>boolean</c> stay
/// <see cref="int"/>/<see cref="bool"/>.</item>
/// <item><c>SvrProcess.getParameterAsInt/getParameterAsString/getParameterAsBigDecimal/getParameterAsBoolean/
/// getParameterAsTimestamp/getParameterToAsTimestamp(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/>/<see cref="SvrProcess.GetParameterAsString(string)"/>/
/// <see cref="SvrProcess.GetParameterAsBigDecimal(string)"/>/<see cref="SvrProcess.GetParameterAsBoolean(string)"/>/
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/>/<see cref="SvrProcess.GetParameterToAsTimestamp(string)"/>,
/// in the Java call order.</item>
/// <item>Java declares the process-identity and parameter-name constants <c>private static final</c>; they become
/// <c>const</c> fields with the Java values unchanged. Java's <c>public static final</c> getter methods become static
/// methods of the same (Pascal-cased) names.</item>
/// </list>
/// <para>
/// The Java class implements no <c>doIt()</c> - the concrete <c>InvoiceWriteOff</c> process supplies it - so this abstract
/// class only overrides <c>prepare()</c>, exactly like the Java source (an abstract class may leave
/// <see cref="SvrProcess.DoIt"/> unimplemented). The generated getters/setters are kept even though only the concrete
/// sibling calls the getters: they are the protected API of the generated parent, and the sibling port
/// (<c>Compiere.Process.InvoiceWriteOff</c>) currently folds them and is re-pointed at this class at integration.
/// </para>
/// <para>Omitted Java members: <c>serialVersionUID</c> does not exist (no Java serialization); nothing else is omitted.</para>
/// </remarks>
public abstract class InvoiceWriteOffAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_Invoice_WriteOff";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Receivables Write-Off";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 171;

    /// <summary>Parameter Name for Organization.</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Business Partner.</summary>
    private const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for Business Partner Group.</summary>
    private const string C_BP_GROUP_ID = "C_BP_Group_ID";

    /// <summary>Parameter Name for Invoice.</summary>
    private const string C_INVOICE_ID = "C_Invoice_ID";

    /// <summary>Parameter Name for Collection Status.</summary>
    private const string INVOICECOLLECTIONTYPE = "InvoiceCollectionType";

    /// <summary>Parameter Name for Dunning Level.</summary>
    private const string C_DUNNINGLEVEL_ID = "C_DunningLevel_ID";

    /// <summary>Parameter Name for Maximum write-off per Invoice.</summary>
    private const string MAXINVWRITEOFFAMT = "MaxInvWriteOffAmt";

    /// <summary>Parameter Name for AP - AR.</summary>
    private const string APAR = "APAR";

    /// <summary>Parameter Name for Date Invoiced.</summary>
    private const string DATEINVOICED = "DateInvoiced";

    /// <summary>Parameter Name for Simulation.</summary>
    private const string ISSIMULATION = "IsSimulation";

    /// <summary>Parameter Name for Create Payment.</summary>
    private const string CREATEPAYMENT = "CreatePayment";

    /// <summary>Parameter Name for Account Date.</summary>
    private const string DATEACCT = "DateAcct";

    /// <summary>Parameter Name for Bank Account.</summary>
    private const string C_BANKACCOUNT_ID = "C_BankAccount_ID";

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Business Partner Group.</summary>
    private int bPGroupId;

    /// <summary>Parameter Value for Invoice.</summary>
    private int invoiceId;

    /// <summary>Parameter Value for Collection Status.</summary>
    private string? invoiceCollectionType;

    /// <summary>Parameter Value for Dunning Level.</summary>
    private int dunningLevelId;

    /// <summary>Parameter Value for Maximum write-off per Invoice.</summary>
    private decimal? maxInvWriteOffAmt;

    /// <summary>Parameter Value for AP - AR.</summary>
    private string? aPAR;

    /// <summary>Parameter Value for Date Invoiced.</summary>
    private DateTime? dateInvoiced;

    /// <summary>Parameter Value for Date Invoiced(To).</summary>
    private DateTime? dateInvoicedTo;

    /// <summary>Parameter Value for Simulation.</summary>
    private bool isSimulation;

    /// <summary>Parameter Value for Create Payment.</summary>
    private bool isCreatePayment;

    /// <summary>Parameter Value for Account Date.</summary>
    private DateTime? dateAcct;

    /// <summary>Parameter Value for Bank Account.</summary>
    private int bankAccountId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        orgId = GetParameterAsInt(AD_ORG_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        bPGroupId = GetParameterAsInt(C_BP_GROUP_ID);
        invoiceId = GetParameterAsInt(C_INVOICE_ID);
        invoiceCollectionType = GetParameterAsString(INVOICECOLLECTIONTYPE);
        dunningLevelId = GetParameterAsInt(C_DUNNINGLEVEL_ID);
        maxInvWriteOffAmt = GetParameterAsBigDecimal(MAXINVWRITEOFFAMT);
        aPAR = GetParameterAsString(APAR);
        dateInvoiced = GetParameterAsTimestamp(DATEINVOICED);
        dateInvoicedTo = GetParameterToAsTimestamp(DATEINVOICED);
        isSimulation = GetParameterAsBoolean(ISSIMULATION);
        isCreatePayment = GetParameterAsBoolean(CREATEPAYMENT);
        dateAcct = GetParameterAsTimestamp(DATEACCT);
        bankAccountId = GetParameterAsInt(C_BANKACCOUNT_ID);
    }

    /// <summary>Getter Parameter Value for Organization.</summary>
    /// <returns>Organization id.</returns>
    protected int GetOrgId() => orgId;

    /// <summary>Setter Parameter Value for Organization.</summary>
    /// <param name="orgId">Organization id.</param>
    protected void SetOrgId(int orgId) => this.orgId = orgId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    /// <returns>Business partner id.</returns>
    protected int GetBPartnerId() => bPartnerId;

    /// <summary>Setter Parameter Value for Business Partner.</summary>
    /// <param name="bPartnerId">Business partner id.</param>
    protected void SetBPartnerId(int bPartnerId) => this.bPartnerId = bPartnerId;

    /// <summary>Getter Parameter Value for Business Partner Group.</summary>
    /// <returns>Business partner group id.</returns>
    protected int GetBPGroupId() => bPGroupId;

    /// <summary>Setter Parameter Value for Business Partner Group.</summary>
    /// <param name="bPGroupId">Business partner group id.</param>
    protected void SetBPGroupId(int bPGroupId) => this.bPGroupId = bPGroupId;

    /// <summary>Getter Parameter Value for Invoice.</summary>
    /// <returns>Invoice id.</returns>
    protected int GetInvoiceId() => invoiceId;

    /// <summary>Setter Parameter Value for Invoice.</summary>
    /// <param name="invoiceId">Invoice id.</param>
    protected void SetInvoiceId(int invoiceId) => this.invoiceId = invoiceId;

    /// <summary>Getter Parameter Value for Collection Status.</summary>
    /// <returns>Collection status.</returns>
    protected string? GetInvoiceCollectionType() => invoiceCollectionType;

    /// <summary>Setter Parameter Value for Collection Status.</summary>
    /// <param name="invoiceCollectionType">Collection status.</param>
    protected void SetInvoiceCollectionType(string? invoiceCollectionType)
        => this.invoiceCollectionType = invoiceCollectionType;

    /// <summary>Getter Parameter Value for Dunning Level.</summary>
    /// <returns>Dunning level id.</returns>
    protected int GetDunningLevelId() => dunningLevelId;

    /// <summary>Setter Parameter Value for Dunning Level.</summary>
    /// <param name="dunningLevelId">Dunning level id.</param>
    protected void SetDunningLevelId(int dunningLevelId) => this.dunningLevelId = dunningLevelId;

    /// <summary>Getter Parameter Value for Maximum write-off per Invoice.</summary>
    /// <returns>Maximum write-off amount.</returns>
    protected decimal? GetMaxInvWriteOffAmt() => maxInvWriteOffAmt;

    /// <summary>Setter Parameter Value for Maximum write-off per Invoice.</summary>
    /// <param name="maxInvWriteOffAmt">Maximum write-off amount.</param>
    protected void SetMaxInvWriteOffAmt(decimal? maxInvWriteOffAmt)
        => this.maxInvWriteOffAmt = maxInvWriteOffAmt;

    /// <summary>Getter Parameter Value for AP - AR.</summary>
    /// <returns>AP - AR.</returns>
    protected string? GetAPAR() => aPAR;

    /// <summary>Setter Parameter Value for AP - AR.</summary>
    /// <param name="aPAR">AP - AR.</param>
    protected void SetAPAR(string? aPAR) => this.aPAR = aPAR;

    /// <summary>Getter Parameter Value for Date Invoiced.</summary>
    /// <returns>Date invoiced.</returns>
    protected DateTime? GetDateInvoiced() => dateInvoiced;

    /// <summary>Setter Parameter Value for Date Invoiced.</summary>
    /// <param name="dateInvoiced">Date invoiced.</param>
    protected void SetDateInvoiced(DateTime? dateInvoiced) => this.dateInvoiced = dateInvoiced;

    /// <summary>Getter Parameter Value for Date Invoiced(To).</summary>
    /// <returns>Date invoiced (to).</returns>
    protected DateTime? GetDateInvoicedTo() => dateInvoicedTo;

    /// <summary>Setter Parameter Value for Date Invoiced(To).</summary>
    /// <param name="dateInvoicedTo">Date invoiced (to).</param>
    protected void SetDateInvoicedTo(DateTime? dateInvoicedTo) => this.dateInvoicedTo = dateInvoicedTo;

    /// <summary>Getter Parameter Value for Simulation.</summary>
    /// <returns>Whether this is a simulation.</returns>
    protected bool IsSimulation() => isSimulation;

    /// <summary>Setter Parameter Value for Simulation.</summary>
    /// <param name="isSimulation">Whether this is a simulation.</param>
    protected void SetIsSimulation(bool isSimulation) => this.isSimulation = isSimulation;

    /// <summary>Getter Parameter Value for Create Payment.</summary>
    /// <returns>Whether a payment is created.</returns>
    protected bool IsCreatePayment() => isCreatePayment;

    /// <summary>Setter Parameter Value for Create Payment.</summary>
    /// <param name="isCreatePayment">Whether a payment is created.</param>
    protected void SetCreatePayment(bool isCreatePayment) => this.isCreatePayment = isCreatePayment;

    /// <summary>Getter Parameter Value for Account Date.</summary>
    /// <returns>Account date.</returns>
    protected DateTime? GetDateAcct() => dateAcct;

    /// <summary>Setter Parameter Value for Account Date.</summary>
    /// <param name="dateAcct">Account date.</param>
    protected void SetDateAcct(DateTime? dateAcct) => this.dateAcct = dateAcct;

    /// <summary>Getter Parameter Value for Bank Account.</summary>
    /// <returns>Bank account id.</returns>
    protected int GetBankAccountId() => bankAccountId;

    /// <summary>Setter Parameter Value for Bank Account.</summary>
    /// <param name="bankAccountId">Bank account id.</param>
    protected void SetBankAccountId(int bankAccountId) => this.bankAccountId = bankAccountId;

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
