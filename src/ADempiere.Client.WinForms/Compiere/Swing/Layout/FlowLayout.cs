namespace Compiere.Swing.Layout;

/// <summary>
/// Left-to-right flow with wrapping (port of <c>java.awt.FlowLayout</c>).
/// </summary>
/// <remarks>
/// <para><b>Mapping.</b> <c>FlowLayout(int align, int hgap, int vgap)</c> keeps Java's constructor and constants (<c>LEFT = 0</c>,
/// <c>CENTER = 1</c>, <c>RIGHT = 2</c>, <c>LEADING = 3</c>, <c>TRAILING = 4</c>) and Java's default gaps (5, 5). Java's
/// <c>add(Component)</c> becomes <see cref="Add(Control, Control)"/>. Java's preferred size is the single-row size (the flow wraps only when the
/// container is narrower), which is what makes a <c>ConfirmPanel</c>'s height come out as button height + 2 * vgap.</para>
/// </remarks>
public sealed class FlowLayout : ILayoutManager
{
    /// <summary>Left alignment (Java <c>FlowLayout.LEFT</c>).</summary>
    public const int LEFT = 0;

    /// <summary>Center alignment (Java <c>FlowLayout.CENTER</c>).</summary>
    public const int CENTER = 1;

    /// <summary>Right alignment (Java <c>FlowLayout.RIGHT</c>).</summary>
    public const int RIGHT = 2;

    /// <summary>Leading alignment (Java <c>FlowLayout.LEADING</c>).</summary>
    public const int LEADING = 3;

    /// <summary>Trailing alignment (Java <c>FlowLayout.TRAILING</c>).</summary>
    public const int TRAILING = 4;

    private readonly Dictionary<Control, List<Control>> m_children = new();

    /// <summary>Creates the layout with center alignment and the Java default gaps (5, 5).</summary>
    public FlowLayout()
        : this(CENTER)
    {
    }

    /// <summary>Creates the layout with the given alignment and the Java default gaps.</summary>
    /// <param name="align">one of the alignment constants.</param>
    public FlowLayout(int align)
        : this(align, 5, 5)
    {
    }

    /// <summary>Creates the layout (Java <c>FlowLayout(int, int, int)</c>).</summary>
    /// <param name="align">one of the alignment constants.</param>
    /// <param name="hgap">the horizontal gap.</param>
    /// <param name="vgap">the vertical gap.</param>
    public FlowLayout(int align, int hgap, int vgap)
    {
        Alignment = align;
        Hgap = hgap;
        Vgap = vgap;
    }

    /// <summary>The alignment (Java <c>getAlignment</c>).</summary>
    public int Alignment { get; }

    /// <summary>The horizontal gap (Java <c>getHgap</c>).</summary>
    public int Hgap { get; }

    /// <summary>The vertical gap (Java <c>getVgap</c>).</summary>
    public int Vgap { get; }

    /// <summary>Adds a child (Java <c>FlowLayout.addLayoutComponent</c>).</summary>
    /// <param name="parent">the container.</param>
    /// <param name="child">the child.</param>
    public void Add(Control parent, Control child)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(child);
        if (!m_children.TryGetValue(parent, out var list))
        {
            list = new List<Control>();
            m_children[parent] = list;
        }

        if (!list.Contains(child))
        {
            list.Add(child);
        }

        if (!parent.Controls.Contains(child))
        {
            parent.Controls.Add(child);
        }
    }

    /// <inheritdoc />
    public void LayoutContainer(Control parent)
    {
        if (parent is null || !m_children.TryGetValue(parent, out var list) || parent.ClientSize.Width <= 0)
        {
            return;
        }

        var available = parent.ClientSize.Width;
        var x = Hgap;
        var y = Vgap;
        var rowHeight = 0;
        var placed = new List<(Control Child, Rectangle Bounds)>();
        foreach (var child in list)
        {
            var preferred = child.GetPreferredSize(Size.Empty);
            if (x > Hgap && x + preferred.Width + Hgap > available)
            {
                //	Wrap to the next row, as Java does when the container is narrower than the content.
                x = Hgap;
                y += rowHeight + Vgap;
                rowHeight = 0;
            }

            var bounds = new Rectangle(x, y, preferred.Width, preferred.Height);
            placed.Add((child, bounds));
            x += preferred.Width + Hgap;
            rowHeight = Math.Max(rowHeight, preferred.Height);
        }

        //	Java moves the whole row according to the alignment.
        var rows = placed.GroupBy(pair => pair.Bounds.Y).ToList();
        foreach (var row in rows)
        {
            var rowWidth = row.Sum(pair => pair.Bounds.Width + Hgap) - Hgap;
            var shift = Alignment switch
            {
                RIGHT => Math.Max(0, available - rowWidth - (2 * Hgap)),	//	Java keeps one hgap at each edge
                CENTER => Math.Max(0, (available - rowWidth) / 2),
                _ => 0,
            };

            foreach (var (child, bounds) in row)
            {
                if (child.Dock != DockStyle.None)
                {
                    child.Dock = DockStyle.None;
                }

                child.Bounds = new Rectangle(bounds.X + shift, bounds.Y, bounds.Width, bounds.Height);
            }
        }
    }

    /// <inheritdoc />
    public Size PreferredSize(Control parent, Size proposed)
    {
        _ = proposed;
        if (parent is null || !m_children.TryGetValue(parent, out var list))
        {
            return Size.Empty;
        }

        var width = 0;
        var height = 0;
        foreach (var child in list)
        {
            var preferred = child.GetPreferredSize(Size.Empty);
            width += preferred.Width + Hgap;
            height = Math.Max(height, preferred.Height);
        }

        return new Size(width + Hgap, height + (2 * Vgap));
    }
}
