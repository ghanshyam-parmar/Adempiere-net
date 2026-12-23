using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Package export detail line.
/// Port of <c>org.compiere.model.MPackageExpDetail</c>.
/// </summary>
public class MPackageExpDetail : X_AD_Package_Exp_Detail
{
    /// <summary>Loads a package export detail by ID.</summary>
    public MPackageExpDetail(IDictionary<string, object?> ctx, int adPackageExpDetailId, string? trxName = null)
        : base(ctx, adPackageExpDetailId, trxName)
    {
    }

    /// <summary>Creates a package export detail from the current reader row.</summary>
    public MPackageExpDetail(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex(COLUMNNAME_Line)) == 0)
        {
            var sql = "SELECT max(" + COLUMNNAME_Line + ")"
                      + "FROM " + Table_Name
                      + " WHERE " + COLUMNNAME_AD_Package_Exp_ID + "=?"
                      + " AND " + COLUMNNAME_AD_Package_Exp_Detail_ID + "<>?";
            var lineNo = DB.GetSQLValue(Get_TrxName(), sql,
                Get_ValueAsInt(GetColumnIndex(COLUMNNAME_AD_Package_Exp_ID)),
                Get_ValueAsInt(GetColumnIndex(COLUMNNAME_AD_Package_Exp_Detail_ID)));
            if (lineNo >= 0)
            {
                Set_ValueNoCheck(COLUMNNAME_Line, lineNo + 10);
            }
        }

        return true;
    }
}
