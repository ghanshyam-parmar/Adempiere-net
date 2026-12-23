using System.Data.Common;
using System.Reflection;
using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Generic model query.
/// First slice of <c>org.compiere.model.Query</c>.
/// </summary>
/// <remarks>
/// Ported: the constructors, <c>SetParameters</c>, <c>SetOrderBy</c>, <c>SetLimit</c>, <c>SetOnlyActiveRecords</c>,
/// <c>SetClient_ID</c>, and <c>List&lt;T&gt;</c>/<c>First&lt;T&gt;</c>/<c>Count</c>/<c>Exists</c>.
/// <para>Not ported: the access/role filter (<c>setApplyAccessFilter</c>), selection queries and aggregate helpers,
/// which need <c>MRole</c> and <c>T_Selection</c>. Java instantiates POs through <c>MTable.getPO</c>; the port uses
/// the generated class's <c>(ctx, reader, trxName)</c> constructor.</para>
/// <para><c>LIMIT/OFFSET</c> is emitted, which is valid for PostgreSQL and SQLite but not Oracle.</para>
/// <para>MySQL/MariaDB were dropped at the user's request (Java supports them); <c>LIMIT/OFFSET</c> would be valid
/// there too, which is why Java's remark lists them.</para>
/// </remarks>
public class Query
{
    /// <summary>Aggregate <c>COUNT</c>.</summary>
    public const string AGGREGATE_COUNT = "COUNT";

    /// <summary>No limit.</summary>
    public const int NO_LIMIT = -1;

    /// <summary>No offset.</summary>
    public const int NO_OFFSET = -1;

    private readonly IDictionary<string, object?> ctx;
    private readonly MTable table;
    private readonly string? whereClause;
    private readonly string? trxName;

    private string? orderBy;
    private object?[]? parameters;
    private int limit = NO_LIMIT;
    private int offset = NO_OFFSET;
    private bool onlyActiveRecords;
    private bool onlyClientId;

    /// <summary>Creates a query over <paramref name="table"/>.</summary>
    public Query(MTable table, string? whereClause, string? trxName)
        : this(table.GetCtx(), table, whereClause, trxName)
    {
    }

    /// <summary>Creates a query over <paramref name="table"/>.</summary>
    public Query(IDictionary<string, object?> ctx, MTable table, string? whereClause, string? trxName)
    {
        this.ctx = ctx;
        this.table = table;
        this.whereClause = whereClause;
        this.trxName = trxName;
    }

    /// <summary>Creates a query over the table named <paramref name="tableName"/>.</summary>
    public Query(IDictionary<string, object?> ctx, string tableName, string? whereClause, string? trxName)
        : this(ctx, MTable.Get(ctx, tableName) ?? throw new ArgumentException("Table Name Not Found - " + tableName), whereClause, trxName)
    {
    }

    /// <summary>Sets the positional parameters of the where clause.</summary>
    public Query SetParameters(params object?[] parameters)
    {
        this.parameters = parameters;
        return this;
    }


    /// <summary>
    /// Sets the query parameters from any sequence (Java <c>setParameters(List&lt;Object&gt;)</c>).
    /// </summary>
    /// <remarks>
    /// This overload is not sugar: without it, a caller that passes a <see cref="List{T}"/> of <c>object?</c> binds to the
    /// <c>params</c> array overload and the whole list becomes a <b>single</b> parameter, which then fails or silently
    /// compares the wrong value. Several ported classes pass lists (for example <c>MAcctSchema.GetClientAcctSchema</c>), so
    /// the sequence overload keeps those call sites correct.
    /// </remarks>
    /// <param name="parameters">the parameters.</param>
    /// <returns>this, for chaining.</returns>
    public Query SetParameters(IEnumerable<object?> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        this.parameters = [.. parameters];
        return this;
    }
    /// <summary>Sets the limit and offset.</summary>
    public Query SetLimit(int limit, int offset)
    {
        this.limit = limit;
        this.offset = offset;
        return this;
    }

    /// <summary>Sets the limit.</summary>
    public Query SetLimit(int limit) => SetLimit(limit, NO_OFFSET);

    /// <summary>Sets the order-by clause.</summary>
    public Query SetOrderBy(string? orderBy)
    {
        this.orderBy = orderBy;
        return this;
    }

    /// <summary>Restricts the query to active records.</summary>
    public Query SetOnlyActiveRecords(bool onlyActiveRecords)
    {
        this.onlyActiveRecords = onlyActiveRecords;
        return this;
    }

    /// <summary>Restricts the query to the client (and system) records.</summary>
    public Query SetClient_ID()
    {
        onlyClientId = true;
        return this;
    }

    /// <summary>Returns all matching records.</summary>
    public List<T> List<T>()
        where T : PO
    {
        var sql = BuildSql();
        var list = new List<T>();

        using var statement = DB.PrepareStatement(sql, BuildParameters(), trxName);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            list.Add(Create<T>(reader));
        }

        return list;
    }

    /// <summary>Returns the first matching record, or <see langword="null"/>.</summary>
    public T? First<T>()
        where T : PO
    {
        var sql = BuildSql();
        using var statement = DB.PrepareStatement(sql, BuildParameters(), trxName);
        using var reader = statement.ExecuteReader();
        return reader.Read() ? Create<T>(reader) : null;
    }

    /// <summary>Returns the number of matching records.</summary>
    public int Count()
    {
        var from = new StringBuilder("SELECT COUNT(*) FROM ").Append(table.GetTableName());
        AppendWhere(from);
        return DB.GetSQLValueEx(trxName, from.ToString(), BuildParameters() ?? []);
    }

    /// <summary>Returns whether any record matches.</summary>
    public bool Exists<T>()
        where T : PO
        => First<T>() is not null;

    /// <summary>Builds the SELECT statement.</summary>
    private string BuildSql()
    {
        var info = POInfo.GetPOInfo(ctx, table.GetID());
        var sql = new StringBuilder(info.BuildSelect());
        AppendWhere(sql);

        if (!string.IsNullOrEmpty(orderBy))
        {
            sql.Append(" ORDER BY ").Append(orderBy);
        }

        if (limit != NO_LIMIT)
        {
            sql.Append(" LIMIT ").Append(limit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        if (offset > 0)
        {
            sql.Append(" OFFSET ").Append(offset.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return sql.ToString();
    }

    /// <summary>Appends the WHERE clause, including the active/client filters.</summary>
    private void AppendWhere(StringBuilder sql)
    {
        var hasWhere = false;
        if (!string.IsNullOrEmpty(whereClause))
        {
            sql.Append(" WHERE (").Append(whereClause).Append(')');
            hasWhere = true;
        }

        var info = POInfo.GetPOInfo(ctx, table.GetID());

        if (onlyActiveRecords && info.GetColumnIndex("IsActive") >= 0)
        {
            sql.Append(hasWhere ? " AND " : " WHERE ").Append("IsActive='Y'");
            hasWhere = true;
        }

        if (onlyClientId)
        {
            sql.Append(hasWhere ? " AND " : " WHERE ").Append("AD_Client_ID IN (0, ?)");
        }
    }

    /// <summary>Builds the parameter list, appending the client ID when requested.</summary>
    private object?[]? BuildParameters()
    {
        if (!onlyClientId)
        {
            return parameters;
        }

        var values = new List<object?>(parameters ?? []);
        values.Add(Env.GetAD_Client_ID(ctx));
        return [.. values];
    }

    /// <summary>Creates a PO from the current reader row using its generated constructor.</summary>
    private T Create<T>(DbDataReader reader)
        where T : PO
    {
        var constructor = typeof(T).GetConstructor(
            BindingFlags.Public | BindingFlags.Instance,
            binder: null,
            [typeof(IDictionary<string, object?>), typeof(DbDataReader), typeof(string)],
            modifiers: null);

        if (constructor is null)
        {
            throw new InvalidOperationException(
                typeof(T).Name + " has no (ctx, DbDataReader, trxName) constructor; generated X_* classes do.");
        }

        return (T)constructor.Invoke([ctx, reader, trxName]);
    }

    /// <summary>Returns the IDs of the matching records (single-key tables only).</summary>
    public List<int> GetIDsAsList()
    {
        var keys = table.GetKeyColumns();
        if (keys.Length != 1)
        {
            throw new Exception("Table " + table + " has 0 or more than 1 key columns");
        }

        var sql = new StringBuilder("SELECT ").Append(keys[0])
            .Append(" FROM ").Append(table.GetTableName());
        AppendWhere(sql);
        if (!string.IsNullOrEmpty(orderBy))
        {
            sql.Append(" ORDER BY ").Append(orderBy);
        }

        var list = new List<int>();
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), BuildParameters(), trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(reader.GetInt32(0));
            }
        }
        catch (Exception ex)
        {
            throw new global::Adempiere.Exceptions.DBException(ex, sql.ToString());
        }

        return list;
    }

    /// <summary>Whether at least one record matches the query (Java's <c>Query.match()</c>).</summary>
    public bool Match() => Count() > 0;
}
