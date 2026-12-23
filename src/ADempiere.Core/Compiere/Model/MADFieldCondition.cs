using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_AD_FieldCondition</c>.
/// Port of <c>org.compiere.model.MADFieldCondition</c>.
/// </summary>
public class MADFieldCondition : X_AD_FieldCondition
{
    /// <summary>Loads the record by ID.</summary>
    public MADFieldCondition(IDictionary<string, object?> ctx, int mADFieldConditionId, string? trxName = null)
        : base(ctx, mADFieldConditionId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MADFieldCondition(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}