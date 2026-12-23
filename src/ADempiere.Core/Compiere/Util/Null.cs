namespace Compiere.Util;

/// <summary>
/// The null value singleton (prints as "NULL").
/// Port of <c>org.compiere.util.Null</c>.
/// </summary>
public sealed class Null
{
    /// <summary>The singleton instance.</summary>
    public static readonly Null NULL = new();

    private Null()
    {
    }

    /// <inheritdoc />
    public override string ToString() => "NULL";
}
