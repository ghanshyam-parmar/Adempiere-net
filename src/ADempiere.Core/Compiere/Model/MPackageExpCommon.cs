using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Common package-export entry (numbering by tens).
/// Port of <c>org.compiere.model.MPackageExpCommon</c>.
/// </summary>
public class MPackageExpCommon : X_AD_Package_Exp_Common
{
    /// <summary>Loads a common package entry by ID.</summary>
    public MPackageExpCommon(IDictionary<string, object?> ctx, int adPackageExpCommonId, string? trxName = null)
        : base(ctx, adPackageExpCommonId, trxName)
    {
    }

    /// <summary>Creates a common package entry from the current reader row.</summary>
    public MPackageExpCommon(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex(COLUMNNAME_Line)) == 0)
        {
            var sql = "SELECT max(Line) FROM AD_Package_Exp_Common"
                      + " WHERE AD_Package_Exp_Common_ID<>?";
            var lineNo = DB.GetSQLValue(Get_TrxName(), sql,
                Get_ValueAsInt(GetColumnIndex("AD_Package_Exp_Common_ID")));
            if (lineNo >= 0)
            {
                Set_ValueNoCheck(COLUMNNAME_Line, lineNo + 10);
            }
        }

        return true;
    }
}
