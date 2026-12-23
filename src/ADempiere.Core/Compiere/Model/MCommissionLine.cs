using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Commission line (multipliers and thresholds of a commission).
/// Port of <c>org.compiere.model.MCommissionLine</c>.
/// </summary>
public class MCommissionLine : X_C_CommissionLine
{
    /// <summary>Loads a commission line by ID.</summary>
    public MCommissionLine(IDictionary<string, object?> ctx, int cCommissionLineId, string? trxName = null)
        : base(ctx, cCommissionLineId, trxName)
    {
        if (cCommissionLineId == 0)
        {
            Line = 0;
            AmtMultiplier = 0m;
            AmtSubtract = 0m;
            CommissionOrders = "N";
            IsPositiveOnly = "N";
            QtyMultiplier = 0m;
            QtySubtract = 0m;
        }
    }

    /// <summary>Creates a commission line from the current reader row.</summary>
    public MCommissionLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// The amount multiplier, converted to a ratio when the line is a percentage.
    /// </summary>
    public decimal? GetAmtMultiplier()
    {
        var multiplier = AmtMultiplier ?? 0m;

        // Apply percentage.
        if (IsPercentage == "Y")
        {
            multiplier /= 100m;
        }

        return multiplier;
    }
}
