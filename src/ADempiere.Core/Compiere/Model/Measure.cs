namespace Compiere.Model;

/// <summary>
/// Performance key indicator interface.
/// Line-for-line port of <c>org.compiere.model.Measure</c> (51 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage17</c>; <c>ADempiere.Core.csproj</c> excludes the
/// <c>Stage*</c> folders from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitution</b>: <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>? (house rule);
/// <c>MMeasure</c> is already ported into <see cref="Compiere.Model"/>. Java method names are kept PascalCased.</para>
/// </remarks>
public interface Measure
{
    /// <summary>Create new measures for the performance goal?</summary>
    /// <param name="measure">measure.</param>
    /// <returns>true if measure not created via MeasureCalc (sql).</returns>
    bool IsCreateMeasures(MMeasure measure);

    /// <summary>Create new measures for the performance goal (called only if IsCreateMeasures is true).</summary>
    /// <param name="measure">measure.</param>
    /// <returns>number created.</returns>
    int CreateMeasures(MMeasure measure);

    /// <summary>Calculate performance goal actual.</summary>
    /// <param name="measure">measure.</param>
    /// <returns>new actual measure.</returns>
    decimal? CalculateMeasure(MMeasure measure);
}
