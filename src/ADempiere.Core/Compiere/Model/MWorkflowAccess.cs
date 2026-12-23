using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_AD_Workflow_Access</c>.
/// Port of <c>org.compiere.model.MWorkflowAccess</c>.
/// </summary>
public class MWorkflowAccess : X_AD_Workflow_Access
{
    /// <summary>Loads the record by ID.</summary>
    public MWorkflowAccess(IDictionary<string, object?> ctx, int mWorkflowAccessId, string? trxName = null)
        : base(ctx, mWorkflowAccessId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MWorkflowAccess(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}