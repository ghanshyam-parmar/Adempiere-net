namespace Compiere.Process;

/// <summary>
/// Generated Process for (Generate Invoice from Receipt).
/// Port of <c>org.compiere.process.InOutCreateInvoiceAbstract</c> (82 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port of the generated abstract process class: the same process identity constants
/// (<c>VALUE_FOR_PROCESS</c>, <c>NAME_FOR_PROCESS</c>, <c>ID_FOR_PROCESS</c>), the same parameter-name constants, the
/// same parameter fields, the same <c>prepare()</c> body and the same getters/setters, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><see cref="int"/> stays <see cref="int"/>; <c>String</c> → <see cref="string"/>? because the Java parameter
/// value is unset until <c>prepare()</c> reads it (Java allows <see langword="null"/>).</item>
/// <item><c>SvrProcess.getParameterAsInt/String(name)</c> →
/// <see cref="SvrProcess.GetParameterAsInt(string)"/> /
/// <see cref="SvrProcess.GetParameterAsString(string)"/>.</item>
/// <item>The Java <c>private static final</c> process identity constants and the <c>public static final</c>
/// parameter-name constants become <c>const</c> fields with the Java values unchanged; the Java
/// <c>public static final</c> identity getters become static methods with the same (Pascal-cased) names.</item>
/// </list>
/// <para>The concrete subclass supplies <c>doIt()</c> exactly as in Java, so this class only overrides
/// <see cref="SvrProcess.Prepare"/> and leaves <see cref="SvrProcess.DoIt"/> abstract.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in this port). None in this class.</para>
/// </remarks>
public abstract class InOutCreateInvoiceAbstract : SvrProcess
{
    /// <summary>Process Value.</summary>
    private const string VALUE_FOR_PROCESS = "M_InOut_CreateInvoice";

    /// <summary>Process Name.</summary>
    private const string NAME_FOR_PROCESS = "Generate Invoice from Receipt";

    /// <summary>Process Id.</summary>
    private const int ID_FOR_PROCESS = 154;

    /// <summary>Parameter Name for Price List.</summary>
    public const string M_PRICELIST_ID = "M_PriceList_ID";

    /// <summary>Parameter Name for Invoice Document No.</summary>
    public const string INVOICEDOCUMENTNO = "InvoiceDocumentNo";

    /// <summary>Parameter Value for Price List.</summary>
    private int priceListId;

    /// <summary>Parameter Value for Invoice Document No.</summary>
    private string? invoiceDocumentNo;

    /// <inheritdoc />
    protected override void Prepare()
    {
        priceListId = GetParameterAsInt(M_PRICELIST_ID);
        invoiceDocumentNo = GetParameterAsString(INVOICEDOCUMENTNO);
    }

    /// <summary>Getter Parameter Value for Price List.</summary>
    /// <returns>Price list id.</returns>
    protected int GetPriceListId() => priceListId;

    /// <summary>Setter Parameter Value for Price List.</summary>
    /// <param name="priceListId">Price list id.</param>
    protected void SetPriceListId(int priceListId) => this.priceListId = priceListId;

    /// <summary>Getter Parameter Value for Invoice Document No.</summary>
    /// <returns>Invoice document number.</returns>
    protected string? GetInvoiceDocumentNo() => invoiceDocumentNo;

    /// <summary>Setter Parameter Value for Invoice Document No.</summary>
    /// <param name="invoiceDocumentNo">Invoice document number.</param>
    protected void SetInvoiceDocumentNo(string? invoiceDocumentNo) => this.invoiceDocumentNo = invoiceDocumentNo;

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
