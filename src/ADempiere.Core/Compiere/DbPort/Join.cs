using System.Text;
using Compiere.Util;

namespace Compiere.DbPort;

/// <summary>
/// Parses an Oracle-style outer-join clause into its table aliases and condition.
/// Port of <c>org.compiere.dbPort.Join</c>.
/// </summary>
public class Join
{
    private string m_joinClause = "";
    private string? m_mainTable;
    private string? m_mainAlias;
    private string? m_joinTable;
    private string? m_joinAlias;
    private bool m_left;
    private string m_condition = "";

    /// <summary>Parses <paramref name="joinClause"/>, e.g. <c>f.AD_Column_ID = c.AD_Column_ID(+)</c>.</summary>
    public Join(string? joinClause)
    {
        if (joinClause is null)
        {
            throw new ArgumentException("Join - clause cannot be null");
        }

        Evaluate(joinClause);
    }

    /// <summary>Evaluates the clause.</summary>
    private void Evaluate(string joinClause)
    {
        m_joinClause = joinClause;
        var indexEqual = joinClause.IndexOf('=', StringComparison.Ordinal);
        m_left = indexEqual < joinClause.IndexOf("(+)", StringComparison.Ordinal); // Converts to LEFT if true

        if (m_left) // f.AD_Column_ID = c.AD_Column_ID(+)  => f / c
        {
            m_mainAlias = joinClause[..Compiere.Util.Util.FindIndexOf(joinClause, '.', '=')].Trim();
            var end = joinClause.IndexOf('.', indexEqual);
            if (end == -1) // No alias
            {
                end = joinClause.IndexOf('(', indexEqual);
            }

            m_joinAlias = joinClause[(indexEqual + 1)..end].Trim();
        }
        else // f.AD_Column_ID(+) = c.AD_Column_ID  => c / f
        {
            var end = joinClause.IndexOf('.', indexEqual);
            if (end == -1) // No alias
            {
                end = joinClause.Length;
            }

            m_mainAlias = joinClause[(indexEqual + 1)..end].Trim();
            m_joinAlias = joinClause[..Compiere.Util.Util.FindIndexOf(joinClause, '.', '(')].Trim();
        }

        m_condition = (Compiere.Util.Util.Replace(joinClause, "(+)", "") ?? "").Trim();
    }

    /// <summary>The original join clause.</summary>
    public string GetJoinClause() => m_joinClause;

    /// <summary>The main table alias.</summary>
    public string? GetMainAlias() => m_mainAlias;

    /// <summary>The join table alias.</summary>
    public string? GetJoinAlias() => m_joinAlias;

    /// <summary>Whether this is a left outer join.</summary>
    public bool IsLeft() => m_left;

    /// <summary>The join condition (without the Oracle <c>(+)</c>).</summary>
    public string GetCondition() => m_condition;

    /// <summary>Sets the main table name; the alias is cleared when it equals the name.</summary>
    public void SetMainTable(string? mainTable)
    {
        if (string.IsNullOrEmpty(mainTable))
        {
            return;
        }

        m_mainTable = mainTable;
        if (m_mainAlias == mainTable)
        {
            m_mainAlias = "";
        }
    }

    /// <summary>The main table name.</summary>
    public string? GetMainTable() => m_mainTable;

    /// <summary>Sets the join table name; the alias is cleared when it equals the name.</summary>
    public void SetJoinTable(string? joinTable)
    {
        if (string.IsNullOrEmpty(joinTable))
        {
            return;
        }

        m_joinTable = joinTable;
        if (m_joinAlias == joinTable)
        {
            m_joinAlias = "";
        }
    }

    /// <summary>The join table name.</summary>
    public string? GetJoinTable() => m_joinTable;

    /// <summary>Whether this join is a condition of the given first join.</summary>
    public bool IsConditionOf(Join first)
    {
        if (m_mainTable is null // Did not find the table from the alias
            && (first.GetJoinTable() == m_joinTable // Same join table
                || first.GetMainAlias() == m_joinAlias)) // Same main table
        {
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("Join[");
        sb.Append(m_joinClause)
            .Append(" - Main=").Append(m_mainTable).Append('/').Append(m_mainAlias)
            .Append(", Join=").Append(m_joinTable).Append('/').Append(m_joinAlias)
            .Append(", Left=").Append(m_left)
            .Append(", Condition=").Append(m_condition)
            .Append(']');
        return sb.ToString();
    }
}
