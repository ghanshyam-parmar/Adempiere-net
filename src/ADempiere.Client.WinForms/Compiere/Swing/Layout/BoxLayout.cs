namespace Compiere.Swing.Layout;

/// <summary>
/// Single-axis stack (port of <c>javax.swing.BoxLayout</c>): children are stacked along X (row) or Y (column).
/// </summary>
/// <remarks>
/// <para><b>Mapping.</b> <c>BoxLayout(Container, int axis)</c> loses the container argument (the parent is passed to the methods); Java's axis
/// constants are kept (<c>X_AXIS = 0</c>, <c>Y_AXIS = 1</c>). <see cref="Box"/> carries Java's static strut/glue factories.</para>
/// </remarks>
public sealed class BoxLayout : ILayoutManager
{
    /// <summary>X axis, i.e. a row (Java <c>BoxLayout.X_AXIS</c>).</summary>
    public const int X_AXIS = 0;

    /// <summary>Y axis, i.e. a column (Java <c>BoxLayout.Y_AXIS</c>).</summary>
    public const int Y_AXIS = 1;

    private readonly Dictionary<Control, List<Control>> m_children = new();

    /// <summary>Creates the layout for the given axis (Java <c>BoxLayout(Container, int)</c>).</summary>
    /// <param name="axis">one of the axis constants.</param>
    public BoxLayout(int axis)
    {
        if (axis is not X_AXIS and not Y_AXIS)
        {
            throw new ArgumentOutOfRangeException(nameof(axis), "axis must be X_AXIS or Y_AXIS");
        }

        Axis = axis;
    }

    /// <summary>The axis (Java <c>getAxis</c>).</summary>
    public int Axis { get; }

    /// <summary>Adds a child (Java <c>BoxLayout.addLayoutComponent</c>).</summary>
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
        if (parent is null || !m_children.TryGetValue(parent, out var list) || list.Count == 0)
        {
            return;
        }

        var position = 0;
        foreach (var child in list)
        {
            var preferred = child.GetPreferredSize(Size.Empty);
            if (child.Dock != DockStyle.None)
            {
                child.Dock = DockStyle.None;
            }

            if (Axis == X_AXIS)
            {
                child.Bounds = new Rectangle(position, 0, preferred.Width, parent.ClientSize.Height);
                position += preferred.Width;
            }
            else
            {
                child.Bounds = new Rectangle(0, position, parent.ClientSize.Width, preferred.Height);
                position += preferred.Height;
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
            if (Axis == X_AXIS)
            {
                width += preferred.Width;
                height = Math.Max(height, preferred.Height);
            }
            else
            {
                width = Math.Max(width, preferred.Width);
                height += preferred.Height;
            }
        }

        return new Size(width, height);
    }
}

/// <summary>Java's <c>javax.swing.Box</c> factories: fixed struts and expanding glue.</summary>
public static class Box
{
    /// <summary>Creates a fixed vertical gap (Java <c>Box.createVerticalStrut</c>).</summary>
    /// <param name="height">the height.</param>
    /// <returns>the spacer control.</returns>
    public static Control CreateVerticalStrut(int height) => new Spacer(new Size(0, height));

    /// <summary>Creates a fixed horizontal gap (Java <c>Box.createHorizontalStrut</c>).</summary>
    /// <param name="width">the width.</param>
    /// <returns>the spacer control.</returns>
    public static Control CreateHorizontalStrut(int width) => new Spacer(new Size(width, 0));

    /// <summary>Creates an expanding spacer (Java <c>Box.createGlue</c>): the port expands every spacer equally in the box.</summary>
    /// <returns>the spacer control.</returns>
    public static Control CreateGlue() => new Spacer(Size.Empty);

    /// <summary>A spacer whose only purpose is to occupy its preferred size.</summary>
    private sealed class Spacer : Control
    {
        private readonly Size m_preferred;

        /// <summary>Creates the spacer.</summary>
        /// <param name="preferred">the preferred size.</param>
        public Spacer(Size preferred)
        {
            m_preferred = preferred;
            TabStop = false;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        /// <inheritdoc />
        public override Size GetPreferredSize(Size proposedSize) => m_preferred;
    }
}
