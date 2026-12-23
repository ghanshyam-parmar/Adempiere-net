using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Queue type definition.
/// Port of <c>org.compiere.model.MADQueueType</c>.
/// </summary>
public class MADQueueType : X_AD_QueueType
{
    private static readonly CCache<int, MADQueueType> queueTypeCacheIds = new(Table_Name, 30);
    private static readonly CCache<string, MADQueueType> queueTypeCacheValues = new(Table_Name, 30);

    /// <summary>Loads a queue type by ID.</summary>
    public MADQueueType(IDictionary<string, object?> ctx, int queueTypeId, string? trxName = null)
        : base(ctx, queueTypeId, trxName)
    {
    }

    /// <summary>Creates a queue type from the current reader row.</summary>
    public MADQueueType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the queue type by ID, or <see langword="null"/>.</summary>
    public static MADQueueType? GetById(IDictionary<string, object?> ctx, int definitionId, string? trxName)
    {
        if (definitionId <= 0)
        {
            return null;
        }

        var definition = queueTypeCacheIds.Get(definitionId);
        if (definition is not null && definition.GetID() > 0)
        {
            return definition;
        }

        definition = new Query(ctx, Table_Name, COLUMNNAME_AD_QueueType_ID + "=?", trxName)
            .SetParameters(definitionId)
            .First<MADQueueType>();

        if (definition is not null && definition.GetID() > 0)
        {
            var clientId = Env.GetAD_Client_ID(ctx);
            var key = clientId + "#" + definition.Value;
            queueTypeCacheValues.Put(key, definition);
            queueTypeCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>Returns the queue type by its code, or <see langword="null"/>.</summary>
    public static MADQueueType? GetByQueueType(IDictionary<string, object?> ctx, string? queueType, string? trxName)
    {
        if (queueType is null)
        {
            return null;
        }

        if (queueTypeCacheValues.Size() == 0)
        {
            GetAll(ctx, true, trxName);
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "#" + queueType;
        var definition = queueTypeCacheValues.Get(key);
        if (definition is not null && definition.GetID() > 0)
        {
            return definition;
        }

        definition = new Query(ctx, Table_Name, COLUMNNAME_QueueType + "=? AND AD_Client_ID IN(0, ?)", trxName)
            .SetParameters(queueType, clientId)
            .SetOrderBy(COLUMNNAME_AD_Client_ID + " DESC")
            .First<MADQueueType>();

        if (definition is not null && definition.GetID() > 0)
        {
            queueTypeCacheValues.Put(key, definition);
            queueTypeCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>Loads (or returns) all queue types.</summary>
    public static List<MADQueueType> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        if (resetCache || queueTypeCacheIds.Size() > 0)
        {
            var definitionList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetClient_ID()
                .SetOrderBy(COLUMNNAME_Name)
                .List<MADQueueType>();

            foreach (var definition in definitionList)
            {
                var clientId = Env.GetAD_Client_ID(ctx);
                var key = clientId + "#" + definition.Value;
                queueTypeCacheIds.Put(definition.Get_ValueAsInt(definition.GetColumnIndex("AD_QueueType_ID")), definition);
                queueTypeCacheValues.Put(key, definition);
            }

            return definitionList;
        }

        return [.. queueTypeCacheIds.Values()];
    }

    /// <inheritdoc />
    public override string ToString()
        => "MADQueueType [getAD_QueueType_ID()=" + Get_ValueAsInt(GetColumnIndex("AD_QueueType_ID"))
           + ", getClassname()=" + Get_ValueAsString(GetColumnIndex("Classname"))
           + ", getName()=" + Name
           + ", getQueueType()=" + Get_ValueAsString(GetColumnIndex("QueueType"))
           + ", getValue()=" + Value + "]";
}
