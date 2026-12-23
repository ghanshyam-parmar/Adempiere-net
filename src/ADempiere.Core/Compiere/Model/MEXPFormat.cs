using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Export format (structure definition with its lines).
/// Port of <c>org.compiere.model.MEXPFormat</c>.
/// </summary>
public class MEXPFormat : X_EXP_Format
{
    private static readonly CCache<string, MEXPFormat> s_cache = new(Table_Name, 50);
    private static readonly CCache<int, MEXPFormat> exp_format_by_id_cache = new(Table_Name, 50);

    private List<MEXPFormatLine>? m_lines;
    private List<MEXPFormatLine>? m_lines_unique;

    /// <summary>Loads a format by ID.</summary>
    public MEXPFormat(IDictionary<string, object?> ctx, int expFormatId, string? trxName = null)
        : base(ctx, expFormatId, trxName)
    {
    }

    /// <summary>Creates a format from the current reader row.</summary>
    public MEXPFormat(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The format lines ordered by position.</summary>
    public List<MEXPFormatLine> GetFormatLines()
        => GetFormatLinesOrderedBy(X_EXP_FormatLine.COLUMNNAME_Position);

    /// <summary>The format lines ordered by the given column.</summary>
    public List<MEXPFormatLine> GetFormatLinesOrderedBy(string? orderBy)
    {
        if (m_lines is not null)
        {
            return m_lines;
        }

        var whereClause = X_EXP_FormatLine.COLUMNNAME_EXP_Format_ID + "=?";
        m_lines = new Query(GetCtx(), I_EXP_FormatLine.Table_Name, whereClause, Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("EXP_Format_ID")))
            .SetOrderBy(orderBy)
            .List<MEXPFormatLine>();

        return m_lines;
    }

    /// <summary>The lines that are part of the unique index.</summary>
    public ICollection<MEXPFormatLine> GetUniqueColumns()
    {
        if (m_lines_unique is not null)
        {
            return m_lines_unique;
        }

        var whereClause = X_EXP_FormatLine.COLUMNNAME_EXP_Format_ID + "= ?"
                          + " AND " + X_EXP_FormatLine.COLUMNNAME_IsPartUniqueIndex + "= ?";
        m_lines_unique = new Query(GetCtx(), I_EXP_FormatLine.Table_Name, whereClause, Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("EXP_Format_ID")), "Y")
            .SetOrderBy(X_EXP_FormatLine.COLUMNNAME_Position)
            .List<MEXPFormatLine>();

        return m_lines_unique;
    }

    /// <summary>Returns the format by ID (cached, with its lines preloaded).</summary>
    public static MEXPFormat Get(IDictionary<string, object?> ctx, int expFormatId, string? trxName)
    {
        var cached = exp_format_by_id_cache.Get(expFormatId);
        if (cached is not null)
        {
            return cached;
        }

        var format = new MEXPFormat(ctx, expFormatId, trxName);
        format.GetFormatLines();
        exp_format_by_id_cache.Put(expFormatId, format);
        return format;
    }

    /// <summary>Returns the format by value/client/version, or <see langword="null"/>.</summary>
    public static MEXPFormat? GetFormatByValueAD_Client_IDAndVersion(IDictionary<string, object?> ctx,
        string? value, int adClientId, string? version, string? trxName)
    {
        var key = value + version;
        var cached = s_cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var whereClause = X_EXP_Format.COLUMNNAME_Value + "=? AND AD_Client_ID = ? AND "
                          + X_EXP_Format.COLUMNNAME_Version + " = ?";

        var format = new Query(ctx, X_EXP_Format.Table_Name, whereClause, trxName)
            .SetParameters(value, adClientId, version)
            .First<MEXPFormat>();

        if (format is not null)
        {
            format.GetFormatLines();
            s_cache.Put(key, format);
            exp_format_by_id_cache.Put(format.Get_ValueAsInt(format.GetColumnIndex("EXP_Format_ID")), format);
        }

        return format;
    }

    /// <summary>Returns the format by UUID (also cached by value+version), or <see langword="null"/>.</summary>
    public static MEXPFormat? GetFormatByUuid(IDictionary<string, object?> ctx, string? uuid, string? trxName)
    {
        var cached = s_cache.Get(uuid ?? "");
        if (cached is not null)
        {
            return cached;
        }

        var format = new Query(ctx, I_EXP_Format.Table_Name, I_EXP_Format.COLUMNNAME_UUID + " = ? ", trxName)
            .SetParameters(uuid)
            .First<MEXPFormat>();

        if (format is not null)
        {
            format.GetFormatLines();
            s_cache.Put(uuid ?? "", format);
            // Set for version also, which is more friendly.
            s_cache.Put(format.Value + format.Version, format);
            exp_format_by_id_cache.Put(format.Get_ValueAsInt(format.GetColumnIndex("EXP_Format_ID")), format);
        }

        return format;
    }

    /// <summary>Returns the format by client/table/version, or <see langword="null"/>.</summary>
    public static MEXPFormat? GetFormatByAD_Client_IDAD_Table_IDAndVersion(IDictionary<string, object?> ctx,
        int adClientId, int adTableId, string? version, string? trxName)
    {
        var key = MTable.GetTableName(ctx, adTableId) + version;
        var cached = s_cache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var whereClause = " AD_Client_ID = ? "
                          + " AND " + X_EXP_Format.COLUMNNAME_AD_Table_ID + " = ? "
                          + " AND " + X_EXP_Format.COLUMNNAME_Version + " = ?";

        var format = new Query(ctx, X_EXP_Format.Table_Name, whereClause, trxName)
            .SetParameters(adClientId, adTableId, version)
            .First<MEXPFormat>();

        if (format is not null)
        {
            format.GetFormatLines();
            s_cache.Put(key, format);
            exp_format_by_id_cache.Put(format.Get_ValueAsInt(format.GetColumnIndex("EXP_Format_ID")), format);
        }

        return format;
    }

    /// <inheritdoc />
    public override string ToString()
        => "X_EXP_Format[ID=" + GetID() + "; Value = " + Value + "]";

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        var ids = GetAllIDs(Table_Name, "EXP_Format_ID=" + Get_ValueAsInt(GetColumnIndex("EXP_Format_ID")),
            Get_TrxName());
        foreach (var id in ids)
        {
            var line = new MEXPFormatLine(GetCtx(), id, Get_TrxName());
            line.Delete(true);
        }

        return true;
    }
}
