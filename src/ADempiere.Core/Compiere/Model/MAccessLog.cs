using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for AccessLog.
/// Port of <c>org.compiere.model.MAccessLog</c>.
/// </summary>
public class MAccessLog : X_AD_AccessLog
{
    /// <summary>Loads the record by ID.</summary>
    public MAccessLog(IDictionary<string, object?> ctx, int mAccessLogId, string? trxName = null)
        : base(ctx, mAccessLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MAccessLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}