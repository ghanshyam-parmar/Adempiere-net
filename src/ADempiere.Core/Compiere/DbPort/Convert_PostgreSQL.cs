using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.DbPort;

/// <summary>
/// Converts Oracle SQL to PostgreSQL dialect.
/// Port of <c>org.compiere.dbPort.Convert_PostgreSQL</c>.
/// </summary>
/// <remarks>
/// <c>DB_PostgreSQL.NATIVE_MARKER</c> is defined here as a literal until <c>DB_PostgreSQL</c> itself is ported
/// (its value is <c>"NATIVE_" + Database.DB_POSTGRESQL + "_KEYWORK"</c>).
/// </remarks>
public class Convert_PostgreSQL : Convert_SQL92
{
    /// <summary>Marker for native PostgreSQL keywords added by <c>DB_PostgreSQL</c>.</summary>
    public const string NATIVE_MARKER = "NATIVE_PostgreSQL_KEYWORK";

    private readonly SortedDictionary<string, string> m_map;
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Convert_PostgreSQL));

    /// <summary>Creates the converter with the PostgreSQL map.</summary>
    public Convert_PostgreSQL()
    {
        m_map = ConvertMap_PostgreSQL.GetConvertMap();
    }

    /// <inheritdoc />
    public override bool IsOracle() => false;

    /// <inheritdoc />
    protected override SortedDictionary<string, string>? GetConvertMap() => m_map;

    /// <inheritdoc />
    protected override List<string> ConvertStatement(string sqlStatement)
    {
        var result = new List<string>();
        var retVars = new Dictionary<string, string>();

        // Validate the Next ID function and use a native sequence when that functionality is active.
        var foundNextFunction = sqlStatement.ToUpperInvariant().IndexOf("NEXTIDFUNC(", StringComparison.Ordinal);
        if (foundNextFunction <= 0)
        {
            foundNextFunction = sqlStatement.ToUpperInvariant().IndexOf("NEXTID(", StringComparison.Ordinal);
        }

        if (foundNextFunction > 0)
        {
            var systemNativeSequence = MSysConfig.GetValue("SYSTEM_NATIVE_SEQUENCE", "N") == "Y";
            var adempiereSys = Ini.IsPropertyBool(Ini.P_ADEMPIERESYS);

            if (systemNativeSequence && !adempiereSys)
            {
                var functionBefore = sqlStatement[..foundNextFunction];
                var functionStart = sqlStatement[foundNextFunction..];
                var functionAfter = functionStart[(functionStart.IndexOf(')') + 1)..];
                var sequence = functionStart[(functionStart.IndexOf('(') + 1)..functionStart.IndexOf(',')];
                var separator = functionStart.IndexOf('\'') + 1;
                var next = functionStart[separator..];
                var system = next[..next.IndexOf('\'')];
                if (system == "N")
                {
                    var seqName = DB.GetSQLValueStringEx(null,
                        "SELECT Name FROM AD_Sequence WHERE AD_Sequence_ID=" + sequence);
                    sqlStatement = functionBefore + " nextval('" + seqName + "_seq') " + functionAfter;
                }
            }
        }

        var statement = ReplaceQuotedStrings(sqlStatement, retVars);
        statement = ConvertWithConvertMap(statement);
        statement = statement.Replace(NATIVE_MARKER, "", StringComparison.Ordinal);

        var cmpString = statement.ToUpperInvariant();
        var isCreate = cmpString.StartsWith("CREATE ", StringComparison.Ordinal);

        // Process.
        if (isCreate && cmpString.Contains(" FUNCTION ", StringComparison.Ordinal))
        {
            // Pass-through.
        }
        else if (isCreate && cmpString.Contains(" TRIGGER ", StringComparison.Ordinal))
        {
            // Pass-through.
        }
        else if (isCreate && cmpString.Contains(" PROCEDURE ", StringComparison.Ordinal))
        {
            // Pass-through.
        }
        else if (isCreate && cmpString.Contains(" VIEW ", StringComparison.Ordinal))
        {
            // Pass-through.
        }
        else if (cmpString.Contains("ALTER TABLE", StringComparison.Ordinal))
        {
            statement = RecoverQuotedStrings(statement, retVars);
            retVars.Clear();
            statement = ConvertDdl(ConvertComplexStatement(statement));
        }
        else if (cmpString.Contains("ROWNUM", StringComparison.Ordinal))
        {
            statement = RecoverQuotedStrings(statement, retVars);
            retVars.Clear();
            statement = ConvertComplexStatement(ConvertAlias(ConvertRowNum(ConvertRowNum(statement))));
        }
        else if (cmpString.Contains("DELETE ", StringComparison.Ordinal)
                 && !cmpString.Contains("DELETE FROM", StringComparison.Ordinal))
        {
            statement = ConvertDelete(statement);
            statement = ConvertComplexStatement(ConvertAlias(statement));
        }
        else if (cmpString.Contains("DELETE FROM", StringComparison.Ordinal))
        {
            statement = ConvertComplexStatement(ConvertAlias(statement));
        }
        else if (cmpString.Contains("UPDATE ", StringComparison.Ordinal))
        {
            statement = ConvertComplexStatement(ConvertUpdate(ConvertAlias(statement)));
        }
        else
        {
            statement = ConvertComplexStatement(ConvertAlias(statement));
        }

        if (retVars.Count > 0)
        {
            statement = RecoverQuotedStrings(statement, retVars);
            // Recovering the quoted strings adds "limit" on column names and reserved words on pagination.
            if (cmpString.Contains("LIMIT", StringComparison.Ordinal))
            {
                statement = ConvertLimit(statement);
            }
        }

        result.Add(statement);
        return result;
    }

    /// <inheritdoc />
    protected override string EscapeQuotedString(string input)
    {
        var output = new StringBuilder();
        var escape = false;
        foreach (var c in input)
        {
            output.Append(c);
            if (c == '\\')
            {
                escape = true;
                output.Append(c);
            }
        }

        return escape ? "E" + output : output.ToString();
    }

    /// <summary>Converts DECODE and outer joins, then casts.</summary>
    protected string ConvertComplexStatement(string sqlStatement)
    {
        var retValue = sqlStatement;

        // Convert all decode parts.
        var found = retValue.ToUpperInvariant().IndexOf("DECODE", StringComparison.Ordinal);
        var fromIndex = 0;
        while (found != -1)
        {
            retValue = ConvertDecode(retValue, fromIndex);
            fromIndex = found + 6;
            found = retValue.ToUpperInvariant().IndexOf("DECODE", fromIndex, StringComparison.Ordinal);
        }

        // Outer join handling.
        var index = retValue.ToUpperInvariant().IndexOf("SELECT ", StringComparison.Ordinal);
        if (index != -1 && retValue.IndexOf("(+)", index, StringComparison.Ordinal) != -1)
        {
            retValue = ConvertOuterJoin(retValue);
        }

        // Convert datatypes from CAST(.. as datatype).
        return ConvertCast(retValue);
    }

    /// <summary>Converts <c>CAST(x AS TYPE(len))</c> data types.</summary>
    private string ConvertCast(string sqlStatement)
    {
        const string patternString = "'([^']|(''))*'";
        const string patternDataType = "([\\w]+)(\\(\\d+\\))?";
        const string pattern = "\\bCAST\\b[\\s]*\\([\\s]*"
                               + "((" + patternString + ")|([^\\s]+))"
                               + "[\\s]*AS[\\s]*"
                               + "(" + patternDataType + ")"
                               + "\\s*\\)";

        const int gidxArg1 = 1;
        const int gidxArg2 = 7; // Datatype without length.

        return Regex.Replace(sqlStatement, pattern, match =>
        {
            var arg1 = match.Groups[gidxArg1].Value;
            var arg2 = match.Groups[gidxArg2].Value;
            var dataType = m_map.GetValueOrDefault("\\b" + arg2.ToUpperInvariant() + "\\b") ?? arg2;
            return "cast(" + arg1 + " as " + dataType + ")";
        }, RegexOptions.IgnoreCase);
    }

    /// <summary>Converts <c>ROWNUM</c> restrictions to <c>LIMIT</c>/<c>OFFSET</c>.</summary>
    private string ConvertRowNum(string sqlStatement)
    {
        sqlStatement = Regex.Replace(sqlStatement, "rownum", "ROWNUM", REGEX_FLAGS);

        string? retValue = null;

        // Find sub-selects (SELECT ... FROM ... WHERE ...).
        var select = sqlStatement;
        var convert = "";
        while (true)
        {
            var sStart = select.IndexOf("(SELECT", StringComparison.Ordinal);
            if (sStart == -1)
            {
                break;
            }

            convert += select[..sStart];
            var open = -1;
            var sEnd = 0;
            for (var i = sStart; i < select.Length; i++)
            {
                var c = select[i];
                if (c == '(')
                {
                    open++;
                }

                if (c == ')')
                {
                    open--;
                }

                if (open == -1)
                {
                    sEnd = i + 1;
                    break;
                }
            }

            if (sEnd == 0)
            {
                break;
            }

            var subselect = select[sStart..sEnd];
            convert = ApplyRowNumRules(convert, subselect, true);
            select = select[sEnd..];
            retValue = select;
        }

        retValue ??= sqlStatement;

        // Apply the same rules to the remaining statement.
        return ApplyRowNumRules(convert, retValue, false);
    }

    /// <summary>Applies the first matching ROWNUM rule and returns the rewritten text.</summary>
    private static string ApplyRowNumRules(string prefix, string clause, bool closedSubQuery)
    {
        string? Apply(string pattern, string removeWith, string replacement)
        {
            var match = Regex.Match(clause, pattern, REGEX_FLAGS);
            if (!match.Success)
            {
                return null;
            }

            var without = Regex.Replace(clause, pattern, removeWith, REGEX_FLAGS);
            var combined = prefix + without;
            // Java drops the last character before appending the converted clause.
            var trimmed = combined.Length > 0 ? combined[..^1] : combined;
            var converted = Regex.Replace(match.Value, pattern, replacement, REGEX_FLAGS);
            return trimmed + converted + (closedSubQuery ? ")" : "");
        }

        return Apply("(?i)AND ROWNUM\\s?<?=\\s?(\\d+)\\s*", "", " LIMIT $1")
               ?? Apply("(?i)WHERE ROWNUM\\s?<?=\\s?(\\d+)\\sAND", "WHERE", " LIMIT $1")
               ?? Apply("(?i)WHERE ROWNUM\\s?<?=\\s?(\\d+)\\s*", "", " LIMIT $1")
               ?? Apply("(?i)AND ROWNUM\\s?>?=\\s?(\\d+)", "", " OFFSET $1")
               ?? Apply("(?i)WHERE ROWNUM\\s?>?=\\s?(\\d+)\\sAND", "WHERE", " OFFSET $1")
               ?? Apply("(?i)WHERE ROWNUM\\s?>?=\\s?(\\d+)\\s*", "", " OFFSET $1")
               ?? prefix + clause;
    }

    /// <summary>Converts a quoted <c>"limit" n</c> back to <c>LIMIT n</c>.</summary>
    private static string ConvertLimit(string sqlStatement)
    {
        const string limitPattern = "\"limit\"\\s+(\\d+)";
        const string limitReplace = "LIMIT $1";
        return Regex.IsMatch(sqlStatement, limitPattern, REGEX_FLAGS)
            ? Regex.Replace(sqlStatement, limitPattern, limitReplace, REGEX_FLAGS)
            : sqlStatement;
    }

    /// <summary>
    /// Converts <c>UPDATE table alias SET (…) = (SELECT …) WHERE …</c> into the PostgreSQL form.
    /// </summary>
    private string ConvertUpdate(string sqlStatement)
    {
        string? targetTable = null;
        string? targetAlias = null;

        var sqlUpper = sqlStatement.ToUpperInvariant();
        var token = new StringBuilder();
        string? previousToken = null;
        var charIndex = 0;
        var sqlLength = sqlUpper.Length;
        var cnt = 0;
        var isUpdate = false;

        // Get the target table and alias.
        while (charIndex < sqlLength)
        {
            var c = sqlStatement[charIndex];
            if (char.IsWhiteSpace(c))
            {
                if (token.Length > 0)
                {
                    cnt++;
                    if (cnt == 1)
                    {
                        isUpdate = string.Equals(token.ToString(), "UPDATE", StringComparison.OrdinalIgnoreCase);
                    }
                    else if (cnt == 2)
                    {
                        targetTable = token.ToString();
                    }
                    else if (cnt == 3)
                    {
                        targetAlias = token.ToString().Trim();
                        if (string.Equals(targetAlias, "SET", StringComparison.OrdinalIgnoreCase)) // No alias
                        {
                            targetAlias = targetTable;
                        }
                    }

                    previousToken = token.ToString();
                    token = new StringBuilder();
                }
            }
            else
            {
                if (string.Equals(previousToken, "SET", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                token.Append(c);
            }

            charIndex++;
        }

        if (!isUpdate || targetTable is null || charIndex >= sqlLength || sqlUpper[charIndex] != '(')
        {
            return sqlStatement;
        }

        var updateFieldsBegin = charIndex;
        string? updateFields = null;
        var select = "";

        // Get the sub-query.
        string? beforePreviousToken = null;
        previousToken = null;
        token = new StringBuilder();
        while (charIndex < sqlLength)
        {
            var c = sqlUpper[charIndex];
            if (char.IsWhiteSpace(c))
            {
                if (token.Length > 0)
                {
                    var currentToken = token.ToString();
                    if (currentToken.StartsWith('('))
                    {
                        if ((beforePreviousToken == ")"
                             || (beforePreviousToken is not null && beforePreviousToken.EndsWith(')')))
                            && previousToken == "=")
                        {
                            select = sqlStatement[(charIndex - currentToken.Length)..];
                            updateFields = sqlStatement[updateFieldsBegin..charIndex];
                            updateFields = updateFields[..updateFields.LastIndexOf(')')];
                            break;
                        }

                        if (previousToken == ")=")
                        {
                            select = sqlStatement[(charIndex - currentToken.Length)..];
                            updateFields = sqlStatement[updateFieldsBegin..charIndex];
                            updateFields = updateFields[..updateFields.LastIndexOf(')')];
                            break;
                        }

                        if (previousToken is not null && previousToken.EndsWith(")=", StringComparison.Ordinal))
                        {
                            select = sqlStatement[(charIndex - currentToken.Length)..];
                            updateFields = sqlStatement[updateFieldsBegin..charIndex];
                            updateFields = updateFields[..updateFields.LastIndexOf(')')];
                            break;
                        }
                    }

                    if (currentToken == ")=(")
                    {
                        select = sqlStatement[(charIndex - 1)..];
                        updateFields = sqlStatement[updateFieldsBegin..charIndex];
                        updateFields = updateFields[..updateFields.LastIndexOf(')')];
                        break;
                    }

                    if (currentToken.EndsWith(")=(SELECT", StringComparison.Ordinal))
                    {
                        select = sqlStatement[(charIndex - 7)..];
                        updateFields = sqlStatement[updateFieldsBegin..charIndex];
                        updateFields = updateFields[..updateFields.LastIndexOf(')')];
                        break;
                    }

                    if (currentToken == "=(" || currentToken.StartsWith("=(", StringComparison.Ordinal))
                    {
                        if (previousToken == ")" || (previousToken is not null && previousToken.EndsWith(')')))
                        {
                            select = sqlStatement[(charIndex - currentToken.Length)..];
                            updateFields = sqlStatement[updateFieldsBegin..charIndex];
                            updateFields = updateFields[..updateFields.LastIndexOf(')')];
                            break;
                        }
                    }

                    beforePreviousToken = previousToken;
                    previousToken = token.ToString();
                    token = new StringBuilder();
                }
            }
            else
            {
                token.Append(c);
            }

            charIndex++;
        }

        if (updateFields is null)
        {
            return sqlStatement;
        }

        if (updateFields.StartsWith('('))
        {
            updateFields = updateFields[1..];
        }

        var subQueryStart = select.IndexOf('(');
        if (subQueryStart == -1)
        {
            return sqlStatement;
        }

        var subQueryEnd = 0;
        var open = -1;
        for (var i = subQueryStart; i < select.Length; i++)
        {
            var c = select[i];
            if (c == '(')
            {
                open++;
            }

            if (c == ')')
            {
                open--;
            }

            if (open == -1)
            {
                subQueryEnd = i + 1;
                break;
            }
        }

        var mainWhere = "";
        var otherUpdateFields = "";

        // Get the update WHERE clause.
        token = new StringBuilder();
        for (var i = subQueryEnd; i < select.Length; i++)
        {
            var c = select[i];
            if (char.IsWhiteSpace(c))
            {
                if (token.Length > 0)
                {
                    if (string.Equals(token.ToString(), "WHERE", StringComparison.OrdinalIgnoreCase))
                    {
                        otherUpdateFields = select[subQueryEnd..(i - 5)].Trim();
                        mainWhere = select[(i + 1)..];
                        break;
                    }

                    token = new StringBuilder();
                }
            }
            else
            {
                token.Append(c);
            }
        }

        var subQuery = select[subQueryStart..subQueryEnd];

        // Get the join table and alias.
        string? joinTable = null;
        string? joinAlias = null;
        string? subWhere = null;
        token = new StringBuilder();
        previousToken = null;
        var joinFieldsBegin = 0;
        string? joinFields = null;
        string? joinFromClause = null;
        var joinFromClauseStart = 0;
        open = -1;
        for (var i = 0; i < subQuery.Length; i++)
        {
            var c = subQuery[i];
            if (char.IsWhiteSpace(c))
            {
                if (token.Length > 0 && open < 0)
                {
                    if (string.Equals(previousToken, "FROM", StringComparison.OrdinalIgnoreCase))
                    {
                        joinTable = token.ToString();
                    }

                    if (string.Equals(token.ToString(), "WHERE", StringComparison.OrdinalIgnoreCase))
                    {
                        subWhere = subQuery[(i + 1)..(subQuery.Length - 1)];
                        joinFromClause = subQuery[joinFromClauseStart..(i - 5)].Trim();
                        break;
                    }

                    if (string.Equals(token.ToString(), "FROM", StringComparison.OrdinalIgnoreCase))
                    {
                        joinFields = subQuery[joinFieldsBegin..(i - 4)];
                        joinFromClauseStart = i;
                    }

                    if (previousToken is not null && previousToken == joinTable)
                    {
                        joinAlias = token.ToString();
                    }

                    previousToken = token.ToString();
                    token = new StringBuilder();
                }
            }
            else
            {
                if (joinFieldsBegin == 0)
                {
                    if (token.Length == 0
                        && (string.Equals(previousToken, "SELECT", StringComparison.OrdinalIgnoreCase)
                            || (previousToken is not null
                                && previousToken.ToUpperInvariant().EndsWith("SELECT", StringComparison.Ordinal))))
                    {
                        joinFieldsBegin = i;
                    }
                }
                else if (c == '(')
                {
                    open++;
                }
                else if (c == ')')
                {
                    open--;
                }

                token.Append(c);
            }
        }

        joinFromClause ??= subQuery[joinFromClauseStart..].Trim();
        joinAlias ??= joinTable;

        // Construct the update clause.
        var update = new StringBuilder("UPDATE ");
        update.Append(targetTable);
        if (targetAlias != targetTable)
        {
            update.Append(' ').Append(targetAlias);
        }

        update.Append(" SET ");

        var f = updateFields.Length;
        joinFields ??= "";

        var useSubQuery = UseAggregateFunction(joinFields);

        while (f > 0)
        {
            f = Compiere.Util.Util.FindIndexOf(updateFields, ',');
            if (f < 0)
            {
                var updateField = updateFields;
                var joinField = joinFields.Trim();
                if (joinField.IndexOf('.') < 0 && IsIdentifier(joinField))
                {
                    joinField = joinAlias + "." + joinField;
                }

                update.Append(updateField.Trim());
                update.Append('=');
                if (useSubQuery)
                {
                    update.Append("( SELECT ").Append(joinField)
                        .Append(" FROM ").Append(joinFromClause)
                        .Append(" WHERE ").Append(subWhere?.Trim())
                        .Append(" ) ").Append(otherUpdateFields);
                    update.Append(" WHERE ").Append(mainWhere);
                }
                else
                {
                    update.Append(joinField);
                    update.Append(otherUpdateFields);
                    update.Append(" FROM ").Append(joinFromClause);
                    update.Append(" WHERE ");
                    var aliasedWhere = AddAliasToIdentifier(subWhere ?? "", joinAlias ?? "");
                    update.Append(aliasedWhere.Trim());
                    mainWhere = mainWhere.Length > 0 ? " AND " + mainWhere : "";
                    mainWhere = AddAliasToIdentifier(mainWhere, targetAlias ?? "");
                    update.Append(mainWhere);
                }
            }
            else
            {
                var updateField = updateFields[..f];
                var fj = Compiere.Util.Util.FindIndexOf(joinFields, ',');
                var joinField = fj > 0 ? joinFields[..fj].Trim() : joinFields.Trim();
                if (joinField.IndexOf('.') < 0 && IsIdentifier(joinField))
                {
                    joinField = joinAlias + "." + joinField;
                }

                update.Append(updateField.Trim());
                update.Append('=');
                if (useSubQuery)
                {
                    update.Append("( SELECT ").Append(joinField)
                        .Append(" FROM ").Append(joinFromClause)
                        .Append(" WHERE ").Append(subWhere?.Trim()).Append(" ) ");
                }
                else
                {
                    update.Append(joinField);
                }

                update.Append(',');
                joinFields = joinFields[(fj + 1)..];
            }

            updateFields = updateFields[(f + 1)..];
            f = updateFields.Length;
        }

        return update.ToString();
    }

    /// <summary>Whether a field uses a standard SQL aggregate function.</summary>
    private bool UseAggregateFunction(string fields)
    {
        var fieldsUpper = fields.ToUpperInvariant();
        var buffer = new StringBuilder();
        string? token = null;
        foreach (var ch in fieldsUpper)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (buffer.Length > 0)
                {
                    token = buffer.ToString();
                    buffer = new StringBuilder();
                }
            }
            else if (IsOperator(ch))
            {
                if (buffer.Length > 0)
                {
                    token = buffer.ToString();
                    buffer = new StringBuilder();
                }
                else
                {
                    token = null;
                }

                if (ch == '(' && token is "SUM" or "MAX" or "MIN" or "COUNT" or "AVG")
                {
                    return true;
                }
            }
            else
            {
                buffer.Append(ch);
            }
        }

        return false;
    }

    /// <summary>Adds the table alias to identifiers in a WHERE clause.</summary>
    private string AddAliasToIdentifier(string where, string alias)
    {
        const string sqlkey = "AND,OR,FROM,WHERE,JOIN,BY,GROUP,IN,INTO,SELECT,NOT,SET,UPDATE,DELETE,HAVING,IS,NULL,EXISTS,BETWEEN,LIKE,INNER,OUTER";

        var tokens = Regex.Split(where.Trim(), "\\s+");
        var result = "";
        var o = -1;
        foreach (var raw in tokens)
        {
            if (raw.Length == 0)
            {
                continue;
            }

            var token = raw;
            var test = token.StartsWith('(') ? token[1..] : token;
            if (!sqlkey.Contains(test, StringComparison.Ordinal))
            {
                token = token.Trim();
                // Skip sub-queries, non-identifiers and fully qualified identifiers.
                if (o != -1)
                {
                    result = result + " " + token;
                }
                else
                {
                    result += " ";
                    var t = new StringBuilder();
                    foreach (var c in token)
                    {
                        if (IsOperator(c))
                        {
                            if (t.Length > 0)
                            {
                                if (c == '(')
                                {
                                    result += t.ToString();
                                }
                                else if (IsIdentifier(t.ToString()) && !t.ToString().Contains('.', StringComparison.Ordinal))
                                {
                                    result = result + alias + "." + t;
                                }
                                else
                                {
                                    result += t.ToString();
                                }

                                t = new StringBuilder();
                            }

                            result += c;
                        }
                        else
                        {
                            t.Append(c);
                        }
                    }

                    if (t.Length > 0)
                    {
                        if ("SELECT".Equals(t.ToString(), StringComparison.OrdinalIgnoreCase))
                        {
                            o = 0;
                            result += t.ToString();
                        }
                        else if (IsIdentifier(t.ToString()) && !t.ToString().Contains('.', StringComparison.Ordinal))
                        {
                            result = result + alias + "." + t;
                        }
                        else
                        {
                            result += t.ToString();
                        }
                    }
                }

                if (o != -1)
                {
                    foreach (var c in token)
                    {
                        if (c == '(')
                        {
                            o++;
                        }

                        if (c == ')')
                        {
                            o--;
                        }
                    }
                }
            }
            else
            {
                result = result + " " + token;
                if ("SELECT".Equals(test, StringComparison.OrdinalIgnoreCase))
                {
                    o = 0;
                }
            }
        }

        return result;
    }

    /// <summary>Whether the token is a valid SQL identifier.</summary>
    private bool IsIdentifier(string token)
    {
        foreach (var c in token)
        {
            if (IsOperator(c))
            {
                return false;
            }
        }

        if (token.StartsWith('\'') && token.EndsWith('\''))
        {
            return false;
        }

        if (decimal.TryParse(token, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
        {
            return false;
        }

        return !IsSqlFunctions(token);
    }

    /// <summary>Whether the token is a standard SQL date/time function.</summary>
    private static bool IsSqlFunctions(string token)
        => string.Equals(token, "current_timestamp", StringComparison.OrdinalIgnoreCase)
           || string.Equals(token, "current_time", StringComparison.OrdinalIgnoreCase)
           || string.Equals(token, "current_date", StringComparison.OrdinalIgnoreCase)
           || string.Equals(token, "localtime", StringComparison.OrdinalIgnoreCase)
           || string.Equals(token, "localtimestamp", StringComparison.OrdinalIgnoreCase);

    /// <summary>Removes table aliases for PostgreSQL 8.1 compatibility.</summary>
    private static string ConvertAlias(string sqlStatement)
    {
        var tokens = Regex.Split(sqlStatement, "\\s");
        string? table = null;
        string? alias = null;

        if (tokens.Length > 2 && string.Equals(tokens[0], "UPDATE", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(tokens[2], "SET", StringComparison.OrdinalIgnoreCase))
            {
                return sqlStatement;
            }

            table = tokens[1];
            alias = tokens[2];
        }
        else if (tokens.Length > 3 && string.Equals(tokens[0], "INSERT", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(tokens[3], "VALUES", StringComparison.OrdinalIgnoreCase)
                || string.Equals(tokens[3], "SELECT", StringComparison.OrdinalIgnoreCase))
            {
                return sqlStatement;
            }

            if (tokens[2].IndexOf('(') > 0)
            {
                return sqlStatement;
            }

            if (tokens[3].IndexOf('(') < 0 || tokens[3].IndexOf('(') > 0)
            {
                table = tokens[2];
                alias = tokens[3];
            }
            else
            {
                return sqlStatement;
            }
        }
        else if (tokens.Length > 3 && string.Equals(tokens[0], "DELETE", StringComparison.OrdinalIgnoreCase))
        {
            if (tokens.Length < 4 || string.Equals(tokens[3], "WHERE", StringComparison.OrdinalIgnoreCase))
            {
                return sqlStatement;
            }

            table = tokens[2];
            alias = tokens[3];
        }

        if (table is null || alias is null)
        {
            return sqlStatement;
        }

        if (alias.IndexOf('(') > 0)
        {
            alias = alias[..alias.IndexOf('(')];
        }

        var converted = Regex.Replace(sqlStatement, "\\s" + Regex.Escape(alias) + "\\s", " ");
        converted = Regex.Replace(converted, "\\b" + Regex.Escape(alias) + "\\.", table + ".");

        foreach (var op in new[] { "+", "-", "*", "/", "%", "<", ">", "=", "|", "(", ")" })
        {
            converted = Regex.Replace(converted,
                "[" + Regex.Escape(op) + "]" + Regex.Escape(alias) + "\\.",
                op + table + ".");
        }

        return converted;
    }

    /// <summary>Converts Oracle <c>ALTER TABLE … MODIFY/ADD</c> DDL to PostgreSQL.</summary>
    private static string ConvertDdl(string sqlStatement)
    {
        if (!sqlStatement.ToUpperInvariant().StartsWith("ALTER TABLE ", StringComparison.Ordinal))
        {
            return sqlStatement;
        }

        string? action = null;
        var beginCol = -1;
        var upper = sqlStatement.ToUpperInvariant();

        var modifyIndex = upper.IndexOf(" MODIFY ", StringComparison.Ordinal);
        var addIndex = upper.IndexOf(" ADD ", StringComparison.Ordinal);
        if (modifyIndex > 0)
        {
            action = " MODIFY ";
            beginCol = modifyIndex + action.Length;
        }
        else if (addIndex > 0
                 && upper.IndexOf(" ADD CONSTRAINT ", StringComparison.Ordinal) < 0
                 && upper.IndexOf(" ADD FOREIGN KEY ", StringComparison.Ordinal) < 0)
        {
            action = " ADD ";
            beginCol = addIndex + action.Length;
        }

        if (beginCol < 0 || action is null)
        {
            return sqlStatement;
        }

        string? type = null;
        string? defaultValue = null;
        string? nullClause = null;
        string? ddl = null;

        var column = sqlStatement[beginCol..];
        var endCol = beginCol + column.IndexOf(' ');
        column = sqlStatement[beginCol..endCol];
        var rest = sqlStatement[(endCol + 1)..];

        if (action == " ADD ")
        {
            var defaultIndex = rest.ToUpperInvariant().IndexOf(" DEFAULT ", StringComparison.Ordinal);
            if (defaultIndex != -1)
            {
                var beforeDefault = rest[..defaultIndex];
                var beginDefault = defaultIndex + 9;
                defaultValue = rest[beginDefault..];
                var nextSpace = defaultValue.IndexOf(' ');
                if (nextSpace > -1)
                {
                    rest = defaultValue[nextSpace..];
                    defaultValue = defaultValue[..defaultValue.IndexOf(' ')];
                }
                else
                {
                    rest = "";
                }

                ddl = defaultValue.Equals("NULL", StringComparison.OrdinalIgnoreCase)
                    || (defaultValue.StartsWith('\'') && defaultValue.EndsWith('\''))
                    ? sqlStatement[..(beginCol - action.Length)] + " ADD COLUMN " + column + " "
                      + beforeDefault.Trim() + " DEFAULT " + defaultValue.Trim() + " " + rest.Trim()
                    : sqlStatement[..(beginCol - action.Length)] + " ADD COLUMN " + column + " "
                      + beforeDefault.Trim() + " DEFAULT '" + defaultValue.Trim() + "' " + rest.Trim();
            }
            else
            {
                ddl = sqlStatement[..(beginCol - action.Length)] + action + "COLUMN " + column + " " + rest.Trim();
            }
        }
        else if (action == " MODIFY ")
        {
            rest = rest.Trim();
            var restUpper = rest.ToUpperInvariant();
            if (restUpper.StartsWith("NOT ", StringComparison.Ordinal)
                || restUpper.StartsWith("NULL ", StringComparison.Ordinal)
                || restUpper == "NULL" || restUpper == "NOT NULL")
            {
                type = null;
            }
            else
            {
                var typeEnd = rest.IndexOf(' ');
                type = typeEnd > 0 ? rest[..typeEnd].Trim() : rest;
                rest = typeEnd > 0 ? rest[typeEnd..] : "";
            }

            if (rest.ToUpperInvariant().IndexOf(" DEFAULT ", StringComparison.Ordinal) != -1)
            {
                var beginDefault = rest.ToUpperInvariant().IndexOf(" DEFAULT ", StringComparison.Ordinal) + 9;
                defaultValue = rest[beginDefault..];
                var nextSpace = defaultValue.IndexOf(' ');
                if (nextSpace > -1)
                {
                    rest = defaultValue[nextSpace..];
                    defaultValue = defaultValue[..defaultValue.IndexOf(' ')];
                }
                else
                {
                    rest = "";
                }

                // Check whether the default value is already quoted.
                defaultValue = defaultValue.Trim();
                if (defaultValue.StartsWith('\'') && defaultValue.EndsWith('\''))
                {
                    defaultValue = defaultValue[1..^1];
                }

                if (rest.ToUpperInvariant().Contains("NOT NULL", StringComparison.Ordinal))
                {
                    nullClause = "NOT NULL";
                }
                else if (rest.ToUpperInvariant().Contains("NULL", StringComparison.Ordinal))
                {
                    nullClause = "NULL";
                }
            }
            else if (rest.ToUpperInvariant().Contains("NOT NULL", StringComparison.Ordinal))
            {
                nullClause = "NOT NULL";
            }
            else if (rest.ToUpperInvariant().Contains("NULL", StringComparison.Ordinal))
            {
                nullClause = "NULL";
            }

            ddl = "INSERT INTO t_alter_column values('";
            var tableName = sqlStatement[..(beginCol - action.Length)];
            tableName = tableName.ToUpperInvariant().Replace("ALTER TABLE", "", StringComparison.Ordinal);
            tableName = tableName.Trim().ToLowerInvariant();
            ddl = ddl + tableName + "','" + column + "',";
            ddl += type is not null ? "'" + type + "'," : "null,";
            ddl += nullClause is not null ? "'" + nullClause + "'," : "null,";
            ddl += defaultValue is not null ? "'" + defaultValue + "'" : "null";
            ddl += ")";
        }

        return ddl ?? sqlStatement;
    }
}
