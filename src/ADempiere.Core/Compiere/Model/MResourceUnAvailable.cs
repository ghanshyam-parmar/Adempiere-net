using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Resource unavailability window.
/// Port of <c>org.compiere.model.MResourceUnAvailable</c>.
/// </summary>
public class MResourceUnAvailable : X_S_ResourceUnAvailable
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MResourceUnAvailable));

    /// <summary>Whether a resource is unavailable at the given time.</summary>
    public static bool IsUnAvailable(I_S_Resource r, DateTime? dateTime)
    {
        var date = TimeUtil.Trunc(dateTime, TimeUtil.TRUNC_DAY);
        var whereClause = COLUMNNAME_S_Resource_ID + "=? AND AD_Client_ID=?"
                                               + " AND TRUNC(" + COLUMNNAME_DateFrom + ", 'DD') <= ?"
                                               + " AND TRUNC(" + COLUMNNAME_DateTo + ", 'DD') >= ?";
        var ctx = r is PO po ? po.GetCtx() : Env.GetCtx();

        return new Query(ctx, I_S_ResourceUnAvailable.Table_Name, whereClause, null)
            .SetParameters(r.S_Resource_ID, r.AD_Client_ID, date, date)
            .Match();
    }


    /// <summary>Loads an unavailability by ID.</summary>
    public MResourceUnAvailable(IDictionary<string, object?> ctx, int sResourceUnAvailableId, string? trxName = null)
        : base(ctx, sResourceUnAvailableId, trxName)
    {
    }

    /// <summary>Creates an unavailability from the current reader row.</summary>
    public MResourceUnAvailable(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        var dateTo = Get_ValueAsDateTime(GetColumnIndex("DateTo"));
        if (dateTo is null)
        {
            Set_ValueNoCheck("DateTo", Get_ValueAsDateTime(GetColumnIndex("DateFrom")));
        }

        if (Get_ValueAsDateTime(GetColumnIndex("DateFrom")) > Get_ValueAsDateTime(GetColumnIndex("DateTo")))
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@DateTo@ > @DateFrom@"));
            return false;
        }

        return true;
    }

    /// <summary>Whether this window covers the given time.</summary>
    public bool IsUnAvailable(DateTime? dateTime)
    {
        var date = TimeUtil.Trunc(dateTime, TimeUtil.TRUNC_DAY);
        var dateFrom = Get_ValueAsDateTime(GetColumnIndex("DateFrom"));
        var dateTo = Get_ValueAsDateTime(GetColumnIndex("DateTo"));

        if (dateFrom is not null && date < dateFrom)
        {
            return false;
        }

        if (dateTo is not null && date > dateTo)
        {
            return false;
        }

        return true;
    }
}
