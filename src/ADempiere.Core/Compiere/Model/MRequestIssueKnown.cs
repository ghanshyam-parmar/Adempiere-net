using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestIssueKnown.
/// Port of <c>org.compiere.model.MRequestIssueKnown</c>.
/// </summary>
public class MRequestIssueKnown : X_R_IssueKnown
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestIssueKnown(IDictionary<string, object?> ctx, int mRequestIssueKnownId, string? trxName = null)
        : base(ctx, mRequestIssueKnownId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestIssueKnown(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}