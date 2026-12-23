using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request status category.
/// Port of <c>org.compiere.model.MStatusCategory</c>.
/// </summary>
public class MStatusCategory : X_R_StatusCategory
{
    private static readonly CCache<int, MStatusCategory> s_cache = new("R_StatusCategory", 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MStatusCategory));

    private MStatus[]? m_status;

    /// <summary>The client's default category, or <see langword="null"/>.</summary>
    public static MStatusCategory? GetDefault(IDictionary<string, object?> ctx)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        const string Sql = "SELECT * FROM R_StatusCategory "
                           + "WHERE AD_Client_ID in (0,?) AND IsDefault='Y' "
                           + "ORDER BY AD_Client_ID DESC";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { adClientId });
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MStatusCategory(ctx, reader, null) : null;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
            return null;
        }
    }

    /// <summary>Creates the client's default category and assigns orphan statuses to it.</summary>
    public static MStatusCategory? CreateDefault(IDictionary<string, object?> ctx)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        var retValue = new MStatusCategory(ctx, 0, null);
        retValue.SetClientOrg(adClientId, 0);
        retValue.Name = Msg.GetMsg(ctx, "Standard");
        retValue.IsDefault = "Y";
        if (!retValue.Save())
        {
            return null;
        }

        var sql = "UPDATE R_Status SET R_StatusCategory_ID="
                  + retValue.Get_ValueAsInt(retValue.GetColumnIndex("R_StatusCategory_ID"))
                  + " WHERE R_StatusCategory_ID IS NULL AND AD_Client_ID=" + adClientId;
        var no = DB.ExecuteUpdate(sql, parameters: null, null);
        Log.Info("Default for AD_Client_ID=" + adClientId + " - Status #" + no);
        return retValue;
    }

    /// <summary>Returns the cached category, loading it when needed.</summary>
    public static MStatusCategory Get(IDictionary<string, object?> ctx, int rStatusCategoryId)
    {
        var cached = s_cache.Get(rStatusCategoryId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MStatusCategory(ctx, rStatusCategoryId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(rStatusCategoryId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads a status category by ID.</summary>
    public MStatusCategory(IDictionary<string, object?> ctx, int rStatusCategoryId, string? trxName = null)
        : base(ctx, rStatusCategoryId, trxName)
    {
        if (rStatusCategoryId == 0)
        {
            IsDefault = "N";
        }
    }

    /// <summary>Creates a status category from the current reader row.</summary>
    public MStatusCategory(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The statuses of this category, ordered by sequence.</summary>
    public MStatus[] GetStatus(bool reload)
    {
        if (m_status is not null && !reload)
        {
            return m_status;
        }

        const string Sql = "SELECT * FROM R_Status WHERE R_StatusCategory_ID=? ORDER BY SeqNo";
        var list = new List<MStatus>();
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { Get_ValueAsInt(GetColumnIndex("R_StatusCategory_ID")) });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MStatus(GetCtx(), reader, null));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        m_status = [.. list];
        return m_status;
    }

    /// <summary>The default status id: first active default, else the first active status, else 0.</summary>
    public int GetDefaultR_Status_ID()
    {
        if (m_status is null)
        {
            GetStatus(false);
        }

        foreach (var status in m_status!)
        {
            if (status.IsDefault == "Y" && status.IsActive == "Y")
            {
                return status.Get_ValueAsInt(status.GetColumnIndex("R_Status_ID"));
            }
        }

        if (m_status!.Length > 0 && m_status[0].IsActive == "Y")
        {
            return m_status[0].Get_ValueAsInt(m_status[0].GetColumnIndex("R_Status_ID"));
        }

        return 0;
    }

    /// <inheritdoc />
    public override string ToString() => "RStatusCategory[" + GetID() + "-" + Name + "]";
}
