using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_AD_PrintGraph</c>.
/// Port of <c>org.compiere.model.MPrintGraph</c>.
/// </summary>
public class MPrintGraph : X_AD_PrintGraph
{
    /// <summary>Loads the record by ID.</summary>
    public MPrintGraph(IDictionary<string, object?> ctx, int mPrintGraphId, string? trxName = null)
        : base(ctx, mPrintGraphId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MPrintGraph(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}