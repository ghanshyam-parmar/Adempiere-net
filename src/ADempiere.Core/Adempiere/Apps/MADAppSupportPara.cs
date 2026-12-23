using Adempiere.Core.Domains.Models;

namespace Adempiere.Apps;

/// <summary>
/// Default parameter of an application support definition.
/// Port of <c>org.adempiere.apps.MADAppSupportPara</c>.
/// </summary>
public class MADAppSupportPara : X_AD_AppSupport_Para
{
    /// <summary>Loads a support parameter by ID.</summary>
    public MADAppSupportPara(IDictionary<string, object?> ctx, int adAppSupportParaId, string? trxName = null)
        : base(ctx, adAppSupportParaId, trxName)
    {
    }

    /// <summary>Creates a support parameter from the current reader row.</summary>
    public MADAppSupportPara(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
