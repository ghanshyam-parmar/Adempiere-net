namespace Compiere.Util;

/// <summary>
/// A typed SQL NULL parameter.
/// Port of <c>org.compiere.util.NullParameter</c>.
/// </summary>
public class NullParameter
{
    private readonly int m_type;

    /// <summary>Creates a null parameter of the given SQL type.</summary>
    public NullParameter(int type) => m_type = type;

    /// <summary>The SQL type (Java's <c>getType()</c>; renamed because <see cref="object.GetType()"/> exists).</summary>
    public int GetParameterType() => m_type;

    /// <inheritdoc />
    public override string ToString() => "NullParameter Type=" + m_type;
}
