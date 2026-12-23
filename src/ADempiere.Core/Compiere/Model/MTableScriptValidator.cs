using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Table event script-validator registry.
/// Port of <c>org.compiere.model.MTableScriptValidator</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java keys the event cache by <c>MultiKey(tableId, event)</c>; the port uses the private
/// <see cref="TableEventKey"/> record with the same equality semantics (<c>MultiKey</c> is not ported).
/// </remarks>
public class MTableScriptValidator : X_AD_Table_ScriptValidator
{
    private static readonly CCache<int, MTableScriptValidator> s_cache = new(Table_Name, 20);
    private static readonly CCache<TableEventKey, List<MTableScriptValidator>> s_cacheTableEvent =
        new(Table_Name + "_TableEvent", 20);

    /// <summary>The cached script validator, or <see langword="null"/>.</summary>
    public static MTableScriptValidator? Get(IDictionary<string, object?> ctx, int adTableScriptValidatorId)
    {
        var cached = s_cache.Get(adTableScriptValidatorId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MTableScriptValidator(ctx, adTableScriptValidatorId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(adTableScriptValidatorId, retValue);
        }

        return retValue;
    }

    /// <summary>The validators of a table and event code, ordered by sequence.</summary>
    public static List<MTableScriptValidator> GetModelValidatorRules(IDictionary<string, object?> ctx, int tableId,
        string? eventModelValidator)
    {
        // Try cache.
        var multiKey = new TableEventKey(tableId, eventModelValidator ?? "");
        var tableScriptValidators = s_cacheTableEvent.Get(multiKey);
        if (tableScriptValidators is not null)
        {
            return tableScriptValidators.Count > 0 ? tableScriptValidators : [];
        }

        //
        // Fetch now.
        const string WhereClause = "AD_Table_ID=? AND EventModelValidator=?";
        tableScriptValidators = new Query(ctx, Table_Name, WhereClause, null)
            .SetParameters(tableId, eventModelValidator)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(COLUMNNAME_SeqNo)
            .List<MTableScriptValidator>();
        // Store to cache.
        foreach (var rule in tableScriptValidators)
        {
            s_cache.Put(rule.GetID(), rule);
        }

        // Store to cache.
        s_cacheTableEvent.Put(multiKey, tableScriptValidators);
        //
        return tableScriptValidators;
    }

    /// <summary>Loads a script validator by ID.</summary>
    public MTableScriptValidator(IDictionary<string, object?> ctx, int adTableScriptValidatorId,
        string? trxName = null)
        : base(ctx, adTableScriptValidatorId, trxName)
    {
    }

    /// <summary>Creates a script validator from the current reader row.</summary>
    public MTableScriptValidator(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("SeqNo")) == 0)
        {
            var sql = "SELECT COALESCE(MAX(SeqNo),0) + 10 FROM " + Table_Name
                      + " WHERE AD_Table_ID=? AND EventModelValidator=?";
            var seqNo = DB.GetSQLValueEx(Get_TrxName(), sql,
                Get_ValueAsInt(GetColumnIndex("AD_Table_ID")),
                Get_ValueAsString(GetColumnIndex("EventModelValidator")));
            Set_ValueNoCheck("SeqNo", seqNo);
        }

        //
        return true;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MTableScriptValidator[" + GetID() + "-" + Get_ValueAsInt(GetColumnIndex("AD_Table_ID")) + "-"
           + Get_ValueAsString(GetColumnIndex("EventModelValidator")) + "]";

    /// <summary>The cache key of a table/event pair.</summary>
    private sealed record TableEventKey(int TableId, string EventModelValidator);
}
