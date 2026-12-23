using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Charge (with its accounting setup).
/// Port of <c>org.compiere.model.MCharge</c>.
/// </summary>
public class MCharge : X_C_Charge
{
    private static readonly CCache<int, MCharge> s_cache = new("C_Charge", 10);
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCharge));

    /// <summary>The expense/revenue account of a charge for an amount.</summary>
    public static MAccount? GetAccount(int chargeId, MAcctSchema? acctSchema, decimal? amount)
    {
        if (chargeId == 0 || acctSchema is null)
        {
            return null;
        }

        var acctName = X_C_Charge_Acct.COLUMNNAME_Ch_Expense_Acct; // expense (positive amt)
        if (amount is < 0m)
        {
            acctName = X_C_Charge_Acct.COLUMNNAME_Ch_Revenue_Acct; // revenue (negative amt)
        }

        var sql = "SELECT " + acctName + " FROM C_Charge_Acct WHERE C_Charge_ID=? AND C_AcctSchema_ID=?";
        var accountId = DB.GetSQLValueEx(acctSchema.Get_TrxName(), sql, chargeId,
            acctSchema.Get_ValueAsInt(acctSchema.GetColumnIndex("C_AcctSchema_ID")));
        // No account.
        if (accountId <= 0)
        {
            s_log.Log(LogLevel.Severe, "NO account for C_Charge_ID=" + chargeId);
            return null;
        }

        // Return account.
        return MAccount.GetValidCombination(acctSchema.GetCtx(), accountId, acctSchema.Get_TrxName());
    }

    /// <summary>The cached charge, or <see langword="null"/>.</summary>
    public static MCharge? Get(IDictionary<string, object?> ctx, int cChargeId)
    {
        var cached = s_cache.Get(cChargeId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MCharge(ctx, cChargeId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(cChargeId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads a charge by ID.</summary>
    public MCharge(IDictionary<string, object?> ctx, int cChargeId, string? trxName = null)
        : base(ctx, cChargeId, trxName)
    {
        if (cChargeId == 0)
        {
            ChargeAmt = 0m;
            IsSameCurrency = "N";
            IsSameTax = "N";
            IsTaxIncluded = "N";
        }
    }

    /// <summary>Creates a charge from the current reader row.</summary>
    public MCharge(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            Insert_Accounting("C_Charge_Acct", "C_AcctSchema_Default", null);
        }

        return success;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete() => Delete_Accounting("C_Charge_Acct");
}
