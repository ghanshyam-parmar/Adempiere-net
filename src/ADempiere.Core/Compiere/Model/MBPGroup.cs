using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Business-partner group.
/// Port of <c>org.compiere.model.MBPGroup</c>.
/// </summary>
/// <remarks>
/// Java's <c>afterSave</c>/<c>beforeDelete</c> call <c>insert_Accounting</c>/<c>delete_Accounting</c>, which the port's
/// <see cref="PO"/> does not provide yet (gated on <c>MAcctSchema</c>); those two hooks are documented deviations.
/// </remarks>
public class MBPGroup : X_C_BP_Group
{
    /// <summary>Priority base: same.</summary>
    public const string PRIORITYBASE_Same = "S";

    private static readonly CCache<int, MBPGroup> s_cache = new("BP_Group", 10);
    private static readonly CCache<int, MBPGroup> s_cacheDefault = new("BP_Group", 5);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MBPGroup));

    /// <summary>The group with the given id.</summary>
    public static MBPGroup Get(IDictionary<string, object?> ctx, int cBpGroupId) => Get(ctx, cBpGroupId, null);

    /// <summary>Returns the cached group, loading it when needed.</summary>
    public static MBPGroup Get(IDictionary<string, object?> ctx, int cBpGroupId, string? trxName)
    {
        var cached = s_cache.Get(cBpGroupId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MBPGroup(ctx, cBpGroupId, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(cBpGroupId, retValue);
        }

        return retValue;
    }

    /// <summary>The client's default group, or <see langword="null"/>.</summary>
    public static MBPGroup? GetDefault(IDictionary<string, object?> ctx)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        var cached = s_cacheDefault.Get(adClientId);
        if (cached is not null)
        {
            return cached;
        }

        const string Sql = "SELECT * FROM C_BP_Group g "
                           + "WHERE IsDefault='Y' AND AD_Client_ID=? "
                           + "ORDER BY IsActive DESC";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { adClientId });
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                cached = new MBPGroup(ctx, reader, null);
                if (cached.GetID() != 0)
                {
                    s_cacheDefault.Put(adClientId, cached);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        if (cached is null)
        {
            Log.Warning("No Default BP Group for AD_Client_ID=" + adClientId);
        }

        return cached;
    }

    /// <summary>The group of a business partner, or <see langword="null"/>.</summary>
    public static MBPGroup? GetOfBPartner(IDictionary<string, object?> ctx, int cBPartnerId)
    {
        const string Sql = "SELECT * FROM C_BP_Group g "
                           + "WHERE EXISTS (SELECT * FROM C_BPartner p "
                           + "WHERE p.C_BPartner_ID=? AND p.C_BP_Group_ID=g.C_BP_Group_ID)";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { cBPartnerId });
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                var retValue = new MBPGroup(ctx, reader, null);
                if (retValue.GetID() != 0)
                {
                    s_cache.Put(retValue.Get_ValueAsInt(retValue.GetColumnIndex("C_BP_Group_ID")), retValue);
                }

                return retValue;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        return null;
    }

    /// <summary>Loads a group by ID.</summary>
    public MBPGroup(IDictionary<string, object?> ctx, int cBpGroupId, string? trxName = null)
        : base(ctx, cBpGroupId, trxName)
    {
        if (cBpGroupId == 0)
        {
            IsConfidentialInfo = "N";
            IsDefault = "N";
            PriorityBase = PRIORITYBASE_Same;
        }
    }

    /// <summary>Creates a group from the current reader row.</summary>
    public MBPGroup(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The credit-watch percentage (90 when unset).</summary>
    public decimal? GetCreditWatchPercent() => CreditWatchPercent ?? 90m;

    /// <summary>The credit-watch ratio (percentage / 100, 0.90 when unset).</summary>
    public decimal GetCreditWatchRatio()
    {
        var bd = CreditWatchPercent;
        if (bd is not null && bd.Value != 0m)
        {
            return Math.Round(bd.Value / 100m, 2, MidpointRounding.AwayFromZero);
        }

        return 0.90m;
    }
}
