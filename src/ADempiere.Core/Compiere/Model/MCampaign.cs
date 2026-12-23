using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Campaign dimension value (with id/value caches).
/// Port of <c>org.compiere.model.MCampaign</c>.
/// </summary>
public class MCampaign : X_C_Campaign
{
    private static readonly CCache<int, MCampaign> campaignCacheIds = new(Table_Name, 30);
    private static readonly CCache<string, MCampaign> campaignCacheValues = new(Table_Name, 30);

    /// <summary>Loads a campaign by ID.</summary>
    public MCampaign(IDictionary<string, object?> ctx, int cCampaignId, string? trxName = null)
        : base(ctx, cCampaignId, trxName)
    {
    }

    /// <summary>Creates a campaign from the current reader row.</summary>
    public MCampaign(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The cached campaign by id, or <see langword="null"/>.</summary>
    public static MCampaign? GetById(IDictionary<string, object?> ctx, int campaignId, string? trxName)
    {
        if (campaignId <= 0)
        {
            return null;
        }

        var cached = campaignCacheIds.Get(campaignId);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var campaign = new Query(ctx, Table_Name, COLUMNNAME_C_Campaign_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(campaignId)
            .First<MCampaign>();
        if (campaign is not null && campaign.GetID() > 0)
        {
            var clientId = Env.GetAD_Client_ID(ctx);
            var key = clientId + "#" + campaign.Value;
            campaignCacheValues.Put(key, campaign);
            campaignCacheIds.Put(campaign.GetID(), campaign);
        }

        return campaign;
    }

    /// <summary>The cached campaign by value, or <see langword="null"/>.</summary>
    public static MCampaign? GetByValue(IDictionary<string, object?> ctx, string? campaignValue, string? trxName)
    {
        if (campaignValue is null)
        {
            return null;
        }

        if (campaignCacheValues.Size() == 0)
        {
            GetAll(ctx, true);
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "#" + campaignValue;
        var campaign = campaignCacheValues.Get(key);
        if (campaign is not null && campaign.GetID() > 0)
        {
            return campaign;
        }

        campaign = new Query(ctx, Table_Name, COLUMNNAME_Value + "=?", trxName)
            .SetClient_ID()
            .SetParameters(campaignValue)
            .First<MCampaign>();
        if (campaign is not null && campaign.GetID() > 0)
        {
            campaignCacheValues.Put(key, campaign);
            campaignCacheIds.Put(campaign.GetID(), campaign);
        }

        return campaign;
    }

    /// <summary>All campaigns of the client (Java's cache condition preserved).</summary>
    public static List<MCampaign> GetAll(IDictionary<string, object?> ctx, bool resetCache)
    {
        if (resetCache || campaignCacheIds.Size() > 0)
        {
            var campaignList = new Query(Env.GetCtx(), Table_Name, null, null)
                .SetClient_ID()
                .SetOrderBy(COLUMNNAME_Name)
                .List<MCampaign>();
            foreach (var campaign in campaignList)
            {
                var clientId = Env.GetAD_Client_ID(ctx);
                var key = clientId + "#" + campaign.Value;
                campaignCacheIds.Put(campaign.Get_ValueAsInt(campaign.GetColumnIndex("C_Campaign_ID")), campaign);
                campaignCacheValues.Put(key, campaign);
            }

            return campaignList;
        }

        return [.. campaignCacheIds.Values()];
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        // Yamel Senih: tree insert moved to PO.
        // Value/name change.
        if (!newRecord && (Is_ValueChanged("Value") || Is_ValueChanged("Name")))
        {
            MAccount.UpdateValueDescription(GetCtx(),
                "C_Campaign_ID=" + Get_ValueAsInt(GetColumnIndex("C_Campaign_ID")), Get_TrxName());
        }

        return true;
    }
}
