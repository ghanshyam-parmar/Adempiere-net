namespace Compiere.Swing;

/// <summary>
/// Progress bar (port of <c>javax.swing.JProgressBar</c> with <c>setStringPainted(true)</c>).
/// </summary>
/// <remarks>
/// <para><b>Mapping.</b> <c>JProgressBar</c> → this control: <c>setMinimum</c>/<c>setMaximum</c>/<c>setValue</c> →
/// <see cref="Minimum"/>/<see cref="Maximum"/>/<see cref="Value"/>, <c>setString</c>/<c>getString</c> → <see cref="SetString"/>/
/// <see cref="GetString"/>, <c>setStringPainted</c> → <see cref="StringPainted"/>, <c>setBorderPainted</c> → <see cref="BorderPainted"/>.
/// <c>setOpaque(false)</c> is the port's fixed behaviour: the control does not paint its background, so the parent's background shows
/// through, exactly as Java's non-opaque bar sits on the panel behind it.</para>
/// <para>WinForms' native <see cref="ProgressBar"/> cannot paint a text string; this control exists so the port can keep Java's
/// painted progress/memory strings instead of moving them to a status label or tooltip.</para>
/// </remarks>
public class CProgressBar : Control
{
    /// <summary>The minimum value (Java <c>getMinimum</c>).</summary>
    private int m_minimum;

    /// <summary>The maximum value (Java <c>getMaximum</c>).</summary>
    private int m_maximum = 100;

    /// <summary>The current value (Java <c>getValue</c>).</summary>
    private int m_value;

    /// <summary>The painted string (Java <c>getString</c>), or <see langword="null"/>.</summary>
    private string? m_string;

    /// <summary>Whether the string is painted (Java <c>isStringPainted</c>).</summary>
    private bool m_stringPainted;

    /// <summary>Whether the border is painted (Java <c>isBorderPainted</c>).</summary>
    private bool m_borderPainted = true;

    /// <summary>Creates the bar (Java <c>new JProgressBar()</c>: 0..100, no painted string).</summary>
    public CProgressBar()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Color.Transparent;
    }

    /// <summary>The minimum value (Java <c>getMinimum</c>/<c>setMinimum</c>).</summary>
    public int Minimum
    {
        get => m_minimum;
        set
        {
            m_minimum = value;
            Invalidate();
        }
    }

    /// <summary>The maximum value (Java <c>getMaximum</c>/<c>setMaximum</c>).</summary>
    public int Maximum
    {
        get => m_maximum;
        set
        {
            m_maximum = value;
            Invalidate();
        }
    }

    /// <summary>The current value (Java <c>getValue</c>/<c>setValue</c>).</summary>
    public int Value
    {
        get => m_value;
        set
        {
            m_value = value;
            Invalidate();
        }
    }

    /// <summary>Whether the string is painted (Java <c>isStringPainted</c>/<c>setStringPainted</c>).</summary>
    public bool StringPainted
    {
        get => m_stringPainted;
        set
        {
            m_stringPainted = value;
            Invalidate();
        }
    }

    /// <summary>Whether the border is painted (Java <c>isBorderPainted</c>/<c>setBorderPainted</c>).</summary>
    public bool BorderPainted
    {
        get => m_borderPainted;
        set
        {
            m_borderPainted = value;
            Invalidate();
        }
    }

    /// <summary>Sets the painted string (Java <c>setString(String)</c>).</summary>
    /// <param name="text">the text, or <see langword="null"/> to paint nothing.</param>
    public void SetString(string? text)
    {
        m_string = text;
        Invalidate();
    }

    /// <summary>The painted string (Java <c>getString</c>).</summary>
    /// <returns>the text, or <see langword="null"/>.</returns>
    public string? GetString() => m_string;

    /// <inheritdoc />
    public override Size GetPreferredSize(Size proposedSize)
    {
        //	Java JProgressBar's preferred height is the font height plus the border insets (~22 px with the label font).
        var height = Font.Height + 6;
        return new Size(Math.Max(100, proposedSize.Width), Math.Max(22, height));
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var bounds = ClientRectangle;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var range = Math.Max(1, m_maximum - m_minimum);
        var fraction = Math.Clamp((m_value - m_minimum) / (double)range, 0.0, 1.0);
        if (fraction > 0)
        {
            //	The filled part uses the theme's primary colour, like Java's Adempiere progress bar UI.
            var width = (int)Math.Round((bounds.Width - 2) * fraction);
            if (width > 0)
            {
                using var fill = new SolidBrush(global::Adempiere.Plaf.AdempierePLAF.GetPrimary2());
                e.Graphics.FillRectangle(fill, new Rectangle(1, 1, width, bounds.Height - 2));
            }
        }

        if (m_borderPainted)
        {
            using var border = new Pen(global::Adempiere.Plaf.AdempierePLAF.GetSecondary2());
            e.Graphics.DrawRectangle(border, 0, 0, bounds.Width - 1, bounds.Height - 1);
        }

        if (m_stringPainted && !string.IsNullOrEmpty(m_string))
        {
            TextRenderer.DrawText(
                e.Graphics,
                m_string,
                Font,
                bounds,
                global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal(),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix);
        }
    }
}
