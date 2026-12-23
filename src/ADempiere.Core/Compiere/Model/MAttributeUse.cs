using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Attribute use (attribute assigned to an attribute set).
/// Port of <c>org.compiere.model.MAttributeUse</c>.
/// </summary>
public class MAttributeUse : X_M_AttributeUse
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAttributeUse));

    /// <summary>Creates an empty attribute use (multi-key table).</summary>
    public MAttributeUse(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, ignored, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates an attribute use from the current reader row.</summary>
    public MAttributeUse(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Also used after delete.
        var sql = "UPDATE M_AttributeSet mas"
                  + " SET IsInstanceAttribute='Y' "
                  + "WHERE M_AttributeSet_ID=" + M_AttributeSet_ID
                  + " AND IsInstanceAttribute='N'"
                  + " AND (IsSerNo='Y' OR IsLot='Y' OR IsGuaranteeDate='Y'"
                  + " OR EXISTS (SELECT * FROM M_AttributeUse mau"
                  + " INNER JOIN M_Attribute ma ON (mau.M_Attribute_ID=ma.M_Attribute_ID) "
                  + "WHERE mau.M_AttributeSet_ID=mas.M_AttributeSet_ID"
                  + " AND mau.IsActive='Y' AND ma.IsActive='Y'"
                  + " AND ma.IsInstanceAttribute='Y')"
                  + ")";
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        if (no != 0)
        {
            Log.Fine("afterSave - Set Instance Attribute");
        }

        sql = "UPDATE M_AttributeSet mas"
              + " SET IsInstanceAttribute='N' "
              + "WHERE M_AttributeSet_ID=" + M_AttributeSet_ID
              + " AND IsInstanceAttribute='Y'"
              + " AND IsSerNo='N' AND IsLot='N' AND IsGuaranteeDate='N'"
              + " AND NOT EXISTS (SELECT * FROM M_AttributeUse mau"
              + " INNER JOIN M_Attribute ma ON (mau.M_Attribute_ID=ma.M_Attribute_ID) "
              + "WHERE mau.M_AttributeSet_ID=mas.M_AttributeSet_ID"
              + " AND mau.IsActive='Y' AND ma.IsActive='Y'"
              + " AND ma.IsInstanceAttribute='Y')";
        no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        if (no != 0)
        {
            Log.Fine("afterSave - Reset Instance Attribute");
        }

        return success;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        AfterSave(false, success);
        return success;
    }
}
