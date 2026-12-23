using System.Globalization;

namespace Compiere.Process;

/// <summary>
/// One parameter of a process instance, with optional range ("to") value and display info.
/// Port of <c>org.compiere.process.ProcessInfoParameter</c>.
/// </summary>
public class ProcessInfoParameter
{
    private string? m_ParameterName;
    private object? m_Parameter;
    private object? m_Parameter_To;
    private string m_Info = "";
    private string m_Info_To = "";

    /// <summary>Creates a parameter.</summary>
    public ProcessInfoParameter(string? parameterName, object? parameter, object? parameter_To, string? info, string? info_To)
    {
        SetParameterName(parameterName);
        SetParameter(parameter);
        SetParameter_To(parameter_To);
        SetInfo(info);
        SetInfo_To(info_To);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        // From .. To
        if (m_Parameter_To is not null || m_Info_To.Length > 0)
        {
            return "ProcessInfoParameter[" + m_ParameterName + "=" + m_Parameter
                   + (m_Parameter is null ? "" : "{" + m_Parameter.GetType().FullName + "}")
                   + " (" + m_Info + ") - "
                   + m_Parameter_To
                   + (m_Parameter_To is null ? "" : "{" + m_Parameter_To.GetType().FullName + "}")
                   + " (" + m_Info_To + ")";
        }

        // Value
        return "ProcessInfoParameter[" + m_ParameterName + "=" + m_Parameter
               + (m_Parameter is null ? "" : "{" + m_Parameter.GetType().FullName + "}")
               + " (" + m_Info + ")";
    }

    /// <summary>The display info of the parameter.</summary>
    public string GetInfo() => m_Info;

    /// <summary>The display info of the "to" parameter.</summary>
    public string GetInfo_To() => m_Info_To;

    /// <summary>The parameter value.</summary>
    public object? GetParameter() => m_Parameter;

    /// <summary>The parameter value as an integer.</summary>
    public int GetParameterAsInt()
    {
        if (m_Parameter is null)
        {
            return 0;
        }

        if (m_Parameter is IConvertible convertible)
        {
            try
            {
                return convertible.ToInt32(CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                // Fall through to the string parse below.
            }
        }

        return int.TryParse(m_Parameter.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
            ? value
            : 0;
    }

    /// <summary>The parameter value as a decimal.</summary>
    public decimal? GetParameterAsBigDecimal()
    {
        if (m_Parameter is null)
        {
            return null;
        }

        if (m_Parameter is decimal value)
        {
            return value;
        }

        return decimal.TryParse(m_Parameter.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    /// <summary>The parameter value as a boolean.</summary>
    public bool GetParameterAsBoolean()
    {
        if (m_Parameter is null)
        {
            return false;
        }

        return m_Parameter is bool flag ? flag : m_Parameter.ToString() == "Y";
    }

    /// <summary>The parameter value as a timestamp.</summary>
    public DateTime? GetParameterAsTimestamp()
    {
        if (m_Parameter is null)
        {
            return null;
        }

        return m_Parameter is DateTime date ? date : null;
    }

    /// <summary>The parameter value as a string.</summary>
    public string? GetParameterAsString() => m_Parameter?.ToString();

    /// <summary>The "to" parameter value.</summary>
    public object? GetParameter_To() => m_Parameter_To;

    /// <summary>The "to" parameter value as an integer.</summary>
    public int GetParameter_ToAsInt()
    {
        if (m_Parameter_To is null)
        {
            return 0;
        }

        if (m_Parameter_To is IConvertible convertible)
        {
            try
            {
                return convertible.ToInt32(CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                // Fall through to the string parse below.
            }
        }

        return int.TryParse(m_Parameter_To.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
            ? value
            : 0;
    }

    /// <summary>The "to" parameter value as a decimal.</summary>
    public decimal? GetParameterToAsBigDecimal()
    {
        if (m_Parameter_To is null)
        {
            return null;
        }

        if (m_Parameter_To is decimal value)
        {
            return value;
        }

        return decimal.TryParse(m_Parameter_To.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    /// <summary>The "to" parameter value as a boolean.</summary>
    public bool GetParameter_ToAsBoolean()
    {
        if (m_Parameter_To is null)
        {
            return false;
        }

        return m_Parameter_To is bool flag ? flag : m_Parameter_To.ToString() == "Y";
    }

    /// <summary>The "to" parameter value as a timestamp.</summary>
    public DateTime? GetParameterToAsTimestamp()
    {
        if (m_Parameter_To is null)
        {
            return null;
        }

        return m_Parameter_To is DateTime date ? date : null;
    }

    /// <summary>The "to" parameter value as a string.</summary>
    public string? GetParameterToAsString() => m_Parameter_To?.ToString();

    /// <summary>The parameter name.</summary>
    public string? GetParameterName() => m_ParameterName;

    /// <summary>Sets the display info.</summary>
    public void SetInfo(string? info) => m_Info = info ?? "";

    /// <summary>Sets the display info of the "to" value.</summary>
    public void SetInfo_To(string? infoTo) => m_Info_To = infoTo ?? "";

    /// <summary>Sets the parameter value.</summary>
    public void SetParameter(object? parameter) => m_Parameter = parameter;

    /// <summary>Sets the "to" parameter value.</summary>
    public void SetParameter_To(object? parameterTo) => m_Parameter_To = parameterTo;

    /// <summary>Sets the parameter name.</summary>
    public void SetParameterName(string? parameterName) => m_ParameterName = parameterName;
}
