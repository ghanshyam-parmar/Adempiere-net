using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// General ledger reconciliation record.
/// Port of <c>org.compiere.model.MFactReconciliation</c>.
/// </summary>
public class MFactReconciliation : X_Fact_Reconciliation
{
    /// <summary>Loads a reconciliation record by ID.</summary>
    public MFactReconciliation(IDictionary<string, object?> ctx, int factReconciliationId, string? trxName = null)
        : base(ctx, factReconciliationId, trxName)
    {
    }

    /// <summary>Creates a reconciliation record from the current reader row.</summary>
    public MFactReconciliation(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
