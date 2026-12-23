using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>Thrown when no currency conversion rate exists.</summary>
public class NoCurrencyConversionException : AdempiereException
{
    /// <summary>Creates the exception.</summary>
    public NoCurrencyConversionException(int cCurrencyId, int cCurrencyIdTo, DateTime? convDate,
        int cConversionTypeId, int adClientId, int adOrgId)
        : base(BuildMessage(cCurrencyId, cCurrencyIdTo, convDate, cConversionTypeId))
    {
    }

    private static string BuildMessage(int cCurrencyId, int cCurrencyIdTo, DateTime? convDate,
        int cConversionTypeId)
    {
        var df = DisplayType.GetDateFormat(DisplayType.Date);
        var sb = new System.Text.StringBuilder("@NoCurrencyConversion@ ")
            .Append(MCurrency.GetISO_Code(Env.GetCtx(), cCurrencyId))
            .Append("->")
            .Append(MCurrency.GetISO_Code(Env.GetCtx(), cCurrencyIdTo));

        sb.Append(", @Date@: ");
        sb.Append(convDate is null ? "*" : df.Format(convDate.Value));

        sb.Append(", @C_ConversionType_ID@: ");
        if (cConversionTypeId > 0)
        {
            var sql = "SELECT " + MConversionType.COLUMNNAME_Name + " FROM " + MConversionType.Table_Name
                      + " WHERE " + MConversionType.COLUMNNAME_C_ConversionType_ID + "=?";
            sb.Append(DB.GetSQLValueStringEx(null, sql, cConversionTypeId));
        }
        else
        {
            sb.Append('*');
        }

        return sb.ToString();
    }
}