namespace Compiere.Process;

/// <summary>
/// Generated Process for (Aging).
/// Port of <c>org.compiere.process.AgingAbstract</c> (187 Java lines).
/// </summary>
/// <remarks>
/// Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the same
/// parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (<c>statementDate</c>);
/// <c>int</c>/<c>boolean</c>/<c>String</c> stay <see cref="int"/>/<see cref="bool"/>/<see cref="string"/>.</item>
/// <item><c>SvrProcess.getParameterAsTimestamp/Boolean/Int(name)</c> →
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/>/<see cref="SvrProcess.GetParameterAsBoolean(string)"/>/
/// <see cref="SvrProcess.GetParameterAsInt(string)"/>.</item>
/// <item>Java declares the process-identity and parameter-name constants <c>public/private static final</c>; they become
/// <c>const</c> fields with the Java values unchanged. Java's <c>public static final</c> getter methods become static
/// methods of the same (Pascal-cased) names.</item>
/// </list>
/// <para>
/// The Java class implements no <c>doIt()</c> - the concrete <c>Aging</c> process supplies it - so this abstract class
/// only overrides <c>prepare()</c>, exactly like the Java source (an abstract class may leave
/// <see cref="SvrProcess.DoIt"/> unimplemented).
/// </para>
/// <para>Omitted Java members: none (the class has no other members). Java's <c>serialVersionUID</c> does not exist
/// (no Java serialization).</para>
/// </remarks>
public abstract class AgingAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "RV_T_Aging";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Aging";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 238;

    /// <summary>Parameter Name for Statement date.</summary>
    public const string STATEMENTDATE = "StatementDate";

    /// <summary>Parameter Name for Account Date.</summary>
    public const string DATEACCT = "DateAcct";

    /// <summary>Parameter Name for Sales Transaction.</summary>
    public const string ISSOTRX = "IsSOTrx";

    /// <summary>Parameter Name for Currency.</summary>
    public const string C_CURRENCY_ID = "C_Currency_ID";

    /// <summary>Parameter Name for Business Partner Group.</summary>
    public const string C_BP_GROUP_ID = "C_BP_Group_ID";

    /// <summary>Parameter Name for Organization.</summary>
    public const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Business Partner.</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for List Invoices.</summary>
    public const string ISLISTINVOICES = "IsListInvoices";

    /// <summary>Parameter Name for Sales Representative.</summary>
    public const string SALESREP_ID = "SalesRep_ID";

    /// <summary>Parameter Value for Statement date.</summary>
    private DateTime? statementDate;

    /// <summary>Parameter Value for Account Date.</summary>
    private bool isDateAcct;

    /// <summary>Parameter Value for Sales Transaction.</summary>
    private bool isSOTrx;

    /// <summary>Parameter Value for Currency.</summary>
    private int currencyId;

    /// <summary>Parameter Value for Business Partner Group.</summary>
    private int bPGroupId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for List Invoices.</summary>
    private bool isListInvoices;

    /// <summary>Parameter Value for Sales Representative.</summary>
    private int salesRepId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        statementDate = GetParameterAsTimestamp(STATEMENTDATE);
        isDateAcct = GetParameterAsBoolean(DATEACCT);
        isSOTrx = GetParameterAsBoolean(ISSOTRX);
        currencyId = GetParameterAsInt(C_CURRENCY_ID);
        bPGroupId = GetParameterAsInt(C_BP_GROUP_ID);
        orgId = GetParameterAsInt(AD_ORG_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        isListInvoices = GetParameterAsBoolean(ISLISTINVOICES);
        salesRepId = GetParameterAsInt(SALESREP_ID);
    }

    /// <summary>Getter Parameter Value for Statement date.</summary>
    /// <returns>Statement date.</returns>
    protected DateTime? GetStatementDate() => statementDate;

    /// <summary>Setter Parameter Value for Statement date.</summary>
    /// <param name="statementDate">Statement date.</param>
    protected void SetStatementDate(DateTime? statementDate) => this.statementDate = statementDate;

    /// <summary>Getter Parameter Value for Account Date.</summary>
    /// <returns>Whether the account date is used.</returns>
    protected bool IsDateAcct() => isDateAcct;

    /// <summary>Setter Parameter Value for Account Date.</summary>
    /// <param name="isDateAcct">Whether the account date is used.</param>
    protected void SetDateAcct(bool isDateAcct) => this.isDateAcct = isDateAcct;

    /// <summary>Getter Parameter Value for Sales Transaction.</summary>
    /// <returns>Whether this is a sales transaction.</returns>
    protected bool IsSOTrx() => isSOTrx;

    /// <summary>Setter Parameter Value for Sales Transaction.</summary>
    /// <param name="isSOTrx">Whether this is a sales transaction.</param>
    protected void SetIsSOTrx(bool isSOTrx) => this.isSOTrx = isSOTrx;

    /// <summary>Getter Parameter Value for Currency.</summary>
    /// <returns>Currency id.</returns>
    protected int GetCurrencyId() => currencyId;

    /// <summary>Setter Parameter Value for Currency.</summary>
    /// <param name="currencyId">Currency id.</param>
    protected void SetCurrencyId(int currencyId) => this.currencyId = currencyId;

    /// <summary>Getter Parameter Value for Business Partner Group.</summary>
    /// <returns>Business partner group id.</returns>
    protected int GetBPGroupId() => bPGroupId;

    /// <summary>Setter Parameter Value for Business Partner Group.</summary>
    /// <param name="bPGroupId">Business partner group id.</param>
    protected void SetBPGroupId(int bPGroupId) => this.bPGroupId = bPGroupId;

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

    /// <summary>Getter Parameter Value for List Invoices.</summary>
    /// <returns>Whether invoices are listed.</returns>
    protected bool IsListInvoices() => isListInvoices;

    /// <summary>Setter Parameter Value for List Invoices.</summary>
    /// <param name="isListInvoices">Whether invoices are listed.</param>
    protected void SetIsListInvoices(bool isListInvoices) => this.isListInvoices = isListInvoices;

    /// <summary>Getter Parameter Value for Sales Representative.</summary>
    /// <returns>Sales representative id.</returns>
    protected int GetSalesRepId() => salesRepId;

    /// <summary>Setter Parameter Value for Sales Representative.</summary>
    /// <param name="salesRepId">Sales representative id.</param>
    protected void SetSalesRepId(int salesRepId) => this.salesRepId = salesRepId;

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
