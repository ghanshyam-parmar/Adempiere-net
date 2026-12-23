namespace Compiere.Util;

/// <summary>
/// Description of an output parameter of a stored procedure (type, scale, name, value).
/// Port of <c>org.compiere.util.OutputParameter</c>.
/// </summary>
public class OutputParameter
{
    private readonly int sqlType = -1;
    private readonly int scale = -1;
    private readonly string? typeName;

    /// <summary>The value.</summary>
    public object? Value { get; set; }

    /// <summary>Creates an output parameter.</summary>
    public OutputParameter(int sqlType, int scale, string? typeName)
    {
        this.sqlType = sqlType;
        this.scale = scale;
        this.typeName = typeName;
    }

    /// <summary>The value (Java's <c>getValue</c>).</summary>
    public object? GetValue() => Value;

    /// <summary>The SQL type.</summary>
    public int GetSqlType() => sqlType;

    /// <summary>The scale.</summary>
    public int GetScale() => scale;

    /// <summary>The type name.</summary>
    public string? GetTypeName() => typeName;
}
