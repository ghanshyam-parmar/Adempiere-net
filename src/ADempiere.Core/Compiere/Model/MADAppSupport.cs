using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Application support definition.
/// Port of <c>org.compiere.model.MADAppSupport</c>.
/// </summary>
public class MADAppSupport : X_AD_AppSupport
{
    private static readonly CCache<int, MADAppSupport> definitionCacheIds = new(Table_Name, 30);
    private static readonly CCache<string, MADAppSupport> definitionCacheValues = new(Table_Name, 30);

    private List<MADAppSupportPara>? defaultParametersList;

    /// <summary>Loads an application support definition by ID.</summary>
    public MADAppSupport(IDictionary<string, object?> ctx, int adAppSupportId, string? trxName = null)
        : base(ctx, adAppSupportId, trxName)
    {
    }

    /// <summary>Creates an application support definition from the current reader row.</summary>
    public MADAppSupport(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the definition by ID, or <see langword="null"/>.</summary>
    public static MADAppSupport? GetById(IDictionary<string, object?> ctx, int definitionId, string? trxName)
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

        definition = new Query(ctx, Table_Name, COLUMNNAME_AD_AppSupport_ID + "=?", trxName)
            .SetParameters(definitionId)
            .First<MADAppSupport>();

        if (definition is not null && definition.GetID() > 0)
        {
            var key = definition.Value ?? "";
            definitionCacheValues.Put(key, definition);
            definitionCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>Returns the definition by application type, or <see langword="null"/>.</summary>
    public static MADAppSupport? GetByApplicationType(IDictionary<string, object?> ctx, string? applicationType,
        string? trxName)
    {
        if (applicationType is null)
        {
            return null;
        }

        if (definitionCacheValues.Size() == 0)
        {
            GetAll(ctx, true, trxName);
        }

        var key = applicationType;
        var definition = definitionCacheValues.Get(key);
        if (definition is not null && definition.GetID() > 0)
        {
            return definition;
        }

        definition = new Query(ctx, Table_Name, COLUMNNAME_ApplicationType + "=?", trxName)
            .SetParameters(applicationType)
            .SetOrderBy(COLUMNNAME_IsDefault + ", " + COLUMNNAME_Value)
            .First<MADAppSupport>();

        if (definition is not null && definition.GetID() > 0)
        {
            definitionCacheValues.Put(key, definition);
            definitionCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>Loads (or returns) all application support definitions.</summary>
    public static List<MADAppSupport> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        if (resetCache || definitionCacheIds.Size() > 0)
        {
            var definitionList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetOrderBy(COLUMNNAME_Value)
                .List<MADAppSupport>();

            foreach (var definition in definitionList)
            {
                var key = definition.Value ?? "";
                definitionCacheIds.Put(
                    definition.Get_ValueAsInt(definition.GetColumnIndex("AD_AppSupport_ID")), definition);
                definitionCacheValues.Put(key, definition);
            }

            return definitionList;
        }

        return [.. definitionCacheIds.Values()];
    }

    /// <summary>The active default parameters of the definition.</summary>
    public List<MADAppSupportPara> GetDefaultParametersList()
    {
        defaultParametersList ??= new Query(GetCtx(), I_AD_AppSupport_Para.Table_Name,
                I_AD_AppSupport_Para.COLUMNNAME_AD_AppSupport_ID + " = ?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_AppSupport_ID")))
            .SetOnlyActiveRecords(true)
            .List<MADAppSupportPara>();

        return defaultParametersList;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MADAppSupport [getAD_AppSupport_ID()=" + Get_ValueAsInt(GetColumnIndex("AD_AppSupport_ID"))
           + ", getClassname()=" + Get_ValueAsString(GetColumnIndex("Classname"))
           + ", getName()=" + Name
           + ", getApplicationType()=" + Get_ValueAsString(GetColumnIndex("ApplicationType"))
           + ", getValue()=" + Value + "]";
}
