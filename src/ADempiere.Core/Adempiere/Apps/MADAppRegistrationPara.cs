using Adempiere.Core.Domains.Models;

namespace Adempiere.Apps;

/// <summary>
/// Parameter of an application registration.
/// Port of <c>org.adempiere.apps.MADAppRegistrationPara</c>.
/// </summary>
public class MADAppRegistrationPara : X_AD_AppRegistration_Para
{
    /// <summary>Loads a registration parameter by ID.</summary>
    public MADAppRegistrationPara(IDictionary<string, object?> ctx, int adAppRegistrationParaId, string? trxName = null)
        : base(ctx, adAppRegistrationParaId, trxName)
    {
    }

    /// <summary>Creates a registration parameter from the current reader row.</summary>
    public MADAppRegistrationPara(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Copies a default parameter into this registration parameter.</summary>
    public void SetDefaultParameter(MADAppSupportPara defaultParameter)
    {
        Set_ValueNoCheck("AD_AppSupport_Para_ID",
            defaultParameter.Get_ValueAsInt(defaultParameter.GetColumnIndex("AD_AppSupport_Para_ID")));
        Description = defaultParameter.Description;
        Set_ValueNoCheck("ParameterType", defaultParameter.ParameterType);
        Set_ValueNoCheck("ParameterName", defaultParameter.ParameterName);
        Set_ValueNoCheck("ParameterValue", defaultParameter.ParameterDefault);
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        MADAppRegistration.ResetCache();
        return success;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        MADAppRegistration.ResetCache();
        return success;
    }

    /// <summary>Sets the owning registration id (helper for cross-instance writes).</summary>
    public void SetAD_AppRegistration_ID(int adAppRegistrationId)
        => Set_ValueNoCheck("AD_AppRegistration_ID", adAppRegistrationId);
}
