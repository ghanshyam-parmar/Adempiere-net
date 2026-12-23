using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Unit of measure, with the X12 codes and precision helpers.
/// Port of <c>org.compiere.model.MUOM</c>.
/// </summary>
public class MUOM : X_C_UOM
{
    /// <summary>X12 unit: second.</summary>
    public const string X12_SECOND = "03";

    /// <summary>X12 unit: minute.</summary>
    public const string X12_MINUTE = "MJ";

    /// <summary>X12 unit: hour.</summary>
    public const string X12_HOUR = "HR";

    /// <summary>X12 unit: day.</summary>
    public const string X12_DAY = "DA";

    /// <summary>X12 unit: work day.</summary>
    public const string X12_DAY_WORK = "WD";

    /// <summary>X12 unit: week.</summary>
    public const string X12_WEEK = "WK";

    /// <summary>X12 unit: month.</summary>
    public const string X12_MONTH = "MO";

    /// <summary>X12 unit: work month.</summary>
    public const string X12_MONTH_WORK = "WM";

    /// <summary>X12 unit: year.</summary>
    public const string X12_YEAR = "YR";

    private static readonly CCache<int, MUOM> s_cache = new(Table_Name, 30);

    /// <summary>The minute UOM id of the client or the server.</summary>
    public static int GetMinute_UOM_ID(IDictionary<string, object?> ctx)
    {
        if (Ini.IsClient())
        {
            foreach (var uom in s_cache.Values())
            {
                if (uom.IsMinute())
                {
                    return uom.Get_ValueAsInt(uom.GetColumnIndex("C_UOM_ID"));
                }
            }
        }

        // Server.
        const string Sql = "SELECT C_UOM_ID FROM C_UOM WHERE IsActive='Y' AND X12DE355=?";
        return DB.GetSQLValue(null, Sql, X12_MINUTE);
    }

    /// <summary>The default UOM id of the client.</summary>
    public static int GetDefault_UOM_ID(IDictionary<string, object?> ctx)
    {
        const string Sql = "SELECT C_UOM_ID "
                           + "FROM C_UOM "
                           + "WHERE AD_Client_ID IN (0,?) "
                           + "ORDER BY IsDefault DESC, AD_Client_ID DESC, C_UOM_ID";
        return DB.GetSQLValue(null, Sql, Env.GetAD_Client_ID(ctx));
    }

    /// <summary>The cached UOM by id.</summary>
    public static MUOM Get(IDictionary<string, object?> ctx, int cUomId)
    {
        if (s_cache.Size() == 0)
        {
            LoadUOMs(ctx);
        }

        var uom = s_cache.Get(cUomId);
        if (uom is not null)
        {
            return uom;
        }

        uom = new MUOM(ctx, cUomId, null);
        s_cache.Put(cUomId, uom);
        return uom;
    }

    /// <summary>The UOM by name.</summary>
    public static MUOM? Get(IDictionary<string, object?> ctx, string? name, string? trxName)
    {
        var table = MTable.Get(Env.GetCtx(), "C_UOM");
        return table?.GetPO("Name = ?", [name], trxName) as MUOM;
    }

    /// <summary>The standard precision of a UOM.</summary>
    public static int GetPrecision(IDictionary<string, object?> ctx, int cUomId)
        => Get(ctx, cUomId).StdPrecision;

    private static void LoadUOMs(IDictionary<string, object?> ctx)
    {
        // Documented gap: the port's Query has no access-filter hook (MRole's SQL constants exist but Query does not
        // expose setApplyAccessFilter), so the client-visible UOM list is selected without the role filter.
        var list = new Query(ctx, Table_Name, "IsActive='Y'", null)
            .List<MUOM>();
        //
        foreach (var uom in list)
        {
            s_cache.Put(uom.GetID(), uom);
        }
    }

    /// <summary>Loads a UOM by ID.</summary>
    public MUOM(IDictionary<string, object?> ctx, int cUomId, string? trxName = null)
        : base(ctx, cUomId, trxName)
    {
        if (cUomId == 0)
        {
            IsDefault = "N";
            StdPrecision = 2;
            CostingPrecision = 6;
        }
    }

    /// <summary>Creates a UOM from the current reader row.</summary>
    public MUOM(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString() => "UOM[ID=" + GetID() + ", Name=" + Name + "]";

    /// <summary>Rounds a quantity to the standard or costing precision.</summary>
    public decimal Round(decimal qty, bool stdPrecision)
    {
        var precision = StdPrecision;
        if (!stdPrecision)
        {
            precision = CostingPrecision;
        }

        if (DecimalScale(qty) > precision)
        {
            return Math.Round(qty, StdPrecision, MidpointRounding.AwayFromZero);
        }

        return qty;
    }

    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>Whether the UOM is seconds.</summary>
    public bool IsSecond() => X12_SECOND.Equals(X12DE355);

    /// <summary>Whether the UOM is minutes.</summary>
    public bool IsMinute() => X12_MINUTE.Equals(X12DE355);

    /// <summary>Whether the UOM is hours.</summary>
    public bool IsHour() => X12_HOUR.Equals(X12DE355);

    /// <summary>Whether the UOM is days.</summary>
    public bool IsDay() => X12_DAY.Equals(X12DE355);

    /// <summary>Whether the UOM is work days.</summary>
    public bool IsWorkDay() => X12_DAY_WORK.Equals(X12DE355);

    /// <summary>Whether the UOM is weeks.</summary>
    public bool IsWeek() => X12_WEEK.Equals(X12DE355);

    /// <summary>Whether the UOM is months.</summary>
    public bool IsMonth() => X12_MONTH.Equals(X12DE355);

    /// <summary>Whether the UOM is work months.</summary>
    public bool IsWorkMonth() => X12_MONTH_WORK.Equals(X12DE355);

    /// <summary>Whether the UOM is years.</summary>
    public bool IsYear() => X12_YEAR.Equals(X12DE355);
}
