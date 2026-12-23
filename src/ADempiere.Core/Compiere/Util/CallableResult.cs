namespace Compiere.Util;

/// <summary>
/// Result of a stored-procedure call: output parameters by ordinal and by name.
/// Port of <c>org.compiere.util.CallableResult</c>.
/// </summary>
public class CallableResult
{
    private Dictionary<int, OutputParameter> m_ordinalOutput = [];
    private Dictionary<string, OutputParameter> m_namedOutput = [];

    /// <summary>The output parameters by ordinal.</summary>
    public Dictionary<int, OutputParameter> GetOrdinalOutput() => m_ordinalOutput;

    /// <summary>Sets the output parameters by ordinal.</summary>
    public void SetOrdinalOutput(Dictionary<int, OutputParameter> ordinalOutput) => m_ordinalOutput = ordinalOutput;

    /// <summary>The output parameters by name.</summary>
    public Dictionary<string, OutputParameter> GetNamedOutput() => m_namedOutput;

    /// <summary>Sets the output parameters by name.</summary>
    public void SetNamedOutput(Dictionary<string, OutputParameter> namedOutput) => m_namedOutput = namedOutput;
}
