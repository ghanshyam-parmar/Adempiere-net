using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Revenue recognition plan.
/// Port of <c>org.compiere.model.MRevenueRecognitionPlan</c>.
/// </summary>
public class MRevenueRecognitionPlan : X_C_RevenueRecognition_Plan
{
    /// <summary>Loads a revenue recognition plan by ID.</summary>
    public MRevenueRecognitionPlan(IDictionary<string, object?> ctx, int cRevenueRecognitionPlanId, string? trxName = null)
        : base(ctx, cRevenueRecognitionPlanId, trxName)
    {
        if (cRevenueRecognitionPlanId == 0)
        {
            Set_ValueNoCheck("TotalAmt", 0m);
            Set_ValueNoCheck("RecognizedAmt", 0m);
        }
    }

    /// <summary>Creates a revenue recognition plan from the current reader row.</summary>
    public MRevenueRecognitionPlan(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord)
        {
            _ = new MRevenueRecognition(GetCtx(),
                Get_ValueAsInt(GetColumnIndex("C_RevenueRecognition_ID")), Get_TrxName());
            // Java's remaining logic is a commented-out database trigger definition (C_ServiceLevel creation).
        }

        return success;
    }
}
