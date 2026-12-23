using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request status.
/// Port of <c>org.compiere.model.MStatus</c>.
/// </summary>
public class MStatus : X_R_Status
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MStatus));
    private static readonly CCache<int, MStatus> s_cache = new("R_Status", 10);
    private static readonly CCache<int, MStatus> s_cacheDefault = new("R_Status", 10);

    /// <summary>Returns the cached status, or <see langword="null"/>.</summary>
    public static MStatus? Get(IDictionary<string, object?> ctx, int rStatusId)
    {
        if (rStatusId == 0)
        {
            return null;
        }

        var cached = s_cache.Get(rStatusId);
        if (cached is null)
        {
            cached = new MStatus(ctx, rStatusId, null);
            s_cache.Put(rStatusId, cached);
        }

        return cached;
    }

    /// <summary>Returns the default status of a request type, or <see langword="null"/>.</summary>
    public static MStatus? GetDefault(IDictionary<string, object?> ctx, int rRequestTypeId)
    {
        var cached = s_cacheDefault.Get(rRequestTypeId);
        if (cached is not null)
        {
            return cached;
        }

        // Get new.
        const string Sql = "SELECT * FROM R_Status s "
                           + "WHERE EXISTS (SELECT * FROM R_RequestType rt "
                           + "WHERE rt.R_StatusCategory_ID=s.R_StatusCategory_ID"
                           + " AND rt.R_RequestType_ID=?)"
                           + " AND IsDefault='Y' "
                           + "ORDER BY SeqNo";

        MStatus? retValue = null;
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { rRequestTypeId });
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                retValue = new MStatus(ctx, reader, null);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        if (retValue is not null)
        {
            s_cacheDefault.Put(rRequestTypeId, retValue);
        }

        return retValue;
    }

    /// <summary>The closed, active statuses of the current client.</summary>
    public static MStatus[] GetClosed(IDictionary<string, object?> ctx)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        const string Sql = "SELECT * FROM R_Status "
                           + "WHERE AD_Client_ID=? AND IsActive='Y' AND IsClosed='Y' "
                           + "ORDER BY Value";

        var list = new List<MStatus>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { adClientId });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MStatus(ctx, reader, null));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        return [.. list];
    }

    /// <summary>Loads a status by ID.</summary>
    public MStatus(IDictionary<string, object?> ctx, int rStatusId, string? trxName = null)
        : base(ctx, rStatusId, trxName)
    {
        if (rStatusId == 0)
        {
            IsClosed = "N";
            IsDefault = "N";
            IsFinalClose = "N";
            IsOpen = "N";
            IsWebCanUpdate = "Y";
        }
    }

    /// <summary>Creates a status from the current reader row.</summary>
    public MStatus(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (IsOpen == "Y" && IsClosed == "Y")
        {
            Set_ValueNoCheck("IsClosed", "N");
        }

        if (IsFinalClose == "Y" && IsClosed != "Y")
        {
            Set_ValueNoCheck("IsFinalClose", "N");
        }

        if (IsWebCanUpdate != "Y" && Get_ValueAsInt(GetColumnIndex("Update_Status_ID")) != 0)
        {
            Set_ValueNoCheck("Update_Status_ID", 0);
        }

        if (Get_ValueAsInt(GetColumnIndex("TimeoutDays")) == 0
            && Get_ValueAsInt(GetColumnIndex("Next_Status_ID")) != 0)
        {
            Set_ValueNoCheck("Next_Status_ID", 0);
        }

        return true;
    }

    /// <inheritdoc />
    public override string ToString() => "MStatus[" + GetID() + "-" + Name + "]";
}
