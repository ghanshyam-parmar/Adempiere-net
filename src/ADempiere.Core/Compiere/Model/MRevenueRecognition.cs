using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Revenue recognition rule.
/// Port of <c>org.compiere.model.MRevenueRecognition</c>.
/// </summary>
public class MRevenueRecognition : X_C_RevenueRecognition
{
    /// <summary>Loads a revenue recognition rule by ID.</summary>
    public MRevenueRecognition(IDictionary<string, object?> ctx, int cRevenueRecognitionId, string? trxName = null)
        : base(ctx, cRevenueRecognitionId, trxName)
    {
    }

    /// <summary>Creates a revenue recognition rule from the current reader row.</summary>
    public MRevenueRecognition(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
