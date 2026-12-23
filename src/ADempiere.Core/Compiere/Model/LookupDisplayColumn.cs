namespace Compiere.Model;

/// <summary>
/// Describes a column used to display lookup values.
/// Port of <c>org.compiere.model.LookupDisplayColumn</c>.
/// </summary>
public class LookupDisplayColumn
{
    /// <summary>The column name.</summary>
    public string? ColumnName;

    /// <summary>Whether the column is translated.</summary>
    public bool IsTranslated;

    /// <summary>The display type.</summary>
    public int DisplayType;

    /// <summary>The reference value id.</summary>
    public int AD_Reference_ID;

    /// <summary>The column SQL (virtual columns).</summary>
    public readonly string? ColumnSQL;

    /// <summary>Whether the column is virtual.</summary>
    public readonly bool IsVirtual;

    /// <summary>Creates a display column.</summary>
    public LookupDisplayColumn(string? columnName, bool isTranslated, int adReferenceId, int adReferenceValueId)
        : this(columnName, null, isTranslated, adReferenceId, adReferenceValueId)
    {
    }

    /// <summary>Creates a display column with column SQL.</summary>
    public LookupDisplayColumn(string? columnName, string? columnSql, bool isTranslated, int adReferenceId,
        int adReferenceValueId)
    {
        ColumnName = columnName;
        IsTranslated = isTranslated;
        DisplayType = adReferenceId;
        AD_Reference_ID = adReferenceValueId;
        ColumnSQL = columnSql;
        IsVirtual = !Compiere.Util.Util.IsEmpty(columnSql, true);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("LookupDisplayColumn[");
        sb.Append("ColumnName=").Append(ColumnName);
        if (IsVirtual)
        {
            sb.Append(",ColumnSQL=").Append(ColumnSQL);
        }

        if (IsTranslated)
        {
            sb.Append(",IsTranslated");
        }

        sb.Append(",DisplayType=").Append(DisplayType);
        if (AD_Reference_ID != 0)
        {
            sb.Append(",AD_Reference_ID=").Append(AD_Reference_ID);
        }

        sb.Append(']');
        return sb.ToString();
    }
}
