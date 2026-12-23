using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestIssueStatus.
/// Port of <c>org.compiere.model.MRequestIssueStatus</c>.
/// </summary>
public class MRequestIssueStatus : X_R_IssueStatus
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestIssueStatus(IDictionary<string, object?> ctx, int mRequestIssueStatusId, string? trxName = null)
        : base(ctx, mRequestIssueStatusId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestIssueStatus(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}