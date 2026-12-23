namespace Compiere.Plaf;

/// <summary>
/// Theme using gray colours. Port of <c>org.compiere.plaf.CharcoalTheme</c>.
/// </summary>
/// <remarks>
/// Java overrides the three primary and three secondary colours plus black/white of <c>DefaultMetalTheme</c>; the port
/// keeps the same values and accessors.
/// </remarks>
public class CharcoalTheme : CompiereTheme
{
    private readonly Color m_primary1 = Color.FromArgb(66, 33, 66);
    private readonly Color m_primary2 = Color.FromArgb(90, 86, 99);
    private readonly Color m_primary3 = Color.FromArgb(99, 99, 99);

    private readonly Color m_secondary1 = Color.FromArgb(0, 0, 0);
    private readonly Color m_secondary2 = Color.FromArgb(51, 51, 51);
    private readonly Color m_secondary3 = Color.FromArgb(102, 102, 102);

    private readonly Color m_black = Color.FromArgb(222, 222, 222);
    private readonly Color m_white = Color.FromArgb(0, 0, 0);

    /// <summary>The theme name (Java <c>getName</c>).</summary>
    /// <returns>"Charcoal".</returns>
    public override string GetName() => "Charcoal";

    /// <summary>Primary 1 (Java <c>getPrimary1</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary1() => m_primary1;

    /// <summary>Primary 2 (Java <c>getPrimary2</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary2() => m_primary2;

    /// <summary>Primary 3 (Java <c>getPrimary3</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetPrimary3() => m_primary3;

    /// <summary>Secondary 1 (Java <c>getSecondary1</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary1() => m_secondary1;

    /// <summary>Secondary 2 (Java <c>getSecondary2</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary2() => m_secondary2;

    /// <summary>Secondary 3 (Java <c>getSecondary3</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetSecondary3() => m_secondary3;

    /// <summary>Black (Java <c>getBlack</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetBlack() => m_black;

    /// <summary>White (Java <c>getWhite</c>).</summary>
    /// <returns>the colour.</returns>
    public override Color GetWhite() => m_white;
}