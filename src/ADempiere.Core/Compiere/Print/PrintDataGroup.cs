using System.Text;

namespace Compiere.Print;

/// <summary>
/// Grouping and function aggregation for print data (group breaks, totals).
/// Port of <c>org.compiere.print.PrintDataGroup</c>.
/// </summary>
public class PrintDataGroup
{
    /// <summary>Key delimiter.</summary>
    public const string DELIMITER = "~";

    /// <summary>Pseudo group name for totals.</summary>
    public const string TOTAL = "=TOTAL=";

    private static readonly object NULL = new();

    private readonly List<string> m_groups = [];
    private readonly Dictionary<string, object> m_groupMap = [];
    private readonly List<string> m_functions = [];
    private readonly Dictionary<string, PrintDataFunction> m_groupFunction = [];

    /// <summary>Adds a grouping column.</summary>
    public void AddGroupColumn(string groupColumnName) => m_groups.Add(groupColumnName);

    /// <summary>The number of grouping columns.</summary>
    public int GetGroupColumnCount() => m_groups.Count;

    /// <summary>Whether the column is a grouping column.</summary>
    public bool IsGroupColumn(string? columnName)
    {
        if (columnName is null || m_groups.Count == 0)
        {
            return false;
        }

        return m_groups.Contains(columnName);
    }

    /// <summary>Registers a function for a column.</summary>
    public void AddFunction(string functionColumnName, char function)
    {
        m_functions.Add(functionColumnName + DELIMITER + function);
        if (!m_groups.Contains(TOTAL))
        {
            m_groups.Add(TOTAL);
        }
    }

    /// <summary>Whether the column has any function.</summary>
    public bool IsFunctionColumn(string? columnName)
    {
        if (columnName is null || m_functions.Count == 0)
        {
            return false;
        }

        return m_functions.Any(f => f.StartsWith(columnName, StringComparison.Ordinal));
    }

    /// <summary>The functions registered for a column.</summary>
    public char[] GetFunctions(string columnName)
    {
        var list = new List<string>(); // The final function list
        foreach (var groupFunction in m_groupFunction.Keys)
        {
            // =TOTAL=~LoadSeq
            if (!groupFunction.StartsWith(columnName, StringComparison.Ordinal))
            {
                continue;
            }

            var group = groupFunction[(groupFunction.LastIndexOf(DELIMITER, StringComparison.Ordinal) + 1)..]; // LoadSeq
            foreach (var colFunction in m_functions)
            {
                // LoadSeq~A
                if (!colFunction.StartsWith(group, StringComparison.Ordinal))
                {
                    continue;
                }

                var function = colFunction[(colFunction.LastIndexOf(DELIMITER, StringComparison.Ordinal) + 1)..];
                if (!list.Contains(function))
                {
                    list.Add(function);
                }
            }
        }

        return [.. list.Select(f => f[0])];
    }

    /// <summary>Whether the specific function is registered for the column.</summary>
    public bool IsFunctionColumn(string? columnName, char function)
    {
        if (columnName is null || m_functions.Count == 0)
        {
            return false;
        }

        var key = columnName + DELIMITER + function;
        return m_functions.Contains(key);
    }

    /// <summary>Adds a value for all groups of a function column.</summary>
    public void AddValue(string functionColumnName, decimal? functionValue)
    {
        if (!IsFunctionColumn(functionColumnName))
        {
            return;
        }

        // Group breaks.
        foreach (var groupColumnName in m_groups)
        {
            var key = groupColumnName + DELIMITER + functionColumnName;
            if (!m_groupFunction.TryGetValue(key, out var pdf))
            {
                pdf = new PrintDataFunction();
            }

            pdf.AddValue(functionValue);
            m_groupFunction[key] = pdf;
        }
    }

    /// <summary>The value of a function for a group column.</summary>
    public decimal? GetValue(string groupColumnName, string functionColumnName, char function)
    {
        var key = groupColumnName + DELIMITER + functionColumnName;
        return m_groupFunction.TryGetValue(key, out var pdf) ? pdf.GetValue(function) : null;
    }

    /// <summary>Resets the aggregation of a group column/function column.</summary>
    public void Reset(string groupColumnName, string functionColumnName)
    {
        var key = groupColumnName + DELIMITER + functionColumnName;
        if (m_groupFunction.TryGetValue(key, out var pdf))
        {
            pdf.Reset();
        }
    }

    /// <summary>Detects a group change and returns the previous value (or <see langword="null"/>).</summary>
    public object? GroupChange(string groupColumnName, object? value) => GroupChange(groupColumnName, value, false);

    /// <summary>Detects a group change, optionally forced, and returns the previous value.</summary>
    public object? GroupChange(string groupColumnName, object? value, bool force)
    {
        if (!IsGroupColumn(groupColumnName))
        {
            return null;
        }

        var newValue = value ?? NULL;
        if (m_groupMap.TryGetValue(groupColumnName, out var oldValue))
        {
            if (newValue.Equals(oldValue) && !force)
            {
                return null;
            }

            m_groupMap[groupColumnName] = newValue;
            return oldValue;
        }

        m_groupMap[groupColumnName] = newValue;
        return null;
    }

    /// <inheritdoc />
    public override string ToString() => ToString(false);

    /// <summary>The group/function representation, optionally including the current data.</summary>
    public string ToString(bool withData)
    {
        var sb = new StringBuilder("PrintDataGroup[");
        sb.Append("Groups=");
        for (var i = 0; i < m_groups.Count; i++)
        {
            if (i != 0)
            {
                sb.Append(',');
            }

            sb.Append(m_groups[i]);
        }

        if (withData)
        {
            foreach (var (key, value) in m_groupMap)
            {
                sb.Append(':').Append(key).Append('=').Append(value);
            }
        }

        sb.Append(";Functions=");
        for (var i = 0; i < m_functions.Count; i++)
        {
            if (i != 0)
            {
                sb.Append(',');
            }

            sb.Append(m_functions[i]);
        }

        if (withData)
        {
            foreach (var (key, value) in m_groupFunction)
            {
                sb.Append(':').Append(key).Append('=').Append(value);
            }
        }

        sb.Append(']');
        return sb.ToString();
    }
}
