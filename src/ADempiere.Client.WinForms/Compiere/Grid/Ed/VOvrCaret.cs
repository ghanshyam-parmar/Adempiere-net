namespace Compiere.Grid.Ed;

/// <summary>
/// Overwrite caret: draws the caret as a top and bottom bracket instead of a vertical bar. Port of
/// <c>org.compiere.grid.ed.VOvrCaret</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the Swing <c>DefaultCaret</c>, which owns the caret position and visibility of a
/// <c>JTextComponent</c>. WinForms text controls draw their own native caret and expose no caret object, so the port keeps
/// the same state (dot, visibility, damaged rectangle) and the same paint geometry; it is installed on a
/// <see cref="TextBoxBase"/> with <see cref="Install"/> and painted from that control's <c>Paint</c> handler (the control's
/// native caret is hidden by the caller when this caret is used).</para>
/// <para>The bracket geometry (2-pixel thick, 4-pixel tall corners, blue) is exactly Java's.</para>
/// </remarks>
public class VOvrCaret
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1513269384035685427L;

    private TextBoxBase? m_component;
    private int m_dot;
    private bool m_visible = true;

    //	Java DefaultCaret's damaged rectangle (x, y, width, height).
    private int x;
    private int y;
    private int width;
    private int height;

    /// <summary>Creates the caret (Java constructor).</summary>
    public VOvrCaret()
    {
    }

    /// <summary>Installs the caret on a text control (the port's replacement for <c>setComponent</c>).</summary>
    /// <param name="component">the text control.</param>
    public void Install(TextBoxBase component)
    {
        m_component = component;
        component.Paint += (_, e) => Paint(e.Graphics);
    }

    /// <summary>The caret is visible (Java <c>isVisible</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsVisible() => m_visible;

    /// <summary>Sets visibility (Java <c>setVisible</c>).</summary>
    /// <param name="visible">the flag.</param>
    public void SetVisible(bool visible) => m_visible = visible;

    /// <summary>The caret position (Java <c>getDot</c>).</summary>
    /// <returns>the position.</returns>
    public int GetDot() => m_dot;

    /// <summary>Sets the caret position (Java <c>setDot</c>).</summary>
    /// <param name="dot">the position.</param>
    public void SetDot(int dot) => m_dot = Math.Max(0, dot);

    /// <summary>The current damaged rectangle (Java <c>x/y/width/height</c> exposed).</summary>
    /// <returns>the rectangle.</returns>
    public Rectangle GetBounds() => new(x, y, width, height);

    /// <summary>
    /// Renders the caret as a top and bottom bracket (Java <c>paint(Graphics)</c>).
    /// </summary>
    /// <param name="g">the graphics.</param>
    public void Paint(Graphics g)
    {
        if (!m_visible || m_component is null)
        {
            return;
        }

        var start = m_component.GetPositionFromCharIndex(m_dot);
        var end = m_component.GetPositionFromCharIndex(Math.Min(m_dot + 1, m_component.TextLength));
        var r = new Rectangle(start.X + m_component.Left, start.Y + m_component.Top,
            Math.Max(1, end.X - start.X), m_component.Font.Height);

        //	Java: g.setColor(Color.blue).
        using var brush = new SolidBrush(Color.Blue);
        const int cHeight = 4;
        const int cThick = 2;
        var cWidth = r.Width;
        //
        g.FillRectangle(brush, r.X - 1, r.Y, cWidth, cThick);					//	top
        g.FillRectangle(brush, r.X - 1, r.Y, cThick, cHeight);					//	|
        g.FillRectangle(brush, r.X - 1 + cWidth, r.Y, cThick, cHeight);			//	  |
        //
        var yStart = r.Y + r.Height;
        g.FillRectangle(brush, r.X - 1, yStart - cThick, cWidth, cThick);		//	bottom
        g.FillRectangle(brush, r.X - 1, yStart - cHeight, cThick, cHeight);		//	|
        g.FillRectangle(brush, r.X - 1 + cWidth, yStart - cHeight, cThick, cHeight);	//	  |
    }

    /// <summary>
    /// Damages the area around the caret so it is repainted at the new position (Java <c>damage</c>).
    /// </summary>
    /// <param name="r">the current caret location, or <see langword="null"/>.</param>
    protected void Damage(Rectangle? r)
    {
        if (r is null)
        {
            return;
        }

        var location = r.Value;
        x = location.X - 4;	//	start 4 pixels before (one required)
        y = location.Y;
        width = 18;			//	sufficient for standard font (18-4=14)
        height = location.Height;
        Repaint();
    }

    /// <summary>Repaints the caret area (Java <c>repaint</c>).</summary>
    private void Repaint() => m_component?.Invalidate(new Rectangle(x, y, width, height));
}
