namespace Compiere.Process;

/// <summary>
/// Generated Process for (Import Inventory).
/// Port of <c>org.compiere.process.ImportInventoryAbstract</c> (202 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (<c>movementDate</c>);
/// <c>int</c>/<c>boolean</c>/<c>String</c> stay <see cref="int"/>/<see cref="bool"/>/<see cref="string"/>.</item>
/// <item><c>SvrProcess.getParameterAsInt/Boolean/Timestamp(name)</c> → the ported
/// <see cref="SvrProcess.GetParameterAsInt(string)"/>/<see cref="SvrProcess.GetParameterAsBoolean(string)"/>/
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/>.</item>
/// <item>Java declares the process-identity and parameter-name constants <c>public/private static final</c>; they become
/// <c>const</c> fields with the Java values unchanged. Java's <c>public static final</c> getter methods become static
/// methods of the same (Pascal-cased) names.</item>
/// </list>
/// <para>
/// The Java class implements no <c>doIt()</c> - the concrete <c>ImportInventory</c> process supplies it - so this abstract
/// class only overrides <c>prepare()</c>, exactly like the Java source (an abstract class may leave
/// <see cref="SvrProcess.DoIt"/> unimplemented).
/// </para>
/// <para>Note: the ported <c>ImportInventory</c> process is self-contained - it does not derive from this type and folds
/// these parameter fields/getters into itself (the established port convention for a generated parent). This staged file
/// is the standalone generated parent the Java class defines; it is not referenced by the ported concrete process.</para>
/// <para>Omitted Java members: none (the class has no other members). Java's <c>serialVersionUID</c> does not exist
/// (no Java serialization).</para>
/// </remarks>
public abstract class ImportInventoryAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "Import_Inventory";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Import Inventory";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 219;

    /// <summary>Parameter Name for Client.</summary>
    public const string AD_CLIENT_ID = "AD_Client_ID";

    /// <summary>Parameter Name for Organization.</summary>
    public const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Locator.</summary>
    public const string M_LOCATOR_ID = "M_Locator_ID";

    /// <summary>Parameter Name for Movement Date.</summary>
    public const string MOVEMENTDATE = "MovementDate";

    /// <summary>Parameter Name for Delete old imported records.</summary>
    public const string DELETEOLDIMPORTED = "DeleteOldImported";

    /// <summary>Parameter Name for Update Costing.</summary>
    public const string ISUPDATECOSTING = "IsUpdateCosting";

    /// <summary>Parameter Name for Accounting Schema.</summary>
    public const string C_ACCTSCHEMA_ID = "C_AcctSchema_ID";

    /// <summary>Parameter Name for Cost Type.</summary>
    public const string M_COSTTYPE_ID = "M_CostType_ID";

    /// <summary>Parameter Name for Cost Element.</summary>
    public const string M_COSTELEMENT_ID = "M_CostElement_ID";

    /// <summary>Parameter Name for Trx Organization.</summary>
    public const string AD_ORGTRX_ID = "AD_OrgTrx_ID";

    /// <summary>Parameter Value for Client.</summary>
    private int clientId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Locator.</summary>
    private int locatorId;

    /// <summary>Parameter Value for Movement Date.</summary>
    private DateTime? movementDate;

    /// <summary>Parameter Value for Delete old imported records.</summary>
    private bool isDeleteOldImported;

    /// <summary>Parameter Value for Update Costing.</summary>
    private bool isUpdateCosting;

    /// <summary>Parameter Value for Accounting Schema.</summary>
    private int acctSchemaId;

    /// <summary>Parameter Value for Cost Type.</summary>
    private int costTypeId;

    /// <summary>Parameter Value for Cost Element.</summary>
    private int costElementId;

    /// <summary>Parameter Value for Trx Organization.</summary>
    private int orgTrxId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        clientId = GetParameterAsInt(AD_CLIENT_ID);
        orgId = GetParameterAsInt(AD_ORG_ID);
        locatorId = GetParameterAsInt(M_LOCATOR_ID);
        movementDate = GetParameterAsTimestamp(MOVEMENTDATE);
        isDeleteOldImported = GetParameterAsBoolean(DELETEOLDIMPORTED);
        isUpdateCosting = GetParameterAsBoolean(ISUPDATECOSTING);
        acctSchemaId = GetParameterAsInt(C_ACCTSCHEMA_ID);
        costTypeId = GetParameterAsInt(M_COSTTYPE_ID);
        costElementId = GetParameterAsInt(M_COSTELEMENT_ID);
        orgTrxId = GetParameterAsInt(AD_ORGTRX_ID);
    }

    /// <summary>Getter Parameter Value for Client.</summary>
    /// <returns>Client id.</returns>
    protected int GetClientId() => clientId;

    /// <summary>Setter Parameter Value for Client.</summary>
    /// <param name="clientId">Client id.</param>
    protected void SetClientId(int clientId) => this.clientId = clientId;

    /// <summary>Getter Parameter Value for Organization.</summary>
    /// <returns>Organization id.</returns>
    protected int GetOrgId() => orgId;

    /// <summary>Setter Parameter Value for Organization.</summary>
    /// <param name="orgId">Organization id.</param>
    protected void SetOrgId(int orgId) => this.orgId = orgId;

    /// <summary>Getter Parameter Value for Locator.</summary>
    /// <returns>Locator id.</returns>
    protected int GetLocatorId() => locatorId;

    /// <summary>Setter Parameter Value for Locator.</summary>
    /// <param name="locatorId">Locator id.</param>
    protected void SetLocatorId(int locatorId) => this.locatorId = locatorId;

    /// <summary>Getter Parameter Value for Movement Date.</summary>
    /// <returns>Movement date.</returns>
    protected DateTime? GetMovementDate() => movementDate;

    /// <summary>Setter Parameter Value for Movement Date.</summary>
    /// <param name="movementDate">Movement date.</param>
    protected void SetMovementDate(DateTime? movementDate) => this.movementDate = movementDate;

    /// <summary>Getter Parameter Value for Delete old imported records.</summary>
    /// <returns>Whether old imported records are deleted.</returns>
    protected bool IsDeleteOldImported() => isDeleteOldImported;

    /// <summary>Setter Parameter Value for Delete old imported records.</summary>
    /// <param name="isDeleteOldImported">Whether old imported records are deleted.</param>
    protected void SetDeleteOldImported(bool isDeleteOldImported) => this.isDeleteOldImported = isDeleteOldImported;

    /// <summary>Getter Parameter Value for Update Costing.</summary>
    /// <returns>Whether costing is updated.</returns>
    protected bool IsUpdateCosting() => isUpdateCosting;

    /// <summary>Setter Parameter Value for Update Costing.</summary>
    /// <param name="isUpdateCosting">Whether costing is updated.</param>
    protected void SetIsUpdateCosting(bool isUpdateCosting) => this.isUpdateCosting = isUpdateCosting;

    /// <summary>Getter Parameter Value for Accounting Schema.</summary>
    /// <returns>Accounting schema id.</returns>
    protected int GetAcctSchemaId() => acctSchemaId;

    /// <summary>Setter Parameter Value for Accounting Schema.</summary>
    /// <param name="acctSchemaId">Accounting schema id.</param>
    protected void SetAcctSchemaId(int acctSchemaId) => this.acctSchemaId = acctSchemaId;

    /// <summary>Getter Parameter Value for Cost Type.</summary>
    /// <returns>Cost type id.</returns>
    protected int GetCostTypeId() => costTypeId;

    /// <summary>Setter Parameter Value for Cost Type.</summary>
    /// <param name="costTypeId">Cost type id.</param>
    protected void SetCostTypeId(int costTypeId) => this.costTypeId = costTypeId;

    /// <summary>Getter Parameter Value for Cost Element.</summary>
    /// <returns>Cost element id.</returns>
    protected int GetCostElementId() => costElementId;

    /// <summary>Setter Parameter Value for Cost Element.</summary>
    /// <param name="costElementId">Cost element id.</param>
    protected void SetCostElementId(int costElementId) => this.costElementId = costElementId;

    /// <summary>Getter Parameter Value for Trx Organization.</summary>
    /// <returns>Transaction organization id.</returns>
    protected int GetOrgTrxId() => orgTrxId;

    /// <summary>Setter Parameter Value for Trx Organization.</summary>
    /// <param name="orgTrxId">Transaction organization id.</param>
    protected void SetOrgTrxId(int orgTrxId) => this.orgTrxId = orgTrxId;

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
