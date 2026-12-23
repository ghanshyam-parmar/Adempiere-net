using Adempiere.Core.Domains.Models;

namespace Compiere.Model.Acct.Core;

/// <summary>
/// Per-currency accounts of an accounting schema (overrides the schema defaults).
/// Port of <c>org.compiere.model.MCurrencyAcct</c>.
/// </summary>
public class MCurrencyAcct : X_C_Currency_Acct
{
    /// <summary>The currency accounts of a schema and currency, or <see langword="null"/>.</summary>
    public static MCurrencyAcct? Get(MAcctSchemaDefault as_, int cCurrencyId)
    {
        var whereClause = I_C_Currency_Acct.COLUMNNAME_C_AcctSchema_ID + "=? AND "
                          + I_C_Currency_Acct.COLUMNNAME_C_Currency_ID + "=?";
        return new Query(as_.GetCtx(), I_C_Currency_Acct.Table_Name, whereClause, null)
            .SetParameters(as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID")), cCurrencyId)
            .First<MCurrencyAcct>();
    }

    /// <summary>Creates the currency accounts from the current reader row.</summary>
    public MCurrencyAcct(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
