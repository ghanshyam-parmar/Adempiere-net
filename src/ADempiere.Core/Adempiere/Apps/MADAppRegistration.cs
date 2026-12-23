using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Apps;

/// <summary>
/// Application registration (integration credentials and parameters).
/// Port of <c>org.adempiere.apps.MADAppRegistration</c>.
/// </summary>
public class MADAppRegistration : X_AD_AppRegistration
{
    private static readonly CCache<int, MADAppRegistration> definitionCacheIds = new(Table_Name, 30);
    private static readonly CCache<string, MADAppRegistration> definitionCacheValues = new(Table_Name, 30);

    private Dictionary<string, MADAppRegistrationPara>? parameters;

    /// <summary>Loads a registration by ID.</summary>
    public MADAppRegistration(IDictionary<string, object?> ctx, int adAppRegistrationId, string? trxName = null)
        : base(ctx, adAppRegistrationId, trxName)
    {
    }

    /// <summary>Creates a registration from the current reader row.</summary>
    public MADAppRegistration(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The cached registration by ID, or <see langword="null"/>.</summary>
    public static MADAppRegistration? GetById(IDictionary<string, object?> ctx, int registrationId, string? trxName)
    {
        if (registrationId <= 0)
        {
            return null;
        }

        var definition = definitionCacheIds.Get(registrationId);
        if (definition is not null && definition.GetID() > 0)
        {
            return definition;
        }

        definition = new Query(ctx, Table_Name, COLUMNNAME_AD_AppRegistration_ID + "=?", trxName)
            .SetParameters(registrationId)
            .First<MADAppRegistration>();
        if (definition is not null && definition.GetID() > 0)
        {
            definitionCacheValues.Put(definition.Value ?? "", definition);
            definitionCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>The cached registration by application type, or <see langword="null"/>.</summary>
    public static MADAppRegistration? GetByApplicationType(IDictionary<string, object?> ctx,
        string? applicationType, string? trxName)
    {
        if (applicationType is null)
        {
            return null;
        }

        if (definitionCacheValues.Size() == 0)
        {
            GetAll(ctx, true, trxName);
        }

        var definition = definitionCacheValues.Get(applicationType);
        if (definition is not null && definition.GetID() > 0)
        {
            return definition;
        }

        definition = new Query(ctx, Table_Name, COLUMNNAME_ApplicationType + "=?", trxName)
            .SetParameters(applicationType)
            .SetOrderBy(COLUMNNAME_Value)
            .First<MADAppRegistration>();

        if (definition is not null && definition.GetID() > 0)
        {
            definitionCacheValues.Put(applicationType, definition);
            definitionCacheIds.Put(definition.GetID(), definition);
        }

        return definition;
    }

    /// <summary>All registrations (optionally resetting the cache).</summary>
    public static List<MADAppRegistration> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        if (resetCache || definitionCacheIds.Size() == 0)
        {
            var definitionList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetOrderBy(COLUMNNAME_Value)
                .List<MADAppRegistration>();
            foreach (var definition in definitionList)
            {
                definitionCacheIds.Put(definition.GetID(), definition);
                definitionCacheValues.Put(definition.Value ?? "", definition);
            }

            return definitionList;
        }

        return [.. definitionCacheIds.Values()];
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache()
    {
        definitionCacheIds.Clear();
        definitionCacheValues.Clear();
    }

    /// <summary>A parameter value by name, or <see langword="null"/>.</summary>
    public string? GetParameterValue(string? parameterName)
    {
        if (parameters is null)
        {
            LoadParameters();
        }

        return parameters!.GetValueOrDefault(parameterName ?? "")?.ParameterValue;
    }

    /// <summary>A parameter type by name, or <see langword="null"/>.</summary>
    public string? GetParameterType(string? parameterName)
    {
        if (parameters is null)
        {
            LoadParameters();
        }

        return parameters!.GetValueOrDefault(parameterName ?? "")?.ParameterType;
    }

    private void LoadParameters()
    {
        parameters = [];
        var list = new Query(GetCtx(), I_AD_AppRegistration_Para.Table_Name,
                COLUMNNAME_AD_AppRegistration_ID + " = ?", Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_AppRegistration_ID")))
            .List<MADAppRegistrationPara>();
        foreach (var parameter in list)
        {
            parameters[parameter.ParameterName ?? ""] = parameter;
        }
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            var defaultParametersList = MADAppSupport.GetById(GetCtx(),
                    Get_ValueAsInt(GetColumnIndex("AD_AppSupport_ID")), Get_TrxName())
                ?.GetDefaultParametersList();
            if (defaultParametersList is not null)
            {
                foreach (var defaultParameter in defaultParametersList)
                {
                    var parameter = new MADAppRegistrationPara(GetCtx(), 0, Get_TrxName());
                    parameter.SetAD_AppRegistration_ID(Get_ValueAsInt(GetColumnIndex("AD_AppRegistration_ID")));
                    parameter.SetDefaultParameter(defaultParameter);
                    parameter.SaveEx();
                }
            }
        }

        return success;
    }

    /// <summary>All parameters of the registration.</summary>
    public Dictionary<string, MADAppRegistrationPara> GetAllParameters()
    {
        if (parameters is null)
        {
            LoadParameters();
        }

        return parameters!;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MADAppRegistration [getAD_AppRegistration_ID()=" + Get_ValueAsInt(GetColumnIndex("AD_AppRegistration_ID"))
           + ", getName()=" + Name + ", getApplicationType()=" + ApplicationType
           + ", getValue()=" + Value + "]";
}
