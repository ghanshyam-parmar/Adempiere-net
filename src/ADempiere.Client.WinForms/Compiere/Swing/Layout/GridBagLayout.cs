namespace Compiere.Swing.Layout;

/// <summary>
/// Grid-bag layout (port of <c>java.awt.GridBagLayout</c>): children are placed on a virtual grid with per-child
/// <see cref="GridBagConstraints"/>; column/row sizes come from the children's preferred sizes and the extra space is distributed by weight.
/// </summary>
/// <remarks>
/// <para><b>Mapping.</b> Java's <c>GridBagLayout.addLayoutComponent(Component, Object)</c> becomes <see cref="Add(Control, Control,
/// GridBagConstraints)"/>; <c>getConstraints</c> → <see cref="GetConstraints"/>, <c>setConstraints</c> → <see cref="SetConstraints"/> and
/// <c>Insets</c> → <see cref="Padding"/>. The algorithm follows Swing's two passes: (1) minimum column/row sizes from the children's preferred
/// sizes and insets, (2) distribution of the remaining space by <c>weightx</c>/<c>weighty</c>, then anchoring each child inside its cell.</para>
/// <para><b>Known simplification (documented):</b> Swing's baseline/relative "remainder" placement and its per-child <c>GridBagLayoutInfo</c>
/// weighting of spanning cells are approximated: a spanning cell contributes its preferred size to the first column/row it covers, and
/// <c>gridwidth = REMAINDER</c> spans to the last used column. That is sufficient for the ported dialogs, which use explicit grid coordinates.</para>
/// </remarks>
public sealed class GridBagLayout : ILayoutManager
{
    private readonly Dictionary<Control, Dictionary<Control, GridBagConstraints>> m_constraints = new();

    /// <summary>Adds a child with its constraints (Java <c>GridBagLayout.addLayoutComponent</c>).</summary>
    /// <param name="parent">the container.</param>
    /// <param name="child">the child.</param>
    /// <param name="constraints">the constraints.</param>
    public void Add(Control parent, Control child, GridBagConstraints constraints)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(child);
        ArgumentNullException.ThrowIfNull(constraints);
        if (!m_constraints.TryGetValue(parent, out var map))
        {
            map = new Dictionary<Control, GridBagConstraints>();
            m_constraints[parent] = map;
        }

        map[child] = constraints.Clone();
        if (!parent.Controls.Contains(child))
        {
            parent.Controls.Add(child);
        }
    }

    /// <summary>Returns a child's constraints (Java <c>getConstraints</c>).</summary>
    /// <param name="parent">the container.</param>
    /// <param name="child">the child.</param>
    /// <returns>the constraints, or <see langword="null"/>.</returns>
    public GridBagConstraints? GetConstraints(Control parent, Control child)
        => m_constraints.TryGetValue(parent, out var map) && map.TryGetValue(child, out var constraints) ? constraints : null;

    /// <summary>Replaces a child's constraints (Java <c>setConstraints</c>).</summary>
    /// <param name="parent">the container.</param>
    /// <param name="child">the child.</param>
    /// <param name="constraints">the constraints.</param>
    public void SetConstraints(Control parent, Control child, GridBagConstraints constraints)
    {
        ArgumentNullException.ThrowIfNull(constraints);
        if (m_constraints.TryGetValue(parent, out var map))
        {
            map[child] = constraints.Clone();
        }
    }

    /// <inheritdoc />
    public void LayoutContainer(Control parent)
    {
        if (parent is null || !m_constraints.TryGetValue(parent, out var map) || map.Count == 0)
        {
            return;
        }

        var info = BuildInfo(parent, map, parent.ClientSize);
        foreach (var (child, constraints) in map)
        {
            var cell = CellBounds(info, constraints);
            Place(child, cell, constraints);
        }
    }

    /// <inheritdoc />
    public Size PreferredSize(Control parent, Size proposed)
    {
        _ = proposed;
        if (parent is null || !m_constraints.TryGetValue(parent, out var map) || map.Count == 0)
        {
            return Size.Empty;
        }

        var info = BuildInfo(parent, map, Size.Empty);
        var width = info.ColumnWidths.Sum() + info.MaxInsets.Left + info.MaxInsets.Right;
        var height = info.RowHeights.Sum() + info.MaxInsets.Top + info.MaxInsets.Bottom;
        return new Size(width, height);
    }

    /// <summary>Computes the grid geometry (Swing's <c>GridBagLayoutInfo</c> pass).</summary>
    /// <param name="parent">the container.</param>
    /// <param name="map">the children with constraints.</param>
    /// <param name="available">the available size, or empty to compute the preferred size.</param>
    /// <returns>the geometry.</returns>
    private static GridBagInfo BuildInfo(Control parent, Dictionary<Control, GridBagConstraints> map, Size available)
    {
        //	1. Resolve RELATIVE positions into concrete coordinates.
        var resolved = map.Select(pair => (Child: pair.Key, Constraints: pair.Value.Clone())).ToList();
        var usedX = new HashSet<int>();
        for (var index = 0; index < resolved.Count; index++)
        {
            var constraint = resolved[index].Constraints;
            if (constraint.gridx == GridBagConstraints.RELATIVE)
            {
                constraint.gridx = 0;
                while (usedX.Contains(constraint.gridx))
                {
                    constraint.gridx++;
                }
            }

            usedX.Add(constraint.gridx);
        }

        var columns = 0;
        var rows = 0;
        foreach (var (_, constraint) in resolved)
        {
            var spanX = constraint.gridwidth <= 0 ? 1 : constraint.gridwidth;
            var spanY = constraint.gridheight <= 0 ? 1 : constraint.gridheight;
            columns = Math.Max(columns, constraint.gridx + spanX);
            rows = Math.Max(rows, constraint.gridy + spanY);
        }

        columns = Math.Max(1, columns);
        rows = Math.Max(1, rows);
        var columnWidths = new int[columns];
        var rowHeights = new int[rows];
        var columnWeights = new double[columns];
        var rowWeights = new double[rows];
        var maxInsets = Padding.Empty;
        var insetsLeft = 0;

        //	2. Minimum sizes from the preferred sizes (+ ipad, + insets), and the weights per column/row.
        foreach (var (child, constraint) in resolved)
        {
            var preferred = child.GetPreferredSize(Size.Empty);
            var spanX = Math.Min(constraint.gridwidth <= 0 ? 1 : constraint.gridwidth, columns - constraint.gridx);
            var spanY = Math.Min(constraint.gridheight <= 0 ? 1 : constraint.gridheight, rows - constraint.gridy);
            var width = preferred.Width + (2 * constraint.ipadx) + constraint.insets.Left + constraint.insets.Right;
            var height = preferred.Height + (2 * constraint.ipady) + constraint.insets.Top + constraint.insets.Bottom;
            if (spanX == 1)
            {
                columnWidths[constraint.gridx] = Math.Max(columnWidths[constraint.gridx], width);
            }
            else
            {
                //	A spanning child contributes its size to the first covered column/row (documented simplification).
                columnWidths[constraint.gridx] = Math.Max(columnWidths[constraint.gridx], (width + spanX - 1) / spanX);
            }

            if (spanY == 1)
            {
                rowHeights[constraint.gridy] = Math.Max(rowHeights[constraint.gridy], height);
            }
            else
            {
                rowHeights[constraint.gridy] = Math.Max(rowHeights[constraint.gridy], (height + spanY - 1) / spanY);
            }

            if (constraint.weightx > columnWeights[constraint.gridx])
            {
                columnWeights[constraint.gridx] = constraint.weightx;
            }

            if (constraint.weighty > rowWeights[constraint.gridy])
            {
                rowWeights[constraint.gridy] = constraint.weighty;
            }

            maxInsets = new Padding(
                Math.Max(maxInsets.Left, constraint.insets.Left),
                Math.Max(maxInsets.Top, constraint.insets.Top),
                Math.Max(maxInsets.Right, constraint.insets.Right),
                Math.Max(maxInsets.Bottom, constraint.insets.Bottom));
            insetsLeft = Math.Max(insetsLeft, constraint.insets.Left);
        }

        //	3. Distribute the remaining space by weight (Swing gives the last weighted column the rounding remainder).
        var extraWidth = available.Width - columnWidths.Sum() - maxInsets.Left - maxInsets.Right;
        var extraHeight = available.Height - rowHeights.Sum() - maxInsets.Top - maxInsets.Bottom;
        if (extraWidth > 0)
        {
            Distribute(columnWidths, columnWeights, extraWidth);
        }

        if (extraHeight > 0)
        {
            Distribute(rowHeights, rowWeights, extraHeight);
        }

        return new GridBagInfo(columnWidths, rowHeights, maxInsets, resolved);
    }

    /// <summary>Distributes <paramref name="extra"/> space over the entries with weight.</summary>
    /// <param name="sizes">the sizes to grow.</param>
    /// <param name="weights">the weights.</param>
    /// <param name="extra">the extra space.</param>
    private static void Distribute(int[] sizes, double[] weights, int extra)
    {
        var total = weights.Sum();
        if (total <= 0)
        {
            return;
        }

        var last = -1;
        for (var index = 0; index < sizes.Length; index++)
        {
            if (weights[index] > 0)
            {
                sizes[index] += (int)(extra * (weights[index] / total));
                last = index;
            }
        }

        if (last >= 0)
        {
            sizes[last] += extra - (int)(extra * (weights.Sum() / total));
        }
    }

    /// <summary>Returns the cell rectangle of a child.</summary>
    /// <param name="info">the geometry.</param>
    /// <param name="constraints">the child's constraints.</param>
    /// <returns>the cell bounds, already reduced by the insets.</returns>
    private static Rectangle CellBounds(GridBagInfo info, GridBagConstraints constraints)
    {
        var x = info.MaxInsets.Left;
        for (var column = 0; column < constraints.gridx && column < info.ColumnWidths.Length; column++)
        {
            x += info.ColumnWidths[column];
        }

        var y = info.MaxInsets.Top;
        for (var row = 0; row < constraints.gridy && row < info.RowHeights.Length; row++)
        {
            y += info.RowHeights[row];
        }

        var spanX = constraints.gridwidth <= 0 ? 1 : Math.Min(constraints.gridwidth, info.ColumnWidths.Length - constraints.gridx);
        var spanY = constraints.gridheight <= 0 ? 1 : Math.Min(constraints.gridheight, info.RowHeights.Length - constraints.gridy);
        var width = 0;
        for (var column = 0; column < spanX; column++)
        {
            width += info.ColumnWidths[constraints.gridx + column];
        }

        var height = 0;
        for (var row = 0; row < spanY; row++)
        {
            height += info.RowHeights[constraints.gridy + row];
        }

        return new Rectangle(
            x + constraints.insets.Left,
            y + constraints.insets.Top,
            Math.Max(0, width - constraints.insets.Left - constraints.insets.Right),
            Math.Max(0, height - constraints.insets.Top - constraints.insets.Bottom));
    }

    /// <summary>Places the child in its cell honouring fill, anchor and ipad.</summary>
    /// <param name="child">the child.</param>
    /// <param name="cell">the cell.</param>
    /// <param name="constraints">the constraints.</param>
    private static void Place(Control child, Rectangle cell, GridBagConstraints constraints)
    {
        if (child.Dock != DockStyle.None)
        {
            child.Dock = DockStyle.None;
        }

        var preferred = child.GetPreferredSize(Size.Empty);
        var fillWidth = constraints.fill is GridBagConstraints.HORIZONTAL or GridBagConstraints.BOTH;
        var fillHeight = constraints.fill is GridBagConstraints.VERTICAL or GridBagConstraints.BOTH;
        var width = fillWidth ? cell.Width : Math.Min(preferred.Width + (2 * constraints.ipadx), cell.Width);
        var height = fillHeight ? cell.Height : Math.Min(preferred.Height + (2 * constraints.ipady), cell.Height);
        var x = constraints.anchor switch
        {
            GridBagConstraints.WEST or GridBagConstraints.NORTHWEST or GridBagConstraints.SOUTHWEST => cell.Left,
            GridBagConstraints.EAST or GridBagConstraints.NORTHEAST or GridBagConstraints.SOUTHEAST => cell.Right - width,
            _ => cell.Left + ((cell.Width - width) / 2),
        };
        var y = constraints.anchor switch
        {
            GridBagConstraints.NORTH or GridBagConstraints.NORTHWEST or GridBagConstraints.NORTHEAST => cell.Top,
            GridBagConstraints.SOUTH or GridBagConstraints.SOUTHWEST or GridBagConstraints.SOUTHEAST => cell.Bottom - height,
            _ => cell.Top + ((cell.Height - height) / 2),
        };
        child.Bounds = new Rectangle(x, y, Math.Max(0, width), Math.Max(0, height));
    }

    /// <summary>The computed grid (Swing's package-private <c>GridBagLayoutInfo</c>).</summary>
    /// <param name="ColumnWidths">the column widths.</param>
    /// <param name="RowHeights">the row heights.</param>
    /// <param name="MaxInsets">the largest insets.</param>
    /// <param name="Children">the children with their resolved constraints.</param>
    private sealed record GridBagInfo(int[] ColumnWidths, int[] RowHeights, Padding MaxInsets,
        List<(Control Child, GridBagConstraints Constraints)> Children);
}
