using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_AD_SetupLog</c>.
/// Port of <c>org.compiere.model.MADSetupLog</c>.
/// </summary>
public class MADSetupLog : X_AD_SetupLog
{
    /// <summary>Loads the record by ID.</summary>
    public MADSetupLog(IDictionary<string, object?> ctx, int mADSetupLogId, string? trxName = null)
        : base(ctx, mADSetupLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MADSetupLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}