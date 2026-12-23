using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Forward-only result set over POs of a table.
/// Port of <c>org.compiere.model.POResultSet&lt;T&gt;</c>.
/// </summary>
/// <typeparam name="T">The PO type.</typeparam>
public class POResultSet<T> where T : PO
{
    private readonly string? trxName;
    private readonly MTable table;
    private System.Data.Common.DbDataReader? resultSet;
    private System.Data.Common.DbCommand? statement;
    private T? currentPO;
    private bool closeOnError = true;

    /// <summary>Creates a result set over an existing reader.</summary>
    public POResultSet(MTable table, System.Data.Common.DbCommand? statement,
        System.Data.Common.DbDataReader resultSet, string? trxName)
    {
        this.table = table;
        this.statement = statement;
        this.resultSet = resultSet;
        this.trxName = trxName;
        closeOnError = false;
    }

    /// <summary>Whether another PO is available (buffering it).</summary>
    public bool HasNext()
    {
        if (currentPO is not null)
        {
            return true;
        }

        currentPO = Next();
        return currentPO is not null;
    }

    /// <summary>The next PO, or <see langword="null"/> when exhausted (closes the set).</summary>
    public T? Next()
    {
        if (currentPO is not null)
        {
            var po = currentPO;
            currentPO = null;
            return po;
        }

        if (resultSet is null)
        {
            return null;
        }

        try
        {
            if (resultSet.Read())
            {
                return (T?)table.GetPO(resultSet, trxName);
            }

            Close(); // Close it when there is no more data to read
            return null;
        }
        catch (Exception ex)
        {
            if (closeOnError)
            {
                Close();
            }

            throw new global::Adempiere.Exceptions.DBException(ex);
        }
    }

    /// <summary>Sets whether errors close the result set.</summary>
    public void SetCloseOnError(bool closeOnError) => this.closeOnError = closeOnError;

    /// <summary>Whether errors close the result set.</summary>
    public bool IsCloseOnError() => closeOnError;

    /// <summary>Closes the reader and statement.</summary>
    public void Close()
    {
        resultSet?.Dispose();
        statement?.Dispose();
        resultSet = null;
        statement = null;
        currentPO = null;
    }
}
