namespace Compiere.Plaf;

/// <summary>
/// Theme using red colours. Port of <c>org.compiere.plaf.RubyTheme</c>.
/// </summary>
/// <remarks>Java overrides the three primary colours of <c>DefaultMetalTheme</c>; the port keeps the same values.</remarks>
public class RubyTheme : CompiereTheme
{
    private readonly Color m_primary1 = Color.FromArgb(80, 10, 22);
    private readonly Color m_primary2 = Color.FromArgb(193, 10, 44);
    private readonly Color m_primary3 = Color.FromArgb(244, 10, 66);

    /// <summary>The theme name (Java <c>getName</c>).</summary>
    /// <returns>"Ruby".</returns>
    public override string GetName() => "Ruby";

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