using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ProjectTypeTask.
/// Port of <c>org.compiere.model.MProjectTypeTask</c>.
/// </summary>
public class MProjectTypeTask : X_C_Task
{
    /// <summary>Loads the record by ID.</summary>
    public MProjectTypeTask(IDictionary<string, object?> ctx, int mProjectTypeTaskId, string? trxName = null)
        : base(ctx, mProjectTypeTaskId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProjectTypeTask(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}