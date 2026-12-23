using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Currency conversion type (spot, period end, average, company).
/// Port of <c>org.compiere.model.MConversionType</c>.
/// </summary>
public class MConversionType : X_C_ConversionType
{
    /// <summary>Spot conversion type.</summary>
    public const int TYPE_SPOT = 114;

    /// <summary>Period-end conversion type.</summary>
    public const int TYPE_PERIOD_END = 115;

    /// <summary>Average conversion type.</summary>
    public const int TYPE_AVERAGE = 200;

    /// <summary>Company conversion type.</summary>
    public const int TYPE_COMPANY = 201;

    private static readonly CCache<int, int> Cache = new("C_ConversionType", 4);

    /// <summary>Loads a conversion type by ID.</summary>
    public MConversionType(IDictionary<string, object?> ctx, int cConversionTypeId, string? trxName = null)
        : base(ctx, cConversionTypeId, trxName)
    {
    }

    /// <summary>Creates a conversion type from the current reader row.</summary>
    public MConversionType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the default conversion type for a client.</summary>
    public static int GetDefault(int adClientId)
    {
        var cached = Cache.Get(adClientId);
        if (cached != 0)
        {
            return cached;
        }

        const string Sql = "SELECT C_ConversionType_ID "
                           + "FROM C_ConversionType "
                           + "WHERE IsActive='Y'"
                           + " AND AD_Client_ID IN (0,?) "
                           + "ORDER BY IsDefault DESC, AD_Client_ID DESC";

        var cConversionTypeId = DB.GetSQLValue(null, Sql, adClientId);
        Cache.Put(adClientId, cConversionTypeId);
        return cConversionTypeId;
    }

    /// <summary>Clears the default cache.</summary>
    public static void ResetCache() => Cache.Clear();
}
