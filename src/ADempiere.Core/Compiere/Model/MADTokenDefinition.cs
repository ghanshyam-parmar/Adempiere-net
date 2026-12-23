using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Token definition.
/// Port of <c>org.compiere.model.MADTokenDefinition</c>.
/// </summary>
public class MADTokenDefinition : X_AD_TokenDefinition
{
    private static readonly CCache<int, MADTokenDefinition> definitionCacheIds = new(Table_Name, 30);
    private static readonly CCache<string, MADTokenDefinition> definitionCacheValues = new(Table_Name, 30);

    /// <summary>Loads a token definition by ID.</summary>
    public MADTokenDefinition(IDictionary<string, object?> ctx, int adTokenDefinitionId, string? trxName = null)
        : base(ctx, adTokenDefinitionId, trxName)
    {
    }

    /// <summary>Creates a token definition from the current reader row.</summary>
    public MADTokenDefinition(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the token definition by ID, or <see langword="null"/>.</summary>
    public static MADTokenDefinition? GetById(IDictionary<string, object?> ctx, int definitionId, string? trxName)
    {
        if (definitionId <= 0)
        {
            return null;
        }

        var definition = definitionCacheIds.Get(definitionId);
        if (definition is not null && definition.GetID() > 0)
        {
            return definition;
        }

        definition = new Query(ctx, Table_Name, COLUMNNAME_AD_TokenDefinition_ID + "=?", trxName)
            .SetParameters(definitionId)
            .First<MADTokenDefinition>();

        if (definition is not null && definition.GetID() > 0)
        {
            var clientId = Env.GetAD_Client_ID(ctx);
            var key = clientId + "#" + definition.Value;
            definitionCacheValues.Put(key, definition);
            definitionCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>Returns the token definition by token type, or <see langword="null"/>.</summary>
    public static MADTokenDefinition? GetByTokenType(IDictionary<string, object?> ctx, string? tokenType, string? trxName)
    {
        if (tokenType is null)
        {
            return null;
        }

        if (definitionCacheValues.Size() == 0)
        {
            GetAll(ctx, true, trxName);
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "#" + tokenType;
        var definition = definitionCacheValues.Get(key);
        if (definition is not null && definition.GetID() > 0)
        {
            return definition;
        }

        definition = new Query(ctx, Table_Name, COLUMNNAME_TokenType + "=? AND AD_Client_ID IN(0, ?)", trxName)
            .SetParameters(tokenType, clientId)
            .SetOrderBy(COLUMNNAME_AD_Client_ID + " DESC")
            .First<MADTokenDefinition>();

        if (definition is not null && definition.GetID() > 0)
        {
            definitionCacheValues.Put(key, definition);
            definitionCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>Loads (or returns) all token definitions.</summary>
    public static List<MADTokenDefinition> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        if (resetCache || definitionCacheIds.Size() > 0)
        {
            var definitionList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetClient_ID()
                .SetOrderBy(COLUMNNAME_Name)
                .List<MADTokenDefinition>();

            foreach (var definition in definitionList)
            {
                var clientId = Env.GetAD_Client_ID(ctx);
                var key = clientId + "#" + definition.Value;
                definitionCacheIds.Put(
                    definition.Get_ValueAsInt(definition.GetColumnIndex("AD_TokenDefinition_ID")), definition);
                definitionCacheValues.Put(key, definition);
            }

            return definitionList;
        }

        return [.. definitionCacheIds.Values()];
    }

    /// <inheritdoc />
    public override string ToString()
        => "MADTokenDefinition [getAD_TokenDefinition_ID()=" + Get_ValueAsInt(GetColumnIndex("AD_TokenDefinition_ID"))
           + ", getClassname()=" + Get_ValueAsString(GetColumnIndex("Classname"))
           + ", getName()=" + Name
           + ", getTokenType()=" + Get_ValueAsString(GetColumnIndex("TokenType"))
           + ", getValue()=" + Value + "]";
}
