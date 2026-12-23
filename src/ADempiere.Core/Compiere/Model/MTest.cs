using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Data-type test record (<c>Test</c> table), used to exercise the PO value layer.
/// Port of <c>org.compiere.model.MTest</c>.
/// </summary>
public class MTest : X_Test
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTest));

    /// <summary>Loads a test record by ID.</summary>
    public MTest(IDictionary<string, object?> ctx, int testId, string? trxName = null)
        : base(ctx, testId, trxName)
    {
    }

    /// <summary>Creates a test record from the current reader row.</summary>
    public MTest(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a test record with generated content.</summary>
    public MTest(IDictionary<string, object?> ctx, string? testString, int testNo)
        : base(ctx, 0, null)
    {
        var name = testString + "_" + testNo;
        Name = name;
        Description = name + " " + name + " " + name;
        Help = Description + " - " + Description;
        Set_ValueNoCheck("T_Date", DateTime.Now);
        Set_ValueNoCheck("T_DateTime", DateTime.Now);
        Set_ValueNoCheck("T_Integer", testNo);
        Set_ValueNoCheck("T_Amount", (decimal)testNo);
        Set_ValueNoCheck("T_Number", 1m / testNo);
        //
        Set_ValueNoCheck("C_Currency_ID", 100); // USD
        Set_ValueNoCheck("C_Location_ID", 109); // Monroe
        Set_ValueNoCheck("C_UOM_ID", 100); // Each
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        Log.Info("***");
        return true;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        Log.Info("*** Success=" + success);
        return success;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        Log.Info("New=" + newRecord + " ***");
        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        Log.Info("New=" + newRecord + ", Success=" + success + " ***");
        return success;
    }
}
