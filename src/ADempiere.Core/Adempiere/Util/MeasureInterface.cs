namespace Adempiere.Util;

/// <summary>
/// A custom measure value.
/// Port of <c>org.adempiere.util.MeasureInterface</c>.
/// </summary>
public interface MeasureInterface
{
    /// <summary>Returns the measure value (<c>BigDecimal</c> in Java).</summary>
    decimal GetValue();
}
