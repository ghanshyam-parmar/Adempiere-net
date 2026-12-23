using System.Data;
using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// Display-type constants and the type predicates/conversions built on them.
/// Port of <c>org.compiere.util.DisplayType</c>.
/// </summary>
/// <remarks>
/// Everything here is the static type system. Three paths are **not** ported because they resolve a reference table
/// through the model layer (<c>MRefTable.getById</c> / <c>MColumn.get</c>), which does not exist yet:
/// <list type="bullet">
/// <item>the <c>referenceValueId &gt; 0</c> branch of <see cref="GetSQLDataType"/>, <see cref="GetDBDataLength"/> and
/// <c>getDBDataType</c>;</item>
/// <item><c>isSameType(MColumn, …)</c> and <c>getDBDataLength(MColumn)</c>, which take an <c>MColumn</c>;</item>
/// <item><c>getDescription(int)</c>, which was not read for this slice.</item>
/// </list>
/// Where the reference branch is missing, the port falls through to the normal ID rules instead of recursing; that is
/// the only behavioural difference and is noted here rather than hidden.
/// </remarks>
public static class DisplayType
{
    /// <summary>String (Java constant <c>String</c>).</summary>
    public const int StringType = 10;

    /// <summary>Integer.</summary>
    public const int Integer = 11;

    /// <summary>Amount.</summary>
    public const int Amount = 12;

    /// <summary>ID.</summary>
    public const int ID = 13;

    /// <summary>Text.</summary>
    public const int Text = 14;

    /// <summary>Date.</summary>
    public const int Date = 15;

    /// <summary>Date-time.</summary>
    public const int DateTime = 16;

    /// <summary>List.</summary>
    public const int List = 17;

    /// <summary>Table.</summary>
    public const int Table = 18;

    /// <summary>Table direct.</summary>
    public const int TableDir = 19;

    /// <summary>Yes/No.</summary>
    public const int YesNo = 20;

    /// <summary>Location.</summary>
    public const int Location = 21;

    /// <summary>Number.</summary>
    public const int Number = 22;

    /// <summary>Binary.</summary>
    public const int Binary = 23;

    /// <summary>Time.</summary>
    public const int Time = 24;

    /// <summary>Account.</summary>
    public const int Account = 25;

    /// <summary>Row ID.</summary>
    public const int RowID = 26;

    /// <summary>Color.</summary>
    public const int Color = 27;

    /// <summary>Button.</summary>
    public const int Button = 28;

    /// <summary>Quantity.</summary>
    public const int Quantity = 29;

    /// <summary>Search.</summary>
    public const int Search = 30;

    /// <summary>Locator.</summary>
    public const int Locator = 31;

    /// <summary>Image.</summary>
    public const int Image = 32;

    /// <summary>Assignment.</summary>
    public const int Assignment = 33;

    /// <summary>Memo.</summary>
    public const int Memo = 34;

    /// <summary>Product attribute.</summary>
    public const int PAttribute = 35;

    /// <summary>Long text.</summary>
    public const int TextLong = 36;

    /// <summary>Cost price.</summary>
    public const int CostPrice = 37;

    /// <summary>File path.</summary>
    public const int FilePath = 38;

    /// <summary>File name.</summary>
    public const int FileName = 39;

    /// <summary>File path or name.</summary>
    public const int FilePathOrName = 53670;

    /// <summary>URL.</summary>
    public const int URL = 40;

    /// <summary>Printer name.</summary>
    public const int PrinterName = 42;

    /// <summary>Chart.</summary>
    public const int Chart = 53370;

    private const int IntegerDigits = 10;
    private const int MaxDigits = 22;
    private const int MaxFraction = 6;
    private const int AmountFraction = 2;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DisplayType));

    /// <summary>Returns true for numeric IDs (Table, Search, Account, …).</summary>
    public static bool IsID(int displayType)
        => displayType is ID or Table or TableDir or Search or Location or Locator
            or Account or Assignment or PAttribute or Image or Color;

    /// <summary>Returns true for numeric types stored as decimal.</summary>
    public static bool IsNumeric(int displayType)
        => displayType is Amount or Number or CostPrice or Integer or Quantity;

    /// <summary>Returns the default scale for databases without dynamic precision.</summary>
    public static int GetDefaultPrecision(int displayType) => displayType switch
    {
        Amount => 2,
        Number => 6,
        CostPrice or Quantity => 4,
        _ => 0,
    };

    /// <summary>Returns true for text types.</summary>
    public static bool IsText(int displayType)
        => displayType is StringType or Text or TextLong or Memo
            or FilePath or FileName or FilePathOrName
            or URL or PrinterName;

    /// <summary>Returns true for date types.</summary>
    public static bool IsDate(int displayType) => displayType is Date or DateTime or Time;

    /// <summary>Returns true for lookup types (List, Table, TableDir, Search).</summary>
    public static bool IsLookup(int displayType)
        => displayType is List or Table or TableDir or Search;

    /// <summary>Returns true for large objects.</summary>
    public static bool IsLOB(int displayType) => displayType is Binary or TextLong;

    /// <summary>Returns the numeric format for <paramref name="displayType"/>.</summary>
    public static DecimalFormat GetNumberFormat(int displayType, Language? language, string? pattern)
    {
        var myLanguage = language ?? Language.GetLoginLanguage();
        var locale = myLanguage.GetLocale();

        var format = new DecimalFormat { Culture = locale };
        if (!string.IsNullOrEmpty(pattern))
        {
            try
            {
                format.ApplyPattern(pattern!);
                return format;
            }
            catch (ArgumentException)
            {
                Log.Log(LogLevel.Warning, "Invalid number format: " + pattern);
            }
        }
        else if (displayType == Integer)
        {
            format.ParseIntegerOnly = true;
            format.MaximumIntegerDigits = IntegerDigits;
            format.MaximumFractionDigits = 0;
        }
        else if (displayType == Quantity)
        {
            format.MaximumIntegerDigits = MaxDigits;
            format.MaximumFractionDigits = MaxFraction;
        }
        else if (displayType is Amount or CostPrice)
        {
            format.MaximumIntegerDigits = MaxDigits;
            format.MaximumFractionDigits = MaxFraction;
            format.MinimumFractionDigits = AmountFraction;
        }
        else
        {
            format.MaximumIntegerDigits = MaxDigits;
            format.MaximumFractionDigits = MaxFraction;
            format.MinimumFractionDigits = 1;
        }

        return format;
    }

    /// <summary>Returns the numeric format for <paramref name="displayType"/>.</summary>
    public static DecimalFormat GetNumberFormat(int displayType, Language? language)
        => GetNumberFormat(displayType, language, null);

    /// <summary>Returns the numeric format for <paramref name="displayType"/>.</summary>
    public static DecimalFormat GetNumberFormat(int displayType)
        => GetNumberFormat(displayType, null);

    /// <summary>Returns the date format.</summary>
    public static SimpleDateFormat GetDateFormat() => GetDateFormat(Date, null);

    /// <summary>Returns the date format for <paramref name="language"/>.</summary>
    public static SimpleDateFormat GetDateFormat(Language? language) => GetDateFormat(Date, language);

    /// <summary>Returns the date format for <paramref name="displayType"/>.</summary>
    public static SimpleDateFormat GetDateFormat(int displayType) => GetDateFormat(displayType, null);

    /// <summary>Returns the date format for <paramref name="displayType"/>.</summary>
    public static SimpleDateFormat GetDateFormat(int displayType, Language? language)
        => GetDateFormat(displayType, language, null);

    /// <summary>Returns the date format for <paramref name="displayType"/>.</summary>
    public static SimpleDateFormat GetDateFormat(int displayType, Language? language, string? pattern)
    {
        var myLanguage = language ?? Env.GetLanguage(Env.GetCtx());

        if (!string.IsNullOrEmpty(pattern))
        {
            try
            {
                return new SimpleDateFormat(pattern!);
            }
            catch (ArgumentException)
            {
                Log.Log(LogLevel.Warning, "Invalid date pattern: " + pattern);
            }
        }

        if (displayType == DateTime)
        {
            return myLanguage.GetDateTimeFormat();
        }

        if (displayType == Time)
        {
            return myLanguage.GetTimeFormat();
        }

        return myLanguage.GetDateFormat();
    }

    /// <summary>Returns the JDBC date format <c>yyyy-MM-dd</c>.</summary>
    public static SimpleDateFormat GetDateFormat_Jdbc() => new("yyyy-MM-dd");

    /// <summary>Returns the default timestamp format <c>yyyy-MM-dd HH:mm:ss</c>.</summary>
    public static SimpleDateFormat GetTimestampFormat_Default() => new("yyyy-MM-dd HH:mm:ss");

    /// <summary>Returns the storage type for <paramref name="displayType"/>.</summary>
    /// <param name="yesNoAsBoolean">When true, Yes/No maps to <see cref="bool"/> instead of string.</param>
    public static Type GetClass(int displayType, bool yesNoAsBoolean)
    {
        if (IsText(displayType) || displayType == List)
        {
            return typeof(string);
        }

        if (IsID(displayType) || displayType == Integer)
        {
            return typeof(int); // Note: Integer is stored as decimal in ADempiere.
        }

        if (IsNumeric(displayType))
        {
            return typeof(decimal);
        }

        if (IsDate(displayType))
        {
            return typeof(DateTime);
        }

        if (displayType == YesNo)
        {
            return yesNoAsBoolean ? typeof(bool) : typeof(string);
        }

        if (displayType == Button)
        {
            return typeof(string);
        }

        if (IsLOB(displayType))
        {
            return typeof(byte[]); // CLOB is string in Java; byte[] for LOBs.
        }

        return typeof(object);
    }

    /// <summary>Returns the SQL data type in Oracle notation.</summary>
    public static string GetSQLDataType(int displayType, string columnName, int fieldLength, int referenceValueId)
    {
        ArgumentNullException.ThrowIfNull(columnName);

        if (columnName == "EntityType" || columnName == "AD_Language")
        {
            return "VARCHAR2(" + fieldLength + ")";
        }

        if (IsID(displayType))
        {
            if (displayType == Image && columnName == "BinaryData")
            {
                return "BLOB";
            }

            // NOTE: the referenceValueId > 0 branch (MRefTable/MColumn recursion) is not ported; see class remarks.
            if (columnName.EndsWith("_ID", StringComparison.Ordinal)
                || columnName.EndsWith("_ID_To", StringComparison.Ordinal)
                || columnName is "AD_Key" or "AD_Display"
                || columnName.EndsWith("tedBy", StringComparison.Ordinal)
                || columnName.EndsWith("_Acct", StringComparison.Ordinal))
            {
                return "NUMBER(10)";
            }

            if (fieldLength < 4)
            {
                return "CHAR(" + fieldLength + ")";
            }

            return "VARCHAR2(" + fieldLength + ")";
        }

        if (displayType == Integer)
        {
            return "NUMBER(10)";
        }

        if (IsDate(displayType))
        {
            return "DATE";
        }

        if (IsNumeric(displayType))
        {
            return "NUMBER";
        }

        if (displayType == Binary)
        {
            return "BLOB";
        }

        if (displayType == TextLong
            || (displayType == Text && fieldLength >= 4000)
            || (displayType == Memo && fieldLength >= 4000))
        {
            return "CLOB";
        }

        if (displayType == YesNo)
        {
            return "CHAR(1)";
        }

        if (displayType == List)
        {
            return fieldLength == 1 ? "CHAR(" + fieldLength + ")" : "NVARCHAR2(" + fieldLength + ")";
        }

        if (displayType is Color or Button)
        {
            return columnName.EndsWith("_ID", StringComparison.Ordinal)
                ? "NUMBER(10)"
                : "CHAR(" + fieldLength + ")";
        }

        if (!IsText(displayType))
        {
            Log.Severe("Unhandled Data Type = " + displayType);
        }

        return "NVARCHAR2(" + fieldLength + ")";
    }

    /// <summary>Returns the DB data length for <paramref name="displayType"/>.</summary>
    public static int GetDBDataLength(int displayType, string columnName, int fieldLength, int referenceValueId)
    {
        ArgumentNullException.ThrowIfNull(columnName);

        if (columnName == "EntityType" || columnName == "AD_Language")
        {
            return fieldLength;
        }

        if (IsID(displayType))
        {
            if (displayType == Image && columnName == "BinaryData")
            {
                return 0;
            }

            // NOTE: the referenceValueId > 0 branch is not ported; see class remarks.
            if (columnName.EndsWith("_ID", StringComparison.Ordinal)
                || columnName.EndsWith("_ID_To", StringComparison.Ordinal)
                || columnName is "AD_Key" or "AD_Display"
                || columnName.EndsWith("tedBy", StringComparison.Ordinal)
                || columnName.EndsWith("_Acct", StringComparison.Ordinal))
            {
                return 10;
            }

            return fieldLength < 4 ? fieldLength : fieldLength;
        }

        if (displayType == Integer)
        {
            return fieldLength <= 0 || fieldLength > 10 ? 10 : fieldLength;
        }

        if (IsDate(displayType))
        {
            return fieldLength <= 0 || fieldLength > 7 ? 7 : fieldLength;
        }

        if (IsNumeric(displayType))
        {
            return fieldLength <= 0 || fieldLength > 22 ? 22 : fieldLength;
        }

        if (displayType == Binary)
        {
            return 0;
        }

        if (displayType == TextLong || (displayType == Text && fieldLength >= 4000))
        {
            return fieldLength;
        }

        if (displayType == YesNo)
        {
            return 1;
        }

        if (displayType == List)
        {
            return fieldLength;
        }

        if (displayType == Button)
        {
            return columnName.EndsWith("_ID", StringComparison.Ordinal) ? 10 : fieldLength;
        }

        if (!IsText(displayType))
        {
            Log.Severe("Unhandled Data Type = " + displayType);
        }

        return fieldLength;
    }

    /// <summary>
    /// Whether the database type/size of a column matches the dictionary definition.
    /// Port of Java <c>DisplayType.isSameType(MColumn, int, int)</c> with the JDBC <c>java.sql.Types</c> ints replaced
    /// by the ported <see cref="DbType"/> mapping (same groupings: varchar, numeric/decimal, date-time families compare
    /// loosely; CLOB/BLOB ignore the length).
    /// </summary>
    /// <param name="column">column.</param>
    /// <param name="dataType">current database type.</param>
    /// <param name="dataLength">current database length/precision.</param>
    /// <returns>true when the physical type matches the dictionary.</returns>
    public static bool IsSameType(Compiere.Model.MColumn column, DbType dataType, int dataLength)
    {
        var columnDataType = GetDBDataType(column.GetAD_Reference_ID(), column.GetColumnName() ?? string.Empty,
            column.GetFieldLength(), column.GetAD_Reference_Value_ID());
        var columnDataLength = GetDBDataLength(column.GetAD_Reference_ID(), column.GetColumnName() ?? string.Empty,
            column.GetFieldLength(), column.GetAD_Reference_Value_ID());
        if (columnDataType == dataType)
        {
            return columnDataLength == 0 || columnDataLength == dataLength;
        }

        //	Varchar
        if (dataType is DbType.String or DbType.StringFixedLength or DbType.AnsiString
                or DbType.AnsiStringFixedLength
            && columnDataType is DbType.String or DbType.StringFixedLength or DbType.AnsiString
                or DbType.AnsiStringFixedLength)
        {
            return columnDataLength == 0 || columnDataLength == dataLength;
        }

        if (dataType is DbType.Decimal or DbType.Double or DbType.Single or DbType.VarNumeric
            && columnDataType is DbType.Decimal or DbType.Double or DbType.Single or DbType.VarNumeric)
        {
            return columnDataLength == 0 || columnDataLength == dataLength;
        }

        if (dataType is DbType.DateTime or DbType.DateTime2 or DbType.DateTimeOffset or DbType.Date or DbType.Time
            && columnDataType is DbType.DateTime or DbType.DateTime2 or DbType.DateTimeOffset or DbType.Date
                or DbType.Time)
        {
            return columnDataLength == 0 || columnDataLength == dataLength;
        }

        //	CLOB / BLOB: the field length is not important
        return dataType == DbType.Binary && columnDataType == DbType.Binary
               || dataType == DbType.String && columnDataType == DbType.String && columnDataLength == 0;
    }
    /// <summary>Returns the <see cref="DbType"/> used to compare against the database.</summary>
    public static DbType GetDBDataType(int displayType, string columnName, int fieldLength, int referenceValueId)
        => GetDBDataTypeCore(displayType, columnName, fieldLength, referenceValueId);

    private static DbType GetDBDataTypeCore(int displayType, string columnName, int fieldLength, int referenceValueId)
    {
        if (columnName == "EntityType" || columnName == "AD_Language")
        {
            return DbType.String;
        }

        if (IsID(displayType))
        {
            if (displayType == Image && columnName == "BinaryData")
            {
                return DbType.Binary;
            }

            if (columnName.EndsWith("_ID", StringComparison.Ordinal)
                || columnName.EndsWith("_ID_To", StringComparison.Ordinal)
                || columnName is "AD_Key" or "AD_Display"
                || columnName.EndsWith("tedBy", StringComparison.Ordinal)
                || columnName.EndsWith("_Acct", StringComparison.Ordinal))
            {
                return DbType.Decimal;
            }

            return fieldLength < 4 ? DbType.AnsiStringFixedLength : DbType.String;
        }

        if (displayType == Integer || IsNumeric(displayType))
        {
            return DbType.Decimal;
        }

        if (IsDate(displayType))
        {
            return DbType.DateTime;
        }

        if (displayType == Binary)
        {
            return DbType.Binary;
        }

        if (displayType == TextLong || (displayType == Text && fieldLength >= 4000))
        {
            return DbType.String;
        }

        if (displayType == YesNo)
        {
            return DbType.AnsiStringFixedLength;
        }

        if (displayType == List)
        {
            return fieldLength == 1 ? DbType.AnsiStringFixedLength : DbType.String;
        }

        if (displayType is Color or Button)
        {
            return columnName.EndsWith("_ID", StringComparison.Ordinal) ? DbType.Decimal : DbType.AnsiStringFixedLength;
        }

        return DbType.String;
    }

    // getDescription(int) is not ported yet: the Java body was not read for this slice, and guessing its
    // translated labels would be worse than leaving it out.
}
