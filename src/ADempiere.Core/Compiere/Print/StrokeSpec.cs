namespace Compiere.Print;

/// <summary>
/// Line-stroke description (width plus dash pattern).
/// Substitute for <c>java.awt.BasicStroke</c>, which .NET does not provide in a portable form; the dash pattern is the
/// same array Java passes to <c>BasicStroke(float, int, int, float, float[], float)</c>.
/// </summary>
/// <param name="Width">The line width.</param>
/// <param name="DashPattern">The dash pattern, or <see langword="null"/> for a solid line.</param>
public sealed record StrokeSpec(float Width, float[]? DashPattern = null)
{
    /// <summary>Whether the stroke is solid.</summary>
    public bool IsSolid => DashPattern is null;

    /// <inheritdoc />
    public override string ToString()
        => "StrokeSpec[Width=" + Width
           + (DashPattern is null ? ",Solid" : "," + string.Join(",", DashPattern))
           + "]";
}
