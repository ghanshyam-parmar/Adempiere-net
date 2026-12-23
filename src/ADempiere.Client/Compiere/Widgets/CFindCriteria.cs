using System.Text;

namespace Compiere.Widgets;

/// <summary>One Find criterion: a column, a Java-like operator and a value.</summary>
/// <param name="Column">the SQL column (must be in the allowed list).</param>
/// <param name="Operator">the operator: <c>=</c>, <c>&lt;&gt;</c>, <c>&gt;</c>, <c>&gt;=</c>, <c>&lt;</c>, <c>&lt;=</c>, <c>Like</c>.</param>
/// <param name="Value">the value (string or number); <c>%</c> wildcards are supported for <c>Like</c>.</param>
/// <param name="Connector">how this row joins the previous one: <c>AND</c> (default) or <c>OR</c>.</param>
public sealed record CFindCriterion(string Column, string Operator, string Value, string Connector = "AND");

/// <summary>
/// Criteria of a ported Find window: turns the criteria rows into a parameterised WHERE clause (the Java <c>MQuery.addRestriction</c>
/// equivalent) so the query helper can bind them safely.
/// </summary>
/// <remarks>
/// <para>
/// Java's <c>Find</c> builds an <c>MQuery</c> from the criteria rows; the SQL fragment here is the portable part both clients can use
/// (the Avalonia Find window uses it against the live database today, the WinForms <c>Find</c> keeps its ported <c>MQuery</c> path).
/// </para>
/// <para>
/// <b>Safety:</b> only columns in the explicit allow-list are accepted and the values are always bound as parameters, never
/// concatenated Ã¢â‚¬â€ the same rule the ported <c>DB.PrepareStatement</c> callers follow.
/// </para>
/// </remarks>
public sealed class CFindCriteria
{
    private static readonly string[] s_allowedColumns =
    [
        "bp.Value", "bp.Name", "bp.Name2", "l.Phone", "loc.City", "loc.Address1",
    ];

    private static readonly string[] s_allowedOperators = ["=", "<>", ">", ">=", "<", "<=", "Like"];

    private static readonly string[] s_allowedConnectors = ["AND", "OR"];

    private readonly List<CFindCriterion> m_criteria = [];

    /// <summary>The criteria in order.</summary>
    public IReadOnlyList<CFindCriterion> Items => m_criteria;

    /// <summary>Adds a criterion; unknown columns/operators are rejected (returns <see langword="false"/>).</summary>
    /// <param name="criterion">the criterion.</param>
    /// <returns>whether the criterion was accepted.</returns>
    public bool Add(CFindCriterion criterion)
    {
        ArgumentNullException.ThrowIfNull(criterion);
        if (!s_allowedColumns.Contains(criterion.Column, StringComparer.Ordinal)
            || !s_allowedOperators.Contains(criterion.Operator, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        var connector = (criterion.Connector ?? "AND").ToUpperInvariant();
        if (!s_allowedConnectors.Contains(connector, StringComparer.Ordinal))
        {
            return false;
        }

        m_criteria.Add(criterion with
        {
            Operator = string.Equals(criterion.Operator, "Like", StringComparison.OrdinalIgnoreCase)
                ? "LIKE"
                : criterion.Operator,
            Connector = connector,
        });
        return true;
    }

    /// <summary>Removes every criterion.</summary>
    public void Clear() => m_criteria.Clear();

    /// <summary>
    /// Builds the parameterised WHERE fragment (<c>AND col op $n Ã¢â‚¬Â¦</c>) or an empty string when there are no criteria.
    /// </summary>
    /// <param name="parameters">receives the parameter values in placeholder order.</param>
    /// <returns>the SQL fragment (without the leading <c>AND</c> keyword).</returns>
    public string BuildWhere(ICollection<object?> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (m_criteria.Count == 0)
        {
            return string.Empty;
        }

        var sql = new StringBuilder();
        foreach (var criterion in m_criteria)
        {
            if (sql.Length > 0)
            {
                //	The row's connector joins it to the previous criterion (Java MQuery AND/OR rows).
                _ = sql.Append(' ').Append(criterion.Connector).Append(' ');
            }

            _ = sql.Append(criterion.Column).Append(' ').Append(criterion.Operator).Append(" ?");
            parameters.Add(string.Equals(criterion.Operator, "LIKE", StringComparison.Ordinal)
                ? "%" + criterion.Value.Trim('%') + "%"
                : criterion.Value);
        }

        return sql.ToString();
    }
}
