using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RecurringRun.
/// Port of <c>org.compiere.model.MRecurringRun</c>.
/// </summary>
public class MRecurringRun : X_C_Recurring_Run
{
    /// <summary>Loads the record by ID.</summary>
    public MRecurringRun(IDictionary<string, object?> ctx, int mRecurringRunId, string? trxName = null)
        : base(ctx, mRecurringRunId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRecurringRun(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}