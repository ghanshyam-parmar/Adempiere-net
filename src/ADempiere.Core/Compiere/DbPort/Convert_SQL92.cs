using System.Text;
using System.Text.RegularExpressions;
using Compiere.Util;

namespace Compiere.DbPort;

/// <summary>
/// Converts Oracle syntax to SQL-92 (outer joins, DECODE, DELETE).
/// Port of <c>org.compiere.dbPort.Convert_SQL92</c>.
/// </summary>
public abstract class Convert_SQL92 : Convert
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Convert_SQL92));

    /// <summary>
    /// Converts Oracle outer joins (<c>(+)</c>) to LEFT/RIGHT OUTER JOIN.
    /// </summary>
    protected string ConvertOuterJoin(string sqlStatement)
    {
        var trace = false;

        var upper = sqlStatement.ToUpperInvariant();
        var fromIndex = Compiere.Util.Util.FindIndexOf(upper, " FROM ");
        var whereIndex = Compiere.Util.Util.FindIndexOf(upper, " WHERE ");
        var endWhereIndex = Compiere.Util.Util.FindIndexOf(upper, " GROUP BY ");
        if (endWhereIndex == -1)
        {
            endWhereIndex = Compiere.Util.Util.FindIndexOf(upper, " ORDER BY ");
        }

        if (endWhereIndex == -1)
        {
            endWhereIndex = sqlStatement.Length;
        }

        if (trace)
        {
            Log.Info("OuterJoin<== " + sqlStatement);
        }

        var selectPart = sqlStatement[..fromIndex];
        var fromPart = sqlStatement[fromIndex..whereIndex];
        var wherePart = sqlStatement[whereIndex..endWhereIndex];
        var rest = sqlStatement[endWhereIndex..];

        // Find and remove all (+) from the WHERE clause.
        var newWherePart = wherePart;
        var joins = new List<string>();
        var pos = newWherePart.IndexOf("(+)", StringComparison.Ordinal);
        while (pos != -1)
        {
            // Find the starting point.
            var start = newWherePart.LastIndexOf(" AND ", pos, StringComparison.Ordinal);
            var startOffset = 5;
            if (start == -1)
            {
                start = newWherePart.LastIndexOf(" OR ", pos, StringComparison.Ordinal);
                startOffset = 4;
            }

            if (start == -1)
            {
                start = newWherePart.LastIndexOf("WHERE ", pos, StringComparison.Ordinal);
                startOffset = 6;
            }

            if (start == -1)
            {
                var error = "Start point not found in clause " + wherePart;
                Log.Severe(error);
                m_conversionError = error;
                return sqlStatement;
            }

            // Find the end point.
            var end = newWherePart.IndexOf(" AND ", pos, StringComparison.Ordinal);
            if (end == -1)
            {
                end = newWherePart.IndexOf(" OR ", pos, StringComparison.Ordinal);
            }

            if (end == -1)
            {
                end = newWherePart.Length;
            }

            // Extract the condition.
            var condition = newWherePart[(start + startOffset)..end];
            joins.Add(condition);
            if (trace)
            {
                Log.Info("->" + condition);
            }

            // New WHERE clause.
            newWherePart = newWherePart[..start] + newWherePart[end..];
            pos = newWherePart.IndexOf("(+)", StringComparison.Ordinal);
        }

        // Correct the beginning.
        newWherePart = newWherePart.Trim();
        if (newWherePart.StartsWith("AND ", StringComparison.Ordinal))
        {
            newWherePart = "WHERE" + newWherePart[3..];
        }
        else if (newWherePart.StartsWith("OR ", StringComparison.Ordinal))
        {
            newWherePart = "WHERE" + newWherePart[2..];
        }

        if (trace)
        {
            Log.Info("=> " + newWherePart);
        }

        // Correct the FROM clause; disassemble FROM.
        var fromParts = fromPart.Trim()[4..].Split(',');
        var fromAlias = new Dictionary<string, string>();  // Tables to be processed
        var fromLookup = new Dictionary<string, string>(); // Used tables
        foreach (var part in fromParts)
        {
            var entry = part.Trim();
            var alias = entry; // No alias
            var table = entry;
            var aPos = entry.LastIndexOf(' ');
            if (aPos != -1)
            {
                alias = entry[(aPos + 1)..];
                table = entry[..entry.IndexOf(' ')]; // May have AS
            }

            fromAlias[alias] = table;
            fromLookup[alias] = table;
            if (trace)
            {
                Log.Info("Alias=" + alias + ", Table=" + table);
            }
        }

        var newFrom = new StringBuilder();
        for (var i = 0; i < joins.Count; i++)
        {
            var first = new Join(joins[i]);
            first.SetMainTable(fromLookup.GetValueOrDefault(first.GetMainAlias() ?? ""));
            fromAlias.Remove(first.GetMainAlias() ?? ""); // Remove from list
            first.SetJoinTable(fromLookup.GetValueOrDefault(first.GetJoinAlias() ?? ""));
            fromAlias.Remove(first.GetJoinAlias() ?? ""); // Remove from list
            if (trace)
            {
                Log.Info("-First: " + first);
            }

            if (newFrom.Length == 0)
            {
                newFrom.Append(" FROM ");
            }
            else
            {
                newFrom.Append(", ");
            }

            newFrom.Append(first.GetMainTable()).Append(' ').Append(first.GetMainAlias())
                .Append(first.IsLeft() ? " LEFT" : " RIGHT").Append(" OUTER JOIN ")
                .Append(first.GetJoinTable()).Append(' ').Append(first.GetJoinAlias())
                .Append(" ON (").Append(first.GetCondition());

            // Keep it open - check for other key comparisons.
            for (var j = i + 1; j < joins.Count; j++)
            {
                var second = new Join(joins[j]);
                second.SetMainTable(fromLookup.GetValueOrDefault(second.GetMainAlias() ?? ""));
                second.SetJoinTable(fromLookup.GetValueOrDefault(second.GetJoinAlias() ?? ""));
                if ((first.GetMainTable() == second.GetMainTable()
                     && first.GetJoinTable() == second.GetJoinTable())
                    || second.IsConditionOf(first))
                {
                    if (trace)
                    {
                        Log.Info("-Second/key: " + second);
                    }

                    newFrom.Append(" AND ").Append(second.GetCondition());
                    joins.RemoveAt(j); // Remove from join list
                    fromAlias.Remove(first.GetJoinAlias() ?? ""); // Remove from table list
                    //----
                    for (var k = i + 1; k < joins.Count; k++)
                    {
                        var third = new Join(joins[k]);
                        third.SetMainTable(fromLookup.GetValueOrDefault(third.GetMainAlias() ?? ""));
                        third.SetJoinTable(fromLookup.GetValueOrDefault(third.GetJoinAlias() ?? ""));
                        if (third.IsConditionOf(second))
                        {
                            if (trace)
                            {
                                Log.Info("-Third/key: " + third);
                            }

                            newFrom.Append(" AND ").Append(third.GetCondition());
                            joins.RemoveAt(k); // Remove from join list
                            fromAlias.Remove(third.GetJoinAlias() ?? ""); // Remove from table list
                        }
                        else if (trace)
                        {
                            Log.Info("-Third/key-skip: " + third);
                        }
                    }
                }
                else if (trace)
                {
                    Log.Info("-Second/key-skip: " + second);
                }
            }

            newFrom.Append(')'); // Close ON

            // Check dependency on the first table.
            for (var j = i + 1; j < joins.Count; j++)
            {
                var second = new Join(joins[j]);
                second.SetMainTable(fromLookup.GetValueOrDefault(second.GetMainAlias() ?? ""));
                second.SetJoinTable(fromLookup.GetValueOrDefault(second.GetJoinAlias() ?? ""));
                if (first.GetMainTable() == second.GetMainTable())
                {
                    if (trace)
                    {
                        Log.Info("-Second/dep: " + second);
                    }

                    newFrom.Insert(6, '('); // _FROM ...
                    newFrom.Append(')');    // Add parentheses on previous relation
                    newFrom.Append(second.IsLeft() ? " LEFT" : " RIGHT").Append(" OUTER JOIN ")
                        .Append(second.GetJoinTable()).Append(' ').Append(second.GetJoinAlias())
                        .Append(" ON (").Append(second.GetCondition());
                    joins.RemoveAt(j); // Remove from join list
                    fromAlias.Remove(second.GetJoinAlias() ?? ""); // Remove from table list
                    // Additional join columns would come here.
                    newFrom.Append(')'); // Close ON
                    //----
                    for (var k = i + 1; k < joins.Count; k++)
                    {
                        var third = new Join(joins[k]);
                        third.SetMainTable(fromLookup.GetValueOrDefault(third.GetMainAlias() ?? ""));
                        third.SetJoinTable(fromLookup.GetValueOrDefault(third.GetJoinAlias() ?? ""));
                        if (second.GetJoinTable() == third.GetMainTable())
                        {
                            if (trace)
                            {
                                Log.Info("-Third-dep: " + third);
                            }

                            newFrom.Insert(6, '('); // _FROM ...
                            newFrom.Append(')');    // Add parentheses on previous relation
                            newFrom.Append(third.IsLeft() ? " LEFT" : " RIGHT").Append(" OUTER JOIN ")
                                .Append(third.GetJoinTable()).Append(' ').Append(third.GetJoinAlias())
                                .Append(" ON (").Append(third.GetCondition());
                            joins.RemoveAt(k); // Remove from join list
                            fromAlias.Remove(third.GetJoinAlias() ?? ""); // Remove from table list
                            // Additional join columns would come here.
                            newFrom.Append(')'); // Close ON
                        }
                        else if (trace)
                        {
                            Log.Info("-Third-skip: " + third);
                        }
                    }
                }
                else if (trace)
                {
                    Log.Info("-Second/dep-skip: " + second);
                }
            }
        }

        // Remaining tables.
        foreach (var (alias, table) in fromAlias.ToList())
        {
            newFrom.Append(", ").Append(table);
            if (table != alias)
            {
                newFrom.Append(' ').Append(alias);
            }
        }

        if (trace)
        {
            Log.Info(newFrom.ToString());
        }

        var retValue = new StringBuilder(sqlStatement.Length + 20);
        retValue.Append(selectPart)
            .Append(newFrom).Append(' ')
            .Append(newWherePart).Append(rest);

        if (trace)
        {
            Log.Info("OuterJoin==> " + retValue);
        }

        return retValue.ToString();
    }

    /// <summary>
    /// Converts <c>DECODE(a, 1, 'one', 2, 'two', 'none')</c> to a CASE expression.
    /// </summary>
    protected string ConvertDecode(string sqlStatement, int fromIndex)
    {
        var statement = sqlStatement;
        var sb = new StringBuilder("CASE");

        var index = statement.ToUpperInvariant().IndexOf("DECODE", fromIndex, StringComparison.Ordinal);
        if (index <= 0)
        {
            return sqlStatement;
        }

        var previousChar = statement[index - 1];
        if (!(char.IsWhiteSpace(previousChar) || IsOperator(previousChar)))
        {
            return sqlStatement;
        }

        var firstPart = statement[..index];

        // Find the opening parenthesis.
        index += 6;
        while (index < statement.Length)
        {
            var c = statement[index];
            if (char.IsWhiteSpace(c))
            {
                index++;
                continue;
            }

            if (c == '(')
            {
                break;
            }

            return sqlStatement;
        }

        statement = statement[(index + 1)..];

        // Find the expression "a" - first comma, ignoring ().
        index = Compiere.Util.Util.FindIndexOf(statement, ',');
        var expression = statement[..index].Trim();

        // Pairs "1, 'one',".
        statement = statement[(index + 1)..];
        index = Compiere.Util.Util.FindIndexOf(statement, ',');
        while (index != -1)
        {
            var first = statement[..index];
            var cc = statement[index];
            statement = statement[(index + 1)..];

            var error = false;
            if (cc == ',')
            {
                index = Compiere.Util.Util.FindIndexOf(statement, ',', ')');
                if (index == -1)
                {
                    error = true;
                }
                else
                {
                    var second = statement[..index];
                    sb.Append(" WHEN ").Append(expression).Append('=').Append(first.Trim())
                        .Append(" THEN ").Append(second.Trim());
                    statement = statement[(index + 1)..];
                    index = Compiere.Util.Util.FindIndexOf(statement, ',', ')');
                }
            }
            else if (cc == ')')
            {
                sb.Append(" ELSE ").Append(first.Trim()).Append(" END");
                index = -1;
            }
            else
            {
                error = true;
            }

            if (error)
            {
                Log.Log(LogLevel.Severe, "SQL=(" + sqlStatement
                                         + ")\n====Result=(" + sb
                                         + ")\n====Statement=(" + statement
                                         + ")\n====First=(" + first
                                         + ")\n====Index=" + index);
                m_conversionError = "Decode conversion error";
            }
        }

        sb.Append(statement);
        sb.Insert(0, firstPart);
        return sb.ToString();
    }

    /// <summary>
    /// Converts <c>DELETE C_Order i WHERE</c> to <c>DELETE FROM C_Order WHERE</c>.
    /// </summary>
    protected string ConvertDelete(string sqlStatement)
    {
        var index = sqlStatement.ToUpperInvariant().IndexOf("DELETE ", StringComparison.Ordinal);
        if (index < 7)
        {
            return "DELETE FROM " + sqlStatement[(index + 7)..];
        }

        return sqlStatement;
    }

    /// <summary>Whether the character is a valid SQL operator.</summary>
    protected bool IsOperator(char c)
        => c is '=' or '<' or '>' or '|' or '(' or ')' or '+' or '-' or '*' or '/' or '!' or ',' or '?'
            or '#' or '@' or '~' or '&' or '^';
}
