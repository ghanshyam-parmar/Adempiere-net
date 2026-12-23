using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Translation maintenance for a base table (adds/resets/deletes its <c>_Trl</c> rows).
/// Port of <c>org.compiere.model.TranslationTable</c>.
/// </summary>
public class TranslationTable
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(TranslationTable));
    private static readonly CCache<string, TranslationTable> Cache = new("TranslationTable", 20);
    private static int? s_activeLanguages;

    private readonly string m_trlTableName;
    private readonly string m_baseTableName;
    private readonly List<string> m_columns = [];

    /// <summary>Creates the descriptor for <paramref name="baseTableName"/>.</summary>
    protected TranslationTable(string baseTableName)
    {
        if (baseTableName is null)
        {
            throw new ArgumentException("Base Table Name is null");
        }

        m_baseTableName = baseTableName;
        m_trlTableName = baseTableName + "_Trl";
        InitColumns();
        Log.Fine(ToString());
    }

    /// <summary>Saves the translation rows for <paramref name="po"/>.</summary>
    public static bool Save(PO po, bool newRecord)
    {
        if (!IsActiveLanguages(false))
        {
            return true;
        }

        var table = Get(po.Get_TableName()!);
        return newRecord ? table.CreateTranslation(po) : table.ResetTranslationFlag(po);
    }

    /// <summary>Deletes the translation rows of <paramref name="po"/>.</summary>
    public static bool Delete(PO po)
    {
        if (!IsActiveLanguages(false))
        {
            return true;
        }

        return Get(po.Get_TableName()!).DeleteTranslation(po);
    }

    /// <summary>Returns the number of active translation languages.</summary>
    public static int GetActiveLanguages(bool requery)
    {
        if (s_activeLanguages is not null && !requery)
        {
            return s_activeLanguages.Value;
        }

        var no = DB.GetSQLValue(null,
            "SELECT COUNT(*) FROM AD_Language WHERE IsActive='Y' AND IsSystemLanguage='Y'");
        s_activeLanguages = no;
        return no;
    }

    /// <summary>Returns whether any translation language is active.</summary>
    public static bool IsActiveLanguages(bool requery) => GetActiveLanguages(requery) > 0;

    /// <summary>Returns the cached descriptor for <paramref name="baseTableName"/>.</summary>
    public static TranslationTable Get(string baseTableName)
    {
        var cached = Cache.Get(baseTableName);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new TranslationTable(baseTableName);
        Cache.Put(baseTableName, retValue);
        return retValue;
    }

    /// <summary>Clears the cache and the active-language count.</summary>
    public static void ResetCache()
    {
        Cache.Clear();
        s_activeLanguages = null;
    }

    /// <summary>Loads the translated columns of the <c>_Trl</c> table.</summary>
    private void InitColumns()
    {
        var table = MTable.Get(Env.GetCtx(), m_trlTableName)
                    ?? throw new ArgumentException("Table Not found=" + m_trlTableName);

        foreach (var column in table.GetColumns(false))
        {
            if (column.IsStandardColumn())
            {
                continue;
            }

            var columnName = column.GetColumnName() ?? "";
            if (columnName.EndsWith("_ID", StringComparison.Ordinal)
                || columnName.StartsWith("AD_Language", StringComparison.Ordinal)
                || columnName == "IsTranslated")
            {
                continue;
            }

            m_columns.Add(columnName);
        }

        if (m_columns.Count == 0)
        {
            throw new ArgumentException("No Columns found=" + m_trlTableName);
        }
    }

    /// <summary>Creates the translation rows for <paramref name="po"/>.</summary>
    public bool CreateTranslation(PO po)
    {
        if (!IsActiveLanguages(false))
        {
            return true;
        }

        if (po.GetID() == 0)
        {
            throw new ArgumentException("PO ID is 0");
        }

        var sql1 = new StringBuilder();
        sql1.Append("INSERT INTO ").Append(m_trlTableName).Append(" (");
        var sql2 = new StringBuilder();
        sql2.Append(") SELECT ");

        // Key columns.
        sql1.Append(m_baseTableName).Append("_ID,AD_Language");
        sql2.Append("b.").Append(m_baseTableName).Append("_ID,l.AD_Language");

        // Base columns.
        sql1.Append(", AD_Client_ID,AD_Org_ID,IsActive, Created,CreatedBy,Updated,UpdatedBy, IsTranslated");
        sql2.Append(", b.AD_Client_ID,b.AD_Org_ID,b.IsActive, b.Created,b.CreatedBy,b.Updated,b.UpdatedBy, 'N'");

        foreach (var columnName in m_columns)
        {
            var value = po.Get_Value(columnName);
            if (value is null)
            {
                continue;
            }

            sql1.Append(',').Append(columnName);
            sql2.Append(",b.").Append(columnName);
        }

        var sql = new StringBuilder();
        sql.Append(sql1).Append(sql2)
            .Append(" FROM AD_Language l, ").Append(m_baseTableName)
            .Append(" b WHERE l.IsActive = 'Y' AND l.IsSystemLanguage = 'Y' AND b.")
            .Append(m_baseTableName).Append("_ID=").Append(po.GetID());

        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, po.Get_TrxName());
        Log.Fine(m_trlTableName + ": ID=" + po.GetID() + " #" + no);
        return no != 0;
    }

    /// <summary>Resets the <c>IsTranslated</c> flag for <paramref name="po"/>.</summary>
    public bool ResetTranslationFlag(PO po)
    {
        if (!IsActiveLanguages(false))
        {
            return true;
        }

        if (po.GetID() == 0)
        {
            throw new ArgumentException("PO ID is 0");
        }

        var sb = new StringBuilder("UPDATE ");
        sb.Append(m_trlTableName)
            .Append(" SET IsTranslated='N',Updated=SysDate WHERE ")
            .Append(m_baseTableName).Append("_ID=").Append(po.GetID());

        var no = DB.ExecuteUpdate(sb.ToString(), parameters: null, po.Get_TrxName());
        Log.Fine(m_trlTableName + ": ID=" + po.GetID() + " #" + no);
        return no != 0;
    }

    /// <summary>Deletes the translation rows of <paramref name="po"/>.</summary>
    public bool DeleteTranslation(PO po)
    {
        if (!IsActiveLanguages(false))
        {
            return true;
        }

        if (po.Get_IDOld() == 0)
        {
            throw new ArgumentException("PO Old ID is 0");
        }

        var sb = new StringBuilder("DELETE  FROM  ");
        sb.Append(m_trlTableName)
            .Append(" WHERE ")
            .Append(m_baseTableName).Append("_ID=").Append(po.Get_IDOld());

        var no = DB.ExecuteUpdate(sb.ToString(), parameters: null, po.Get_TrxName());
        Log.Fine(m_trlTableName + ": ID=" + po.Get_IDOld() + " #" + no);
        return no != 0;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("TranslationTable[");
        sb.Append(m_trlTableName).Append('(').Append(m_baseTableName).Append(')');
        foreach (var column in m_columns)
        {
            sb.Append('-').Append(column);
        }

        sb.Append(']');
        return sb.ToString();
    }
}
