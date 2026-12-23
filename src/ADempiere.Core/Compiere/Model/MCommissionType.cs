using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Commission type (defines the custom query and its amount/quantity/currency/date columns).
/// Port of <c>org.compiere.model.MCommissionType</c> (371 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.util.List</c> -&gt;
/// <see cref="List{T}"/>; <c>java.util.stream.Collectors</c> -&gt; collection spread;
/// <c>Env.getAD_Client_ID</c> -&gt; <see cref="Env.GetAD_Client_ID"/>.</para>
/// <para><c>org.adempiere.model.MView</c> and <c>MViewColumn</c> are not on disk, so the view/column lookups are done
/// with the generated <see cref="X_AD_View_Definition"/>/<see cref="X_AD_View_Column"/> rows, replicating
/// <c>MView.getViewColumns()</c> (active definitions ordered by <c>SeqNo</c>, then their active columns) and
/// <c>MViewColumn.getById()</c> (cached by <c>AD_View_Column_ID</c>) column for column. The public
/// <c>getView()</c> (returns <c>MView</c>) is therefore omitted.</para>
/// <para>Java's <c>getAll</c> reload guard really is <c>resetCache || cacheIds.size() &gt; 0</c> (not <c>== 0</c>);
/// it is kept as-is.</para>
/// </remarks>
public class MCommissionType : X_C_CommissionType
{
    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCommissionTypeId">Commission type or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionType(IDictionary<string, object?> ctx, int cCommissionTypeId, string? trxName = null)
        : base(ctx, cCommissionTypeId, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionType(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Cache by id.</summary>
    private static readonly CCache<int, MCommissionType> s_commissionTypeCacheIds = new(Table_Name, 30);

    /// <summary>Cache by client and value.</summary>
    private static readonly CCache<string, MCommissionType> s_commissionTypeCacheValues = new(Table_Name, 30);

    /// <summary>Cache of view columns by id (Java's <c>MViewColumn</c> cache).</summary>
    private static readonly CCache<int, X_AD_View_Column> s_viewColumnCache = new(X_AD_View_Column.Table_Name, 30);

    /// <summary>Current view columns.</summary>
    private List<X_AD_View_Column>? viewColumns;

    /// <summary>Get/load a commission type by id [cached].</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="commissionTypeId">Commission type id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The commission type, or <see langword="null"/>.</returns>
    public static MCommissionType? GetById(IDictionary<string, object?> ctx, int commissionTypeId, string? trxName)
    {
        if (commissionTypeId <= 0)
        {
            return null;
        }

        var commissionType = s_commissionTypeCacheIds.Get(commissionTypeId);
        if (commissionType is not null && commissionType.GetID() > 0)
        {
            return commissionType;
        }

        commissionType = new Query(ctx, Table_Name, COLUMNNAME_C_CommissionType_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(commissionTypeId)
            .First<MCommissionType>();
        if (commissionType is not null && commissionType.GetID() > 0)
        {
            var clientId = Env.GetAD_Client_ID(ctx);
            var key = clientId + "#" + (commissionType.Value ?? "");
            s_commissionTypeCacheValues.Put(key, commissionType);
            s_commissionTypeCacheIds.Put(commissionType.GetID(), commissionType);
        }

        return commissionType;
    }

    /// <summary>Get a commission type by value [cached].</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="value">Value.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The commission type, or <see langword="null"/>.</returns>
    public static MCommissionType? GetByValue(IDictionary<string, object?> ctx, string? value, string? trxName)
    {
        if (value is null)
        {
            return null;
        }

        if (s_commissionTypeCacheValues.Size() == 0)
        {
            GetAll(ctx, true, trxName);
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "#" + value;
        var commissionType = s_commissionTypeCacheValues.Get(key);
        if (commissionType is not null && commissionType.GetID() > 0)
        {
            return commissionType;
        }

        commissionType = new Query(ctx, Table_Name, COLUMNNAME_Value + "=?", trxName)
            .SetClient_ID()
            .SetParameters(value)
            .SetOrderBy(COLUMNNAME_Value)
            .First<MCommissionType>();

        if (commissionType is not null && commissionType.GetID() > 0)
        {
            s_commissionTypeCacheValues.Put(key, commissionType);
            s_commissionTypeCacheIds.Put(commissionType.GetID(), commissionType);
        }

        return commissionType;
    }

    /// <summary>Get all commission types.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="resetCache">Whether to reload the cache.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The commission types.</returns>
    public static List<MCommissionType> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        List<MCommissionType> commissionTypeList;
        if (resetCache || s_commissionTypeCacheIds.Size() > 0)
        {
            commissionTypeList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetClient_ID()
                .SetOrderBy(COLUMNNAME_Name)
                .List<MCommissionType>();
            foreach (var definition in commissionTypeList)
            {
                var clientId = Env.GetAD_Client_ID(ctx);
                var key = clientId + "#" + (definition.Value ?? "");
                s_commissionTypeCacheIds.Put(definition.C_CommissionType_ID, definition);
                s_commissionTypeCacheValues.Put(key, definition);
            }

            return commissionTypeList;
        }

        commissionTypeList = [.. s_commissionTypeCacheIds.Values()];
        return commissionTypeList;
    }

    /// <summary>Get the view columns of this commission type.</summary>
    /// <returns>The active view columns, definition by definition.</returns>
    /// <remarks>Replicates <c>MView.getViewColumns()</c>; see the type remarks.</remarks>
    private List<X_AD_View_Column> GetViewColumns()
    {
        var allColumns = viewColumns;
        if (allColumns is not null)
        {
            return allColumns;
        }

        allColumns = [];
        var definitions = new Query(Env.GetCtx(), X_AD_View_Definition.Table_Name,
                X_AD_View_Definition.COLUMNNAME_AD_View_ID + "=?", Get_TrxName())
            .SetParameters(AD_View_ID)
            .SetOrderBy(X_AD_View_Definition.COLUMNNAME_SeqNo)
            .SetOnlyActiveRecords(true)
            .List<X_AD_View_Definition>();
        foreach (var definition in definitions)
        {
            var columns = new Query(Env.GetCtx(), X_AD_View_Column.Table_Name,
                    X_AD_View_Column.COLUMNNAME_AD_View_Definition_ID + "=?", Get_TrxName())
                .SetParameters(definition.GetID())
                .SetOnlyActiveRecords(true)
                .List<X_AD_View_Column>();
            allColumns.AddRange(columns);
        }

        viewColumns = allColumns;
        return allColumns;
    }

    /// <summary>Get/load a view column by id [cached].</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="viewColumnId">View column id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The view column, or <see langword="null"/>.</returns>
    /// <remarks>Replicates <c>MViewColumn.getById()</c>; see the type remarks.</remarks>
    private static X_AD_View_Column? GetViewColumnById(IDictionary<string, object?> ctx, int viewColumnId,
        string? trxName)
    {
        if (viewColumnId <= 0)
        {
            return null;
        }

        var viewColumn = s_viewColumnCache.Get(viewColumnId);
        if (viewColumn is not null && viewColumn.GetID() > 0)
        {
            return viewColumn;
        }

        viewColumn = new Query(ctx, X_AD_View_Column.Table_Name, X_AD_View_Column.COLUMNNAME_AD_View_Column_ID + "=?",
                trxName)
            .SetParameters(viewColumnId)
            .First<X_AD_View_Column>();
        if (viewColumn is not null && viewColumn.GetID() > 0)
        {
            s_viewColumnCache.Put(viewColumn.GetID(), viewColumn);
        }

        return viewColumn;
    }

    /// <summary>Get the amount view column.</summary>
    /// <returns>The view column, or <see langword="null"/>.</returns>
    private X_AD_View_Column? GetAmountViewColumn() => GetViewColumnById(GetCtx(), AmountColumn_ID, Get_TrxName());

    /// <summary>Get the quantity view column.</summary>
    /// <returns>The view column, or <see langword="null"/>.</returns>
    private X_AD_View_Column? GetQuantityViewColumn() => GetViewColumnById(GetCtx(), QuantityColumn_ID, Get_TrxName());

    /// <summary>Get the currency view column.</summary>
    /// <returns>The view column, or <see langword="null"/>.</returns>
    private X_AD_View_Column? GetCurrencyViewColumn() => GetViewColumnById(GetCtx(), CurrencyColumn_ID, Get_TrxName());

    /// <summary>Get the document-date view column.</summary>
    /// <returns>The view column, or <see langword="null"/>.</returns>
    private X_AD_View_Column? GetDateDocViewColumn() => GetViewColumnById(GetCtx(), DateDocColumn_ID, Get_TrxName());

    /// <summary>Get the SQL name of the amount column.</summary>
    /// <returns>Column SQL, or <see langword="null"/>.</returns>
    public string? GetSQLAmountColumnName()
    {
        var viewColumn = GetAmountViewColumn();
        if (viewColumn is null)
        {
            return null;
        }

        return viewColumn.ColumnSQL;
    }

    /// <summary>Get the SQL name of the quantity column.</summary>
    /// <returns>Column SQL, or <see langword="null"/>.</returns>
    public string? GetSQLQuantityColumnName()
    {
        var viewColumn = GetQuantityViewColumn();
        if (viewColumn is null)
        {
            return null;
        }

        return viewColumn.ColumnSQL;
    }

    /// <summary>Get the SQL name of the currency column.</summary>
    /// <returns>Column SQL, or <see langword="null"/>.</returns>
    public string? GetSQLCurrencyColumnName()
    {
        var viewColumn = GetCurrencyViewColumn();
        if (viewColumn is null)
        {
            return null;
        }

        return viewColumn.ColumnSQL;
    }

    /// <summary>Get the SQL name of the document-date column.</summary>
    /// <returns>Column SQL, or <see langword="null"/>.</returns>
    public string? GetSQLDateDocColumnName()
    {
        var viewColumn = GetDateDocViewColumn();
        if (viewColumn is null)
        {
            return null;
        }

        return viewColumn.ColumnSQL;
    }

    /// <summary>Get the name of the amount column.</summary>
    /// <returns>Column name, or <see langword="null"/>.</returns>
    public string? GetAmountColumnName()
    {
        var viewColumn = GetAmountViewColumn();
        if (viewColumn is null)
        {
            return null;
        }

        return viewColumn.ColumnName;
    }

    /// <summary>Get the name of the quantity column.</summary>
    /// <returns>Column name, or <see langword="null"/>.</returns>
    public string? GetQuantityColumnName()
    {
        var viewColumn = GetQuantityViewColumn();
        if (viewColumn is null)
        {
            return null;
        }

        return viewColumn.ColumnName;
    }

    /// <summary>Get the name of the currency column.</summary>
    /// <returns>Column name, or <see langword="null"/>.</returns>
    public string? GetCurrencyColumnName()
    {
        var viewColumn = GetCurrencyViewColumn();
        if (viewColumn is null)
        {
            return null;
        }

        return viewColumn.ColumnName;
    }

    /// <summary>Get the name of the document-date column.</summary>
    /// <returns>Column name, or <see langword="null"/>.</returns>
    public string? GetDateDocColumnName()
    {
        var viewColumn = GetDateDocViewColumn();
        if (viewColumn is null)
        {
            return null;
        }

        return viewColumn.ColumnName;
    }

    /// <summary>Get an available column SQL.</summary>
    /// <param name="columnNames">Candidate column names.</param>
    /// <returns>The matching column SQL, or <see langword="null"/>.</returns>
    public string? GetSQLColumnName(params string[] columnNames)
    {
        //	Java returns null when the commission type has no view; without view columns the loop below returns null too.
        foreach (var viewColumn in GetViewColumns())
        {
            if (viewColumn.AD_Column_ID > 0)
            {
                var column = MColumn.Get(GetCtx(), viewColumn.AD_Column_ID);
                foreach (var columnName in columnNames)
                {
                    if (column.GetColumnName() == columnName)
                    {
                        return viewColumn.ColumnSQL;
                    }
                }
            }
            else
            {
                foreach (var columnName in columnNames)
                {
                    if (viewColumn.ColumnName?.Contains(columnName, StringComparison.Ordinal) == true)
                    {
                        return viewColumn.ColumnSQL;
                    }
                }
            }
        }

        //	Default
        return null;
    }

    /// <summary>Get an available column name.</summary>
    /// <param name="columnNames">Candidate column names.</param>
    /// <returns>The matching column name, or <see langword="null"/>.</returns>
    public string? GetColumnName(params string[] columnNames)
    {
        //	Java returns null when the commission type has no view; without view columns the loop below returns null too.
        foreach (var viewColumn in GetViewColumns())
        {
            if (viewColumn.AD_Column_ID > 0)
            {
                var column = MColumn.Get(GetCtx(), viewColumn.AD_Column_ID);
                foreach (var columnName in columnNames)
                {
                    if (column.GetColumnName() == columnName)
                    {
                        return viewColumn.ColumnName;
                    }
                }
            }
            else
            {
                foreach (var columnName in columnNames)
                {
                    if (viewColumn.ColumnName?.Contains(columnName, StringComparison.Ordinal) == true)
                    {
                        return viewColumn.ColumnName;
                    }
                }
            }
        }

        //	Default
        return null;
    }

    /// <summary>Verify whether a column name is valid for filtering.</summary>
    /// <param name="columnName">Column name.</param>
    /// <returns>True when the view has a column of that name.</returns>
    public bool IsValidColumn(string columnName)
    {
        //	Java returns false when the commission type has no view; without view columns the loop below returns false too.
        foreach (var viewColumn in GetViewColumns())
        {
            if (viewColumn.AD_Column_ID > 0)
            {
                var column = MColumn.Get(GetCtx(), viewColumn.AD_Column_ID);
                if (column.GetColumnName() == columnName)
                {
                    return true;
                }
            }
        }

        //	Default
        return false;
    }
}
