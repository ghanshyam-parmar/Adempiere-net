namespace Compiere.Util;

/// <summary>
/// Result of an SQL execute call: update count plus the accumulated result sets.
/// Port of <c>org.compiere.util.ExecuteResult</c>.
/// </summary>
/// <remarks>
/// Java stores JDBC <c>ResultSet</c> objects; the port stores <see cref="System.Data.Common.DbDataReader"/> instances,
/// which is the ADO.NET equivalent.
/// </remarks>
public class ExecuteResult
{
    private readonly List<System.Data.Common.DbDataReader> m_resultSets = [];
    private int m_resultSetPointer;
    private int m_updateCount = -1;
    private bool firstResult;

    /// <summary>The update count of the first statement.</summary>
    public int GetUpdateCount()
    {
        if (m_updateCount > 0)
        {
            return m_updateCount;
        }

        return -1;
    }

    /// <summary>Sets the update count.</summary>
    public void SetUpdateCount(int updateCount) => m_updateCount = updateCount;

    /// <summary>Adds a result set.</summary>
    public void AddResultSet(System.Data.Common.DbDataReader reader) => m_resultSets.Add(reader);

    /// <summary>Moves to the next result set, closing the current one.</summary>
    public bool GetMoreResults()
    {
        if (m_resultSetPointer >= m_resultSets.Count)
        {
            return false;
        }

        // Implicitly close the current result set.
        try
        {
            m_resultSets[m_resultSetPointer].Dispose();
        }
        catch
        {
            // Java swallows SQLException here too.
        }

        m_resultSetPointer++;
        return m_resultSetPointer < m_resultSets.Count;
    }

    /// <summary>The current result set, or <see langword="null"/>.</summary>
    public System.Data.Common.DbDataReader? GetResultSet()
        => m_resultSetPointer >= m_resultSets.Count ? null : m_resultSets[m_resultSetPointer];

    /// <summary>Whether the first result was a result set.</summary>
    public bool IsFirstResult() => firstResult;

    /// <summary>Sets whether the first result was a result set.</summary>
    public void SetFirstResult(bool value) => firstResult = value;
}
