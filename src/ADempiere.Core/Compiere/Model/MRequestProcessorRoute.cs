using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestProcessorRoute.
/// Port of <c>org.compiere.model.MRequestProcessorRoute</c>.
/// </summary>
public class MRequestProcessorRoute : X_R_RequestProcessor_Route
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestProcessorRoute(IDictionary<string, object?> ctx, int mRequestProcessorRouteId, string? trxName = null)
        : base(ctx, mRequestProcessorRouteId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestProcessorRoute(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}