namespace Compiere.Swing;

/// <summary>
/// A border that paints a title over another border. Port of <c>javax.swing.border.TitledBorder</c>.
/// </summary>
/// <remarks>
/// Java lays the title out with its own justification/position constants; the port keeps the constants and paints the
/// title along the top edge (the position the client uses), then delegates to the wrapped border.
/// </remarks>
public class TitledBorder : AbstractBorder
{
    /// <summary>Title centred on the border (Java <c>CENTER</c>).</summary>
    public const int CENTER = 2;

    /// <summary>Title at the leading edge (Java <c>LEADING</c>).</summary>
    public const int LEADING = 3;

    /// <summary>Title at the trailing edge (Java <c>TRAILING</c>).</summary>
    public const int TRAILING = 4;

    /// <summary>Default justification (Java <c>DEFAULT_JUSTIFICATION</c>).</summary>
    public const int DEFAULT_JUSTIFICATION = LEADING;

    /// <summary>Title above the border (Java <c>TOP</c>).</summary>
    public const int TOP = 1;

    /// <summary>Title inside the border (Java <c>TITLE_POSITION</c>? default).</summary>
    public const int DEFAULT_POSITION = TOP;

    private readonly Border? m_border;
    private readonly string m_title;
    private readonly int m_titleJustification;
    private Font? m_titleFont;
    private Color? m_titleColor;

    /// <summary>Creates an empty titled border (Java <c>TitledBorder()</c>).</summary>
    public TitledBorder()
        : this(null, string.Empty)
    {
    }

    /// <summary>Creates a titled border (Java <c>TitledBorder(String)</c>).</summary>
    /// <param name="title">the title.</param>
    public TitledBorder(string? title)
        : this(null, title)
    {
    }

    /// <summary>Creates a titled border around another border (Java <c>TitledBorder(Border, String)</c>).</summary>
    /// <param name="border">the wrapped border.</param>
    /// <param name="title">the title.</param>
    public TitledBorder(Border? border, string? title)
        : this(border, title, DEFAULT_JUSTIFICATION, DEFAULT_POSITION, null, null)
    {
    }

    /// <summary>Creates a fully specified titled border (Java <c>TitledBorder(Border, String, int, int, Font, Color)</c>).</summary>
    /// <param name="border">the wrapped border.</param>
    /// <param name="title">the title.</param>
    /// <param name="titleJustification">the justification.</param>
    /// <param name="titlePosition">the position.</param>
    /// <param name="titleFont">the title font, or <see langword="null"/>.</param>
    /// <param name="titleColor">the title colour, or <see langword="null"/>.</param>
    public TitledBorder(Border? border, string? title, int titleJustification, int titlePosition, Font? titleFont,
        Color? titleColor)
    {
        m_border = border;
        m_title = title ?? string.Empty;
        m_titleJustification = titleJustification;
        _ = titlePosition;
        m_titleFont = titleFont;
        m_titleColor = titleColor;
    }

    /// <summary>The wrapped border (Java <c>getBorder</c>).</summary>
    /// <returns>the border, or <see langword="null"/>.</returns>
    public Border? GetBorder() => m_border;

    /// <summary>The title (Java <c>getTitle</c>).</summary>
    /// <returns>the title.</returns>
    public string GetTitle() => m_title;

    /// <summary>The title justification (Java <c>getTitleJustification</c>).</summary>
    /// <returns>the justification.</returns>
    public int GetTitleJustification() => m_titleJustification;

    /// <summary>The title font, or <see langword="null"/> (Java <c>getTitleFont</c>).</summary>
    /// <returns>the font.</returns>
    public Font? GetTitleFont() => m_titleFont;

    /// <summary>The title colour, or <see langword="null"/> (Java <c>getTitleColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color? GetTitleColor() => m_titleColor;

    /// <summary>Sets the title font (Java <c>setTitleFont</c>).</summary>
    /// <param name="titleFont">the font.</param>
    public void SetTitleFont(Font? titleFont) => m_titleFont = titleFont;

    /// <summary>Sets the title colour (Java <c>setTitleColor</c>).</summary>
    /// <param name="titleColor">the colour.</param>
    public void SetTitleColor(Color? titleColor) => m_titleColor = titleColor;

    /// <inheritdoc />
    public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
    {
        m_border?.PaintBorder(c, g, x, y, width, height);
        if (m_title.Length == 0)
        {
            return;
        }

        using var brush = new SolidBrush(m_titleColor ?? SystemColors.WindowText);
        var font = m_titleFont ?? c.Font;
        var size = TextRenderer.MeasureText(g, m_title, font);
        var textX = m_titleJustification switch
        {
            CENTER => x + (width - size.Width) / 2,
            TRAILING => x + width - size.Width,
            _ => x + 2,
        };
        g.DrawString(m_title, font, brush, textX, y + 1);
    }

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c)
    {
        var inner = m_border?.GetBorderInsets(c) ?? Padding.Empty;
        var fontHeight = m_titleFont?.Height ?? c?.Font.Height ?? 0;
        return new Padding(inner.Left, inner.Top + fontHeight + 2, inner.Right, inner.Bottom);
    }

    /// <inheritdoc />
    public override Padding GetBorderInsets(Control? c, Padding insets) => GetBorderInsets(c);
}
