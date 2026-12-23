using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Quality test definition.
/// Port of <c>org.compiere.model.MQualityTest</c>.
/// </summary>
public class MQualityTest : X_M_QualityTest
{
    /// <summary>Loads a quality test by ID.</summary>
    public MQualityTest(IDictionary<string, object?> ctx, int mQualityTestId, string? trxName = null)
        : base(ctx, mQualityTestId, trxName)
    {
    }

    /// <summary>Creates a quality test from the current reader row.</summary>
    public MQualityTest(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates and saves a pending result for an attribute-set instance.</summary>
    public MQualityTestResult CreateResult(int mAttributesetinstanceId)
    {
        var result = new MQualityTestResult(GetCtx(), 0, Get_TrxName());
        result.SetClientOrg(this);
        result.SetM_QualityTest_ID(Get_ValueAsInt(GetColumnIndex("M_QualityTest_ID")));
        result.SetM_AttributeSetInstance_ID(mAttributesetinstanceId);
        result.SetProcessed(false);
        result.SetIsQCPass(false);
        result.SaveEx();
        return result;
    }
}
