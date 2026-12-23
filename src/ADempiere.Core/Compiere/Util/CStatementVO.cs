namespace Compiere.Util;

/// <summary>
/// Value object describing a prepared statement (result-set type/concurrency, SQL, transaction).
/// Port of <c>org.compiere.util.CStatementVO</c>.
/// </summary>
public class CStatementVO
{
    private int m_resultSetType;
    private int m_resultSetConcurrency;
    private string? m_sql;
    private string? m_trxName;

    /// <summary>Creates a statement VO.</summary>
    public CStatementVO(int resultSetType, int resultSetConcurrency)
    {
        SetResultSetType(resultSetType);
        SetResultSetConcurrency(resultSetConcurrency);
    }

    /// <summary>Creates a statement VO with SQL.</summary>
    public CStatementVO(int resultSetType, int resultSetConcurrency, string? sql)
        : this(resultSetType, resultSetConcurrency)
    {
        SetSql(sql);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("CStatementVO[");
        sb.Append("SQL=" + GetSql());
        if (m_trxName is not null)
        {
            sb.Append(" TrxName=" + m_trxName);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>The SQL.</summary>
    public string? GetSql() => m_sql;

    /// <summary>Sets the SQL.</summary>
    public void SetSql(string? sql) => m_sql = sql;

    /// <summary>The result-set concurrency.</summary>
    public int GetResultSetConcurrency() => m_resultSetConcurrency;

    /// <summary>The result-set type.</summary>
    public int GetResultSetType() => m_resultSetType;

    /// <summary>Sets the result-set type.</summary>
    public void SetResultSetType(int resultSetType) => m_resultSetType = resultSetType;

    /// <summary>Sets the result-set concurrency.</summary>
    public void SetResultSetConcurrency(int resultSetConcurrency) => m_resultSetConcurrency = resultSetConcurrency;

    /// <summary>The transaction name.</summary>
    public string? GetTrxName() => m_trxName;

    /// <summary>Sets the transaction name.</summary>
    public void SetTrxName(string? trxName) => m_trxName = trxName;
}
