using Compiere.Model.Core;

namespace Compiere.Apps.Wf;

/// <summary>
/// Workflow node icon: draws the icon that belongs to an <c>AD_WF_Node</c> action, or a magenta dot when the node has no
/// icon. Port of <c>org.compiere.apps.wf.WFIcon</c>.
/// </summary>
/// <remarks>
/// <para>Java implements <c>javax.swing.Icon</c>: it paints a <c>javax.swing.Icon</c> obtained from
/// <c>MTreeNode.getIcon(int)</c> centred in a 20×20 box, falling back to a 10×10 magenta dot. The port keeps the same
/// geometry and the same fallback branch; <see cref="PaintIcon"/> is called with a <see cref="Graphics"/> instead of the
/// Swing <c>Graphics2D</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>javax.swing.Icon</c> → <see cref="Image"/>, the mapping the port uses everywhere. The image is exposed through
/// <see cref="ToImage"/> as well as being painted, because a WinForms caller usually needs the image (for a
/// <see cref="ToolStripItem"/> or a button image) rather than a painter.</item>
/// <item><c>MTreeNode.getIcon(int)</c> returns a <see cref="string"/> in the ported <see cref="MTreeNode"/> (the GIF file name
/// of the node type), not a Swing icon: the client ships no GIF assets and renders every icon from the Font Awesome font
/// through <c>Compiere.Apps.AIcon</c> (the substitution documented in <c>AIcon</c>/<c>EnvImages</c>). The port therefore maps
/// the node type to a Font Awesome glyph in <see cref="GetNodeImage"/>; a node type without an icon (index <c>0</c>, or an
/// unknown name) yields <see langword="null"/> and takes Java's magenta-dot branch.</item>
/// <item><c>Graphics2D.setColor(Color.magenta)</c> + <c>fillOval</c> → a <see cref="SolidBrush"/> of
/// <see cref="Color.Magenta"/> + <see cref="Graphics.FillEllipse(Brush, int, int, int, int)"/>.</item>
/// <item><c>paintIcon(Component, Graphics, int, int)</c> → <see cref="PaintIcon"/> with a nullable <see cref="Control"/>
/// (WinForms painting does not always have a component; the Java argument is unused there too).</item>
/// <item><c>WIDTH</c>/<c>HEIGHT</c> are mutable statics in Java; the port declares them as constants because nothing in
/// either implementation assigns them.</item>
/// </list>
/// </remarks>
public class WFIcon
{
    /// <summary>The icon width in pixels (Java <c>WIDTH</c>; the image itself is 16×16).</summary>
    private const int WIDTH = 20;

    /// <summary>The icon height in pixels (Java <c>HEIGHT</c>).</summary>
    private const int HEIGHT = 20;

    /// <summary>The diameter of the fallback dot (Java's local <c>size</c>).</summary>
    private const int DOT_SIZE = 10;

    /// <summary>The image index of the node action (Java <c>m_type</c>).</summary>
    private readonly int m_type;

    /// <summary>
    /// Creates the icon for a workflow action indicator (Java <c>WFIcon(String)</c>).
    /// </summary>
    /// <param name="action">the action indicator; <see langword="null"/> leaves the type at <c>0</c> (no icon).</param>
    public WFIcon(string? action)
    {
        if (action is not null)
        {
            m_type = MTreeNode.GetImageIndex(action);
        }
    }

    /// <summary>The image index this icon paints (port-only accessor for the Java field <c>m_type</c>).</summary>
    /// <returns>the <see cref="MTreeNode"/> image index.</returns>
    /// <remarks>Named <c>GetImageIndex</c> rather than <c>GetType</c>, which would hide <see cref="object.GetType"/>.</remarks>
    public int GetImageIndex() => m_type;

    /// <summary>The icon width (Java <c>getIconWidth</c>).</summary>
    /// <returns>the width in pixels.</returns>
    public int GetIconWidth() => WIDTH;

    /// <summary>The icon height (Java <c>getIconHeight</c>).</summary>
    /// <returns>the height in pixels.</returns>
    public int GetIconHeight() => HEIGHT;

    /// <summary>The node icon as an image, or <see langword="null"/> for a node without an icon (port-only accessor).</summary>
    /// <returns>the 16×16 image, or <see langword="null"/>.</returns>
    public Image? ToImage() => GetNodeImage(m_type);

    /// <summary>
    /// Draws the icon at the specified location (Java <c>paintIcon</c>). The node icon is centred in the 20×20 box; without
    /// an icon a magenta dot is drawn, exactly as in Java.
    /// </summary>
    /// <param name="c">the component being painted, or <see langword="null"/> (unused, as in Java).</param>
    /// <param name="g">the graphics to paint on.</param>
    /// <param name="x">the x coordinate.</param>
    /// <param name="y">the y coordinate.</param>
    public void PaintIcon(Control? c, Graphics g, int x, int y)
    {
        _ = c;
        var image = GetNodeImage(m_type);
        if (image is not null)
        {
            var xI = x + (WIDTH - image.Width) / 2;
            var yI = y + (HEIGHT - image.Height) / 2;
            g.DrawImage(image, xI, yI);
        }
        else //	draw dot
        {
            var xI = x + (WIDTH - DOT_SIZE) / 2;
            var yI = y + (HEIGHT - DOT_SIZE) / 2;
            using var brush = new SolidBrush(Color.Magenta);
            g.FillEllipse(brush, xI, yI, DOT_SIZE, DOT_SIZE);
        }
    }

    /// <summary>
    /// Resolves the image of a node image index. The GIF names of <see cref="MTreeNode.GetIcon(int)"/> become the Font Awesome
    /// glyphs of the client (see the class remarks).
    /// </summary>
    /// <param name="index">the <see cref="MTreeNode"/> image index.</param>
    /// <returns>the image, or <see langword="null"/> when the index has no icon.</returns>
    private static Image? GetNodeImage(int index)
    {
        //	The glyphs are the Font Awesome 6 Free (solid) counterparts of the GIF icons the Java tree shipped
        //	(mWindow.gif, mReport.gif, ...). Unknown names keep Java's magenta-dot branch.
        var glyph = MTreeNode.GetIcon(index) switch
        {
            "mWindow.gif" => '\uf2d0', //	fa-window-maximize
            "mReport.gif" => '\uf15c', //	fa-file-lines
            "mProcess.gif" => '\uf085', //	fa-gears
            "mWorkFlow.gif" => '\uf542', //	fa-diagram-project
            "mWorkbench.gif" => '\uf0db', //	fa-table-columns
            "mSetVariable.gif" => '\uf1de', //	fa-sliders
            "mUserChoice.gif" => '\uf0ae', //	fa-list-check
            "mDocAction.gif" => '\uf0e7', //	fa-bolt
            _ => '\0',
        };
        return glyph == '\0' ? null : Compiere.Apps.AIcon.GetIcon(glyph);
    }
}
