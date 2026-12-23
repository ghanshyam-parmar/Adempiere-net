using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Distribution list line.
/// Port of <c>org.compiere.model.MDistributionListLine</c>.
/// </summary>
public class MDistributionListLine : X_M_DistributionListLine
{
    /// <summary>Loads a distribution list line by ID.</summary>
    public MDistributionListLine(IDictionary<string, object?> ctx, int mDistributionListLineId, string? trxName = null)
        : base(ctx, mDistributionListLineId, trxName)
    {
    }

    /// <summary>Creates a distribution list line from the current reader row.</summary>
    public MDistributionListLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The minimum quantity, defaulting to zero.</summary>
    public decimal? GetMinQty() => MinQty ?? 0m;

    /// <summary>The ratio, defaulting to zero.</summary>
    public decimal? GetRatio() => Ratio ?? 0m;
}
