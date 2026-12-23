using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Bank.
/// Port of <c>org.compiere.model.MBank</c>.
/// </summary>
public class MBank : X_C_Bank
{
    private static readonly CCache<int, MBank> Cache = new("C_Bank", 3);

    /// <summary>Loads a bank by ID.</summary>
    public MBank(IDictionary<string, object?> ctx, int cBankId, string? trxName = null)
        : base(ctx, cBankId, trxName)
    {
    }

    /// <summary>Creates a bank from the current reader row.</summary>
    public MBank(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached bank, loading it when needed.</summary>
    public static MBank Get(IDictionary<string, object?> ctx, int cBankId)
    {
        var cached = Cache.Get(cBankId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MBank(ctx, cBankId, null);
        if (retValue.GetID() != 0)
        {
            Cache.Put(cBankId, retValue);
        }

        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => Cache.Clear();

    /// <inheritdoc />
    public override string ToString() => "MBank[" + GetID() + "-" + Name + "]";
}
