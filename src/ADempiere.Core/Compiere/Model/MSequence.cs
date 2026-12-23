using System.Globalization;
using XSeq = global::Adempiere.Core.Domains.Models.X_AD_Sequence;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Table ID sequences.
/// Partial port of <c>org.compiere.model.MSequence</c>: the static <c>getNextID</c> used by <c>DB.getNextID</c>.
/// </summary>
/// <remarks>
/// The instance side (the <c>PO</c>-derived <c>AD_Sequence</c> row and <c>createTableSequence</c>) is not ported yet.
/// <para>Deliberately not ported from the static path:</para>
/// <list type="bullet">
/// <item>the centralized-ID HTTP fetch (<c>DICTIONARY_ID_USE_CENTRALIZED_ID</c>,
/// <c>PROJECT_ID_USE_CENTRALIZED_ID</c>) — it needs network calls into adempiere.net;</item>
/// <item>the Oracle stored-procedure path (<c>nextID(conn, …)</c>); the port always uses the SQL path, which is what
/// PostgreSQL uses (MySQL/MariaDB were dropped at the user's request; Java also supports them);</item>
/// <item>the native-sequence mode, handled by <c>DB.getNextID</c>.</item>
/// </list>
/// <para>Behaviour preserved: <c>AdempiereSys</c> selects <c>CurrentNextSys</c> instead of <c>CurrentNext</c>, the
/// increment is applied by the UPDATE rather than in memory, the row is locked for the duration (where the database
/// supports it), and a failure retries up to three times.</para>
/// </remarks>
public static class MSequence
{
    /// <summary>Table name.</summary>
    public const string Table_Name = "AD_Sequence";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MSequence));

    /// <summary>Returns the next ID for <paramref name="tableName"/>.</summary>
    public static int GetNextID(int adClientId, string tableName) => GetNextID(adClientId, tableName, null);

    /// <summary>Returns the next ID for <paramref name="tableName"/> within <paramref name="trxName"/>.</summary>
    public static int GetNextID(int adClientId, string tableName, string? trxName)
    {
        ArgumentException.ThrowIfNullOrEmpty(tableName);

        var retValue = -1;

        // Check AdempiereSys.
        var adempiereSys = Ini.IsPropertyBool(Ini.P_ADEMPIERESYS);
        if (adempiereSys && adClientId > 11)
        {
            adempiereSys = false;
        }

        var selectSql = BuildSelectSql();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            TransactionConnection? connection = null;
            try
            {
                connection = DB.GetConnectionID();
                if (connection is null)
                {
                    return -1;
                }

                using var command = connection.CreateCommand(selectSql);
                command.CommandText = SqlParameterBinder.Bind(command, selectSql, [tableName]);

                using var reader = command.ExecuteReader();

                if (reader.Read())
                {
                    var currentNext = JdbcRead.GetInt(reader, 0);
                    var currentNextSys = JdbcRead.GetInt(reader, 1);
                    var incrementNo = JdbcRead.GetInt(reader, 2);
                    var adSequenceId = JdbcRead.GetInt(reader, 3);

                    reader.Close();

                    retValue = adempiereSys ? currentNextSys : currentNext;

                    var updateSql = adempiereSys
                        ? "UPDATE AD_Sequence SET CurrentNextSys = CurrentNextSys + ? WHERE AD_Sequence_ID = ?"
                        : "UPDATE AD_Sequence SET CurrentNext = CurrentNext + ? WHERE AD_Sequence_ID = ?";

                    using var update = connection.CreateCommand(updateSql);
                    update.CommandText = SqlParameterBinder.Bind(update, updateSql, [incrementNo, adSequenceId]);
                    update.ExecuteNonQuery();

                    connection.Commit();
                }
                else
                {
                    Log.Severe("No record found - " + tableName);
                }

                break; // EXIT
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, tableName + " - " + ex.Message, ex);
                try
                {
                    connection?.Rollback();
                }
                catch (Exception rollbackEx)
                {
                    Log.Finest(rollbackEx.Message);
                }
            }
            finally
            {
                connection?.Dispose();
            }
        }

        return retValue;
    }

    /// <summary>
    /// Builds the locking SELECT. PostgreSQL, Oracle and the generic path differ only in the lock clause, as in Java.
    /// </summary>
    private static string BuildSelectSql()
    {
        const string Columns = "SELECT CurrentNext, CurrentNextSys, IncrementNo, AD_Sequence_ID"
                               + " FROM AD_Sequence"
                               + " WHERE Name=?"
                               + " AND IsActive='Y' AND IsTableID='Y' AND IsAutoSequence='Y' ";

        if (DB.IsPostgreSQL())
        {
            return Columns + " FOR UPDATE OF AD_Sequence ";
        }

        if (DB.IsOracle())
        {
            return Columns + "FOR UPDATE";
        }

        // Any other dialect (for example SQLite): no explicit lock clause.
        return Columns;
    }

    /// <summary>
    /// Creates the AD_Sequence entry (and, in native-sequence mode, the database sequence) for a table.
    /// Port of the static Java <c>MSequence.createTableSequence(Properties, String, String)</c>.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="tableName">table name.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>true when the sequence exists/was created.</returns>
    /// <remarks>
    /// Java's <c>MSequence</c> is a <c>PO</c> subclass; the port declares it static, so the sequence row is written
    /// through the generated <c>X_AD_Sequence</c> row with the same values (client/organization 0, name, description,
    /// <c>IsTableID</c>).
    /// </remarks>
    public static bool CreateTableSequence(IDictionary<string, object?> ctx, string tableName, string? trxName)
    {
        if (MSysConfig.GetBooleanValue("SYSTEM_NATIVE_SEQUENCE", false))
        {
            var nextId = GetNextID(Env.GetAD_Client_ID(ctx), tableName, trxName);
            if (nextId == -1)
            {
                var nativeRow = new XSeq(ctx, 0, trxName);
                nativeRow.Set_ValueOfColumn("AD_Client_ID", 0);
                nativeRow.Set_ValueOfColumn("AD_Org_ID", 0);
                nativeRow.Name = tableName;
                nativeRow.Description = "Table " + tableName;
                nativeRow.IsTableID = "Y";
                nativeRow.SaveEx();
                nextId = 1000000;
            }

            return Compiere.Db.Core.CConnection.Get().GetDatabase()!.CreateSequence(tableName + "_SEQ", 1, 0,
                99999999, nextId, trxName);
        }

        var row = new XSeq(ctx, 0, trxName);
        row.Set_ValueOfColumn("AD_Client_ID", 0);
        row.Set_ValueOfColumn("AD_Org_ID", 0);
        row.Name = tableName;
        row.Description = "Table " + tableName;
        row.IsTableID = "Y";
        return row.Save();
    }
}
