namespace Compiere.Plaf;

/// <summary>
/// Theme using glowing green colours. Port of <c>org.compiere.plaf.EmeraldTheme</c>.
/// </summary>
/// <remarks>
/// Java extends the JDK <c>DefaultMetalTheme</c>; the port derives from <see cref="CompiereTheme"/> and overrides the three
/// primary colours with the same values. <c>ColorUIResource</c> is <see cref="Color"/>.
/// </remarks>
public class EmeraldTheme : CompiereTheme
{
    private readonly Color m_primary1 = Color.FromArgb(51, 142, 71);
    private readonly Color m_primary2 = Color.FromArgb(102, 193, 122);
    private readonly Color m_primary3 = Color.FromArgb(153, 244, 173);

    /// <summary>The theme name (Java <c>getName</c>).</summary>
    /// <returns>"Emerald".</returns>
    public override string GetName() => "Emerald";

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
