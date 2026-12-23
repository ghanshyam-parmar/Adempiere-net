namespace Compiere.Swing.Layout;

/// <summary>
/// Five-region layout (port of <c>java.awt.BorderLayout</c>): NORTH and SOUTH get their preferred height across the full width, EAST and WEST
/// their preferred width full height in the middle band, and CENTER takes what is left.
/// </summary>
/// <remarks>
/// <para><b>Mapping.</b> <c>BorderLayout(int hgap, int vgap)</c> keeps Java's constructor and constants
/// (<c>NORTH = 1</c>, <c>SOUTH = 5</c>, <c>EAST = 3</c>, <c>WEST = 7</c>, <c>CENTER = 0</c>). Java's
/// <c>add(Component, Object)</c> becomes <see cref="Add(Control, Control, int)"/>; the manager stores the constraint, so the WinForms docking
/// order problem disappears (there is no z-order dependency).</para>
/// </remarks>
public sealed class BorderLayout : ILayoutManager
{
    /// <summary>Center region (Java <c>BorderLayout.CENTER</c>).</summary>
    public const int CENTER = 0;

    /// <summary>North region (Java <c>BorderLayout.NORTH</c>).</summary>
    public const int NORTH = 1;

    /// <summary>East region (Java <c>BorderLayout.EAST</c>).</summary>
    public const int EAST = 3;

    /// <summary>South region (Java <c>BorderLayout.SOUTH</c>).</summary>
    public const int SOUTH = 5;

    /// <summary>West region (Java <c>BorderLayout.WEST</c>).</summary>
    public const int WEST = 7;

    /// <summary>The constraint of every child, keyed by container (port-only: WinForms has no constraint slot on a Control).</summary>
    private readonly Dictionary<Control, Dictionary<int, Control>> m_children = new();

    /// <summary>Creates the layout with the Java default gaps (0).</summary>
    public BorderLayout()
        : this(0, 0)
    {
    }

    /// <summary>Creates the layout with the given gaps (Java <c>BorderLayout(int, int)</c>).</summary>
    /// <param name="hgap">horizontal gap between the regions.</param>
    /// <param name="vgap">vertical gap between the regions.</param>
    public BorderLayout(int hgap, int vgap)
    {
        Hgap = hgap;
        Vgap = vgap;
    }

    /// <summary>The horizontal gap (Java <c>getHgap</c>).</summary>
    public int Hgap { get; }

    /// <summary>The vertical gap (Java <c>getVgap</c>).</summary>
    public int Vgap { get; }

    /// <summary>Adds a child with a region constraint (Java <c>BorderLayout.addLayoutComponent</c>).</summary>
    /// <param name="parent">the container.</param>
    /// <param name="child">the child.</param>
    /// <param name="constraint">one of the region constants.</param>
    public void Add(Control parent, Control child, int constraint)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(child);
        if (!m_children.TryGetValue(parent, out var regions))
        {
            regions = new Dictionary<int, Control>();
            m_children[parent] = regions;
        }

        foreach (var existing in regions.Where(pair => ReferenceEquals(pair.Value, child)).Select(pair => pair.Key).ToList())
        {
            _ = regions.Remove(existing);
        }

        regions[constraint] = child;
        if (!parent.Controls.Contains(child))
        {
            parent.Controls.Add(child);
        }
    }

    /// <inheritdoc />
    public void LayoutContainer(Control parent)
    {
        if (parent is null || !m_children.TryGetValue(parent, out var regions) || parent.ClientSize.Width <= 0 || parent.ClientSize.Height <= 0)
        {
            return;
        }

        var width = parent.ClientSize.Width;
        var height = parent.ClientSize.Height;
        var top = 0;
        var bottom = height;

        //	Java lays out in this order: north, south, then west/east on the remaining band, then center.
        if (regions.TryGetValue(NORTH, out var north))
        {
            var preferred = north.GetPreferredSize(Size.Empty).Height;
            Place(north, 0, 0, width, preferred);
            top = preferred + Vgap;
        }

        if (regions.TryGetValue(SOUTH, out var south))
        {
            var preferred = south.GetPreferredSize(Size.Empty).Height;
            bottom -= preferred;
            Place(south, 0, bottom, width, preferred);
            bottom -= Vgap;
        }

        var left = 0;
        var right = width;
        if (regions.TryGetValue(WEST, out var west))
        {
            var preferred = west.GetPreferredSize(Size.Empty).Width;
            Place(west, 0, top, preferred, Math.Max(0, bottom - top));
            left = preferred + Hgap;
        }

        if (regions.TryGetValue(EAST, out var east))
        {
            var preferred = east.GetPreferredSize(Size.Empty).Width;
            right -= preferred;
            Place(east, right, top, preferred, Math.Max(0, bottom - top));
            right -= Hgap;
        }

        if (regions.TryGetValue(CENTER, out var center))
        {
            Place(center, left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
        }
    }

    /// <inheritdoc />
    public Size PreferredSize(Control parent, Size proposed)
    {
        _ = proposed;
        if (parent is null || !m_children.TryGetValue(parent, out var regions))
        {
            return Size.Empty;
        }

        var north = regions.TryGetValue(NORTH, out var n) ? n.GetPreferredSize(Size.Empty) : Size.Empty;
        var south = regions.TryGetValue(SOUTH, out var s) ? s.GetPreferredSize(Size.Empty) : Size.Empty;
        var west = regions.TryGetValue(WEST, out var w) ? w.GetPreferredSize(Size.Empty) : Size.Empty;
        var east = regions.TryGetValue(EAST, out var e) ? e.GetPreferredSize(Size.Empty) : Size.Empty;
        var center = regions.TryGetValue(CENTER, out var c) ? c.GetPreferredSize(Size.Empty) : Size.Empty;

        var width = Math.Max(west.Width + center.Width + east.Width + (2 * Hgap), Math.Max(north.Width, south.Width));
        var height = north.Height + south.Height + Math.Max(center.Height, Math.Max(west.Height, east.Height)) + (2 * Vgap);
        return new Size(width, height);
    }

    /// <summary>Places a child without changing its docking (port-only helper).</summary>
    /// <param name="child">the child.</param>
    /// <param name="x">left.</param>
    /// <param name="y">top.</param>
    /// <param name="width">width.</param>
    /// <param name="height">height.</param>
    private static void Place(Control child, int x, int y, int width, int height)
    {
        if (child.Dock != DockStyle.None)
        {
            //	A docked child would be re-placed by WinForms' own layout engine after this call.
            child.Dock = DockStyle.None;
        }

        child.Bounds = new Rectangle(x, y, width, height);
    }
}
