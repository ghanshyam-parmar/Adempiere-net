using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Activity dimension value (with id/value caches).
/// Port of <c>org.compiere.model.MActivity</c>.
/// </summary>
public class MActivity : X_C_Activity
{
    private static readonly CCache<int, MActivity> activityCacheIds = new(Table_Name, 30);
    private static readonly CCache<string, MActivity> activityCacheValues = new(Table_Name, 30);

    /// <summary>The activity by id (deprecated form).</summary>
    [Obsolete("Use GetById")]
    public static MActivity? Get(IDictionary<string, object?> ctx, int activityId) => GetById(ctx, activityId, null);

    /// <summary>The cached activity by id, or <see langword="null"/>.</summary>
    public static MActivity? GetById(IDictionary<string, object?> ctx, int activityId, string? trxName)
    {
        if (activityId <= 0)
        {
            return null;
        }

        var cached = activityCacheIds.Get(activityId);
        if (cached is not null && cached.GetID() > 0)
        {
            return cached;
        }

        var activity = new Query(ctx, Table_Name, COLUMNNAME_C_Activity_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(activityId)
            .First<MActivity>();
        if (activity is not null && activity.GetID() > 0)
        {
            var clientId = Env.GetAD_Client_ID(ctx);
            var key = clientId + "#" + activity.Value;
            activityCacheValues.Put(key, activity);
            activityCacheIds.Put(activity.GetID(), activity);
        }

        return activity;
    }

    /// <summary>The cached activity by value, or <see langword="null"/>.</summary>
    public static MActivity? GetByValue(IDictionary<string, object?> ctx, string? activityValue, string? trxName)
    {
        if (activityValue is null)
        {
            return null;
        }

        if (activityCacheValues.Size() == 0)
        {
            GetAll(ctx, true, trxName);
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "#" + activityValue;
        var activity = activityCacheValues.Get(key);
        if (activity is not null && activity.GetID() > 0)
        {
            return activity;
        }

        activity = new Query(ctx, Table_Name, COLUMNNAME_Value + "=?", trxName)
            .SetClient_ID()
            .SetParameters(activityValue)
            .First<MActivity>();
        if (activity is not null && activity.GetID() > 0)
        {
            activityCacheValues.Put(key, activity);
            activityCacheIds.Put(activity.GetID(), activity);
        }

        return activity;
    }

    /// <summary>All activities of the client (Java's cache condition preserved).</summary>
    public static List<MActivity> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        if (resetCache || activityCacheIds.Size() > 0)
        {
            var activitiesList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetClient_ID()
                .SetOrderBy(COLUMNNAME_Name)
                .List<MActivity>();
            foreach (var activity in activitiesList)
            {
                var clientId = Env.GetAD_Client_ID(ctx);
                var key = clientId + "#" + activity.Value;
                activityCacheIds.Put(activity.Get_ValueAsInt(activity.GetColumnIndex("C_Activity_ID")), activity);
                activityCacheValues.Put(key, activity);
            }

            return activitiesList;
        }

        return [.. activityCacheIds.Values()];
    }

    /// <summary>Loads an activity by ID.</summary>
    public MActivity(IDictionary<string, object?> ctx, int cActivityId, string? trxName = null)
        : base(ctx, cActivityId, trxName)
    {
    }

    /// <summary>Creates an activity from the current reader row.</summary>
    public MActivity(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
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
                "C_Activity_ID=" + Get_ValueAsInt(GetColumnIndex("C_Activity_ID")), Get_TrxName());
        }

        return true;
    }
}
