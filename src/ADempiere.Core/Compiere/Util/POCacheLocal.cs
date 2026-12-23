using Compiere.Model;
using Compiere.Util;

namespace Compiere.Util;

/// <summary>
/// Per-parent cache of a PO referenced by an id column.
/// Port of <c>org.compiere.util.POCacheLocal&lt;T&gt;</c>.
/// </summary>
/// <remarks>
/// Java reads the target table name from the class's static <c>Table_Name</c> field via reflection; the port does the
/// same over the public C# constant (<c>cl.GetField("Table_Name")</c>), so behaviour matches.
/// </remarks>
public class POCacheLocal<T> where T : PO
{
    private readonly PO parent;
    private readonly string po_tableName;
    private readonly string idColumnName;
    private T? po;

    /// <summary>Creates a cache using the default id column name.</summary>
    public static POCacheLocal<T> NewInstance(PO parent, Type cl)
        => new(parent, cl);

    /// <summary>Creates a cache with an explicit id column name.</summary>
    public static POCacheLocal<T> NewInstance(PO parent, Type cl, string? idColumnName)
        => new(parent, cl, idColumnName);

    private POCacheLocal(PO parent, Type cl)
        : this(parent, cl, null)
    {
    }

    private POCacheLocal(PO parent, Type cl, string? idColumnName)
    {
        this.parent = parent;
        try
        {
            var field = cl.GetField("Table_Name");
            po_tableName = (string)(field?.GetValue(null) ?? "");
        }
        catch (Exception ex)
        {
            throw new global::Adempiere.Exceptions.AdempiereException(ex);
        }

        this.idColumnName = idColumnName ?? po_tableName + "_ID";
    }

    /// <summary>The cached PO (re-read when invalid or when requested), or <see langword="null"/>.</summary>
    public T? Get(bool requery)
    {
        var id = Get_id();
        if (id <= 0)
        {
            po = null;
            return null;
        }

        if (requery || !IsValidPO(po))
        {
            po = Load(parent.GetCtx(), id, parent.Get_TrxName());
        }

        return po;
    }

    /// <summary>Sets the cached PO when it is valid.</summary>
    public void Set(T? value)
    {
        if (IsValidPO(value))
        {
            po = value;
        }
    }

    private bool IsValidPO(T? value)
    {
        var id = Get_id();
        return id > 0
               && value is not null
               && value.GetID() == id
               && Equals(parent.Get_TrxName(), value.Get_TrxName());
    }

    /// <summary>Loads the PO by id.</summary>
    protected T? Load(IDictionary<string, object?> ctx, int id, string? trxName)
        => (T?)MTable.Get(ctx, po_tableName)?.GetPO(id, trxName);

    private int Get_id() => parent.Get_ValueAsInt(parent.GetColumnIndex(idColumnName));
}
