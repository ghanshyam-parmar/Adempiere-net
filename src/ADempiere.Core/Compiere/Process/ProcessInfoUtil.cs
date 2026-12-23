using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Loads and stores process information (summary, logs, parameters) from <c>AD_PInstance*</c>.
/// Port of <c>org.compiere.process.ProcessInfoUtil</c>.
/// </summary>
public class ProcessInfoUtil
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ProcessInfoUtil));

    /// <summary>Loads the summary of an instance, retrying while the result is not available.</summary>
    public static void SetSummaryFromDB(ProcessInfo pi)
    {
        const int SleepTime = 2000; // 2 seconds
        const int NoRetry = 5; // 10 seconds total
        const string Sql = "SELECT Result, ErrorMsg FROM AD_PInstance "
                           + "WHERE AD_PInstance_ID=?"
                           + " AND Result IS NOT NULL";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { pi.GetAD_PInstance_ID() });

            for (var noTry = 0; noTry < NoRetry; noTry++)
            {
                using (var reader = statement.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        // We have a result.
                        var result = reader.GetInt32(0);
                        if (result == 1)
                        {
                            pi.SetSummary(Msg.GetMsg(Env.GetCtx(), "Success"));
                        }
                        else
                        {
                            pi.SetSummary(Msg.GetMsg(Env.GetCtx(), "Failure"), true);
                        }

                        var message = reader.IsDBNull(1) ? null : reader.GetString(1);

                        if (message is not null)
                        {
                            pi.AddSummary("  (" + Msg.ParseTranslation(Env.GetCtx(), message) + ")");
                        }

                        return;
                    }
                }

                // Sleep.
                try
                {
                    Log.Fine("sleeping");
                    Thread.Sleep(SleepTime);
                }
                catch (ThreadInterruptedException ie)
                {
                    Log.Log(LogLevel.Severe, "Sleep Thread", ie);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
            pi.SetSummary(ex.Message, true);
            return;
        }

        pi.SetSummary(Msg.GetMsg(Env.GetCtx(), "Timeout"), true);
    }

    /// <summary>Loads the log entries of an instance (does not overwrite an existing log).</summary>
    public static void SetLogFromDB(ProcessInfo pi)
    {
        // Check if the log already exists - don't overwrite or duplicate.
        if (pi.GetLogList() is not null && pi.GetLogList()!.Count > 0)
        {
            return;
        }

        const string Sql = "SELECT AD_PInstance_Log_ID, P_ID, P_Date, P_Number, P_Msg "
                           + "FROM AD_PInstance_Log "
                           + "WHERE AD_PInstance_ID=? "
                           + "ORDER BY AD_PInstance_Log_ID";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { pi.GetAD_PInstance_ID() });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                pi.AddLog(reader.GetInt32(0), reader.GetInt32(1),
                    reader.IsDBNull(2) ? null : reader.GetDateTime(2),
                    reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "setLogFromDB", ex);
        }
    }

    /// <summary>Saves the log entries of an instance into <c>AD_PInstance_Log</c>.</summary>
    public static void SaveLogToDB(ProcessInfo pi)
    {
        var logs = pi.GetLogs();
        if (logs is null || logs.Length == 0)
        {
            return;
        }

        if (pi.GetAD_PInstance_ID() == 0)
        {
            return;
        }

        foreach (var log in logs)
        {
            var sql = new System.Text.StringBuilder("INSERT INTO AD_PInstance_Log "
                                                   + "(AD_PInstance_ID, AD_PInstance_Log_ID, P_Date, P_ID, P_Number, P_Msg)"
                                                   + " VALUES (");
            sql.Append(pi.GetAD_PInstance_ID()).Append(',')
                .Append(log.GetLog_ID()).Append(',');

            if (log.GetP_Date() is null)
            {
                sql.Append("NULL,");
            }
            else
            {
                sql.Append(DB.To_Date(log.GetP_Date()!.Value, false)).Append(',');
            }

            if (log.GetP_ID() == 0)
            {
                sql.Append("NULL,");
            }
            else
            {
                sql.Append(log.GetP_ID()).Append(',');
            }

            if (log.GetP_Number() is null)
            {
                sql.Append("NULL,");
            }
            else
            {
                sql.Append(log.GetP_Number()!.Value
                    .ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(',');
            }

            if (log.GetP_Msg() is null)
            {
                sql.Append("NULL)");
            }
            else
            {
                sql.Append(DB.To_String(log.GetP_Msg(), 2000)).Append(')');
            }

            DB.ExecuteUpdate(sql.ToString(), parameters: null, null);
        }
    }

    /// <summary>Loads the parameters of an instance from <c>AD_PInstance_Para</c>.</summary>
    public static void SetParameterFromDB(ProcessInfo pi)
    {
        var list = new List<ProcessInfoParameter>();
        const string Sql = "SELECT p.ParameterName,"                     //  1
                           + " p.P_String,p.P_String_To, p.P_Number,p.P_Number_To," //  2/3 4/5
                           + " p.P_Date,p.P_Date_To, p.Info,p.Info_To, "   //  6/7 8/9
                           + " i.AD_Client_ID, i.AD_Org_ID, i.AD_User_ID " // 10..12
                           + "FROM AD_PInstance_Para p"
                           + " INNER JOIN AD_PInstance i ON (p.AD_PInstance_ID=i.AD_PInstance_ID) "
                           + "WHERE p.AD_PInstance_ID=? "
                           + "ORDER BY p.SeqNo";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { pi.GetAD_PInstance_ID() });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var parameterName = reader.IsDBNull(0) ? null : reader.GetString(0);

                // String.
                object? parameter = reader.IsDBNull(1) ? null : reader.GetString(1);
                object? parameterTo = reader.IsDBNull(2) ? null : reader.GetString(2);

                // BigDecimal.
                if (parameter is null && parameterTo is null)
                {
                    parameter = reader.IsDBNull(3) ? null : reader.GetDecimal(3);
                    parameterTo = reader.IsDBNull(4) ? null : reader.GetDecimal(4);
                }

                // Timestamp.
                if (parameter is null && parameterTo is null)
                {
                    parameter = reader.IsDBNull(5) ? null : reader.GetDateTime(5);
                    parameterTo = reader.IsDBNull(6) ? null : reader.GetDateTime(6);
                }

                // Info.
                var info = reader.IsDBNull(7) ? null : reader.GetString(7);
                var infoTo = reader.IsDBNull(8) ? null : reader.GetString(8);

                list.Add(new ProcessInfoParameter(parameterName, parameter, parameterTo, info, infoTo));

                if (parameterName == "Selection" && parameter is not null && "Y".Equals(parameter))
                {
                    pi.SetIsSelection(true);
                }

                if (pi.GetAD_Client_IDOrNull() is null)
                {
                    pi.SetAD_Client_ID(reader.GetInt32(9));
                }

                if (pi.GetAD_User_IDOrNull() is null)
                {
                    pi.SetAD_User_ID(reader.GetInt32(11));
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        pi.SetParameter([.. list]);
    }
}
