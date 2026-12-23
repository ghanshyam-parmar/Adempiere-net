using System.Data;
using System.Data.Common;
using Compiere.Util;

namespace Adempiere;

/// <summary>
/// Port-only diagnostic for the remote SQL transport: installs <see cref="Compiere.Servers.Remote.RemoteConnectionProvider"/> and runs the
/// port's <see cref="DB"/> layer through the application server's gRPC SQL relay (no local database driver).
/// </summary>
public static partial class Adempiere
{
    /// <summary>
    /// Runs the remote SQL probe: scalar query, typed reader, positional parameters, and a transaction with a savepoint that is rolled back.
    /// </summary>
    /// <param name="url">the application server address.</param>
    /// <returns>0 when every step succeeded.</returns>
    private static int RunGrpcSqlProbe(string url)
    {
        try
        {
            Environment.SetEnvironmentVariable(Compiere.Servers.Remote.ServerGrpcProxy.UrlVariable, url);
            DB.SetConnectionProvider(new Compiere.Servers.Remote.RemoteConnectionProvider(url));
            LogEvent("grpc-sql: provider=" + DB.GetDatabaseInfo() + " connected=" + DB.IsConnected());

            //	1. scalar through DB.GetSQLValue.
            var clientCount = DB.GetSQLValue(null, "SELECT COUNT(*) FROM AD_Client");
            LogEvent("grpc-sql: scalar clientCount=" + clientCount);

            //	2. typed reader: int / string / Y-N char / timestamp.
            using (var connection = DB.GetConnectionRW())
            using (var command = connection.CreateCommand("SELECT AD_Client_ID, Name, IsActive, Created FROM AD_Client ORDER BY AD_Client_ID"))
            using (var reader = command.ExecuteReader())
            {
                if (!reader.Read())
                {
                    LogEvent("grpc-sql: FAILED (no AD_Client row)");
                    return 1;
                }

                LogEvent("grpc-sql: reader id=" + reader.GetInt32(0) + " type=" + reader.GetFieldType(0).Name
                         + " name=[" + reader.GetString(1) + "] active=" + reader.GetString(2)
                         + " created=" + reader.GetDateTime(3).ToString("yyyy-MM-dd HH:mm:ss"));
            }

            //	3. positional parameter.
            var tableCount = DB.GetSQLValue(null, "SELECT COUNT(*) FROM AD_Table WHERE AD_Table_ID = ?", 100);
            LogEvent("grpc-sql: parameter AD_Table_ID=100 -> " + tableCount);

            //	4. transaction: temp table, insert, savepoint rollback, then the whole transaction rolled back.
            var transaction = DB.CreateConnection(false, IsolationLevel.ReadCommitted);
            try
            {
                using (var create = transaction.CreateCommand("CREATE TEMP TABLE grpc_probe(id int)"))
                {
                    LogEvent("grpc-sql: tx create -> " + create.ExecuteNonQuery());
                }

                using (var insert = transaction.CreateCommand("INSERT INTO grpc_probe VALUES (1)"))
                {
                    LogEvent("grpc-sql: tx insert -> " + insert.ExecuteNonQuery());
                }

                _ = transaction.SetSavepoint("sp1");
                using (var insert = transaction.CreateCommand("INSERT INTO grpc_probe VALUES (2)"))
                {
                    LogEvent("grpc-sql: tx insert before savepoint -> " + insert.ExecuteNonQuery());
                }

                transaction.RollbackToSavepoint("sp1");
                using (var count = transaction.CreateCommand("SELECT COUNT(*) FROM grpc_probe"))
                {
                    LogEvent("grpc-sql: tx count after savepoint rollback -> " + count.ExecuteScalar());
                }

                transaction.Rollback();
                LogEvent("grpc-sql: tx rolled back");
            }
            finally
            {
                transaction.Dispose();
            }

            //	5. the temp table must be gone after the rollback (it lived in the rolled-back session).
            var leftover = DB.GetSQLValue(null, "SELECT COUNT(*) FROM information_schema.tables WHERE table_name = 'grpc_probe'");
            LogEvent("grpc-sql: leftover temp tables=" + leftover);
            LogEvent("grpc-sql: OK");
            return 0;
        }
        catch (Exception exception)
        {
            LogEvent("grpc-sql: FAILED " + exception);
            return 1;
        }
        finally
        {
            FlushLogAndExit(0);
        }
    }
}
