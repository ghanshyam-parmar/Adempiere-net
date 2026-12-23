using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Contact interest (subscription of a user to an interest area).
/// Port of <c>org.compiere.model.MContactInterest</c>.
/// </summary>
public class MContactInterest : X_R_ContactInterest
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MContactInterest));

    /// <summary>Returns the interest, creating an unsaved one when missing.</summary>
    public static MContactInterest Get(IDictionary<string, object?> ctx, int rInterestAreaId, int adUserId,
        bool isActive, string? trxName)
    {
        const string WhereClause = I_R_ContactInterest.COLUMNNAME_R_InterestArea_ID + "=? AND "
                                   + I_R_ContactInterest.COLUMNNAME_AD_User_ID + "=?";
        var retValue = new Query(ctx, I_R_ContactInterest.Table_Name, WhereClause, trxName)
            .SetParameters(rInterestAreaId, adUserId)
            .First<MContactInterest>();

        if (retValue is null)
        {
            retValue = new MContactInterest(ctx, rInterestAreaId, adUserId, isActive, trxName);
            Log.Fine("NOT found - " + retValue);
        }
        else
        {
            Log.Fine("Found - " + retValue);
        }

        return retValue;
    }

    /// <summary>Creates an empty interest (multi-key table).</summary>
    public MContactInterest(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates an interest for an area and user.</summary>
    public MContactInterest(IDictionary<string, object?> ctx, int rInterestAreaId, int adUserId, bool isActive,
        string? trxName)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck("R_InterestArea_ID", rInterestAreaId);
        Set_ValueNoCheck("AD_User_ID", adUserId);
        Set_ValueNoCheck("IsActive", isActive ? "Y" : "N");
    }

    /// <summary>Creates an interest from the current reader row.</summary>
    public MContactInterest(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the opt-out date (defaulting to now) and deactivates the interest.</summary>
    public void SetOptOutDate(DateTime? optOutDate)
    {
        optOutDate ??= DateTime.Now;
        Log.Fine("" + optOutDate);
        Set_ValueNoCheck("OptOutDate", optOutDate);
        Set_ValueNoCheck("IsActive", "N");
    }

    /// <summary>Unsubscribes (stamps the opt-out date).</summary>
    public void Unsubscribe() => SetOptOutDate(null);

    /// <summary>Whether the user opted out.</summary>
    public bool IsOptOut() => Get_ValueAsDateTime(GetColumnIndex("OptOutDate")) is not null;

    /// <summary>Sets the subscribe date (defaulting to now), clearing the opt-out.</summary>
    public void SetSubscribeDate(DateTime? subscribeDate)
    {
        subscribeDate ??= DateTime.Now;
        Log.Fine("" + subscribeDate);
        Set_ValueNoCheck("SubscribeDate", subscribeDate);
        Set_ValueNoCheck("OptOutDate", null);
        Set_ValueNoCheck("IsActive", "Y");
    }

    /// <summary>Subscribes (stamps the subscribe date and activates).</summary>
    public void Subscribe()
    {
        SetSubscribeDate(null);
        if (IsActive != "Y")
        {
            Set_ValueNoCheck("IsActive", "Y");
        }
    }

    /// <summary>Subscribes or unsubscribes.</summary>
    public void Subscribe(bool subscribe)
    {
        if (subscribe)
        {
            SetSubscribeDate(null);
        }
        else
        {
            SetOptOutDate(null);
        }
    }

    /// <summary>Whether the user is actively subscribed.</summary>
    public bool IsSubscribed() => IsActive == "Y" && Get_ValueAsDateTime(GetColumnIndex("OptOutDate")) is null;

    /// <inheritdoc />
    public override string ToString()
        => "MContactInterest[" + "R_InterestArea_ID=" + Get_ValueAsInt(GetColumnIndex("R_InterestArea_ID"))
           + ",AD_User_ID=" + Get_ValueAsInt(GetColumnIndex("AD_User_ID"))
           + ",Subscribed=" + IsSubscribed()
           + "]";
}
