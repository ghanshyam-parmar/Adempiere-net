using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// General ledger settings of an accounting schema.
/// Port of <c>org.compiere.model.MAcctSchemaGL</c>.
/// </summary>
public class MAcctSchemaGL : X_C_AcctSchema_GL
{
    /// <summary>Loads the GL settings of an accounting schema, or <see langword="null"/>.</summary>
    public static MAcctSchemaGL? Get(IDictionary<string, object?> ctx, int cAcctSchemaId)
    {
        const string WhereClause = "C_AcctSchema_ID=?";
        return new Query(ctx, I_C_AcctSchema_GL.Table_Name, WhereClause, null)
            .SetParameters(cAcctSchemaId)
            .First<MAcctSchemaGL>();
    }

    /// <summary>Loads the GL settings by ID.</summary>
    public MAcctSchemaGL(IDictionary<string, object?> ctx, int cAcctSchemaId, string? trxName = null)
        : base(ctx, cAcctSchemaId, trxName)
    {
        if (cAcctSchemaId == 0)
        {
            UseCurrencyBalancing = "N";
            UseSuspenseBalancing = "N";
            UseSuspenseError = "N";
        }
    }

    /// <summary>Creates GL settings from the current reader row.</summary>
    public MAcctSchemaGL(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The accounting columns (name and value) of this schema.</summary>
    public List<KeyNamePair> GetAcctInfo()
    {
        var list = new List<KeyNamePair>();
        for (var i = 0; i < Get_ColumnCount(); i++)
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

    /// <summary>Sets a column value.</summary>
    public bool SetValue(string columnName, int? value) => Set_Value(columnName, value);

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Org_ID")) != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        return true;
    }
}
