using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestIssueRecommendation.
/// Port of <c>org.compiere.model.MRequestIssueRecommendation</c>.
/// </summary>
public class MRequestIssueRecommendation : X_R_IssueRecommendation
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestIssueRecommendation(IDictionary<string, object?> ctx, int mRequestIssueRecommendationId, string? trxName = null)
        : base(ctx, mRequestIssueRecommendationId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestIssueRecommendation(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}