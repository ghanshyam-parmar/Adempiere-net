using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Advertisement.
/// Port of <c>org.compiere.model.MAd</c>.
/// </summary>
/// <remarks>
/// Java's <c>addClick(HttpServletRequest)</c> receives the servlet request but does not use it; the port takes
/// <see cref="object"/> instead of the unported <c>javax.servlet</c> type and behaves identically.
/// </remarks>
public class MAd : X_CM_Ad
{
    /// <summary>Loads an advertisement by ID.</summary>
    public MAd(IDictionary<string, object?> ctx, int cmAdId, string? trxName = null)
        : base(ctx, cmAdId, trxName)
    {
    }

    /// <summary>Creates an advertisement from the current reader row.</summary>
    public MAd(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The current impression count (actual + start).</summary>
    public int GetCurrentImpression()
        => Get_ValueAsInt(GetColumnIndex("ActualImpression")) + Get_ValueAsInt(GetColumnIndex("StartImpression"));

    /// <summary>Increments the impression count and deactivates the ad when the maximum is reached.</summary>
    public void AddImpression()
    {
        Set_ValueNoCheck("ActualImpression",
            Get_ValueAsInt(GetColumnIndex("ActualImpression")) + 1);
        if (GetCurrentImpression() >= Get_ValueAsInt(GetColumnIndex("MaxImpression")))
        {
            Set_ValueNoCheck("IsActive", "N");
        }

        Save();
    }

    /// <summary>Returns the least-shown active advertisement of a category and records an impression.</summary>
    public static MAd? GetNext(IDictionary<string, object?> ctx, int cmAdCatId, string? trxName)
    {
        MAd? thisAd = null;
        var thisAds = GetAllIDs("CM_Ad",
            "ActualImpression+StartImpression<MaxImpression AND CM_Ad_Cat_ID=" + cmAdCatId, trxName);
        foreach (var adId in thisAds)
        {
            var tempAd = new MAd(ctx, adId, trxName);
            if (thisAd is null)
            {
                thisAd = tempAd;
            }

            if (tempAd.GetCurrentImpression() <= thisAd.GetCurrentImpression())
            {
                thisAd = tempAd;
            }
        }

        thisAd?.AddImpression();
        return thisAd;
    }

    /// <summary>Increments the click count (the request is unused, as in Java).</summary>
    public void AddClick(object? request)
    {
        Set_ValueNoCheck("ActualClick", Get_ValueAsInt(GetColumnIndex("ActualClick")) + 1);
        if (Get_ValueAsInt(GetColumnIndex("ActualClick")) > Get_ValueAsInt(GetColumnIndex("MaxClick")))
        {
            Set_ValueNoCheck("IsActive", "Y");
        }

        Save();
    }
}
