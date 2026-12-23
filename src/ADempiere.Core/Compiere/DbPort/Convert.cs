using System.Data.Common;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model;
using Compiere.Util;
using Adempiere.Exceptions;

namespace Compiere.DbPort;

/// <summary>
/// Base class for converting Oracle-flavoured SQL to another dialect.
/// Port of <c>org.compiere.dbPort.Convert</c>.
/// </summary>
/// <remarks>
/// Deviation: <c>logMigrationScript</c> logs the Oracle statement and any supplied PostgreSQL statement; when the
/// PostgreSQL statement is not supplied it is left unlogged (Java converts it with <c>Convert_PostgreSQL</c> first).
/// MySQL/MariaDB were dropped at the user's request (Java supports them), so Java's third argument - the MySQL
/// statement - and its log branch are absent here. The rest of the class is complete.
/// </remarks>
public abstract class Convert
{
    /// <summary>Regex flags: case-insensitive and dot matches line ends.</summary>
    public const RegexOptions REGEX_FLAGS = RegexOptions.IgnoreCase | RegexOptions.Singleline;

    /// <summary>Statement used.</summary>
    protected DbCommand? m_stmt;

    /// <summary>Last conversion error.</summary>
    protected string? m_conversionError;

    /// <summary>Last execution error.</summary>
    protected Exception? m_exception;

    /// <summary>Verbose messages.</summary>
    protected bool m_verbose = true;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Convert));
    private static StreamWriter? writerOr;
    private static StreamWriter? writerPg;

    /// <summary>Sets verbose output.</summary>
    public void SetVerbose(bool verbose) => m_verbose = verbose;

    /// <summary>Executes the converted statements, stopping at the first error.</summary>
    public bool Execute(string sqlStatements, DbConnection? conn)
    {
        if (conn is null)
        {
            throw new InvalidOperationException("Require connection");
        }

        var sql = ConvertSql(sqlStatements);
        m_exception = null;
        if (m_conversionError is not null || sql is null)
        {
            return false;
        }

        var ok = true;
        var i = 0;
        string? statement = null;
        try
        {
            m_stmt ??= conn.CreateCommand();

            for (i = 0; ok && i < sql.Length; i++)
            {
                statement = sql[i];
                if (statement.Length == 0)
                {
                    if (m_verbose)
                    {
                        Log.Finer("Skipping empty (" + i + ")");
                    }

                    continue;
                }

                if (m_verbose)
                {
                    Log.Info("Executing (" + i + ") <<" + statement + ">>");
                }
                else
                {
                    Log.Info("Executing " + i);
                }

                try
                {
                    m_stmt.CommandText = statement;
                    var no = m_stmt.ExecuteNonQuery();
                    if (m_verbose)
                    {
                        Log.Fine("- ok " + no);
                    }
                }
                catch (DbException ex)
                {
                    // Ignore drop errors.
                    if (!statement.StartsWith("DROP ", StringComparison.Ordinal))
                    {
                        ok = false;
                        m_exception = ex;
                    }

                    if (!m_verbose)
                    {
                        Log.Info("Executing (" + i + ") <<" + statement + ">>");
                    }

                    Log.Info("Error executing " + i + "/" + sql.Length + " = " + ex.Message);
                }
            }
        }
        catch (DbException e)
        {
            m_exception = e;
            if (!m_verbose)
            {
                Log.Info("Executing (" + i + ") <<" + statement + ">>");
            }

            Log.Info("Error executing " + i + "/" + sql.Length + " = " + e.Message);
            return false;
        }

        return ok;
    }

    /// <summary>The last execution exception.</summary>
    public Exception? GetException() => m_exception;

    /// <summary>Whether a conversion or execution error occurred.</summary>
    public bool HasError() => m_exception is not null || m_conversionError is not null;

    /// <summary>Converts all statements and joins them with <c>/</c> separators.</summary>
    public string ConvertAll(string sqlStatements)
    {
        var sql = ConvertSql(sqlStatements);
        var sb = new StringBuilder(sqlStatements.Length + 10);
        foreach (var statement in sql)
        {
            sb.Append(statement).Append("\n/\n");
            if (m_verbose)
            {
                Log.Info("Statement " + statement);
            }
        }

        return sb.ToString();
    }

    /// <summary>Converts the statements.</summary>
    public string[] ConvertSql(string sqlStatements)
    {
        m_conversionError = null;
        if (string.IsNullOrEmpty(sqlStatements))
        {
            m_conversionError = "SQL_Statement is null or has zero length";
            Log.Info(m_conversionError);
            return [];
        }

        return ConvertIt(sqlStatements);
    }

    /// <summary>The last conversion error, or <see langword="null"/>.</summary>
    public string? GetConversionError() => m_conversionError;

    /// <summary>Runs the dialect-specific conversion.</summary>
    protected string[] ConvertIt(string sqlStatements)
    {
        var result = new List<string>();
        result.AddRange(ConvertStatement(sqlStatements)); // May return more than one target statement
        return [.. result];
    }

    /// <summary>Trims a statement and collapses whitespace.</summary>
    protected string CleanUpStatement(string statement)
    {
        var clean = statement.Trim();
        clean = Regex.Replace(clean, "\\s+", " ");
        return clean.Trim();
    }

    /// <summary>Replaces quoted strings with markers and returns the map of markers.</summary>
    protected string ReplaceQuotedStrings(string inputValue, IDictionary<string, string> retVars)
    {
        // Save every value.
        retVars.Clear();

        // First replace double quotes so they are not matched by the regexp.
        var quoteMarkerRandom = GetQuotedKey();
        var quoteMarker = "<--" + quoteMarkerRandom + "-->";
        inputValue = inputValue.Replace("''", quoteMarker, StringComparison.Ordinal);

        var p = new Regex("'[[^']*]*'");
        var retValue = new StringBuilder(inputValue.Length);
        var last = 0;
        foreach (Match m in p.Matches(inputValue))
        {
            quoteMarkerRandom--;
            var key = "<--" + quoteMarkerRandom + "-->";
            var varValue = inputValue[m.Index..(m.Index + m.Length)].Replace(quoteMarker, "''", StringComparison.Ordinal);
            retVars[key] = varValue;

            retValue.Append(inputValue, last, m.Index - last).Append(key);
            last = m.Index + m.Length;
        }

        retValue.Append(inputValue, last, inputValue.Length - last);

        return retValue.ToString().Replace(quoteMarker, "''", StringComparison.Ordinal);
    }

    /// <summary>A random marker base.</summary>
    protected long GetQuotedKey() => Random.Shared.NextInt64(100000000000000000L, 999999999999999999L);

    /// <summary>Restores the quoted strings from the markers.</summary>
    protected string RecoverQuotedStrings(string retValue, IDictionary<string, string> retVars)
    {
        var result = retValue;
        foreach (var (key, value) in retVars)
        {
            result = result.Replace(key, EscapeQuotedString(value), StringComparison.Ordinal);
        }

        return result;
    }

    /// <summary>Hook for database-specific escaping of quoted strings.</summary>
    protected virtual string EscapeQuotedString(string input) => input;

    /// <summary>Applies the conversion map.</summary>
    private string ApplyConvertMap(string sqlStatement)
    {
        // Error checks.
        if (sqlStatement.ToUpperInvariant().Contains("EXCEPTION WHEN", StringComparison.Ordinal))
        {
            var error = "Exception clause needs to be converted: " + sqlStatement;
            Log.Info(error);
            m_conversionError = error;
            return sqlStatement;
        }

        var retValue = sqlStatement;

        var convertMap = GetConvertMap();
        if (convertMap is not null)
        {
            foreach (var (regex, replacement) in convertMap)
            {
                try
                {
                    retValue = Regex.Replace(retValue, regex, replacement, REGEX_FLAGS);
                }
                catch (Exception e)
                {
                    var error = "Error expression: " + regex + " - " + e.Message;
                    Log.Info(error);
                    m_conversionError = error;
                }
            }
        }

        return retValue;
    }

    /// <summary>Cleans up and applies the conversion map.</summary>
    protected string ConvertWithConvertMap(string sqlStatement)
    {
        try
        {
            sqlStatement = ApplyConvertMap(CleanUpStatement(sqlStatement));
        }
        catch (Exception e)
        {
            Log.Warning(e.Message);
            m_exception = e;
        }

        return sqlStatement;
    }

    /// <summary>The conversion map for the dialect, or <see langword="null"/>.</summary>
    protected virtual SortedDictionary<string, string>? GetConvertMap() => null;

    /// <summary>Converts a single statement (dialect-specific).</summary>
    protected abstract List<string> ConvertStatement(string sqlStatement);

    /// <summary>Whether the database supports the native Oracle dialect.</summary>
    public abstract bool IsOracle();

    /// <summary>Logs a migration script when the system property is enabled.</summary>
    public static void LogMigrationScript(string? oraStatement, string? pgStatement)
    {
        var logMigrationScript = Ini.IsPropertyBool(Ini.P_LOGMIGRATIONSCRIPT);
        if (!logMigrationScript || oraStatement is null)
        {
            return;
        }

        if (DontLog(oraStatement))
        {
            return;
        }

        try
        {
            writerOr ??= new StreamWriter(File.Create(Path.Combine(Path.GetTempPath(),
                "migration_script_" + Guid.NewGuid().ToString("N") + "_oracle.sql")), new UTF8Encoding(false));
            WriteLogMigrationScript(writerOr, oraStatement);
        }
        catch (IOException e)
        {
            Log.Warning(e.Message);
        }

        // NOTE: when pgStatement is null, Java converts it with Convert_PostgreSQL; the port only logs a supplied one.
        if (pgStatement is not null)
        {
            try
            {
                writerPg ??= new StreamWriter(File.Create(Path.Combine(Path.GetTempPath(),
                    "migration_script_" + Guid.NewGuid().ToString("N") + "_postgresql.sql")), new UTF8Encoding(false));
                WriteLogMigrationScript(writerPg, pgStatement);
            }
            catch (IOException e)
            {
                Log.Warning(e.Message);
            }
        }
    }

    /// <summary>Whether the statement should not be logged.</summary>
    private static bool DontLog(string statement)
    {
        string[] exceptionTables =
        [
            "AD_ACCESSLOG", "AD_ALERTPROCESSORLOG", "AD_CHANGELOG", "AD_ISSUE", "AD_LDAPPROCESSORLOG",
            "AD_PACKAGE_IMP", "AD_PACKAGE_IMP_BACKUP", "AD_PACKAGE_IMP_DETAIL", "AD_PACKAGE_IMP_INST",
            "AD_PACKAGE_IMP_PROC", "AD_PINSTANCE", "AD_PINSTANCE_LOG", "AD_PINSTANCE_PARA",
            "AD_REPLICATION_LOG", "AD_SCHEDULERLOG", "AD_SESSION", "AD_WORKFLOWPROCESSORLOG",
            "CM_WEBACCESSLOG", "C_ACCTPROCESSORLOG", "K_INDEXLOG", "R_REQUESTPROCESSORLOG",
            "T_AGING", "T_ALTER_COLUMN", "T_DISTRIBUTIONRUNDETAIL", "T_INVENTORYVALUE", "T_INVOICEGL",
            "T_REPLENISH", "T_REPORT", "T_REPORTSTATEMENT", "T_SELECTION", "T_SELECTION2", "T_SPOOL",
            "T_TRANSACTION", "T_TRIALBALANCE",
            // Do not log *Access records.
            "AD_PROCESS_ACCESS", "AD_WINDOW_ACCESS", "AD_WORKFLOW_ACCESS", "AD_FORM_ACCESS",
            "AD_MIGRATION", "AD_MIGRATIONSTEP", "AD_MIGRATIONDATA", "AD_RECENTITEM"
        ];

        var uppStmt = statement.ToUpperInvariant().Trim();

        // Don't log selects.
        if (uppStmt.StartsWith("SELECT ", StringComparison.Ordinal))
        {
            return true;
        }

        // Don't log update to statistic process.
        if (uppStmt.StartsWith("UPDATE AD_PROCESS SET STATISTIC_", StringComparison.Ordinal))
        {
            return true;
        }

        // Don't log DELETE FROM Some_Table WHERE AD_Table_ID=? AND Record_ID=?
        if (uppStmt.StartsWith("DELETE FROM ", StringComparison.Ordinal)
            && uppStmt.EndsWith(" WHERE AD_TABLE_ID=? AND RECORD_ID=?", StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var table in exceptionTables)
        {
            if (uppStmt.StartsWith("INSERT INTO " + table + " ", StringComparison.Ordinal)
                || uppStmt.StartsWith("DELETE FROM " + table + " ", StringComparison.Ordinal)
                || uppStmt.StartsWith("DELETE " + table + " ", StringComparison.Ordinal)
                || uppStmt.StartsWith("UPDATE " + table + " ", StringComparison.Ordinal)
                || uppStmt.StartsWith("INSERT INTO " + table + "(", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes a statement to a migration log.</summary>
    private static void WriteLogMigrationScript(StreamWriter writer, string statement)
    {
        var comment = MSysConfig.GetValue("DICTIONARY_ID_COMMENTS");
        var dateTimeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

        writer.Write("-- ");
        writer.Write(dateTimeText);
        writer.Write('\n');
        // Log the SysConfig comment.
        writer.Write("-- ");
        writer.Write(comment);
        writer.Write('\n');
        // Log the statement.
        writer.Write(statement);
        // Close the statement.
        writer.Write("\n;\n\n");
        writer.Flush();
    }
}
