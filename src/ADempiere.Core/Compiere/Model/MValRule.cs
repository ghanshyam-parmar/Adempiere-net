using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Validation rule (cached).
/// Port of <c>org.compiere.model.MValRule</c>.
/// </summary>
public class MValRule : X_AD_Val_Rule
{
    private static readonly CCache<int, MValRule> Cache = new(Table_Name, 20);

    /// <summary>Loads a validation rule by ID.</summary>
    public MValRule(IDictionary<string, object?> ctx, int adValRuleId, string? trxName = null)
        : base(ctx, adValRuleId, trxName)
    {
    }

    /// <summary>Creates a validation rule from the current reader row.</summary>
    public MValRule(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached validation rule.</summary>
    public static MValRule Get(IDictionary<string, object?> ctx, int valRuleId)
    {
        var cached = Cache.Get(valRuleId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MValRule(ctx, valRuleId, null);
        if (retValue.GetID() != 0)
        {
            Cache.Put(valRuleId, retValue);
        }

        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => Cache.Clear();
}
