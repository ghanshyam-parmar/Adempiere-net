using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Impexp;

/// <summary>
/// Import Format Row with parsing capability.
/// Port of <c>org.compiere.impexp.ImpFormatRow</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>StringBuffer</c> → <see cref="StringBuilder"/>,
/// <c>BigDecimal</c> → <see cref="decimal"/>, <c>Timestamp</c> → <see cref="DateTime"/>,
/// <c>java.text.SimpleDateFormat</c> → <see cref="Compiere.Util.SimpleDateFormat"/>,
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>.
/// <para>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item>The generated <c>X_AD_ImpFormat_Row</c> of this port does not emit the Java list constants
/// (<c>DATATYPE_String</c>, <c>DATATYPE_Date</c>, <c>DATATYPE_Number</c>, <c>DATATYPE_Constant</c>). They are
/// reproduced as private constants with the values of
/// <c>org.adempiere.core.domains.models.X_AD_ImpFormat_Row</c> (<c>S</c>/<c>D</c>/<c>N</c>/<c>C</c>).</item>
/// <item><c>org.compiere.model.Callout</c> is not ported (the port has callout-like process classes, but no
/// <c>Callout</c> interface and no <c>convert(String, String)</c> contract). The <c>callout</c> argument of
/// <see cref="SetFormatInfo"/> is therefore accepted and ignored, and <see cref="Parse"/> does not apply a callout.
/// The rest of the parsing behaviour is unchanged.</item>
/// <item>Java's <c>DateFormat.getDateInstance()</c> fallback → <see cref="DisplayType.GetDateFormat()"/> (the port's
/// date format for the login language); Java's <c>setLenient(true)</c> is not reproduced because the port's
/// <see cref="Compiere.Util.SimpleDateFormat"/> always parses strictly. A value that only a lenient parser would accept
/// falls into the same <c>ParseException</c> path and is replaced with the current time, as Java does.</item>
/// <item>Java returns <c>Timestamp.toString()</c> with the milliseconds cut off; the port formats the same
/// <c>yyyy-MM-dd HH:mm:ss</c> JDBC text and cuts at the <c>'.'</c>, so the result is identical.</item>
/// <item><c>BigDecimal.divide(..., 2, RoundingMode.HALF_UP)</c> → <see cref="Math.Round(decimal, int, MidpointRounding)"/>
/// with <see cref="MidpointRounding.AwayFromZero"/> (Java's <c>HALF_UP</c>).</item>
/// <item>Null-safety: where Java calls <c>dataType.equals(...)</c>/<c>m_dataType.equals(...)</c>, the port compares the
/// constant first, so a null data type takes the "DataType must be S/D/N/C" branch instead of throwing
/// <c>NullPointerException</c>.</item>
/// </list>
/// </para>
/// </remarks>
public sealed class ImpFormatRow
{
    private const string DATATYPE_String = "S";
    private const string DATATYPE_Date = "D";
    private const string DATATYPE_Number = "N";
    private const string DATATYPE_Constant = "C";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ImpFormatRow));

    private int m_seqNo;
    private string? m_columnName;
    private int m_startNo;
    private int m_endNo;
    private string? m_dataType;
    private string m_dataFormat = "";
    private string m_decimalPoint = ".";
    private bool m_divideBy100;
    private string m_constantValue = "";
    private bool m_constantIsString = true;
    //
    private string? m_defaultValue;
    //
    private SimpleDateFormat? m_dformat;
    private int m_maxLength;

    /// <summary>
    /// Constructor for fixed format.
    /// </summary>
    /// <param name="seqNo">Sequence.</param>
    /// <param name="columnName">DB column name.</param>
    /// <param name="startNo">Start no.</param>
    /// <param name="endNo">End no.</param>
    /// <param name="dataType">Data type - see <c>DATATYPE_</c> constants.</param>
    /// <param name="maxLength">If String it is the maximum length (truncated).</param>
    public ImpFormatRow(int seqNo, string? columnName, int startNo, int endNo, string? dataType, int maxLength)
    {
        m_seqNo = seqNo;
        SetColumnName(columnName);
        m_startNo = startNo;
        m_endNo = endNo;
        SetDataType(dataType);
        SetMaxLength(maxLength);
    }	//	ImpFormatRow

    /// <summary>
    /// Constructor for non-fixed format.
    /// </summary>
    /// <param name="seqNo">Sequence.</param>
    /// <param name="columnName">DB column name.</param>
    /// <param name="dataType">Data type - see <c>DATATYPE_</c> constants.</param>
    /// <param name="maxLength">If String it is the maximum length (truncated).</param>
    public ImpFormatRow(int seqNo, string? columnName, string? dataType, int maxLength)
    {
        m_seqNo = seqNo;
        SetColumnName(columnName);
        SetDataType(dataType);
        SetMaxLength(maxLength);
    }	//	ImpFormatRow

    /// <summary>
    /// Sequence No.
    /// </summary>
    /// <returns>Seq no.</returns>
    public int GetSeqNo() => m_seqNo;

    /// <summary>
    /// Set Sequence No.
    /// </summary>
    /// <param name="newSeqNo">Sequence.</param>
    public void SetSeqNo(int newSeqNo) => m_seqNo = newSeqNo;

    /// <summary>
    /// Start Position.
    /// </summary>
    /// <param name="newStartNo">Start position.</param>
    public void SetStartNo(int newStartNo) => m_startNo = newStartNo;

    /// <summary>
    /// Get Start Position.
    /// </summary>
    /// <returns>Start position.</returns>
    public int GetStartNo() => m_startNo;

    /// <summary>
    /// End Position.
    /// </summary>
    /// <param name="newEndNo">End position.</param>
    public void SetEndNo(int newEndNo) => m_endNo = newEndNo;

    /// <summary>
    /// Get End Position.
    /// </summary>
    /// <returns>End Position.</returns>
    public int GetEndNo() => m_endNo;

    /// <summary>
    /// Column.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    public void SetColumnName(string? columnName)
    {
        if (global::Compiere.Util.Util.IsEmpty(columnName))
        {
            throw new ArgumentException("ColumnName must be at least 1 char");
        }

        m_columnName = columnName;
    }   //  SetColumnName

    /// <summary>
    /// Get Column Name.
    /// </summary>
    /// <returns>Column Name.</returns>
    public string? GetColumnName() => m_columnName;

    /// <summary>
    /// Data Type.
    /// </summary>
    /// <param name="dataType">Data type - see <c>DATATYPE_</c> constants.</param>
    public void SetDataType(string? dataType)
    {
        if (DATATYPE_String.Equals(dataType) || DATATYPE_Date.Equals(dataType)
            || DATATYPE_Number.Equals(dataType) || DATATYPE_Constant.Equals(dataType))
        {
            m_dataType = dataType;
        }
        else
        {
            throw new ArgumentException("DataType must be S/D/N/C");
        }
    }   //  SetDataType

    /// <summary>
    /// Data Type.
    /// </summary>
    /// <returns>Data type.</returns>
    public string? GetDataType() => m_dataType;

    /// <summary>
    /// Is String.
    /// </summary>
    /// <returns>True if data type is String.</returns>
    public bool IsString()
    {
        if (DATATYPE_Constant.Equals(m_dataType))
        {
            return m_constantIsString;
        }

        return DATATYPE_String.Equals(m_dataType);
    }	//	IsString

    /// <summary>
    /// Is Number.
    /// </summary>
    /// <returns>True if data type is Number.</returns>
    public bool IsNumber() => DATATYPE_Number.Equals(m_dataType);

    /// <summary>
    /// Is Date.
    /// </summary>
    /// <returns>True if data type is Date.</returns>
    public bool IsDate() => DATATYPE_Date.Equals(m_dataType);

    /// <summary>
    /// Is Constant.
    /// </summary>
    /// <returns>True if data type is Constant.</returns>
    public bool IsConstant() => DATATYPE_Constant.Equals(m_dataType);

    /// <summary>
    /// Set Format Info.
    /// </summary>
    /// <param name="dataFormat">Data format - see <c>DATATYPE_</c> constants.</param>
    /// <param name="decimalPoint">Decimal point representation.</param>
    /// <param name="divideBy100">Divide number by 100.</param>
    /// <param name="constantValue">Constant value.</param>
    /// <param name="callout">Java callout - accepted and ignored (see the class remarks).</param>
    /// <param name="defaultValue">Default.</param>
    public void SetFormatInfo(string? dataFormat, string? decimalPoint, bool divideBy100,
        string? constantValue, string? callout, string? defaultValue)
    {
        if (dataFormat is null)
        {
            m_dataFormat = "";
        }
        else
        {
            m_dataFormat = dataFormat;
        }

        m_dformat = null; // ADD THIS LINE TO RESET date format
        //	number
        if (decimalPoint is null || !decimalPoint.Equals(",", StringComparison.Ordinal))
        {
            m_decimalPoint = ".";
        }
        else
        {
            m_decimalPoint = ",";
        }

        m_divideBy100 = divideBy100;
        //	constant
        if (constantValue is null
            || constantValue.Length == 0
            || !DATATYPE_Constant.Equals(m_dataType))
        {
            m_constantValue = "";
            m_constantIsString = true;
        }
        else
        {
            m_constantValue = constantValue;
            m_constantIsString = false;
            for (var i = 0; i < m_constantValue.Length; i++)
            {
                var c = m_constantValue[i];
                if (!(char.IsDigit(c) || c == '.'))	//	if a constant number, it must be with . (not ,)
                {
                    m_constantIsString = true;
                    break;
                }
            }
        }

        //		default
        m_defaultValue = defaultValue;

        //	callout
        //	GAP: org.compiere.model.Callout is not ported. Java resolves the class through Class.forName, instantiates
        //	it and keeps the method name (m_callout/m_method) so that parse() can call convert(); the port has no
        //	Callout interface, so the callout text is not resolved. See the class remarks.
    }   //  SetFormatInfo

    /// <summary>
    /// Get Format.
    /// </summary>
    /// <returns>Data Format.</returns>
    public string GetDataFormat() => m_dataFormat;

    /// <summary>
    /// Get Decimal Point.
    /// </summary>
    /// <returns>Decimal Point.</returns>
    public string GetDecimalPoint() => m_decimalPoint;

    /// <summary>
    /// Divide result by 100.
    /// </summary>
    /// <returns>True if result will be divided by 100.</returns>
    public bool IsDivideBy100() => m_divideBy100;

    /// <summary>
    /// Get the constant value.
    /// </summary>
    /// <returns>Constant value.</returns>
    public string GetConstantValue() => m_constantValue;

    /// <summary>
    /// Get the default value.
    /// </summary>
    /// <returns>Default value.</returns>
    public string? GetDefaultValue() => m_defaultValue;

    /// <summary>
    /// Set maximum length for Strings (truncated). Ignored, if 0.
    /// </summary>
    /// <param name="maxLength">Max length.</param>
    public void SetMaxLength(int maxLength) => m_maxLength = maxLength;

    /// <summary>
    /// Parse value. Field content in [] are treated as comments.
    /// </summary>
    /// <param name="info">Data item.</param>
    /// <returns>Parsed info.</returns>
    public string Parse(string? info)
    {
        if (info is null || info.Length == 0)
        {
            return "";
        }

        //	Comment ?
        if (info.StartsWith("[", StringComparison.Ordinal) && info.EndsWith("]", StringComparison.Ordinal))
        {
            return "";
        }

        //
        string? retValue;
        if (IsNumber())
        {
            retValue = ParseNumber(info);
        }
        else if (IsDate())
        {
            retValue = ParseDate(info);
        }
        else if (IsConstant())
        {
            retValue = m_constantIsString ? ParseString(m_constantValue) : m_constantValue;
        }
        else
        {
            retValue = ParseString(info);
        }

        //
        //	GAP: Java applies m_callout.convert(m_method, retValue) here; Callout is not ported (see class remarks).
        if (retValue is null)
        {
            retValue = "";
        }

        return retValue.Trim();
    }	//	Parse

    /// <summary>
    /// Return date as <c>YYYY-MM-DD HH24:MI:SS</c> (JDBC Timestamp format w/o milliseconds).
    /// </summary>
    /// <param name="info">Data.</param>
    /// <returns>Date as JDBC format String.</returns>
    private string ParseDate(string info)
    {
        if (m_dformat is null)
        {
            try
            {
                m_dformat = new SimpleDateFormat(m_dataFormat);
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "ImpFormatRow.parseDate Format=" + m_dataFormat, e);
            }

            //	Java: m_dformat = (SimpleDateFormat)DateFormat.getDateInstance();
            m_dformat ??= DisplayType.GetDateFormat();
            //	Java: m_dformat.setLenient(true); the port's SimpleDateFormat has no leniency switch (strict parsing).
        }

        DateTime ts;
        //	Java: m_dformat is non-null here; the local keeps the port's nullable analysis explicit.
        var dformat = m_dformat ?? DisplayType.GetDateFormat();
        try
        {
            ts = dformat.Parse(info);
        }
        catch (FormatException pe)
        {
            Log.Log(LogLevel.Severe, "ImpFormatRow.parseDate - " + info, pe);
            ts = DateTime.Now;	//	Java: new Timestamp(System.currentTimeMillis())
        }

        //
        var dateString = ts.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
        var dot = dateString.IndexOf('.');
        return dot >= 0 ? dateString[..dot] : dateString;	//	cut off milliseconds
    }	//	ParseDate

    /// <summary>
    /// Return String. - clean ' and backslash - check max length.
    /// </summary>
    /// <param name="info">Data.</param>
    /// <returns>Info within in SQL format.</returns>
    private string ParseString(string info)
    {
        var retValue = info;
        //	Length restriction
        if (m_maxLength > 0 && retValue.Length > m_maxLength)
        {
            retValue = retValue[..m_maxLength];
        }

        //  copy characters		(wee need to look through anyway)
        var output = new StringBuilder(retValue.Length);
        foreach (var c in retValue)
        {
            if (c == '\'')
            {
                output.Append("''");
            }
            else if (c == '\\')
            {
                output.Append("\\\\");
            }
            else
            {
                output.Append(c);
            }
        }

        return output.ToString();
    }	//	ParseString

    /// <summary>
    /// Return number with "." decimal.
    /// </summary>
    /// <param name="info">Data.</param>
    /// <returns>Converted number.</returns>
    private string ParseNumber(string info)
    {
        var hasPoint = info.Contains('.', StringComparison.Ordinal);
        var hasComma = info.Contains(',', StringComparison.Ordinal);
        //	delete thousands
        if (hasComma && m_decimalPoint.Equals(".", StringComparison.Ordinal))
        {
            info = info.Replace(',', ' ');
        }

        if (hasPoint && m_decimalPoint.Equals(",", StringComparison.Ordinal))
        {
            info = info.Replace('.', ' ');
        }

        hasComma = info.Contains(',', StringComparison.Ordinal);

        //	replace decimal
        if (hasComma && m_decimalPoint.Equals(",", StringComparison.Ordinal))
        {
            info = info.Replace(',', '.');
        }

        //	remove everything but digits & '.' & '-'
        var sb = new StringBuilder();
        foreach (var c in info)
        {
            if (char.IsDigit(c) || c == '.' || c == '-')
            {
                sb.Append(c);
            }
        }

        if (sb.Length == 0)
        {
            return "0";
        }

        //	Java: new BigDecimal(sb.toString())
        var bd = decimal.Parse(sb.ToString(),
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture);
        if (m_divideBy100)	//	assumed two decimal scale
        {
            bd = Math.Round(bd / 100m, 2, MidpointRounding.AwayFromZero);
        }

        return bd.ToString(CultureInfo.InvariantCulture);
    }	//	ParseNumber

}	//	ImpFormatRow
