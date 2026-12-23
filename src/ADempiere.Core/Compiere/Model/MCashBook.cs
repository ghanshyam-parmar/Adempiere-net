using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Cash book (cash journal definition).
/// Port of <c>org.compiere.model.MCashBook</c>.
/// </summary>
/// <remarks>
/// Java's <c>afterSave</c>/<c>beforeDelete</c> call <c>insert_Accounting</c>/<c>delete_Accounting</c>, which the port's
/// <see cref="PO"/> does not provide yet (gated on <c>MAcctSchema</c>); those two hooks are documented deviations.
/// </remarks>
public class MCashBook : X_C_CashBook
{
    private static readonly CCache<int, MCashBook> s_cache = new("", 20);

    /// <summary>The cash book with the given id.</summary>
    public static MCashBook Get(IDictionary<string, object?> ctx, int cCashBookId)
        => Get(ctx, cCashBookId, null);

    /// <summary>Returns the cached cash book, loading it when needed.</summary>
    public static MCashBook Get(IDictionary<string, object?> ctx, int cCashBookId, string? trxName)
    {
        var cached = s_cache.Get(cCashBookId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MCashBook(ctx, cCashBookId, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(cCashBookId, retValue);
        }

        return retValue;
    }

    /// <summary>The cash book of an organization and currency, or <see langword="null"/>.</summary>
    public static MCashBook? Get(IDictionary<string, object?> ctx, int adOrgId, int cCurrencyId)
    {
        // Try from cache.
        foreach (var cb in s_cache.Values())
        {
            if (cb.Get_ValueAsInt(cb.GetColumnIndex("AD_Org_ID")) == adOrgId
                && cb.Get_ValueAsInt(cb.GetColumnIndex("C_Currency_ID")) == cCurrencyId)
            {
                return cb;
            }
        }

        // Get from DB.
        var whereClause = I_C_CashBook.COLUMNNAME_AD_Org_ID + "=? AND "
                          + I_C_CashBook.COLUMNNAME_C_Currency_ID + "=?";
        var retValue = new Query(ctx, I_C_CashBook.Table_Name, whereClause, null)
            .SetParameters(adOrgId, cCurrencyId)
            .SetOrderBy("IsDefault DESC")
            .First<MCashBook>();

        if (retValue is not null)
        {
            s_cache.Put(retValue.Get_ValueAsInt(retValue.GetColumnIndex("C_CashBook_ID")), retValue);
        }

        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_cache.Clear();

    /// <summary>Loads a cash book by ID.</summary>
    public MCashBook(IDictionary<string, object?> ctx, int cCashBookId, string? trxName = null)
        : base(ctx, cCashBookId, trxName)
    {
    }

    /// <summary>Creates a cash book from the current reader row.</summary>
    public MCashBook(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
