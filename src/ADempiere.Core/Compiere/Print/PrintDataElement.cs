using Compiere.Model;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// A single printable value (column name, value, display type and formatting).
/// Port of <c>org.compiere.print.PrintDataElement</c>.
/// </summary>
public class PrintDataElement
{
    /// <summary>XML tag name.</summary>
    public const string XML_TAG = "element";

    /// <summary>XML attribute: name.</summary>
    public const string XML_ATTRIBUTE_NAME = "name";

    /// <summary>XML attribute: key.</summary>
    public const string XML_ATTRIBUTE_KEY = "key";

    private readonly string m_columnName;
    private readonly object? m_value;
    private readonly int m_displayType;
    private readonly bool m_isPKey;
    private readonly bool m_isPageBreak;
    private string? m_formatPattern;
    private string? m_foreignColumnName;

    /// <summary>Creates a print data element.</summary>
    public PrintDataElement(string columnName, object? value, int displayType, bool isPKey, bool isPageBreak,
        string? format, string? foreignColumnName)
    {
        m_columnName = columnName ?? throw new ArgumentException("PrintDataElement - Name cannot be null");
        m_value = value;
        m_displayType = displayType;
        m_isPKey = isPKey;
        m_isPageBreak = isPageBreak;
        m_formatPattern = format;
        m_foreignColumnName = foreignColumnName;
    }

    /// <summary>Creates a print data element with a format pattern and a foreign column name.</summary>
    public PrintDataElement(string columnName, object? value, int displayType, string? pattern,
        string? foreignColumnName)
        : this(columnName, value, displayType, false, false, pattern, foreignColumnName)
    {
    }

    /// <summary>Creates a print data element with a format pattern.</summary>
    public PrintDataElement(string columnName, object? value, int displayType, string? pattern)
        : this(columnName, value, displayType, false, false, pattern, null)
    {
    }

    /// <summary>Creates a print data element.</summary>
    public PrintDataElement(string columnName, object? value, int displayType, bool isPKey, bool isPageBreak,
        string? format)
        : this(columnName, value, displayType, isPKey, isPageBreak, format, null)
    {
    }

    /// <summary>The column name.</summary>
    public string GetColumnName() => m_columnName;

    /// <summary>The foreign column name, or the column name when unset.</summary>
    public string GetForeignColumnName() => m_foreignColumnName ?? m_columnName;

    /// <summary>Sets the foreign column name.</summary>
    public void SetForeignColumnName(string? foreignColumnName) => m_foreignColumnName = foreignColumnName;

    /// <summary>The raw value.</summary>
    public object? GetValue() => m_value;

    /// <summary>The numeric value used by print functions.</summary>
    public decimal GetFunctionValue()
    {
        if (m_value is null)
        {
            return 0m;
        }

        // Numbers - return number value.
        if (m_value is decimal d)
        {
            return d;
        }

        if (m_value is IConvertible and not bool)
        {
            try
            {
                return Convert.ToDecimal(m_value, System.Globalization.CultureInfo.InvariantCulture);
            }
            catch
            {
                // Fall through to the length rule below.
            }
        }

        // Boolean - return 1 for true, 0 for false.
        if (m_value is bool b)
        {
            return b ? 1m : 0m;
        }

        // Return length.
        var s = m_value.ToString() ?? "";
        return s.Length;
    }

    /// <summary>The display value, formatted according to the display type.</summary>
    public string GetValueDisplay(Language? language)
    {
        if (m_value is null)
        {
            return "";
        }

        var retValue = m_value.ToString() ?? "";
        if (m_displayType == DisplayType.Location)
        {
            return GetValueDisplay_Location();
        }

        // ID columns should be printed as ID numbers.
        if (DisplayType.ID == m_displayType && m_value is KeyNamePair keyNamePair)
        {
            return keyNamePair.GetID() ?? "";
        }

        if (m_columnName == "C_BPartner_Location_ID" || m_columnName == "Bill_Location_ID")
        {
            return GetValueDisplay_BPLocation();
        }

        if (m_displayType == 0 || m_value is string || m_value is NamePair)
        {
            // Keep the raw text.
        }
        else if (language is not null) // Optional formatting of numbers and dates.
        {
            if (DisplayType.IsNumeric(m_displayType))
            {
                retValue = DisplayType.GetNumberFormat(m_displayType, language, m_formatPattern).Format(Convert.ToDecimal(m_value, System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (DisplayType.IsDate(m_displayType))
            {
                retValue = DisplayType.GetDateFormat(m_displayType, language, m_formatPattern).Format((DateTime)m_value);
            }
            else if (m_value is bool)
            {
                if (m_value.ToString() == "True")
                {
                    retValue = Msg.GetMsg(Env.GetCtx(), "Yes");
                }
                else if (m_value.ToString() == "False")
                {
                    retValue = Msg.GetMsg(Env.GetCtx(), "No");
                }
            }
        }

        return retValue;
    }

    /// <summary>Whether the string is a number.</summary>
    public static bool IsNumeric(string str) => System.Text.RegularExpressions.Regex.IsMatch(str, @"-?\d+(\.\d+)?");

    /// <summary>The value as text (the id for name pairs).</summary>
    public string GetValueAsString()
    {
        if (m_value is null)
        {
            return "";
        }

        var retValue = m_value.ToString() ?? "";
        if (m_value is NamePair namePair)
        {
            retValue = namePair.GetID() ?? "";
        }

        return retValue;
    }

    private string GetValueDisplay_BPLocation()
    {
        try
        {
            var cBPartnerLocationId = int.Parse(GetValueKey(), System.Globalization.CultureInfo.InvariantCulture);
            if (cBPartnerLocationId != 0)
            {
                var loc = MLocation.GetBPLocation(Env.GetCtx(), cBPartnerLocationId, null);
                if (loc is not null)
                {
                    return loc.ToStringCR();
                }
            }
        }
        catch
        {
            // Fall through to the raw value.
        }

        return m_value?.ToString() ?? "";
    }

    private string GetValueDisplay_Location()
    {
        try
        {
            var cLocationId = int.Parse(GetValueKey(), System.Globalization.CultureInfo.InvariantCulture);
            if (cLocationId != 0)
            {
                var loc = new MLocation(Env.GetCtx(), cLocationId, null);
                return loc.ToStringCR();
            }
        }
        catch
        {
            // Fall through to the raw value.
        }

        return m_value?.ToString() ?? "";
    }

    /// <summary>The key (id) of the value when it is a name pair.</summary>
    public string GetValueKey() => m_value is NamePair namePair ? (namePair.GetID() ?? "") : "";

    /// <summary>Whether the value is null.</summary>
    public bool IsNull() => m_value is null;

    /// <summary>The display type.</summary>
    public int GetDisplayType() => m_displayType;

    /// <summary>Whether the value is numeric.</summary>
    public bool IsNumeric()
    {
        if (m_displayType == 0)
        {
            return m_value is decimal;
        }

        return DisplayType.IsNumeric(m_displayType);
    }

    /// <summary>Whether the value is a date.</summary>
    public bool IsDate()
    {
        if (m_displayType == 0)
        {
            return m_value is DateTime;
        }

        return DisplayType.IsDate(m_displayType);
    }

    /// <summary>Whether the value is an id (raw ID columns excluded).</summary>
    public bool IsID()
    {
        if (DisplayType.ID == m_displayType)
        {
            return false;
        }

        return DisplayType.IsID(m_displayType);
    }

    /// <summary>Whether the value is yes/no.</summary>
    public bool IsYesNo()
    {
        if (m_displayType == 0)
        {
            return m_value is bool;
        }

        return DisplayType.YesNo == m_displayType;
    }

    /// <summary>Whether this is a primary key column.</summary>
    public bool IsPKey() => m_isPKey;

    /// <summary>Whether this element starts a page.</summary>
    public bool IsPageBreak() => m_isPageBreak;

    /// <inheritdoc />
    public override int GetHashCode()
        => m_value is null ? m_columnName.GetHashCode() : m_columnName.GetHashCode() + m_value.GetHashCode();

    /// <inheritdoc />
    public override bool Equals(object? compare)
    {
        if (compare is PrintDataElement pde && pde.GetColumnName() == m_columnName)
        {
            if (pde.GetValue() is not null && pde.GetValue()!.Equals(m_value))
            {
                return true;
            }

            if (pde.GetValue() is null && m_value is null)
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder(m_columnName).Append('=').Append(m_value);
        if (m_isPKey)
        {
            sb.Append("(PK)");
        }

        return sb.ToString();
    }

    /// <summary>Whether the value carries a key (is a name pair).</summary>
    public bool HasKey() => m_value is NamePair;

    /// <summary>The extended representation (id and name for name pairs).</summary>
    public string ToStringX()
    {
        if (m_value is NamePair pp)
        {
            var sb = new System.Text.StringBuilder(m_columnName);
            sb.Append('(').Append(pp.GetID()).Append(')')
                .Append('=').Append(pp.Name);
            if (m_isPKey)
            {
                sb.Append("(PK)");
            }

            return sb.ToString();
        }

        return ToString();
    }

    /// <summary>The format pattern.</summary>
    public string? GetM_formatPattern() => m_formatPattern;

    /// <summary>Sets the format pattern.</summary>
    public void SetM_formatPattern(string? pattern) => m_formatPattern = pattern;
}
