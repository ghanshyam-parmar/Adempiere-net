namespace Compiere.Process;

/// <summary>
/// Generated Process for (Create PO from Requisition).
/// Port of <c>org.compiere.process.RequisitionPOCreateAbstract</c> (259 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the same
/// parameter fields in the same order, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (<c>dateDoc</c>, <c>dateDocTo</c>, <c>dateRequired</c>,
/// <c>dateRequiredTo</c>); <c>java.lang.String</c> → <see cref="string"/>? (<c>priorityRule</c>);
/// <c>int</c>/<c>boolean</c> stay <see cref="int"/>/<see cref="bool"/>.</item>
/// <item><c>SvrProcess.getParameterAsInt/getParameterAsTimestamp/getParameterToAsTimestamp/getParameterAsString/
/// getParameterAsBoolean(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/>/<see cref="SvrProcess.GetParameterAsTimestamp(string)"/>/
/// <see cref="SvrProcess.GetParameterToAsTimestamp(string)"/>/<see cref="SvrProcess.GetParameterAsString(string)"/>/
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>, in the Java call order.</item>
/// <item>Java declares the process-identity constants <c>private static final</c> and the parameter-name constants
/// <c>public static final</c>; they become <c>const</c> fields with the Java access levels and values unchanged. Java's
/// <c>public static final</c> getter methods become static methods of the same (Pascal-cased) names.</item>
/// </list>
/// <para>
/// The Java class implements no <c>doIt()</c> - the concrete <c>RequisitionPOCreate</c> process supplies it - so this
/// abstract class only overrides <c>prepare()</c>, exactly like the Java source (an abstract class may leave
/// <see cref="SvrProcess.DoIt"/> unimplemented). The generated setters are kept even though only the concrete sibling calls
/// the getters: they are the protected API of the generated parent, and the sibling port
/// (<c>Compiere.Process.RequisitionPOCreate</c>) currently folds them and is re-pointed at this class at integration.
/// </para>
/// <para>Omitted Java members: <c>serialVersionUID</c> does not exist (no Java serialization); nothing else is omitted.</para>
/// </remarks>
public abstract class RequisitionPOCreateAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "M_Requisition_POCreate";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Create PO from Requisition";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 337;

    /// <summary>Parameter Name for Requisition.</summary>
    public const string M_REQUISITION_ID = "M_Requisition_ID";

    /// <summary>Parameter Name for Organization.</summary>
    public const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Warehouse.</summary>
    public const string M_WAREHOUSE_ID = "M_Warehouse_ID";

    /// <summary>Parameter Name for Document Date.</summary>
    public const string DATEDOC = "DateDoc";

    /// <summary>Parameter Name for Date Required.</summary>
    public const string DATEREQUIRED = "DateRequired";

    /// <summary>Parameter Name for Priority.</summary>
    public const string PRIORITYRULE = "PriorityRule";

    /// <summary>Parameter Name for User/Contact.</summary>
    public const string AD_USER_ID = "AD_User_ID";

    /// <summary>Parameter Name for Product.</summary>
    public const string M_PRODUCT_ID = "M_Product_ID";

    /// <summary>Parameter Name for Product Category.</summary>
    public const string M_PRODUCT_CATEGORY_ID = "M_Product_Category_ID";

    /// <summary>Parameter Name for Business Partner Group.</summary>
    public const string C_BP_GROUP_ID = "C_BP_Group_ID";

    /// <summary>Parameter Name for Consolidate to one Document.</summary>
    public const string CONSOLIDATEDOCUMENT = "ConsolidateDocument";

    /// <summary>Parameter Name for Document Type.</summary>
    public const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>Parameter Value for Requisition.</summary>
    private int requisitionId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Warehouse.</summary>
    private int warehouseId;

    /// <summary>Parameter Value for Document Date.</summary>
    private DateTime? dateDoc;

    /// <summary>Parameter Value for Document Date(To).</summary>
    private DateTime? dateDocTo;

    /// <summary>Parameter Value for Date Required.</summary>
    private DateTime? dateRequired;

    /// <summary>Parameter Value for Date Required(To).</summary>
    private DateTime? dateRequiredTo;

    /// <summary>Parameter Value for Priority.</summary>
    private string? priorityRule;

    /// <summary>Parameter Value for User/Contact.</summary>
    private int userId;

    /// <summary>Parameter Value for Product.</summary>
    private int productId;

    /// <summary>Parameter Value for Product Category.</summary>
    private int productCategoryId;

    /// <summary>Parameter Value for Business Partner Group.</summary>
    private int bPGroupId;

    /// <summary>Parameter Value for Consolidate to one Document.</summary>
    private bool isConsolidateDocument;

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <inheritdoc />
    protected override void Prepare()
    {
        requisitionId = GetParameterAsInt(M_REQUISITION_ID);
        orgId = GetParameterAsInt(AD_ORG_ID);
        warehouseId = GetParameterAsInt(M_WAREHOUSE_ID);
        dateDoc = GetParameterAsTimestamp(DATEDOC);
        dateDocTo = GetParameterToAsTimestamp(DATEDOC);
        dateRequired = GetParameterAsTimestamp(DATEREQUIRED);
        dateRequiredTo = GetParameterToAsTimestamp(DATEREQUIRED);
        priorityRule = GetParameterAsString(PRIORITYRULE);
        userId = GetParameterAsInt(AD_USER_ID);
        productId = GetParameterAsInt(M_PRODUCT_ID);
        productCategoryId = GetParameterAsInt(M_PRODUCT_CATEGORY_ID);
        bPGroupId = GetParameterAsInt(C_BP_GROUP_ID);
        isConsolidateDocument = GetParameterAsBoolean(CONSOLIDATEDOCUMENT);
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);
    }

    /// <summary>Getter Parameter Value for Requisition.</summary>
    /// <returns>Requisition id.</returns>
    protected int GetRequisitionId() => requisitionId;

    /// <summary>Setter Parameter Value for Requisition.</summary>
    /// <param name="requisitionId">Requisition id.</param>
    protected void SetRequisitionId(int requisitionId) => this.requisitionId = requisitionId;

    /// <summary>Getter Parameter Value for Organization.</summary>
    /// <returns>Organization id.</returns>
    protected int GetOrgId() => orgId;

    /// <summary>Setter Parameter Value for Organization.</summary>
    /// <param name="orgId">Organization id.</param>
    protected void SetOrgId(int orgId) => this.orgId = orgId;

    /// <summary>Getter Parameter Value for Warehouse.</summary>
    /// <returns>Warehouse id.</returns>
    protected int GetWarehouseId() => warehouseId;

    /// <summary>Setter Parameter Value for Warehouse.</summary>
    /// <param name="warehouseId">Warehouse id.</param>
    protected void SetWarehouseId(int warehouseId) => this.warehouseId = warehouseId;

    /// <summary>Getter Parameter Value for Document Date.</summary>
    /// <returns>Document date.</returns>
    protected DateTime? GetDateDoc() => dateDoc;

    /// <summary>Setter Parameter Value for Document Date.</summary>
    /// <param name="dateDoc">Document date.</param>
    protected void SetDateDoc(DateTime? dateDoc) => this.dateDoc = dateDoc;

    /// <summary>Getter Parameter Value for Document Date(To).</summary>
    /// <returns>Document date (to).</returns>
    protected DateTime? GetDateDocTo() => dateDocTo;

    /// <summary>Setter Parameter Value for Document Date(To).</summary>
    /// <param name="dateDocTo">Document date (to).</param>
    protected void SetDateDocTo(DateTime? dateDocTo) => this.dateDocTo = dateDocTo;

    /// <summary>Getter Parameter Value for Date Required.</summary>
    /// <returns>Date required.</returns>
    protected DateTime? GetDateRequired() => dateRequired;

    /// <summary>Setter Parameter Value for Date Required.</summary>
    /// <param name="dateRequired">Date required.</param>
    protected void SetDateRequired(DateTime? dateRequired) => this.dateRequired = dateRequired;

    /// <summary>Getter Parameter Value for Date Required(To).</summary>
    /// <returns>Date required (to).</returns>
    protected DateTime? GetDateRequiredTo() => dateRequiredTo;

    /// <summary>Setter Parameter Value for Date Required(To).</summary>
    /// <param name="dateRequiredTo">Date required (to).</param>
    protected void SetDateRequiredTo(DateTime? dateRequiredTo) => this.dateRequiredTo = dateRequiredTo;

    /// <summary>Getter Parameter Value for Priority.</summary>
    /// <returns>Priority rule.</returns>
    protected string? GetPriorityRule() => priorityRule;

    /// <summary>Setter Parameter Value for Priority.</summary>
    /// <param name="priorityRule">Priority rule.</param>
    protected void SetPriorityRule(string? priorityRule) => this.priorityRule = priorityRule;

    /// <summary>Getter Parameter Value for User/Contact.</summary>
    /// <returns>User/contact id.</returns>
    protected int GetUserId() => userId;

    /// <summary>Setter Parameter Value for User/Contact.</summary>
    /// <param name="userId">User/contact id.</param>
    protected void SetUserId(int userId) => this.userId = userId;

    /// <summary>Getter Parameter Value for Product.</summary>
    /// <returns>Product id.</returns>
    protected int GetProductId() => productId;

    /// <summary>Setter Parameter Value for Product.</summary>
    /// <param name="productId">Product id.</param>
    protected void SetProductId(int productId) => this.productId = productId;

    /// <summary>Getter Parameter Value for Product Category.</summary>
    /// <returns>Product category id.</returns>
    protected int GetProductCategoryId() => productCategoryId;

    /// <summary>Setter Parameter Value for Product Category.</summary>
    /// <param name="productCategoryId">Product category id.</param>
    protected void SetProductCategoryId(int productCategoryId) => this.productCategoryId = productCategoryId;

    /// <summary>Getter Parameter Value for Business Partner Group.</summary>
    /// <returns>Business partner group id.</returns>
    protected int GetBPGroupId() => bPGroupId;

    /// <summary>Setter Parameter Value for Business Partner Group.</summary>
    /// <param name="bPGroupId">Business partner group id.</param>
    protected void SetBPGroupId(int bPGroupId) => this.bPGroupId = bPGroupId;

    /// <summary>Getter Parameter Value for Consolidate to one Document.</summary>
    /// <returns>Whether to consolidate to one document.</returns>
    protected bool IsConsolidateDocument() => isConsolidateDocument;

    /// <summary>Setter Parameter Value for Consolidate to one Document.</summary>
    /// <param name="isConsolidateDocument">Whether to consolidate to one document.</param>
    protected void SetConsolidateDocument(bool isConsolidateDocument)
        => this.isConsolidateDocument = isConsolidateDocument;

    /// <summary>Getter Parameter Value for Document Type.</summary>
    /// <returns>Document type id.</returns>
    protected int GetDocTypeId() => docTypeId;

    /// <summary>Setter Parameter Value for Document Type.</summary>
    /// <param name="docTypeId">Document type id.</param>
    protected void SetDocTypeId(int docTypeId) => this.docTypeId = docTypeId;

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
