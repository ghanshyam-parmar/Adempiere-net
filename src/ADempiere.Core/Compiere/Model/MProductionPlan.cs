using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for ProductionPlan.
/// Port of <c>org.compiere.model.MProductionPlan</c>.
/// </summary>
public class MProductionPlan : X_M_ProductionPlan
{
    /// <summary>Loads the record by ID.</summary>
    public MProductionPlan(IDictionary<string, object?> ctx, int mProductionPlanId, string? trxName = null)
        : base(ctx, mProductionPlanId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MProductionPlan(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}