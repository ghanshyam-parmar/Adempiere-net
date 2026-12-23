using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Info-window definition.
/// Port of <c>org.compiere.model.MInfoWindow</c>.
/// </summary>
public class MInfoWindow : X_AD_InfoWindow
{
    /// <summary>Loads an info window by ID.</summary>
    public MInfoWindow(IDictionary<string, object?> ctx, int adInfoWindowId, string? trxName = null)
        : base(ctx, adInfoWindowId, trxName)
    {
    }

    /// <summary>Creates an info window from the current reader row.</summary>
    public MInfoWindow(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
