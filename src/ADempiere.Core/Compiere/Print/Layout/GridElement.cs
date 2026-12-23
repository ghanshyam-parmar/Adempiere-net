using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// Grid element: a simple table with rows/columns but no headers.
/// Port of <c>org.compiere.print.layout.GridElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>; <c>java.awt.Font</c> → <see cref="FontSpec"/>;
/// <c>java.awt.Paint</c>/<c>java.awt.Color</c> → <see cref="Rgb"/>; <c>java.awt.geom.Point2D</c> →
/// <see cref="PointSpec"/>; <c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object.</item>
/// <item>The cell content is the Java <c>AttributedString</c> + <c>TextLayout</c> pair. The port has no attributed text
/// or text-layout engine, so each cell keeps the text, its <see cref="FontSpec"/>, its <see cref="Rgb"/> foreground and
/// the <see cref="TextMetrics"/> measured by <see cref="PrintTextMetrics"/> (the metric substitution for
/// <c>TextLayout</c>/<c>FontRenderContext</c>). The size arithmetic (<c>(int)(ascent+descent+leading)+1</c>,
/// <c>(int)advance+1</c>, the max-per-row/column and the gap sums) is unchanged.</item>
/// <item>The Java <c>AttributedCharacterIterator[][] m_iterator</c> field is omitted: it is only written in Java and its
/// only reader is commented out in <c>paint</c> (<c>m_textLayout.draw</c> is used instead), so keeping it would be an
/// unused member here.</item>
/// <item>Java throws <c>IllegalStateException</c>/<c>ArrayIndexOutOfBoundsException</c>; the port throws
/// <see cref="InvalidOperationException"/>/<see cref="IndexOutOfRangeException"/> with the same messages.</item>
/// </list>
/// </remarks>
public class GridElement : PrintElement
{
    /// <summary>Gap between rows.</summary>
    private int m_rowGap = 3;

    /// <summary>Gap between columns.</summary>
    private int m_colGap = 5;

    /// <summary>Rows.</summary>
    private readonly int m_rows;

    /// <summary>Columns.</summary>
    private readonly int m_cols;

    /// <summary>The layout data (Java <c>TextLayout[][]</c>).</summary>
    private GridText?[][] m_textLayout;

    /// <summary>Row height.</summary>
    private readonly int[] m_rowHeight;

    /// <summary>Column width.</summary>
    private readonly int[] m_colWidth;

    /// <summary>Creates a grid element; call <see cref="SetData(int, int, string?, FontSpec, Rgb)"/> to fill it.</summary>
    /// <param name="rows">The maximum number of rows.</param>
    /// <param name="cols">The maximum number of columns.</param>
    public GridElement(int rows, int cols)
    {
        m_rows = rows;
        m_cols = cols;
        m_textLayout = new GridText?[rows][];
        m_rowHeight = new int[rows];
        m_colWidth = new int[cols];
        // Explicit init.
        for (var r = 0; r < m_rows; r++)
        {
            m_textLayout[r] = new GridText?[cols];
            m_rowHeight[r] = 0;
            for (var c = 0; c < m_cols; c++)
            {
                m_textLayout[r][c] = null;
            }
        }

        for (var c = 0; c < m_cols; c++)
        {
            m_colWidth[c] = 0;
        }
    }

    /// <summary>Creates the cell layout from data and calculates the size (Java <c>TextLayout</c> construction).</summary>
    /// <param name="row">The row.</param>
    /// <param name="col">The column.</param>
    /// <param name="stringData">The info element.</param>
    /// <param name="font">The font.</param>
    /// <param name="foreground">The foreground colour.</param>
    public void SetData(int row, int col, string? stringData, FontSpec font, Rgb foreground)
    {
        if (stringData == null || stringData.Length == 0)
        {
            return;
        }

        //
        var metrics = PrintTextMetrics.Measure(stringData, font);
        SetData(row, col, stringData, font, foreground, metrics);
    }

    /// <summary>Stores the measured cell and updates the row/column maxima.</summary>
    /// <param name="row">The row.</param>
    /// <param name="col">The column.</param>
    /// <param name="text">The cell text.</param>
    /// <param name="font">The font.</param>
    /// <param name="foreground">The foreground colour.</param>
    /// <param name="metrics">The measured metrics (Java <c>TextLayout</c>).</param>
    private void SetData(int row, int col, string text, FontSpec font, Rgb foreground, TextMetrics metrics)
    {
        if (p_sizeCalculated)
        {
            throw new InvalidOperationException("Size already calculated");
        }

        if (row < 0 || row >= m_rows)
        {
            throw new IndexOutOfRangeException("Row Index=" + row + " Rows=" + m_rows);
        }

        if (col < 0 || col >= m_cols)
        {
            throw new IndexOutOfRangeException("Column Index=" + col + " Cols=" + m_cols);
        }

        //
        m_textLayout[row][col] = new GridText(text, font, foreground, metrics);
        // Set size.
        var height = (int)(metrics.Ascent + metrics.Descent + metrics.Leading) + 1;
        var width = (int)metrics.Advance + 1;
        if (m_rowHeight[row] < height)
        {
            m_rowHeight[row] = height;
        }

        if (m_colWidth[col] < width)
        {
            m_colWidth[col] = width;
        }
    }

    /// <summary>Sets the row/column gap.</summary>
    /// <param name="rowGap">The row gap.</param>
    /// <param name="colGap">The column gap.</param>
    public void SetGap(int rowGap, int colGap)
    {
        m_rowGap = rowGap;
        m_colGap = colGap;
    }

    /// <summary>Lays out and calculates the size, setting <see cref="PrintElement.p_width"/> and
    /// <see cref="PrintElement.p_height"/>.</summary>
    /// <returns><see langword="true"/> when calculated.</returns>
    protected override bool CalculateSize()
    {
        p_height = 0;
        for (var r = 0; r < m_rows; r++)
        {
            p_height += m_rowHeight[r];
            if (m_rowHeight[r] > 0)
            {
                p_height += m_rowGap;
            }
        }

        p_height -= m_rowGap; // Remove last.
        p_width = 0;
        for (var c = 0; c < m_cols; c++)
        {
            p_width += m_colWidth[c];
            if (m_colWidth[c] > 0)
            {
                p_width += m_colGap;
            }
        }

        p_width -= m_colGap; // Remove last.
        return true;
    }

    /// <summary>Paints the grid.</summary>
    /// <param name="g2D">The graphics surface.</param>
    /// <param name="pageNo">The page number for multi-page support (<c>0</c> = header/footer) - ignored.</param>
    /// <param name="pageStart">The top-left location of the page.</param>
    /// <param name="ctx">The print context.</param>
    /// <param name="isView">Whether this is the online view (ids are links).</param>
    public override void Paint(PrintSurface g2D, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
        var location = GetAbsoluteLocation(pageStart);
        var y = (float)location.Y;
        //
        for (var row = 0; row < m_rows; row++)
        {
            var x = (float)location.X;
            for (var col = 0; col < m_cols; col++)
            {
                var cell = m_textLayout[row][col];
                if (cell != null)
                {
                    // Java calls TextLayout.draw(g2D, x, y), which paints with the font/foreground carried by the
                    // attributed text; the port sets them on the surface first, which is the same device state.
                    g2D.SetFont(cell.Font);
                    g2D.SetPaint(cell.Foreground);
                    var yy = y + cell.Metrics.Ascent;
                    g2D.DrawString(cell.Text, x, yy);
                }

                x += m_colWidth[col];
                if (m_colWidth[col] > 0)
                {
                    x += m_colGap;
                }
            }

            y += m_rowHeight[row];
            if (m_rowHeight[row] > 0)
            {
                y += m_rowGap;
            }
        }
    }

    /// <summary>
    /// One measured grid cell: the Java <c>AttributedString</c>/<c>TextLayout</c> pair reduced to the values the layout
    /// and the device need (the metric substitution described in the class remarks).
    /// </summary>
    private sealed class GridText
    {
        /// <summary>Creates a cell.</summary>
        /// <param name="text">The text.</param>
        /// <param name="font">The font.</param>
        /// <param name="foreground">The foreground colour.</param>
        /// <param name="metrics">The measured metrics.</param>
        public GridText(string text, FontSpec font, Rgb foreground, TextMetrics metrics)
        {
            Text = text;
            Font = font;
            Foreground = foreground;
            Metrics = metrics;
        }

        /// <summary>The text.</summary>
        public string Text { get; }

        /// <summary>The font.</summary>
        public FontSpec Font { get; }

        /// <summary>The foreground.</summary>
        public Rgb Foreground { get; }

        /// <summary>The metrics.</summary>
        public TextMetrics Metrics { get; }
    }
}
