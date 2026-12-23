using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Private (per-user) record lock.
/// Port of <c>org.compiere.model.MPrivateAccess</c>.
/// </summary>
public class MPrivateAccess : X_AD_Private_Access
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPrivateAccess));

    /// <summary>Creates an empty lock (multi-key table).</summary>
    public MPrivateAccess(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates a lock from the current reader row.</summary>
    public MPrivateAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a lock for a user/table/record.</summary>
    public MPrivateAccess(IDictionary<string, object?> ctx, int adUserId, int adTableId, int recordId)
        : base(ctx, 0, null)
    {
        Set_ValueNoCheck("AD_User_ID", adUserId);
        Set_ValueNoCheck("AD_Table_ID", adTableId);
        Set_ValueNoCheck("Record_ID", recordId);
    }

    /// <summary>Returns the lock of a user on a record, or <see langword="null"/>.</summary>
    public static MPrivateAccess? Get(IDictionary<string, object?> ctx, int adUserId, int adTableId, int recordId)
    {
        const string Sql = "SELECT * FROM AD_Private_Access WHERE AD_User_ID=? AND AD_Table_ID=? AND Record_ID=?";

        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { adUserId, adTableId, recordId });
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MPrivateAccess(ctx, reader, null) : null;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "MPrivateAccess", ex);
            return null;
        }
    }

    /// <summary>The WHERE clause excluding records locked by other users.</summary>
    public static string GetLockedRecordWhere(int adTableId, int adUserId)
        => " NOT IN ( SELECT Record_ID FROM AD_Private_Access WHERE AD_Table_ID = "
           + adTableId + " AND AD_User_ID <> " + adUserId + " AND IsActive = 'Y' )";
}
