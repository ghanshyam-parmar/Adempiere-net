namespace Compiere.Swing.Layout;

/// <summary>
/// Equal-cell grid (port of <c>java.awt.GridLayout</c>): the container is divided into <c>rows × cols</c> cells of identical size.
/// </summary>
/// <remarks>
/// <para><b>Mapping.</b> Java's <c>GridLayout(int rows, int cols, int hgap, int vgap)</c> and its rule that one of rows/cols may be zero (then
/// the other one determines the count) are kept; <c>add(Component)</c> becomes <see cref="Add(Control, Control)"/> and the children are placed in
/// insertion order.</para>
/// </remarks>
public sealed class GridLayout : ILayoutManager
{
    private readonly Dictionary<Control, List<Control>> m_children = new();

    /// <summary>Creates a one-column layout with the Java default gaps (0).</summary>
    public GridLayout()
        : this(1, 0)
    {
    }

    /// <summary>Creates the layout with the Java default gaps (0).</summary>
    /// <param name="rows">the rows, or 0.</param>
    /// <param name="cols">the columns, or 0.</param>
    public GridLayout(int rows, int cols)
        : this(rows, cols, 0, 0)
    {
    }

    /// <summary>Creates the layout (Java <c>GridLayout(int, int, int, int)</c>).</summary>
    /// <param name="rows">the rows, or 0.</param>
    /// <param name="cols">the columns, or 0.</param>
    /// <param name="hgap">the horizontal gap.</param>
    /// <param name="vgap">the vertical gap.</param>
    public GridLayout(int rows, int cols, int hgap, int vgap)
    {
        if (rows < 0 || cols < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rows), "rows and cols must be non-negative");
        }

        if (rows == 0 && cols == 0)
        {
            throw new ArgumentException("rows and cols cannot both be zero");
        }

        Rows = rows;
        Columns = cols;
        Hgap = hgap;
        Vgap = vgap;
    }

    /// <summary>The rows (Java <c>getRows</c>).</summary>
    public int Rows { get; }

    /// <summary>The columns (Java <c>getColumns</c>).</summary>
    public int Columns { get; }

    /// <summary>The horizontal gap (Java <c>getHgap</c>).</summary>
    public int Hgap { get; }

    /// <summary>The vertical gap (Java <c>getVgap</c>).</summary>
    public int Vgap { get; }

    /// <summary>Adds a child (Java <c>GridLayout.addLayoutComponent</c>).</summary>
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
        if (parent is null || !m_children.TryGetValue(parent, out var list) || list.Count == 0 || parent.ClientSize.Width <= 0)
        {
            return;
        }

        //	Java GridLayout: rows wins when both are set — ncols = ceil(ncomponents / nrows) — and a zero rows/cols value is derived
        //	from the component count. AMenu's "new GridLayout(); setColumns(2)" therefore keeps rows=1 and gets 3 columns for 3 children.
        var columns = Columns;
        var rows = Rows;
        if (rows > 0)
        {
            columns = (int)Math.Ceiling(list.Count / (double)rows);
        }
        else
        {
            columns = Math.Max(1, columns);
            rows = (int)Math.Ceiling(list.Count / (double)columns);
        }

        columns = Math.Max(1, columns);
        rows = Math.Max(1, rows);

        var cellWidth = (parent.ClientSize.Width - ((columns + 1) * Hgap)) / columns;
        var cellHeight = (parent.ClientSize.Height - ((rows + 1) * Vgap)) / rows;
        for (var index = 0; index < list.Count; index++)
        {
            var row = index / columns;
            var column = index % columns;
            var child = list[index];
            if (child.Dock != DockStyle.None)
            {
                child.Dock = DockStyle.None;
            }

            child.Bounds = new Rectangle(
                Hgap + (column * (cellWidth + Hgap)),
                Vgap + (row * (cellHeight + Vgap)),
                Math.Max(0, cellWidth),
                Math.Max(0, cellHeight));
        }
    }

    /// <inheritdoc />
    public Size PreferredSize(Control parent, Size proposed)
    {
        _ = proposed;
        if (parent is null || !m_children.TryGetValue(parent, out var list) || list.Count == 0)
        {
            return Size.Empty;
        }

        var columns = Columns;
        var rows = Rows;
        if (rows > 0)
        {
            columns = (int)Math.Ceiling(list.Count / (double)rows);
        }
        else
        {
            columns = Math.Max(1, columns);
            rows = (int)Math.Ceiling(list.Count / (double)columns);
        }

        columns = Math.Max(1, columns);
        rows = Math.Max(1, rows);
        var cellWidth = 0;
        var cellHeight = 0;
        foreach (var child in list)
        {
            var preferred = child.GetPreferredSize(Size.Empty);
            cellWidth = Math.Max(cellWidth, preferred.Width);
            cellHeight = Math.Max(cellHeight, preferred.Height);
        }

        return new Size(
            (columns * cellWidth) + ((columns + 1) * Hgap),
            (rows * cellHeight) + ((rows + 1) * Vgap));
    }
}
