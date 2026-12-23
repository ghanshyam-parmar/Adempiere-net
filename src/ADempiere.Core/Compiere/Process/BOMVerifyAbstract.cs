namespace Compiere.Process;

/// <summary>
/// Generated Process for (Verify BOM Structure).
/// Port of <c>org.compiere.process.BOMVerifyAbstract</c> (98 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>boolean</c> stays <see cref="bool"/> (Y/N parameter flag).</item>
/// <item><c>SvrProcess.getParameterAsInt/Boolean(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> /
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class BOMVerifyAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "M_Product_BOM_Verify";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Verify BOM Structure";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 53229;

    /// <summary>Parameter Name for Product.</summary>
    public const string M_PRODUCT_ID = "M_Product_ID";

    /// <summary>Parameter Name for Product Category.</summary>
    public const string M_PRODUCT_CATEGORY_ID = "M_Product_Category_ID";

    /// <summary>Parameter Name for Re-Validate.</summary>
    public const string ISREVALIDATE = "IsReValidate";

    /// <summary>Parameter Value for Product.</summary>
    private int productId;

    /// <summary>Parameter Value for Product Category.</summary>
    private int productCategoryId;

    /// <summary>Parameter Value for Re-Validate.</summary>
    private bool isReValidate;

    /// <inheritdoc />
    protected override void Prepare()
    {
        productId = GetParameterAsInt(M_PRODUCT_ID);
        productCategoryId = GetParameterAsInt(M_PRODUCT_CATEGORY_ID);
        isReValidate = GetParameterAsBoolean(ISREVALIDATE);
    }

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

    /// <summary>Getter Parameter Value for Re-Validate.</summary>
    /// <returns>Whether the BOM is re-validated.</returns>
    protected bool IsReValidate() => isReValidate;

    /// <summary>Setter Parameter Value for Re-Validate.</summary>
    /// <param name="isReValidate">Whether the BOM is re-validated.</param>
    protected void SetIsReValidate(bool isReValidate) => this.isReValidate = isReValidate;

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
