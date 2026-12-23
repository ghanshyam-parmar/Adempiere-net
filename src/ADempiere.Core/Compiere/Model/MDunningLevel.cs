using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Dunning level.
/// Port of <c>org.compiere.model.MDunningLevel</c>.
/// </summary>
public class MDunningLevel : X_C_DunningLevel
{
    private MDunning? dunning;

    /// <summary>Loads a dunning level by ID.</summary>
    public MDunningLevel(IDictionary<string, object?> ctx, int cDunningLevelId, string? trxName = null)
        : base(ctx, cDunningLevelId, trxName)
    {
    }

    /// <summary>Creates a dunning level from the current reader row.</summary>
    public MDunningLevel(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The dunning configuration this level belongs to.</summary>
    public MDunning GetParent()
    {
        dunning ??= new MDunning(GetCtx(), Get_ValueAsInt(GetColumnIndex("C_Dunning_ID")), Get_TrxName());
        return dunning;
    }

    /// <summary>Previous levels, or <see langword="null"/> when levels are not created sequentially.</summary>
    public List<MDunningLevel>? GetPreviousLevels()
    {
        // Prevent generation if not sequential.
        if (GetParent().CreateLevelsSequentially != "Y")
        {
            return null;
        }

        // Return list.
        return new Query(GetCtx(), I_C_DunningLevel.Table_Name,
                "C_Dunning_ID = ? AND (DaysAfterDue + DaysBetweenDunning) < ?", Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("C_Dunning_ID")),
                Get_ValueAsInt(GetColumnIndex("DaysAfterDue")) + Get_ValueAsInt(GetColumnIndex("DaysBetweenDunning")))
            .List<MDunningLevel>();
    }
}
