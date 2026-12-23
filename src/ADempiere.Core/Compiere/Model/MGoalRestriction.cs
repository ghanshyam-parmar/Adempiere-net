using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Goal restriction (limits the measure of a goal to a business partner/product/org selection).
/// Port of <c>org.compiere.model.MGoalRestriction</c>.
/// </summary>
public class MGoalRestriction : X_PA_GoalRestriction
{
    /// <summary>Loads a goal restriction by ID.</summary>
    public MGoalRestriction(IDictionary<string, object?> ctx, int paGoalRestrictionId, string? trxName = null)
        : base(ctx, paGoalRestrictionId, trxName)
    {
    }

    /// <summary>Creates a goal restriction from the current reader row.</summary>
    public MGoalRestriction(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString() => "MGoalRestriction[" + GetID() + "-" + Name + "]";
}
