using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Generic <see cref="IDocumentLine"/> adapter over a plain <see cref="PO"/> record.
/// </summary>
/// <remarks>
/// Documented substitution: the concrete document-line classes (<c>MInOutLine</c>, <c>MInvoiceLine</c>, <c>MMatchPO</c>,
/// <c>MMatchInv</c>, <c>MLandedCostAllocation</c>, <c>MTransaction</c>) are not ported yet, so code that needs an
/// <see cref="IDocumentLine"/> can wrap the loaded record in this adapter. Every member reads the same column by name;
/// values that do not exist on the record fall back to 0/<see langword="null"/>, matching JDBC's default coercion.
/// </remarks>
public class GenericDocumentLine : IDocumentLine
{
    private readonly PO m_po;

    /// <summary>Wraps a persistent record as a document line.</summary>
    public GenericDocumentLine(PO po)
    {
        m_po = po;
    }

    /// <summary>The wrapped record.</summary>
    public PO GetPO() => m_po;

    private int Int(string columnName)
    {
        var index = m_po.GetColumnIndex(columnName);
        return index < 0 ? 0 : m_po.Get_ValueAsInt(index);
    }

    private decimal? Dec(string columnName)
    {
        var index = m_po.GetColumnIndex(columnName);
        return index < 0 ? null : m_po.Get_ValueAsDecimal(index);
    }

    private string? Str(string columnName)
    {
        var index = m_po.GetColumnIndex(columnName);
        return index < 0 ? null : m_po.Get_ValueAsString(index);
    }

    private DateTime? Date(string columnName)
    {
        var index = m_po.GetColumnIndex(columnName);
        return index < 0 ? null : m_po.Get_ValueAsDateTime(index);
    }

    /// <inheritdoc />
    public IDictionary<string, object?> GetCtx() => m_po.GetCtx();

    /// <inheritdoc />
    public string? Get_TrxName() => m_po.Get_TrxName();

    /// <inheritdoc />
    public string? Get_TableName() => m_po.Get_TableName();

    /// <inheritdoc />
    public int GetID() => m_po.GetID();

    /// <inheritdoc />
    public int AD_Client_ID => m_po.GetAD_Client_ID();

    /// <inheritdoc />
    public int AD_Org_ID => m_po.GetAD_Org_ID();

    /// <inheritdoc />
    public int M_Product_ID => Int("M_Product_ID");

    /// <inheritdoc />
    public int C_DocType_ID => Int("C_DocType_ID");

    /// <inheritdoc />
    public string? GetDescription() => Str("Description");

    /// <inheritdoc />
    public int M_Locator_ID
    {
        get => Int("M_Locator_ID");
        set => m_po.Set_ValueOfColumn("M_Locator_ID", value);
    }

    /// <inheritdoc />
    public int M_LocatorTo_ID => Int("M_LocatorTo_ID");

    /// <inheritdoc />
    public int M_AttributeSetInstance_ID
    {
        get => Int("M_AttributeSetInstance_ID");
        set => m_po.Set_ValueOfColumn("M_AttributeSetInstance_ID", value);
    }

    /// <inheritdoc />
    public int M_AttributeSetInstanceTo_ID => Int("M_AttributeSetInstanceTo_ID");

    /// <inheritdoc />
    public DateTime? GetDateAcct() => Date("DateAcct");

    /// <inheritdoc />
    public decimal? GetMovementQty() => Dec("MovementQty");

    /// <inheritdoc />
    public bool IsSOTrx() => Str("IsSOTrx") == "Y";

    /// <inheritdoc />
    public int GetReversalLine_ID() => Int(Get_TableName() + "_ID");

    /// <inheritdoc />
    public int C_Currency_ID => Int("C_Currency_ID");

    /// <inheritdoc />
    public int C_ConversionType_ID => Int("C_ConversionType_ID");

    /// <inheritdoc />
    public decimal? GetPriceActual() => Dec("PriceActual");

    /// <inheritdoc />
    public decimal? GetPriceActualCurrency() => Dec("PriceActual");

    /// <inheritdoc />
    public IDocumentLine? GetReversalDocumentLine() => null;

    /// <inheritdoc />
    public bool IsReversalParent() => Int("Reversal_ID") > 0;
}
