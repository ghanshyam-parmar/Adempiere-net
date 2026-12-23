using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Quality-test result.
/// Port of <c>org.compiere.model.MQualityTestResult</c>.
/// </summary>
public class MQualityTestResult : X_M_QualityTestResult
{
    /// <summary>Creates a result from the current reader row.</summary>
    public MQualityTestResult(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Loads a result by ID.</summary>
    public MQualityTestResult(IDictionary<string, object?> ctx, int mQualityTestResultId, string? trxName = null)
        : base(ctx, mQualityTestResultId, trxName)
    {
    }

    /// <summary>Sets the quality test reference.</summary>
    public void SetM_QualityTest_ID(int value) => Set_ValueNoCheck("M_QualityTest_ID", value);

    /// <summary>Sets the attribute-set instance reference.</summary>
    public void SetM_AttributeSetInstance_ID(int value) => Set_ValueNoCheck("M_AttributeSetInstance_ID", value);

    /// <summary>Sets the processed flag.</summary>
    public void SetProcessed(bool value) => Set_ValueNoCheck("Processed", value ? "Y" : "N");

    /// <summary>Sets the QC-pass flag.</summary>
    public void SetIsQCPass(bool value) => Set_ValueNoCheck("IsQCPass", value ? "Y" : "N");
}
