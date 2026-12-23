using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Bank account document (next check/transfer numbers per payment rule).
/// Port of <c>org.compiere.model.MBankAccountDoc</c>.
/// </summary>
public class MBankAccountDoc : X_C_BankAccountDoc
{
    private static readonly CCache<string, MBankAccountDoc> s_cache = new("C_BankAccountDoc", 5);

    /// <summary>Loads a bank account document by ID.</summary>
    public MBankAccountDoc(IDictionary<string, object?> ctx, int cBankAccountDocId, string? trxName = null)
        : base(ctx, cBankAccountDocId, trxName)
    {
    }

    /// <summary>Creates a bank account document from the current reader row.</summary>
    public MBankAccountDoc(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the document configuration for a bank account and payment rule.</summary>
    public static MBankAccountDoc? Get(int bankAccountId, string? paymentRule)
    {
        var key = bankAccountId + "-" + paymentRule;
        var cached = s_cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        return new Query(Env.GetCtx(), Table_Name, "C_BankAccount_ID = ? AND PaymentRule = ? ", null)
            .SetParameters(bankAccountId, paymentRule)
            .First<MBankAccountDoc>();
    }
}
