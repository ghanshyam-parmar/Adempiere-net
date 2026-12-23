using Compiere.Model;

namespace Compiere.Asset.Model;

/// <summary>
/// Attribute-access wrapper for a persistent object, used by the fixed-asset code.
/// Reduced port of <c>org.compiere.asset.model.SetGetModel</c> (20 Java lines): wraps a <see cref="PO"/> and exposes its context,
/// transaction and generic attribute access.
/// </summary>
public class SetGetModel
{
    private readonly PO m_po;

    /// <summary>Wraps a persistent object.</summary>
    /// <param name="po">the record.</param>
    public SetGetModel(PO po)
    {
        m_po = po;
    }

    /// <summary>The wrapped record (port-only accessor; Java's model interface).</summary>
    /// <returns>the record.</returns>
    public PO GetPO() => m_po;

    /// <summary>The context (Java <c>getCtx()</c>).</summary>
    /// <returns>the context.</returns>
    public IDictionary<string, object?> GetCtx() => m_po.GetCtx();

    /// <summary>The transaction (Java <c>get_TrxName()</c>).</summary>
    /// <returns>the transaction.</returns>
    public string? Get_TrxName() => m_po.Get_TrxName();

    /// <summary>Gets a column value generically (Java <c>get_AttrValue</c>).</summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the value.</returns>
    public object? Get_AttrValue(string columnName) => m_po.Get_Value(columnName);

    /// <summary>Sets a column value generically (Java <c>set_AttrValue</c>).</summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="value">the value.</param>
    public void Set_AttrValue(string columnName, object? value) => m_po.Set_ValueOfColumn(columnName, value);
}

/// <summary>
/// Generic attribute get/set helpers over <see cref="SetGetModel"/>.
/// Reduced port of <c>org.compiere.asset.model.SetGetUtil</c> (652 Java lines): only the members the ported
/// <see cref="Compiere.Asset.Model.Validator.FixedAsset"/> validator uses (the attribute gets/sets are delegated to the wrapped
/// <see cref="PO"/>).
/// </summary>
public static class SetGetUtil
{
    /// <summary>Wraps a persistent object (Java <c>wrap(PO)</c>).</summary>
    /// <param name="po">the record.</param>
    /// <returns>the wrapper.</returns>
    public static SetGetModel Wrap(PO po) => new(po);

    /// <summary>Gets a column value as an integer (Java <c>get_AttrValueAsInt</c>).</summary>
    /// <param name="model">the wrapper.</param>
    /// <param name="columnName">the column name.</param>
    /// <returns>the integer value.</returns>
    public static int Get_AttrValueAsInt(SetGetModel model, string columnName)
    {
        var po = model.GetPO();
        return po.Get_ValueAsInt(po.GetColumnIndex(columnName));
    }

    /// <summary>Gets a column value as a boolean (Java <c>get_AttrValueAsBoolean</c>).</summary>
    /// <param name="model">the wrapper.</param>
    /// <param name="columnName">the column name.</param>
    /// <returns>the boolean value.</returns>
    public static bool Get_AttrValueAsBoolean(SetGetModel model, string columnName)
        => model.GetPO().Get_ValueAsBoolean(columnName);
}
