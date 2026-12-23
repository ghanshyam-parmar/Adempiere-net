namespace Compiere.Util;

/// <summary>
/// Converts an amount into words.
/// Port of <c>org.compiere.util.AmtInWords</c>.
/// </summary>
/// <remarks>
/// Java implementations are discovered by reflection from <see cref="Msg.GetAmtInWords"/>:
/// <c>org.compiere.util.AmtInWords_XX</c> for language code <c>XX</c>. The port keeps that convention, so
/// implementations use the same names (<c>AmtInWords_EN</c>, …).
/// </remarks>
public interface AmtInWords
{
    /// <summary>Returns <paramref name="amount"/> in words, e.g. <c>three*five*two 80/100</c>.</summary>
    string GetAmtInWords(string amount);
}
