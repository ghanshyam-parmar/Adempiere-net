namespace Compiere.Process;

/// <summary>
/// Generated Process for (Create Dunning Run).
/// Port of <c>org.compiere.process.DunningRunCreateAbstract</c> (217 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (<c>dunningDate</c>);
/// <c>int</c>/<c>boolean</c>/<c>String</c> stay <see cref="int"/>/<see cref="bool"/>/<see cref="string"/>.</item>
/// <item><c>SvrProcess.getParameterAsInt/Boolean/Timestamp(name)</c> → the ported
/// <see cref="SvrProcess.GetParameterAsInt(string)"/>/<see cref="SvrProcess.GetParameterAsBoolean(string)"/>/
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/>.</item>
/// <item>Java declares the process-identity and parameter-name constants <c>public/private static final</c>; they become
/// <c>const</c> fields with the Java values unchanged. Java's <c>public static final</c> getter methods become static
/// methods of the same (Pascal-cased) names.</item>
/// </list>
/// <para>
/// The Java class implements no <c>doIt()</c> - the concrete <c>DunningRunCreate</c> process supplies it - so this
/// abstract class only overrides <c>prepare()</c>, exactly like the Java source (an abstract class may leave
/// <see cref="SvrProcess.DoIt"/> unimplemented).
/// </para>
/// <para>Note: the ported <c>DunningRunCreate</c> process is self-contained - it does not derive from this type and
/// repeats these parameter fields/getters (the established port convention for a generated parent). This staged file is
/// the standalone generated parent the Java class defines; it is not referenced by the ported concrete process.</para>
/// <para>Omitted Java members: none (the class has no other members). Java's <c>serialVersionUID</c> does not exist
/// (no Java serialization).</para>
/// </remarks>
public abstract class DunningRunCreateAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "C_DunningRun_Create";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create Dunning Run";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 289;

    /// <summary>Parameter Name for Organization.</summary>
    public const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Include Disputed.</summary>
    public const string INCLUDEINDISPUTE = "IncludeInDispute";

    /// <summary>Parameter Name for Only Sales Invoices.</summary>
    public const string ONLYSOTRX = "OnlySOTrx";

    /// <summary>Parameter Name for Default Sales Rep.</summary>
    public const string SALESREP_ID = "SalesRep_ID";

    /// <summary>Parameter Name for Dunning Currency.</summary>
    public const string C_CURRENCY_ID = "C_Currency_ID";

    /// <summary>Parameter Name for Include All Currencies.</summary>
    public const string ISALLCURRENCIES = "IsAllCurrencies";

    /// <summary>Parameter Name for Business Partner.</summary>
    public const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for Business Partner Group.</summary>
    public const string C_BP_GROUP_ID = "C_BP_Group_ID";

    /// <summary>Parameter Name for Dunning Date.</summary>
    public const string DUNNINGDATE = "DunningDate";

    /// <summary>Parameter Name for Dunning.</summary>
    public const string C_DUNNING_ID = "C_Dunning_ID";

    /// <summary>Parameter Name for Dunning Level.</summary>
    public const string C_DUNNINGLEVEL_ID = "C_DunningLevel_ID";

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Include Disputed.</summary>
    private bool isIncludeInDispute;

    /// <summary>Parameter Value for Only Sales Invoices.</summary>
    private bool isOnlySOTrx;

    /// <summary>Parameter Value for Default Sales Rep.</summary>
    private int salesRepId;

    /// <summary>Parameter Value for Dunning Currency.</summary>
    private int currencyId;

    /// <summary>Parameter Value for Include All Currencies.</summary>
    private bool isAllCurrencies;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Business Partner Group.</summary>
    private int bPGroupId;

    /// <summary>Parameter Value for Dunning Date.</summary>
    private DateTime? dunningDate;

    /// <summary>Parameter Value for Dunning.</summary>
    private int dunningId;

    /// <summary>Parameter Value for Dunning Level.</summary>
    private int dunningLevelId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        orgId = GetParameterAsInt(AD_ORG_ID);
        isIncludeInDispute = GetParameterAsBoolean(INCLUDEINDISPUTE);
        isOnlySOTrx = GetParameterAsBoolean(ONLYSOTRX);
        salesRepId = GetParameterAsInt(SALESREP_ID);
        currencyId = GetParameterAsInt(C_CURRENCY_ID);
        isAllCurrencies = GetParameterAsBoolean(ISALLCURRENCIES);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        bPGroupId = GetParameterAsInt(C_BP_GROUP_ID);
        dunningDate = GetParameterAsTimestamp(DUNNINGDATE);
        dunningId = GetParameterAsInt(C_DUNNING_ID);
        dunningLevelId = GetParameterAsInt(C_DUNNINGLEVEL_ID);
    }

    /// <summary>Getter Parameter Value for Organization.</summary>
    /// <returns>Organization id.</returns>
    protected int GetOrgId() => orgId;

    /// <summary>Setter Parameter Value for Organization.</summary>
    /// <param name="orgId">Organization id.</param>
    protected void SetOrgId(int orgId) => this.orgId = orgId;

    /// <summary>Getter Parameter Value for Include Disputed.</summary>
    /// <returns>Whether disputed invoices are included.</returns>
    protected bool IsIncludeInDispute() => isIncludeInDispute;

    /// <summary>Setter Parameter Value for Include Disputed.</summary>
    /// <param name="isIncludeInDispute">Whether disputed invoices are included.</param>
    protected void SetIncludeInDispute(bool isIncludeInDispute) => this.isIncludeInDispute = isIncludeInDispute;

    /// <summary>Getter Parameter Value for Only Sales Invoices.</summary>
    /// <returns>Whether only sales invoices are dunned.</returns>
    protected bool IsOnlySOTrx() => isOnlySOTrx;

    /// <summary>Setter Parameter Value for Only Sales Invoices.</summary>
    /// <param name="isOnlySOTrx">Whether only sales invoices are dunned.</param>
    protected void SetOnlySOTrx(bool isOnlySOTrx) => this.isOnlySOTrx = isOnlySOTrx;

    /// <summary>Getter Parameter Value for Default Sales Rep.</summary>
    /// <returns>Sales representative id.</returns>
    protected int GetSalesRepId() => salesRepId;

    /// <summary>Setter Parameter Value for Default Sales Rep.</summary>
    /// <param name="salesRepId">Sales representative id.</param>
    protected void SetSalesRepId(int salesRepId) => this.salesRepId = salesRepId;

    /// <summary>Getter Parameter Value for Dunning Currency.</summary>
    /// <returns>Currency id.</returns>
    protected int GetCurrencyId() => currencyId;

    /// <summary>Setter Parameter Value for Dunning Currency.</summary>
    /// <param name="currencyId">Currency id.</param>
    protected void SetCurrencyId(int currencyId) => this.currencyId = currencyId;

    /// <summary>Getter Parameter Value for Include All Currencies.</summary>
    /// <returns>Whether all currencies are included.</returns>
    protected bool IsAllCurrencies() => isAllCurrencies;

    /// <summary>Setter Parameter Value for Include All Currencies.</summary>
    /// <param name="isAllCurrencies">Whether all currencies are included.</param>
    protected void SetIsAllCurrencies(bool isAllCurrencies) => this.isAllCurrencies = isAllCurrencies;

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

    /// <summary>Getter Parameter Value for Dunning Date.</summary>
    /// <returns>Dunning date.</returns>
    protected DateTime? GetDunningDate() => dunningDate;

    /// <summary>Setter Parameter Value for Dunning Date.</summary>
    /// <param name="dunningDate">Dunning date.</param>
    protected void SetDunningDate(DateTime? dunningDate) => this.dunningDate = dunningDate;

    /// <summary>Getter Parameter Value for Dunning.</summary>
    /// <returns>Dunning id.</returns>
    protected int GetDunningId() => dunningId;

    /// <summary>Setter Parameter Value for Dunning.</summary>
    /// <param name="dunningId">Dunning id.</param>
    protected void SetDunningId(int dunningId) => this.dunningId = dunningId;

    /// <summary>Getter Parameter Value for Dunning Level.</summary>
    /// <returns>Dunning level id.</returns>
    protected int GetDunningLevelId() => dunningLevelId;

    /// <summary>Setter Parameter Value for Dunning Level.</summary>
    /// <param name="dunningLevelId">Dunning level id.</param>
    protected void SetDunningLevelId(int dunningLevelId) => this.dunningLevelId = dunningLevelId;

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
