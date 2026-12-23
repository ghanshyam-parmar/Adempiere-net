using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Change log entry for an audited column.
/// Port of <c>org.compiere.model.MChangeLog</c>.
/// </summary>
public class MChangeLog : X_AD_ChangeLog
{
    /// <summary>Marker for a NULL value.</summary>
    public const string NULL = "NULL";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MChangeLog));
    private static int[]? s_changeLog;

    /// <summary>Loads a change log entry by ID.</summary>
    public MChangeLog(IDictionary<string, object?> ctx, int adChangeLogId, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        ArgumentNullException.ThrowIfNull(ctx);
    }

    /// <summary>Creates a change log entry from the current reader row.</summary>
    public MChangeLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Backward-compatible constructor (Java's deprecated overload).</summary>
    public MChangeLog(
        IDictionary<string, object?> ctx,
        int adChangeLogId,
        string? trxName,
        int adSessionId,
        int adTableId,
        int adColumnId,
        int recordId,
        int adClientId,
        int adOrgId,
        object? oldValue,
        object? newValue)
        : this(ctx, adChangeLogId, trxName, adSessionId, adTableId, adColumnId, recordId, adClientId, adOrgId,
            oldValue, newValue, null)
    {
    }

    /// <summary>Full constructor.</summary>
    public MChangeLog(
        IDictionary<string, object?> ctx,
        int adChangeLogId,
        string? trxName,
        int adSessionId,
        int adTableId,
        int adColumnId,
        int recordId,
        int adClientId,
        int adOrgId,
        object? oldValue,
        object? newValue,
        string? eventName)
        : base(ctx, 0, trxName)
    {
        if (adChangeLogId == 0)
        {
            adChangeLogId = DB.GetNextID(adClientId, Table_Name, trxName);
            if (adChangeLogId <= 0)
            {
                Log.Severe("No NextID (" + adChangeLogId + ")");
            }
        }

        Set_ValueNoCheck("AD_ChangeLog_ID", adChangeLogId);
        Set_TrxName(trxName);
        Set_ValueNoCheck("AD_Session_ID", adSessionId);
        Set_ValueNoCheck("AD_Table_ID", adTableId);
        Set_ValueNoCheck("AD_Column_ID", adColumnId);
        Set_ValueNoCheck("Record_ID", recordId);
        SetClientOrg(adClientId, adOrgId);
        SetOldValue(oldValue);
        SetNewValue(newValue);
        Set_ValueNoCheck("EventChangeLog", eventName);
    }

    /// <summary>Returns whether changes are tracked for a table.</summary>
    public static bool IsLogged(int adTableId)
    {
        if (s_changeLog is null || s_changeLog.Length == 0)
        {
            FillChangeLog();
        }

        return Array.BinarySearch(s_changeLog!, adTableId) >= 0;
    }

    /// <summary>Clears the logged-tables cache.</summary>
    public static void ResetCache() => s_changeLog = null;

    /// <summary>Loads the tables that are logged.</summary>
    private static void FillChangeLog()
    {
        var list = new List<int>(40);
        const string Sql = "SELECT t.AD_Table_ID FROM AD_Table t "
                           + "WHERE t.IsChangeLog='Y'"
                           + " OR EXISTS (SELECT * FROM AD_Column c "
                           + "WHERE t.AD_Table_ID=c.AD_Table_ID AND c.ColumnName='EntityType') "
                           + "ORDER BY t.AD_Table_ID";

        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(reader.GetInt32(0));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        s_changeLog = [.. list];
        Log.Info("#" + s_changeLog.Length);
    }

    /// <summary>Sets the old value; NULL becomes the marker.</summary>
    public void SetOldValue(object? oldValue)
        => Set_ValueNoCheck("OldValue", oldValue?.ToString() ?? NULL);

    /// <summary>Whether the old value is null.</summary>
    public bool IsOldNull()
    {
        var value = Get_ValueAsString("OldValue");
        return value is null || value == NULL;
    }

    /// <summary>Sets the new value; NULL becomes the marker.</summary>
    public void SetNewValue(object? newValue)
        => Set_ValueNoCheck("NewValue", newValue?.ToString() ?? NULL);

    /// <summary>Whether the new value is null.</summary>
    public bool IsNewNull()
    {
        var value = Get_ValueAsString("NewValue");
        return value is null || value == NULL;
    }
}
