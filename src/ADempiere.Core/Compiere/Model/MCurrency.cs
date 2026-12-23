using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Currency model.
/// Port of <c>org.compiere.model.MCurrency</c>.
/// </summary>
/// <remarks>
/// Java's <c>main</c> in this class is commented out, so there is no utility entry point to port.
/// </remarks>
public class MCurrency : X_C_Currency
{
    private static readonly CCache<int, MCurrency> s_currencies = new("C_Currency", 50);
    private static readonly CCache<string, MCurrency> s_currenciesISO = new("C_CurrencyISO", 50);

    /// <summary>Loads a currency by ID.</summary>
    public MCurrency(IDictionary<string, object?> ctx, int cCurrencyId, string? trxName = null)
        : base(ctx, cCurrencyId, trxName)
    {
        if (cCurrencyId == 0)
        {
            IsEMUMember = "N";
            IsEuro = "N";
            StdPrecision = 2;
            CostingPrecision = 4;
        }
    }

    /// <summary>Creates a currency from the current reader row.</summary>
    public MCurrency(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a currency definition.</summary>
    public MCurrency(
        IDictionary<string, object?> ctx,
        string? isoCode,
        string? description,
        string? curSymbol,
        int stdPrecision,
        int costingPrecision,
        string? trxName)
        : base(ctx, 0, trxName)
    {
        ISO_Code = isoCode;
        Description = description;
        CurSymbol = curSymbol;
        StdPrecision = stdPrecision;
        CostingPrecision = costingPrecision;
        IsEMUMember = "N";
        IsEuro = "N";
    }

    /// <summary>Returns the currency with <paramref name="isoCode"/>.</summary>
    public static MCurrency? Get(IDictionary<string, object?> ctx, string? isoCode)
    {
        var cached = s_currenciesISO.Get(isoCode ?? "");
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new Query(ctx, Table_Name, "ISO_Code=?", null)
            .SetParameters(isoCode)
            .First<MCurrency>();

        if (retValue is not null)
        {
            s_currenciesISO.Put(isoCode ?? "", retValue);
        }

        return retValue;
    }

    /// <summary>Returns the currency with <paramref name="cCurrencyId"/>.</summary>
    public static MCurrency Get(IDictionary<string, object?> ctx, int cCurrencyId)
    {
        var cached = s_currencies.Get(cCurrencyId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MCurrency(ctx, cCurrencyId, null);

        // Only system currencies (client 0) are cached.
        if (retValue.AD_Client_ID == 0)
        {
            s_currencies.Put(cCurrencyId, retValue);
        }

        return retValue;
    }

    /// <summary>Returns the ISO code of <paramref name="cCurrencyId"/>, cached in the context.</summary>
    public static string? GetISO_Code(IDictionary<string, object?> ctx, int cCurrencyId)
    {
        var contextKey = "C_Currency_" + cCurrencyId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (ctx.TryGetValue(contextKey, out var cached) && cached?.ToString() is { } value)
        {
            return value;
        }

        var retValue = Get(ctx, cCurrencyId).ISO_Code;
        ctx[contextKey] = retValue;
        return retValue;
    }

    /// <summary>Returns the standard precision of <paramref name="cCurrencyId"/>.</summary>
    public static int GetStdPrecision(IDictionary<string, object?> ctx, int cCurrencyId)
        => Get(ctx, cCurrencyId).StdPrecision;

    /// <summary>Clears the currency caches.</summary>
    public static void ResetCache()
    {
        s_currencies.Clear();
        s_currenciesISO.Clear();
    }

    /// <inheritdoc />
    public override string ToString()
        => "MCurrency[" + C_Currency_ID + "-" + ISO_Code + "-" + CurSymbol
           + "," + Description + ",Precision=" + StdPrecision + "/" + CostingPrecision + "]";
}
