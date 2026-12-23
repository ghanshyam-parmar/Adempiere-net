using System.Text;
using System.Text.RegularExpressions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Parses the FROM clauses of a (possibly nested) SELECT statement and extracts the referenced tables.
/// Port of <c>org.compiere.model.AccessSqlParser</c>.
/// </summary>
public class AccessSqlParser
{
    private const string From = " FROM ";
    private const int FromLength = 6;
    private const string Where = " WHERE ";
    private const string On = " ON ";

    private readonly CLogger log = CLogger.GetCLogger(typeof(AccessSqlParser));

    private string? m_sqlOriginal;
    private string[]? m_sql;
    private readonly List<TableInfo[]> m_tableInfo = [];

    /// <summary>Creates a parser; set the SQL and parse manually.</summary>
    public AccessSqlParser()
    {
    }

    /// <summary>Creates a parser and parses <paramref name="sql"/>.</summary>
    public AccessSqlParser(string sql)
    {
        SetSql(sql);
    }

    /// <summary>Sets and parses the SQL.</summary>
    public void SetSql(string? sql)
    {
        if (sql is null)
        {
            throw new ArgumentException("No SQL");
        }

        m_sqlOriginal = sql;
        if (m_sqlOriginal.Contains("\nFROM ", StringComparison.Ordinal))
        {
            m_sqlOriginal = m_sqlOriginal.Replace("\nFROM ", From, StringComparison.Ordinal);
        }

        if (m_sqlOriginal.Contains("\nWHERE ", StringComparison.Ordinal))
        {
            m_sqlOriginal = m_sqlOriginal.Replace("\nWHERE ", Where, StringComparison.Ordinal);
        }

        Parse();
    }

    /// <summary>The (original) SQL.</summary>
    public string? GetSql() => m_sqlOriginal;

    /// <summary>Parses the original SQL.</summary>
    public bool Parse()
    {
        if (string.IsNullOrEmpty(m_sqlOriginal))
        {
            throw new ArgumentException("No SQL");
        }

        GetSelectStatements();

        // Analyse each select.
        for (var i = 0; i < m_sql!.Length; i++)
        {
            var info = GetTableInfoForSql(m_sql[i].Trim());
            m_tableInfo.Add(info);
        }

        if (CLogMgt.IsLevelFinest())
        {
            log.Fine(ToString());
        }

        return m_tableInfo.Count > 0;
    }

    /// <summary>Splits the original SQL into its (sub-)select statements.</summary>
    private void GetSelectStatements()
    {
        string[] sqlIn = [m_sqlOriginal!];
        string[] sqlOut;

        try
        {
            sqlOut = GetSubSql(sqlIn);
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, m_sqlOriginal ?? "", ex);
            throw new ArgumentException(m_sqlOriginal);
        }

        // A sub-query was found.
        var rounds = 0;
        while (sqlIn.Length != sqlOut.Length)
        {
            if (++rounds > 40)
            {
                // Guard: the rewrite must converge; a statement that keeps changing length is refused instead of looping.
                throw new ArgumentException("SQL rewrite did not converge (" + sqlIn.Length + " <-> " + sqlOut.Length + "): " + m_sqlOriginal);
            }

            sqlIn = sqlOut;
            try
            {
                sqlOut = GetSubSql(sqlIn);
            }
            catch (Exception ex)
            {
                log.Log(LogLevel.Severe, m_sqlOriginal ?? "", ex);
                throw new ArgumentException(sqlOut.Length + ": " + m_sqlOriginal);
            }
        }

        m_sql = sqlOut;
    }

    /// <summary>Extracts one level of sub-selects from the given statements.</summary>
    private string[] GetSubSql(string[] sqlIn)
    {
        var list = new List<string>();
        var pattern = new Regex(@"\(\s*SELECT", RegexOptions.IgnoreCase);

        foreach (var input in sqlIn)
        {
            var sql = input;
            //	Java searches with `matcher.find(7)` — the offset matters: a statement that *starts* with "(" (an already
            //	extracted sub-select) must not be matched again, otherwise every round re-adds a copy of it and the
            //	flattening loop never converges.
            var startAt = Math.Min(7, sql.Length);
            var matcher = pattern.Match(sql, startAt);
            while (matcher.Success)
            {
                var index = matcher.Index;
                var endIndex = index + 1;
                var parenthesisLevel = 0;

                // Search for the end of the SQL (Java: `while (endIndex++ < sql.length())` with the char read after the
                // increment; the port must allow the last character to be inspected, otherwise a sub-select that ends at
                // the very end of the statement is never closed and the rewrite below loops forever).
                while (endIndex++ < sql.Length)
                {
                    if (endIndex >= sql.Length)
                    {
                        break;
                    }

                    var c = sql[endIndex];
                    if (c == ')')
                    {
                        if (parenthesisLevel == 0)
                        {
                            break;
                        }

                        parenthesisLevel--;
                    }
                    else if (c == '(')
                    {
                        parenthesisLevel++;
                    }
                }

                // Guard: an unbalanced sub-select would otherwise keep re-writing the same statement.
                if (endIndex > sql.Length)
                {
                    log.Log(LogLevel.Severe, "Unbalanced sub-select - " + sql);
                    break;
                }

                var subSql = sql[index..(endIndex + 1)];
                list.Add(subSql);

                // Remove inner SQL (##).
                sql = sql[..(index + 1)] + "##" + sql[endIndex..];
                matcher = pattern.Match(sql, Math.Min(7, sql.Length));

                // Guard: a pathological statement cannot produce an unbounded number of rewrites.
                if (list.Count > 500)
                {
                    log.Log(LogLevel.Severe, "Too many sub-selects - " + m_sqlOriginal);
                    break;
                }
            }

            list.Add(sql); // Last SQL
        }

        return [.. list];
    }

    /// <summary>Extracts the tables of one SQL statement.</summary>
    private TableInfo[] GetTableInfoForSql(string sql)
    {
        var list = new List<TableInfo>();

        // Remove ().
        if (sql.StartsWith('(') && sql.EndsWith(')'))
        {
            sql = sql[1..^1];
        }

        var fromIndex = sql.IndexOf(From, StringComparison.Ordinal);
        if (fromIndex != sql.LastIndexOf(From, StringComparison.Ordinal))
        {
            log.Log(LogLevel.Warning, "More than one FROM clause - " + sql);
        }

        while (fromIndex != -1)
        {
            var from = sql[(fromIndex + FromLength)..];
            var index = from.LastIndexOf(Where, StringComparison.Ordinal);
            if (index != -1)
            {
                from = from[..index];
            }

            from = Regex.Replace(from, @"[\r\n\t ]+AS[\r\n\t ]+", " ");
            from = Regex.Replace(from, @"[\r\n\t ]+as[\r\n\t ]+", " ");
            from = Regex.Replace(from, @"[\r\n\t ]+INNER[\r\n\t ]+JOIN[\r\n\t ]+", ", ");
            from = Regex.Replace(from, @"[\r\n\t ]+LEFT[\r\n\t ]+OUTER[\r\n\t ]+JOIN[\r\n\t ]+", ", ");
            from = Regex.Replace(from, @"[\r\n\t ]+RIGHT[\r\n\t ]+OUTER[\r\n\t ]+JOIN[\r\n\t ]+", ", ");
            from = Regex.Replace(from, @"[\r\n\t ]+FULL[\r\n\t ]+JOIN[\r\n\t ]+", ", ");
            from = Regex.Replace(from, @"[\r\n\t ]+[Oo][Nn][\r\n\t ]+", On);

            // Remove ON clause.
            index = from.IndexOf(On, StringComparison.Ordinal);
            while (index != -1)
            {
                // ADEMPIERE-70: the FROM clause can have subordinate queries in the form (##).
                // Assume the ON clause has multiple nested clauses like (a OR (b AND c)).
                var indexNextOn = from.IndexOf(On, index + 4, StringComparison.Ordinal);
                var indexClose = indexNextOn != -1
                    ? from.LastIndexOf(')', indexNextOn)
                    : from.LastIndexOf(')', from.Length - 1);

                if (indexClose != -1)
                {
                    if (index > indexClose)
                    {
                        throw new InvalidOperationException(
                            "Could not remove (index=" + index + " > indexClose=" + indexClose + ") - " + from);
                    }

                    from = from[..index] + from[(indexClose + 1)..];
                }
                else
                {
                    log.Log(LogLevel.Severe, "Could not remove ON " + from);
                    break;
                }

                index = from.IndexOf(On, StringComparison.Ordinal);
            }

            foreach (var tableString in from.Split(','))
            {
                var table = tableString.Trim();
                TableInfo tableInfo;
                var parts = table.Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 1)
                {
                    tableInfo = new TableInfo(parts[0], parts[1]);
                }
                else
                {
                    tableInfo = new TableInfo(table);
                }

                list.Add(tableInfo);
            }

            sql = sql[..fromIndex];
            fromIndex = sql.LastIndexOf(From, StringComparison.Ordinal);
        }

        return [.. list];
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("AccessSqlParser[");
        if (m_tableInfo.Count == 0)
        {
            sb.Append(m_sqlOriginal);
        }
        else
        {
            for (var i = 0; i < m_tableInfo.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append('|');
                }

                var info = m_tableInfo[i];
                for (var ii = 0; ii < info.Length; ii++)
                {
                    if (ii > 0)
                    {
                        sb.Append(',');
                    }

                    sb.Append(info[ii]);
                }
            }
        }

        sb.Append('|').Append(GetMainSqlIndex());
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>The table info of a statement index.</summary>
    public TableInfo[]? GetTableInfo(int index)
        => index < 0 || index >= m_tableInfo.Count ? null : m_tableInfo[index];

    /// <summary>The SQL of a statement index.</summary>
    public string? GetSqlStatement(int index)
        => m_sql is null || index < 0 || index >= m_sql.Length ? null : m_sql[index];

    /// <summary>The number of SQL statements.</summary>
    public int GetNoSqlStatments() => m_sql?.Length ?? 0;

    /// <summary>The index of the main statement, or -1.</summary>
    public int GetMainSqlIndex()
    {
        if (m_sql is null)
        {
            return -1;
        }

        if (m_sql.Length == 1)
        {
            return 0;
        }

        for (var i = m_sql.Length - 1; i >= 0; i--)
        {
            if (m_sql[i].Length > 0 && m_sql[i][0] != '(')
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The main SQL statement.</summary>
    public string? GetMainSql()
    {
        if (m_sql is null)
        {
            return m_sqlOriginal;
        }

        if (m_sql.Length == 1)
        {
            return m_sql[0];
        }

        for (var i = m_sql.Length - 1; i >= 0; i--)
        {
            if (m_sql[i].Length > 0 && m_sql[i][0] != '(')
            {
                return m_sql[i];
            }
        }

        return "";
    }

    /// <summary>Table name and optional synonym.</summary>
    public class TableInfo
    {
        private readonly string m_tableName;
        private readonly string? m_synonym;

        /// <summary>Creates a table info with a synonym.</summary>
        public TableInfo(string tableName, string? synonym)
        {
            m_tableName = tableName;
            m_synonym = synonym;
        }

        /// <summary>Creates a table info without a synonym.</summary>
        public TableInfo(string tableName)
            : this(tableName, null)
        {
        }

        /// <summary>The synonym, or <c>""</c>.</summary>
        public string GetSynonym() => m_synonym ?? "";

        /// <summary>The table name.</summary>
        public string GetTableName() => m_tableName;

        /// <inheritdoc />
        public override string ToString()
            => GetSynonym().Length > 0 ? m_tableName + "=" + m_synonym : m_tableName;
    }
}
