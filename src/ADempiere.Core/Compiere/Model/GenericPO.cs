using System.Collections;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Context wrapper that carries the table name for <see cref="GenericPO"/>.
/// Port of the package-private <c>compiere.model.PropertiesWrapper</c> used by <c>GenericPO</c>.
/// </summary>
public sealed class PropertiesWrapper : IDictionary<string, object?>
{
    /// <summary>The wrapped context.</summary>
    public IDictionary<string, object?> Source { get; }

    /// <summary>The table name.</summary>
    public string TableName { get; }

    /// <summary>Wraps a context for a table.</summary>
    public PropertiesWrapper(IDictionary<string, object?> source, string tableName)
    {
        Source = source;
        TableName = tableName;
    }

    /// <inheritdoc />
    public object? this[string key]
    {
        get => Source[key];
        set => Source[key] = value;
    }

    /// <inheritdoc />
    public ICollection<string> Keys => Source.Keys;

    /// <inheritdoc />
    public ICollection<object?> Values => Source.Values;

    /// <inheritdoc />
    public int Count => Source.Count;

    /// <inheritdoc />
    public bool IsReadOnly => Source.IsReadOnly;

    /// <inheritdoc />
    public void Add(string key, object? value) => Source.Add(key, value);

    /// <inheritdoc />
    public void Add(KeyValuePair<string, object?> item) => Source.Add(item);

    /// <inheritdoc />
    public void Clear() => Source.Clear();

    /// <inheritdoc />
    public bool Contains(KeyValuePair<string, object?> item) => Source.Contains(item);

    /// <inheritdoc />
    public bool ContainsKey(string key) => Source.ContainsKey(key);

    /// <inheritdoc />
    public void CopyTo(KeyValuePair<string, object?>[] array, int arrayIndex) => Source.CopyTo(array, arrayIndex);

    /// <inheritdoc />
    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => Source.GetEnumerator();

    /// <inheritdoc />
    public bool Remove(string key) => Source.Remove(key);

    /// <inheritdoc />
    public bool Remove(KeyValuePair<string, object?> item) => Source.Remove(item);

    /// <inheritdoc />
    public bool TryGetValue(string key, out object? value) => Source.TryGetValue(key, out value);

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// PO for any table, including those without a generated or hand-ported model class.
/// Port of <c>org.compiere.model.GenericPO</c>.
/// </summary>
public class GenericPO : PO
{
    private int tableId;
    private string? tableName;

    /// <summary>Creates a PO for a table by ID.</summary>
    public GenericPO(string tableName, IDictionary<string, object?> ctx, int id)
        : base(new PropertiesWrapper(ctx, tableName), id, null, null)
    {
    }

    /// <summary>Creates a PO for a table from a reader row.</summary>
    public GenericPO(string tableName, IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader)
        : base(new PropertiesWrapper(ctx, tableName), 0, null, reader)
    {
    }

    /// <summary>Creates a PO for a table by ID in a transaction.</summary>
    public GenericPO(string tableName, IDictionary<string, object?> ctx, int id, string? trxName)
        : base(new PropertiesWrapper(ctx, tableName), id, trxName, null)
    {
    }

    /// <summary>Creates a PO for a table from a reader row in a transaction.</summary>
    public GenericPO(string tableName, IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName)
        : base(new PropertiesWrapper(ctx, tableName), 0, trxName, reader)
    {
    }

    /// <inheritdoc />
    protected override POInfo InitPO(IDictionary<string, object?> ctx)
    {
        var wrapper = (PropertiesWrapper)ctx;
        p_ctx = wrapper.Source;
        tableName = wrapper.TableName;
        tableId = MTable.GetTableID(tableName);
        return POInfo.GetPOInfo(p_ctx, tableId, Get_TrxName())!;
    }

    /// <inheritdoc />
    public override string ToString() => "GenericPO[Table=" + tableId + ",ID=" + GetID() + "]";

    /// <summary>Reference ID of the organization transaction list.</summary>
    public const int AD_ORGTRX_ID_AD_Reference_ID = 130;

    /// <summary>Sets the transaction organization.</summary>
    public void SetAD_OrgTrx_ID(int adOrgTrxId)
        => Set_Value("AD_OrgTrx_ID", adOrgTrxId == 0 ? null : adOrgTrxId);

    /// <summary>The transaction organization.</summary>
    public int GetAD_OrgTrx_ID() => Get_ValueAsInt(GetColumnIndex("AD_OrgTrx_ID"));

    /// <inheritdoc />
    protected override int Get_AccessLevel()
        => int.TryParse(p_info?.GetAccessLevel(), out var level) ? level : 7;
}
