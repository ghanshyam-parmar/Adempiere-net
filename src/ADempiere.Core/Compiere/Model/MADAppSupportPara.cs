using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_AD_AppSupport_Para</c>.
/// Port of <c>org.compiere.model.MADAppSupportPara</c>.
/// </summary>
public class MADAppSupportPara : X_AD_AppSupport_Para
{
    /// <summary>Loads the record by ID.</summary>
    public MADAppSupportPara(IDictionary<string, object?> ctx, int mADAppSupportParaId, string? trxName = null)
        : base(ctx, mADAppSupportParaId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MADAppSupportPara(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}