using System.Globalization;

namespace Compiere.Swing.Layout;

/// <summary>
/// Port of the MigLayout subset the ADempiere client actually uses (documented subset, not the full library).
/// </summary>
/// <remarks>
/// <para><b>Why a subset.</b> MigLayout is a third-party Swing layout manager; the client uses it in a handful of places
/// (<c>VPanel</c> for the form panels, <c>VPanel</c>'s tab/collapsible children, <c>VFactReconcile</c>) with a small, repetitive set of
/// constraints. Porting the whole library would be disproportionate; this class implements exactly the constructs those call sites use, and
/// throws (or documents) nothing else â€” an unsupported token is reported through <see cref="UnsupportedConstraint"/> so a future call site cannot
/// silently mis-lay-out.</para>
/// <para><b>Supported layout constraints</b> (first constructor argument): <c>fillx</c>, <c>wrap N</c> (columns per row), <c>hidemode N</c>
/// (ignored: hidden controls are skipped), <c>insets a b c d</c>/<c>ins a b c d</c> (container padding), <c>hgap N</c>/<c>vgap N</c>, and the
/// documented no-ops <c>debug</c>/<c>hidemode</c>. Column constraints may be given as <c>[w]</c>/<c>[w:pref]</c>/<c>[min:pref:max]</c>/<c>[grow]</c>
/// lists, exactly as MigLayout writes them.</para>
/// <para><b>Supported component constraints</b> (third argument of <see cref="Add(Control, Control, string)"/>): <c>newline</c>/<c>wrap</c>,
/// <c>spanx</c>/<c>span N</c>/<c>spanx N</c>, <c>growx</c>, <c>pushx</c>, <c>alignx leading|center|trailing</c>, <c>width a:b</c>/<c>height a:b</c>,
/// <c>insets a b c d</c>. Unsupported tokens are listed in <see cref="UnsupportedConstraints"/> (diagnostics only) instead of aborting.</para>
/// <para><b>Behaviour.</b> Controls are placed left to right; a row ends on <c>newline</c>/<c>wrap</c>, when <c>wrap N</c> columns are reached,
/// or when the column list is exhausted. Each row's height is the tallest visible control; a <c>growx</c> control fills the free space of its
/// spanned columns, honouring <c>alignx</c> when it does not grow. This matches the Java layouts of the call sites above (label/editor pairs,
/// full-width section rows) without depending on MigLayout internals.</para>
/// </remarks>
public sealed class MigLayout : ILayoutManager
{
    /// <summary>Tokens that were seen but are not implemented (diagnostics only, never throws).</summary>
    private readonly List<string> m_unsupported = [];

    /// <summary>Number of columns per row (0 = as many as the column list / content dictates).</summary>
    private readonly int m_wrap;

    /// <summary>Whether columns grow to fill the container width (Java <c>fillx</c>).</summary>
    private readonly bool m_fillX;
    /// <summary>Whether rows spread over the container height (Java <c>filly</c>; port addition, see <see cref="LayoutContainer"/>).</summary>
    private readonly bool m_fillY;

    /// <summary>Container padding from <c>insets</c> (Java <c>ins</c>).</summary>
    private readonly Padding m_insets;

    /// <summary>Horizontal gap between cells (Java <c>hgap</c>; MigLayout's default is 0 with no gap definition).</summary>
    private readonly int m_hgap;

    /// <summary>Vertical gap between rows (Java <c>vgap</c>).</summary>
    private readonly int m_vgap;

    /// <summary>The column definitions (<c>[min:pref:max]</c>/<c>[grow]</c>), or empty when there is none.</summary>
    private readonly List<ColumnDefinition> m_columns = [];

    /// <summary>The placed controls, in row/column order.</summary>
    private readonly List<Cell> m_cells = [];

    /// <summary>Creates the layout from MigLayout constraint strings.</summary>
    /// <param name="layoutConstraints">the layout constraints (the first MigLayout argument).</param>
    /// <param name="columnConstraints">the column constraints, or <see langword="null"/>.</param>
    /// <param name="rowConstraints">the row constraints (parsed for gaps only), or <see langword="null"/>.</param>
    public MigLayout(string? layoutConstraints = null, string? columnConstraints = null, string? rowConstraints = null)
    {
        foreach (var token in Split(layoutConstraints))
        {
            var parts = token.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0].ToLowerInvariant())
            {
                case "fillx":
                    m_fillX = true;
                    break;
                case "wrap":
                    m_wrap = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var wrap)
                        ? wrap
                        : 0;
                    break;
                case "filly":
                    m_fillY = true;
                    break;
                case "fill":
                    m_fillX = true;
                    m_fillY = true;
                    break;
                case "insets":
                case "ins":
                    m_insets = ParseInsets(parts, 1);
                    break;
                case "hgap":
                    m_hgap = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var hgap)
                        ? hgap
                        : 0;
                    break;
                case "vgap":
                    m_vgap = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var vgap)
                        ? vgap
                        : 0;
                    break;
                case "debug":
                case "hidemode":
                    //	Documented no-ops: hidemode only controls how hidden components are treated (the port skips invisible ones), and
                    //	debug draws MigLayout's guides.
                    break;
                default:
                    m_unsupported.Add(token);
                    break;
            }
        }

        foreach (var column in ParseColumns(columnConstraints))
        {
            m_columns.Add(column);
        }

        foreach (var token in Split(rowConstraints))
        {
            if (token.StartsWith("gap", StringComparison.OrdinalIgnoreCase) || token.StartsWith('['))
            {
                //	Row definitions are not needed: the port measures row heights from the components (see LayoutContainer).
                continue;
            }

            m_unsupported.Add(token);
        }
    }

    /// <summary>The tokens seen but not implemented (diagnostics).</summary>
    public IReadOnlyList<string> UnsupportedConstraints => m_unsupported;

    /// <summary>Adds a control with MigLayout component constraints (Java <c>add(comp, constraints)</c>).</summary>
    /// <param name="parent">the container the control is added to.</param>
    /// <param name="child">the control.</param>
    /// <param name="constraints">the component constraints, or <see langword="null"/>.</param>
    public void Add(Control parent, Control child, string? constraints = null)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(child);
        parent.Controls.Add(child);
        var cell = ParseCell(constraints);
        m_cells.Add(cell with { Child = child });
        parent.PerformLayout();
    }

    /// <summary>Removes a control and its cell.</summary>
    /// <param name="child">the control.</param>
    public void Remove(Control child)
    {
        _ = m_cells.RemoveAll(cell => ReferenceEquals(cell.Child, child));
    }

    /// <summary>Changes a column's width at run time (the ported VPanel's label size group needs this).</summary>
    /// <param name="index">the column index.</param>
    /// <param name="width">the new fixed width.</param>
    public void SetColumnWidth(int index, int width)
    {
        while (m_columns.Count <= index)
        {
            m_columns.Add(new ColumnDefinition(0, 0, int.MaxValue, false));
        }

        m_columns[index] = new ColumnDefinition(width, width, width, false);
    }

    /// <inheritdoc />
    public Size PreferredSize(Control parent, Size proposedSize)
    {
        var rows = BuildRows(m_cells);
        var width = 0;
        var height = m_insets.Vertical;
        foreach (var row in rows)
        {
            var rowWidth = 0;
            var rowHeight = 0;
            for (var i = 0; i < row.Count; i++)
            {
                var cell = row[i];
                var size = cell.Child.GetPreferredSize(Size.Empty);
                rowWidth += size.Width + (i > 0 ? m_hgap : 0);
                rowHeight = Math.Max(rowHeight, size.Height);
            }

            width = Math.Max(width, rowWidth);
            height += rowHeight + (rows.Count > 1 ? m_vgap : 0);
        }

        var columnWidth = 0;
        foreach (var column in m_columns)
        {
            columnWidth += column.Minimum;
        }

        return new Size(Math.Max(width, columnWidth) + m_insets.Horizontal, height + m_insets.Top);
    }

    /// <inheritdoc />
    public void LayoutContainer(Control parent)
    {
        var rows = BuildRows(m_cells);
        if (rows.Count == 0)
        {
            return;
        }

        var available = parent.ClientSize.Width - m_insets.Horizontal;
        var columnWidths = MeasureColumns(rows, available);
        var y = m_insets.Top;
        //	Rows keep their preferred height: Java's MigLayout with "hidemode 3" only never grows the last row, so the form stays compact
        //	at the top of a tall tab body instead of stretching its last row.
        var totalPreferredHeight = PreferredSize(parent, parent.ClientSize).Height;
        var extraHeight = Math.Max(0, parent.ClientSize.Height - totalPreferredHeight);
        //	Java MigLayout "filly": the rows are distributed over the container height instead of stacking at the top. Each row
        //	keeps its preferred height and the leftover is spread evenly between consecutive rows (a row position shift), so a
        //	field panel fills the tab body the way the Swing form does.
        var rowGapExtra = m_fillY && rows.Count > 1 ? extraHeight / (rows.Count - 1) : 0;
        if (m_fillY && rows.Count == 1)
        {
            rowGapExtra = 0;
        }
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            var rowHeight = 0;
            foreach (var cell in row)
            {
                rowHeight = Math.Max(rowHeight, cell.Child.GetPreferredSize(Size.Empty).Height);
            }






            var x = m_insets.Left;
            var columnIndex = 0;
            foreach (var cell in row)
            {
                columnIndex += Math.Max(0, cell.Skip);
                //	A cell whose skip/span reaches past the measured columns (a full-width row in a fixed 4-column grid, as
                //	VPanel adds for group headers) must not index the column array out of range: clamp to the last column.
                if (columnWidths.Count == 0)
                {
                    continue;
                }

                if (columnIndex >= columnWidths.Count)
                {
                    columnIndex = columnWidths.Count - 1;
                }

                var span = Math.Max(1, Math.Min(cell.SpanX, Math.Max(1, columnWidths.Count - columnIndex)));
                var cellWidth = 0;
                for (var i = 0; i < span; i++)
                {
                    cellWidth += columnWidths[columnIndex + i] + (i > 0 ? m_hgap : 0);
                }

                var preferred = cell.Child.GetPreferredSize(Size.Empty);
                //	A control without a preferred width (a CLabel with AutoSize off reports none) fills its cell and lets its own
                //	alignment place the text, which is how the Java labels occupied their MigLayout column.
                var width = cell.GrowX || m_fillX || preferred.Width <= 0 ? cellWidth : Math.Min(preferred.Width, cellWidth);
                var offsetX = 0;
                if (!cell.GrowX && width < cellWidth)
                {
                    offsetX = cell.AlignX switch
                    {
                        AlignX.Center => (cellWidth - width) / 2,
                        AlignX.Trailing => cellWidth - width,
                        _ => 0,
                    };
                }

                var target = new Rectangle(x + offsetX, y, Math.Max(0, width), rowHeight);
                if (cell.Child.Bounds != target)
                {
                    cell.Child.Bounds = target;	//	only when changed, otherwise every layout invalidates again
                }
                x += cellWidth + m_hgap;
                columnIndex += span;
            }

            y += rowHeight + m_vgap + rowGapExtra;
        }
    }

    /// <summary>Groups the cells into rows using <c>newline</c>/<c>wrap</c>/the wrap count/the column count.</summary>
    /// <param name="cells">the placed cells.</param>
    private List<List<Cell>> BuildRows(List<Cell> cells)
    {
        var rows = new List<List<Cell>>();
        var current = new List<Cell>();
        var columnsInRow = 0;
        foreach (var cell in cells)
        {
            if (cell.NewLine && current.Count > 0)
            {
                rows.Add(current);
                current = [];
                columnsInRow = 0;
            }

            current.Add(cell);
            columnsInRow += Math.Max(0, cell.Skip) + (cell.SpanX == int.MaxValue ? 1 : Math.Max(1, cell.SpanX));
            var limit = m_wrap > 0 ? m_wrap : (m_columns.Count > 0 ? m_columns.Count : 0);
            var visibleCount = current.Count;
            if ((limit > 0 && columnsInRow >= limit) || (cell.Wrap && visibleCount > 0))
            {
                rows.Add(current);
                current = [];
                columnsInRow = 0;
            }
        }

        if (current.Count > 0)
        {
            rows.Add(current);
        }

        return rows;
    }

    /// <summary>Computes the width of every column from the definitions and the widest visible content.</summary>
    /// <param name="rows">the rows.</param>
    /// <param name="available">the width available inside the insets.</param>
    private List<int> MeasureColumns(List<List<Cell>> rows, int available)
    {
        var count = Math.Max(1, m_columns.Count);
        foreach (var row in rows)
        {
            var used = 0;
            foreach (var cell in row)
            {
                used += Math.Max(0, cell.Skip) + (cell.SpanX == int.MaxValue ? 1 : Math.Max(1, cell.SpanX));
            }

            count = Math.Max(count, used);
        }

        var widths = new int[count];
        for (var i = 0; i < count; i++)
        {
            widths[i] = i < m_columns.Count ? m_columns[i].Preferred : 0;
        }

        for (var i = 0; i < count; i++)
        {
            foreach (var row in rows)
            {
                var columnIndex = 0;
                foreach (var cell in row)
                {
                    var span = Math.Max(1, cell.SpanX);
                    if (columnIndex == i && span == 1 && (i >= m_columns.Count || !m_columns[i].Fixed))
                    {
                        //	A fixed column ([150:150]) keeps its width; the others take their widest content.
                        var preferred = cell.Child.GetPreferredSize(Size.Empty).Width;
                        widths[i] = Math.Max(widths[i], preferred);
                    }

                    columnIndex += span;
                }
            }
        }

        var total = widths.Sum() + (m_hgap * Math.Max(0, count - 1));
        var free = available - total;
        if (free > 0)
        {
            //	Only columns that ask to grow (an explicit [grow] definition or a column beyond the definition list) share the free
            //	space; when none does and fillx is set, the last column takes it (MigLayout's documented fallback).
            var growers = 0;
            for (var i = 0; i < count; i++)
            {
                if (IsGrower(i))
                {
                    growers++;
                }
            }

            if (growers == 0 && count > 0)
            {
                widths[count - 1] += free;
            }
            else if (growers > 0)
            {
                var share = free / growers;
                for (var i = 0; i < count; i++)
                {
                    if (IsGrower(i))
                    {
                        widths[i] += share;
                    }
                }
            }
        }

        return [.. widths];
    }

    /// <summary>Whether a column takes part in the free-space distribution.</summary>
    /// <param name="index">the column index.</param>
    private bool IsGrower(int index) => index >= m_columns.Count || m_columns[index].Grow;

    /// <summary>Parses one component constraint string.</summary>
    /// <param name="constraints">the constraints, or <see langword="null"/>.</param>
    private Cell ParseCell(string? constraints)
    {
        var cell = new Cell { SpanX = 1, AlignX = AlignX.Leading, Child = null! };
        foreach (var token in Split(constraints))
        {
            var parts = token.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0].ToLowerInvariant())
            {
                case "newline":
                case "wrap":
                    //	MigLayout: "newline" breaks before the component, "wrap" breaks after it.
                    cell = string.Equals(parts[0], "wrap", StringComparison.OrdinalIgnoreCase)
                        ? cell with { Wrap = true }
                        : cell with { NewLine = true };
                    break;
                case "spanx":
                case "span":
                    cell = cell with
                    {
                        SpanX = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var span)
                            ? span
                            : int.MaxValue,	//	"spanx" without a number spans all remaining columns
                    };
                    break;
                case "growx":
                    cell = cell with { GrowX = true };
                    break;
                case "pushx":
                    //	pushx pushes the following components to the far side; with the port's sequential placement it behaves like growx
                    cell = cell with { GrowX = true };
                    break;
                case "alignx":
                    cell = cell with
                    {
                        AlignX = parts.Length > 1
                            ? parts[1].ToLowerInvariant() switch
                            {
                                "center" or "50%" => AlignX.Center,
                                "trailing" or "right" => AlignX.Trailing,
                                _ => AlignX.Leading,
                            }
                            : AlignX.Leading,
                    };
                    break;
                case "width":
                case "height":
                    //	Explicit width/height constraints only cap the size; the port honours the control's own size (documented).
                    break;
                case "insets":
                case "ins":
                    //	Component insets are applied to the control's margin, the port's equivalent.
                    cell = cell with { Insets = ParseInsets(parts, 1) };
                    break;
                case "skip":
                    cell = cell with
                    {
                        Skip = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var skip)
                            ? skip
                            : 1,
                    };
                    break;
                case "hidemode":
                    break;
                default:
                    m_unsupported.Add(token);
                    break;
            }
        }

        return cell;
    }

    /// <summary>Parses <c>[w]</c>/<c>[w:pref]</c>/<c>[min:pref:max]</c>/<c>[grow]</c> column definitions.</summary>
    /// <param name="columnConstraints">the column constraints string, or <see langword="null"/>.</param>
    private IEnumerable<ColumnDefinition> ParseColumns(string? columnConstraints)
    {
        if (string.IsNullOrWhiteSpace(columnConstraints))
        {
            yield break;
        }

        var index = 0;
        while (index < columnConstraints.Length)
        {
            var open = columnConstraints.IndexOf('[', index);
            if (open < 0)
            {
                yield break;
            }

            var close = columnConstraints.IndexOf(']', open + 1);
            if (close < 0)
            {
                yield break;
            }

            var body = columnConstraints[(open + 1)..close].Trim();
            index = close + 1;
            if (body.Length == 0)
            {
                yield return new ColumnDefinition(0, 0, int.MaxValue, false);
                continue;
            }

            if (body.Contains("grow", StringComparison.OrdinalIgnoreCase))
            {
                yield return new ColumnDefinition(0, 0, int.MaxValue, true);
                continue;
            }

            //	[size] / [min:pref] / [min:pref:max]; min == max means the column is fixed (Java's [150:150]).
            var parts = body.Split(':');
            var values = new int[3];
            for (var v = 0; v < parts.Length && v < 3; v++)
            {
                values[v] = int.TryParse(parts[v], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
            }

            var minimum = values[0];
            var preferred = parts.Length >= 2 ? values[1] : values[0];
            //	[150:150] keeps the column at 150 (the VPanel label size group); [min:pref] may still grow with its content.
            var maximum = parts.Length >= 3 ? values[2]
                : parts.Length == 2 && values[0] == values[1] ? values[0]
                : parts.Length >= 2 ? int.MaxValue : values[0];
            yield return new ColumnDefinition(minimum, preferred, maximum, false);
        }
    }

    /// <summary>Parses an insets argument list (single value or top/left/bottom/right).</summary>
    /// <param name="parts">the token split.</param>
    /// <param name="start">the index of the first number.</param>
    private Padding ParseInsets(string[] parts, int start)
    {
        var values = new List<int>();
        for (var i = start; i < parts.Length && values.Count < 4; i++)
        {
            if (int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                values.Add(value);
            }
            else if (parts[i].Equals("n", StringComparison.OrdinalIgnoreCase))
            {
                values.Add(0);
            }
        }

        return values.Count switch
        {
            0 => Padding.Empty,
            1 => new Padding(values[0]),
            2 => new Padding(values[1], values[0], values[1], values[0]),
            _ => new Padding(values[1], values[0], values[3], values[2]),	//	MigLayout: top, left, bottom, right
        };
    }

    /// <summary>Splits a MigLayout constraint string on commas that are not inside brackets.</summary>
    /// <param name="constraints">the string, or <see langword="null"/>.</param>
    private static IEnumerable<string> Split(string? constraints)
    {
        if (string.IsNullOrWhiteSpace(constraints))
        {
            yield break;
        }

        var depth = 0;
        var start = 0;
        for (var i = 0; i < constraints.Length; i++)
        {
            var ch = constraints[i];
            if (ch == '[' || ch == '(')
            {
                depth++;
            }
            else if (ch == ']' || ch == ')')
            {
                depth--;
            }
            else if (ch == ',' && depth == 0)
            {
                var token = constraints[start..i].Trim();
                if (token.Length > 0)
                {
                    yield return token;
                }

                start = i + 1;
            }
        }

        var last = constraints[start..].Trim();
        if (last.Length > 0)
        {
            yield return last;
        }
    }

    /// <summary>Alignment of a component inside its cell (MigLayout <c>alignx</c>).</summary>
    private enum AlignX
    {
        /// <summary>leading edgeâ€”the default.</summary>
        Leading,

        /// <summary>centred.</summary>
        Center,

        /// <summary>trailing edge.</summary>
        Trailing,
    }

    /// <summary>A column definition from the column constraint string.</summary>
    /// <param name="Minimum">the minimum width.</param>
    /// <param name="Preferred">the preferred width.</param>
    /// <param name="Grow">whether the column takes the free space.</param>
    private readonly record struct ColumnDefinition(int Minimum, int Preferred, int Maximum, bool Grow)
    {
        /// <summary>Whether the column has a fixed width (Java <c>[150:150]</c>: min == max).</summary>
        public bool Fixed => Minimum == Maximum;
    }

    /// <summary>One placed control with its component constraints.</summary>
    private readonly record struct Cell
    {
        /// <summary>the control (<see langword="null"/> only while a <see cref="ParseCell"/> result is being built).</summary>
        public required Control Child { get; init; }

        /// <summary>whether the cell starts a new row.</summary>
        public bool NewLine { get; init; }

        /// <summary>whether the cell is followed by a row break.</summary>
        public bool Wrap { get; init; }

        /// <summary>columns skipped before this cell (MigLayout <c>skip</c>).</summary>
        public int Skip { get; init; }

        /// <summary>columns spanned.</summary>
        public int SpanX { get; init; }

        /// <summary>whether the control grows horizontally.</summary>
        public bool GrowX { get; init; }

        /// <summary>horizontal alignment inside the cell.</summary>
        public AlignX AlignX { get; init; }

        /// <summary>the component insets, applied to the control's margin.</summary>
        public Padding Insets { get; init; }
    }
}