namespace Compiere.Plaf;

/// <summary>
/// Theme using "blue-green" colours. Port of <c>org.compiere.plaf.AquaTheme</c>.
/// </summary>
/// <remarks>
/// Java extends the Swing <c>DefaultMetalTheme</c> and only overrides the three primary colours; the port keeps the class
/// and the same values. It derives from <see cref="CompiereTheme"/> because that is the port's theme type (the JDK's
/// <c>DefaultMetalTheme</c> has no counterpart).
/// </remarks>
public class AquaTheme : CompiereTheme
{
    private readonly Color m_primary1 = Color.FromArgb(102, 153, 153);
    private readonly Color m_primary2 = Color.FromArgb(128, 192, 192);
    private readonly Color m_primary3 = Color.FromArgb(159, 235, 235);

    /// <summary>The theme name (Java <c>getName</c>).</summary>
    /// <returns>"Aqua".</returns>
    public override string GetName() => "Aqua";

    /// <summary>Primary 1 (Java <c>getPrimary1</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary1() => m_primary1;

    /// <summary>Primary 2 (Java <c>getPrimary2</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary2() => m_primary2;

    /// <summary>Primary 3 (Java <c>getPrimary3</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary3() => m_primary3;
}