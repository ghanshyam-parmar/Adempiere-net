namespace Compiere.Drawing;

/// <summary>
/// A UI font described platform-independently: family name, size in points and style.
/// </summary>
/// <remarks>
/// <para>
/// The portable stand-in for <c>java.awt.Font</c> / <c>System.Drawing.Font</c>. The ported Java painters only need the
/// family, the size and the style flags (and <c>Font.deriveFont</c>/<c>deriveFont(int)</c>), so this value type carries
/// exactly that and the UI back end materialises it (<see cref="Compiere.Swing.WinFormsPainter"/> for WinForms, an Avalonia
/// adapter later).
/// </para>
/// <para>
/// It is a <see langword="readonly"/> record struct so it compares by value, like a font descriptor, and can cross the
/// shared client boundary without a platform dependency.
/// </para>
/// </remarks>
/// <param name="Family">the family name (Java's logical names <c>Dialog</c>/<c>SansSerif</c> are resolved by the back end).</param>
/// <param name="Size">the size in points.</param>
/// <param name="Style">the style flags.</param>
public readonly record struct CFont(string Family, float Size, CFontStyle Style)
{
    /// <summary>The logical Dialog family, Java's <c>FONT_DEFAULT</c> (the back end resolves it to the system UI font).</summary>
    public const string Dialog = "Dialog";

    /// <summary>Whether the font is bold (Java <c>Font.isBold</c>).</summary>
    public bool IsBold => (Style & CFontStyle.Bold) != 0;

    /// <summary>Whether the font is italic (Java <c>Font.isItalic</c>).</summary>
    public bool IsItalic => (Style & CFontStyle.Italic) != 0;

    /// <summary>Returns the same font in the given style (Java <c>Font.deriveFont(int)</c>).</summary>
    /// <param name="style">the new style.</param>
    /// <returns>the derived font.</returns>
    public CFont WithStyle(CFontStyle style) => this with { Style = style };

    /// <summary>Returns the same font at the given size (Java <c>Font.deriveFont(float)</c>).</summary>
    /// <param name="size">the new size in points.</param>
    /// <returns>the derived font.</returns>
    public CFont WithSize(float size) => this with { Size = size };

    /// <summary>Returns the same font in the given family.</summary>
    /// <param name="family">the new family.</param>
    /// <returns>the derived font.</returns>
    public CFont WithFamily(string family) => this with { Family = family };

    /// <summary>The Java <c>toString</c> form (<c>family,style=size</c>), useful in logs.</summary>
    /// <returns>the description.</returns>
    public override string ToString()
        => Family + "," + Style.ToString().ToLowerInvariant() + "=" + Size.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
