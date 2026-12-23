using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Interest area (newsletter/topic subscription).
/// Port of <c>org.compiere.model.MInterestArea</c>.
/// </summary>
public class MInterestArea : X_R_InterestArea
{
    private static readonly CCache<int, MInterestArea> s_cache = new("R_InterestArea", 5);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInterestArea));

    private int m_AD_User_ID = -1;
    private MContactInterest? m_ci;

    /// <summary>All active interest areas.</summary>
    public static MInterestArea[] GetAll(IDictionary<string, object?> ctx)
    {
        var list = new List<MInterestArea>();
        const string Sql = "SELECT * FROM R_InterestArea WHERE IsActive='Y'";
        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MInterestArea(ctx, reader, null));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        return [.. list];
    }

    /// <summary>Returns the cached interest area, loading it when needed.</summary>
    public static MInterestArea Get(IDictionary<string, object?> ctx, int rInterestAreaId)
    {
        var cached = s_cache.Get(rInterestAreaId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MInterestArea(ctx, rInterestAreaId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(rInterestAreaId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads an interest area by ID.</summary>
    public MInterestArea(IDictionary<string, object?> ctx, int rInterestAreaId, string? trxName = null)
        : base(ctx, rInterestAreaId, trxName)
    {
        if (rInterestAreaId == 0)
        {
            IsSelfService = "N";
        }
    }

    /// <summary>Creates an interest area from the current reader row.</summary>
    public MInterestArea(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The value, falling back to the name when empty.</summary>
    public string? GetValue()
    {
        var s = Value;
        return !string.IsNullOrEmpty(s) ? s : Name;
    }

    /// <inheritdoc />
    public override string ToString() => "MInterestArea[" + GetID() + " - " + Name + "]";

    /// <summary>Loads the subscription information for a user.</summary>
    public void SetSubscriptionInfo(int adUserId)
    {
        m_AD_User_ID = adUserId;
        m_ci = MContactInterest.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("R_InterestArea_ID")), adUserId,
            false, Get_TrxName());
    }

    /// <summary>Sets the user used for subscription information.</summary>
    public void SetAD_User_ID(int adUserId) => m_AD_User_ID = adUserId;

    /// <summary>The user used for subscription information.</summary>
    public int GetAD_User_ID() => m_AD_User_ID;

    /// <summary>The subscribe date, or <see langword="null"/>.</summary>
    public DateTime? GetSubscribeDate()
        => m_ci?.Get_ValueAsDateTime(m_ci.GetColumnIndex("SubscribeDate"));

    /// <summary>The opt-out date, or <see langword="null"/>.</summary>
    public DateTime? GetOptOutDate()
        => m_ci?.Get_ValueAsDateTime(m_ci.GetColumnIndex("OptOutDate"));

    /// <summary>Whether the user is subscribed.</summary>
    public bool IsSubscribed()
    {
        if (m_AD_User_ID <= 0 || m_ci is null)
        {
            return false;
        }

        return m_ci.IsSubscribed();
    }
}
