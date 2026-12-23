using System.Data;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Saves a large object (text or binary) into a column, outside of the normal PO save path.
/// Port of <c>org.compiere.model.PO_LOB</c>.
/// </summary>
public class PO_LOB
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(PO_LOB));

    private string m_tableName;
    private string m_columnName;
    private string m_whereClause;
    private readonly int m_displayType;
    private readonly object? m_value;

    /// <summary>Creates a LOB save operation.</summary>
    public PO_LOB(string tableName, string columnName, string whereClause, int displayType, object? value)
    {
        m_tableName = tableName;
        m_columnName = columnName;
        m_whereClause = whereClause;
        m_displayType = displayType;
        m_value = value;
    }

    /// <summary>Saves with a new where clause.</summary>
    public bool Save(string whereClause, string? trxName)
    {
        m_whereClause = whereClause;
        return Save(trxName);
    }

    /// <summary>Saves the value (or sets the column to null when there is nothing to store).</summary>
    public bool Save(string? trxName)
    {
        var hasText = m_value is string { Length: > 0 };
        var hasBytes = m_value is byte[] { Length: > 0 };
        if (!hasText && !hasBytes)
        {
            var nullSql = "UPDATE " + m_tableName
                          + " SET " + m_columnName
                          + "=null WHERE " + m_whereClause;
            var nullNo = DB.ExecuteUpdate(nullSql, parameters: null, trxName);
            Log.Fine("save [" + trxName + "] #" + nullNo + " - no data - set to null - " + m_value);
            if (nullNo == 0)
            {
                Log.Warning("[" + trxName + "] - not updated - " + nullSql);
            }

            return true;
        }

        var sql = "UPDATE " + m_tableName
                  + " SET " + m_columnName
                  + "=? WHERE " + m_whereClause;

        Log.Fine("[" + trxName + "] - Local - " + m_value);

        // Connection.
        Trx? trx = null;
        if (trxName is not null)
        {
            trx = Trx.Get(trxName, false);
        }

        TransactionConnection? con = null;
        if (trx is not null)
        {
            con = trx.GetConnection();
        }

        con ??= DB.CreateConnection(false, IsolationLevel.ReadCommitted);
        if (con is null)
        {
            Log.Log(LogLevel.Severe, "Could not get Connection");
            return false;
        }

        var success = true;
        try
        {
            using var command = con.CreateCommand(sql);
            var parameter = command.CreateParameter();
            parameter.ParameterName = "p1";
            if (DisplayType.IsText(m_displayType))
            {
                parameter.Value = (string)m_value!;
            }
            else
            {
                parameter.Value = (byte[])m_value!;
            }

            command.Parameters.Add(parameter);
            var no = command.ExecuteNonQuery();
            if (no != 1)
            {
                Log.Warning("[" + trxName + "] - Not updated #" + no + " - " + sql);
                success = false;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "[" + trxName + "] - " + sql, ex);
            success = false;
        }

        // Success - commit local trx.
        if (success)
        {
            if (trx is not null)
            {
                // The transaction owns the connection.
                trx = null;
                con = null;
            }
            else
            {
                try
                {
                    con.Commit();
                }
                catch (Exception ex)
                {
                    Log.Log(LogLevel.Severe, "[" + trxName + "] - commit ", ex);
                    success = false;
                }
                finally
                {
                    con.Dispose();
                    con = null;
                }
            }
        }

        // Error - roll back.
        if (!success)
        {
            Log.Log(LogLevel.Severe, "[" + trxName + "] - rollback");
            if (trx is not null)
            {
                trx.Rollback();
                trx = null;
                con = null;
            }
            else
            {
                try
                {
                    con?.Rollback();
                }
                catch (Exception ex)
                {
                    Log.Log(LogLevel.Severe, "[" + trxName + "] - rollback", ex);
                }
                finally
                {
                    con?.Dispose();
                    con = null;
                }
            }
        }

        return success;
    }

    /// <inheritdoc />
    public override string ToString()
        => "PO_LOB[" + m_tableName + "." + m_columnName
           + ",DisplayType=" + m_displayType
           + "]";
}
