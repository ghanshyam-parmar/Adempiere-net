using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Acct.Core;

/// <summary>
/// Default accounts of an accounting schema (with per-currency overrides).
/// Port of <c>org.compiere.model.MAcctSchemaDefault</c>.
/// </summary>
public class MAcctSchemaDefault : X_C_AcctSchema_Default
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MAcctSchemaDefault));

    /// <summary>The default accounts of a schema, or <see langword="null"/>.</summary>
    public static MAcctSchemaDefault? Get(IDictionary<string, object?> ctx, int cAcctSchemaId)
    {
        const string WhereClause = "C_AcctSchema_ID=?";
        // Java uses firstOnly(); the port takes the first row of the same query.
        return new Query(ctx, I_C_AcctSchema_Default.Table_Name, WhereClause, null)
            .SetParameters(cAcctSchemaId)
            .First<MAcctSchemaDefault>();
    }

    /// <summary>Loads the default accounts by schema id.</summary>
    public MAcctSchemaDefault(IDictionary<string, object?> ctx, int cAcctSchemaId, string? trxName = null)
        : base(ctx, cAcctSchemaId, trxName)
    {
    }

    /// <summary>Creates the default accounts from the current reader row.</summary>
    public MAcctSchemaDefault(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The realized-gain account, honoring a per-currency override.</summary>
    public int GetRealizedGain_Acct(int cCurrencyId)
    {
        var acct = MCurrencyAcct.Get(this, cCurrencyId);
        return acct is not null ? acct.RealizedGain_Acct : RealizedGain_Acct;
    }

    /// <summary>The realized-loss account, honoring a per-currency override.</summary>
    public int GetRealizedLoss_Acct(int cCurrencyId)
    {
        var acct = MCurrencyAcct.Get(this, cCurrencyId);
        return acct is not null ? acct.RealizedLoss_Acct : RealizedLoss_Acct;
    }

    /// <summary>The account columns of this record as (id, column name) pairs.</summary>
    public List<KeyNamePair> GetAcctInfo()
    {
        var list = new List<KeyNamePair>();
        for (var i = 0; i < GetColumnCount(); i++)
        {
            var columnName = Get_ColumnName(i);
            if (columnName is not null && columnName.EndsWith("Acct", StringComparison.Ordinal))
            {
                var id = Get_ValueAsInt(i);
                list.Add(new KeyNamePair(id, columnName));
            }
        }

        return list;
    }

    /// <summary>Sets a column value by name (Java's <c>setValue</c> override).</summary>
    public bool SetValue(string columnName, int? value) => Set_ValueNoCheck(columnName, value);

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_Org_ID != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        return true;
    }
}
