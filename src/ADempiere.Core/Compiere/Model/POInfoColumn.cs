using System.Globalization;

namespace Compiere.Model;

/// <summary>
/// Value object describing one persistent-object column.
/// Port of <c>org.compiere.model.POInfoColumn</c>.
/// </summary>
/// <remarks>
/// Java exposes the properties as public fields, and callers read them directly, so the port keeps the same public
/// field names (<c>AD_Column_ID</c>, <c>ColumnName</c>, …) instead of converting them to properties.
/// </remarks>
public class POInfoColumn
{
    /// <summary>Sentinel: the caller does not know the reference of the referenced table's key column.</summary>
    public const int KEY_REFERENCE_UNKNOWN = -1;

    /// <summary>Column ID.</summary>
    public int AD_Column_ID;

    /// <summary>Column name.</summary>
    public string? ColumnName;

    /// <summary>Virtual column SQL.</summary>
    public string? ColumnSQL;

    /// <summary>Is lazy loading.</summary>
    public bool IsLazyLoading;

    /// <summary>Display type.</summary>
    public int DisplayType;

    /// <summary>Data type.</summary>
    public Type? ColumnClass;

    /// <summary>Mandatory.</summary>
    public bool IsMandatory;

    /// <summary>Default value logic.</summary>
    public string? DefaultLogic;

    /// <summary>Updateable.</summary>
    public bool IsUpdateable;

    /// <summary>Label.</summary>
    public string? ColumnLabel;

    /// <summary>Description.</summary>
    public string? ColumnDescription;

    /// <summary>Primary key.</summary>
    public bool IsKey;

    /// <summary>Foreign key to parent.</summary>
    public bool IsParent;

    /// <summary>Translated.</summary>
    public bool IsTranslated;

    /// <summary>Encrypted.</summary>
    public bool IsEncrypted;

    /// <summary>Allow logging.</summary>
    public bool IsAllowLogging;

    /// <summary>Reference value.</summary>
    public int AD_Reference_Value_ID;

    /// <summary>Validation code.</summary>
    public string? ValidationCode;

    /// <summary>Field length.</summary>
    public int FieldLength;

    /// <summary>Minimum value.</summary>
    public string? ValueMin;

    /// <summary>Maximum value.</summary>
    public string? ValueMax;

    /// <summary>Minimum value as number.</summary>
    public decimal? ValueMin_BD;

    /// <summary>Maximum value as number.</summary>
    public decimal? ValueMax_BD;

    /// <summary>Calculated column (metas: pr50_us215).</summary>
    public bool IsCalculated;

    /// <summary>Allow copy from model.</summary>
    public bool IsAllowCopy;

    /// <summary>Creates the column info, looking up the reference's key column when needed.</summary>
    public POInfoColumn(
        int adColumnId,
        string? columnName,
        string? columnSql,
        int displayType,
        bool isMandatory,
        bool isUpdateable,
        string? defaultLogic,
        string? columnLabel,
        string? columnDescription,
        bool isKey,
        bool isParent,
        int referencevalueId,
        string? validationCode,
        int fieldLength,
        string? valueMin,
        string? valueMax,
        bool isTranslated,
        bool isEncrypted,
        bool isAllowLogging,
        bool isAllowCopy,
        string? transactionName)
        : this(
            adColumnId, columnName, columnSql, displayType, isMandatory, isUpdateable, defaultLogic,
            columnLabel, columnDescription, isKey, isParent, referencevalueId, validationCode,
            fieldLength, valueMin, valueMax, isTranslated, isEncrypted, isAllowLogging, isAllowCopy,
            transactionName, KEY_REFERENCE_UNKNOWN)
    {
    }

    /// <summary>Creates the column info with the referenced key's reference already resolved.</summary>
    public POInfoColumn(
        int adColumnId,
        string? columnName,
        string? columnSql,
        int displayType,
        bool isMandatory,
        bool isUpdateable,
        string? defaultLogic,
        string? columnLabel,
        string? columnDescription,
        bool isKey,
        bool isParent,
        int referencevalueId,
        string? validationCode,
        int fieldLength,
        string? valueMin,
        string? valueMax,
        bool isTranslated,
        bool isEncrypted,
        bool isAllowLogging,
        bool isAllowCopy,
        string? transactionName,
        int keyColumnReferenceId)
    {
        AD_Column_ID = adColumnId;
        ColumnName = columnName;
        ColumnSQL = columnSql;
        DisplayType = displayType;

        if (columnName is "AD_Language" or "EntityType")
        {
            DisplayType = Compiere.Util.DisplayType.StringType;
            ColumnClass = typeof(string);
        }
        else if (columnName is "Posted" or "Processed" or "Processing")
        {
            ColumnClass = typeof(bool);
        }
        else if (columnName == "Record_ID")
        {
            DisplayType = Compiere.Util.DisplayType.ID;
            ColumnClass = typeof(int);
        }
        else
        {
            ColumnClass = Compiere.Util.DisplayType.GetClass(displayType, true);
        }

        // ADEMPIERE-101: a Table reference whose key column is a String behaves as a String column.
        if (Compiere.Util.DisplayType.Table == DisplayType && referencevalueId > 0)
        {
            var resolvedKeyColumnReferenceId = keyColumnReferenceId;
            if (resolvedKeyColumnReferenceId == KEY_REFERENCE_UNKNOWN)
            {
                // Get the key ID.
                const string SqlKey = "Select AD_Key FROM AD_Ref_Table WHERE AD_Reference_ID=?";
                var keyColumnId = Compiere.Util.DB.GetSQLValueEx(transactionName, SqlKey, referencevalueId);

                // Get the reference ID.
                const string SqlRef = "Select AD_Reference_ID FROM AD_Column WHERE AD_Column_ID=?";
                resolvedKeyColumnReferenceId = Compiere.Util.DB.GetSQLValueEx(transactionName, SqlRef, keyColumnId);
            }

            if (Compiere.Util.DisplayType.StringType == resolvedKeyColumnReferenceId)
            {
                DisplayType = Compiere.Util.DisplayType.StringType;
                ColumnClass = typeof(string);
            }
        }

        IsMandatory = isMandatory;
        IsUpdateable = isUpdateable;
        DefaultLogic = defaultLogic;
        ColumnLabel = columnLabel;
        ColumnDescription = columnDescription;
        IsKey = isKey;
        IsParent = isParent;

        AD_Reference_Value_ID = referencevalueId;
        ValidationCode = validationCode;

        FieldLength = fieldLength;
        ValueMin = valueMin;
        try
        {
            if (!string.IsNullOrEmpty(valueMin))
            {
                ValueMin_BD = decimal.Parse(valueMin!, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }
        catch (Exception ex)
        {
            Compiere.Util.CLogger.Get().Log(Compiere.Util.LogLevel.Severe, "ValueMin=" + valueMin, ex);
        }

        ValueMax = valueMax;
        try
        {
            if (!string.IsNullOrEmpty(valueMax))
            {
                ValueMax_BD = decimal.Parse(valueMax!, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }
        catch (Exception ex)
        {
            Compiere.Util.CLogger.Get().Log(Compiere.Util.LogLevel.Severe, "ValueMax=" + valueMax, ex);
        }

        IsTranslated = isTranslated;
        IsEncrypted = isEncrypted;
        IsAllowLogging = isAllowLogging;
        IsAllowCopy = isAllowCopy;
    }

    /// <inheritdoc />
    public override string ToString()
        => $"POInfo.Column[{ColumnName},ID={AD_Column_ID},DisplayType={DisplayType},ColumnClass={ColumnClass},IsAllowCopy={IsAllowCopy}]";
}
