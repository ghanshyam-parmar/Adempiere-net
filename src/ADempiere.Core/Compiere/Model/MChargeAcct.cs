using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;

namespace Compiere.Model;

/// <summary>
/// Charge accounting (per schema).
/// Port of <c>org.compiere.model.MChargeAcct</c>.
/// </summary>
public class MChargeAcct : X_C_Charge_Acct
{
    /// <summary>The charge accounting of a schema and charge, or <see langword="null"/>.</summary>
    public static MChargeAcct? Get(MAcctSchema as_, int cChargeId, string? trx)
    {
        var whereClause = I_C_Charge_Acct.COLUMNNAME_C_AcctSchema_ID + "=? AND "
                          + I_C_Charge_Acct.COLUMNNAME_C_Charge_ID + "=?";
        return new Query(as_.GetCtx(), I_C_Charge_Acct.Table_Name, whereClause, trx)
            .SetParameters(as_.Get_ValueAsInt(as_.GetColumnIndex("C_AcctSchema_ID")), cChargeId)
            .First<MChargeAcct>();
    }

    /// <summary>Creates the charge accounting from the current reader row.</summary>
    public MChargeAcct(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Loads the charge accounting by ID.</summary>
    public MChargeAcct(IDictionary<string, object?> ctx, int cChargeAcctId, string? trxName = null)
        : base(ctx, cChargeAcctId, trxName)
    {
    }
}
