using System.Drawing;
using Compiere.Drawing;
using Compiere.Plaf;

namespace Compiere.Print;

/// <summary>
/// Paints one report page through the shared <see cref="IPainter"/> surface: white sheet, theme frame, title, row/column summary,
/// placeholder table frame and page footer.
/// </summary>
/// <remarks>
/// The Avalonia preview/PDF print adaptor and the WinForms report printer all call this, so the printed page and the on-screen
/// preview are painted by the same code.
/// </remarks>
public static class ReportPagePainter
{
    /// <summary>Paints a report page into <paramref name="bounds"/>.</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the page rectangle.</param>
    /// <param name="title">the report title.</param>
    /// <param name="rows">the row count.</param>
    /// <param name="columns">the column count.</param>
    /// <param name="source">the source description, or <see langword="null"/>.</param>
    /// <param name="titleFont">the title font.</param>
    /// <param name="bodyFont">the body font.</param>
    /// <param name="pageNo">the page number shown in the footer (1-based).</param>
    /// <param name="pageCount">the total number of pages (1 for a single-page report).</param>
    public static void Paint(IPainter painter, Rectangle bounds, string title, int rows, int columns, string? source,
        CFont titleFont, CFont bodyFont, ReportTableData? data = null, int pageNo = 1, int pageCount = 1)
    {
        ArgumentNullException.ThrowIfNull(painter);
        painter.FillRectangle(CompierePalette.White, bounds);
        painter.DrawRectangle(CompierePalette.Secondary1, bounds);

        //	Title band and summary line, as the Java report header/footer show them.
        painter.DrawText(title, titleFont, CompierePalette.Black,
            new Rectangle(16, 12, Math.Max(0, bounds.Width - 32), 24), CTextAlign.Center);
        painter.DrawLine(CompierePalette.Secondary2, new Point(16, 40), new Point(bounds.Width - 16, 40));

        var summary = "Rows: " + rows + "   Columns: " + columns;
        painter.DrawText(summary, bodyFont, CompierePalette.Black,
            new Rectangle(16, 46, Math.Max(0, bounds.Width - 32), 22));
        if (!string.IsNullOrEmpty(source))
        {
            painter.DrawText("Source: " + source, bodyFont, CompierePalette.Black,
                new Rectangle(16, 68, Math.Max(0, bounds.Width - 32), 22));
        }

        //	The report body: real data rows when supplied (the Java report body), otherwise a placeholder table frame.
        var body = new Rectangle(16, 96, Math.Max(0, bounds.Width - 32), Math.Max(0, bounds.Height - 128));
        painter.DrawRectangle(CompierePalette.Secondary2, body);
        if (data is { Columns.Count: > 0 } && data.Rows.Count > 0)
        {
            DrawTable(painter, body, data, bodyFont);
        }
        else
        {
            var lineY = body.Y + 24;
            while (lineY < body.Bottom - 8)
            {
                painter.DrawLine(CompierePalette.Secondary2, new Point(body.X + 8, lineY),
                    new Point(body.Right - 8, lineY));
                lineY += 24;
            }
        }

        var footer = pageCount > 1 ? "Page " + pageNo + " of " + pageCount : "Page " + pageNo;
        painter.DrawText(footer, bodyFont, CompierePalette.Black,
            new Rectangle(16, bounds.Height - 28, Math.Max(0, bounds.Width - 32), 20), CTextAlign.Center);
    }

    /// <summary>
    /// Rows that fit on one page of the given size: the body frame starts at y=96, the header row occupies the first 20 px and the
    /// footer the last 28 px; data rows are 18 px high.
    /// </summary>
    /// <param name="bounds">the page rectangle.</param>
    /// <returns>the rows per page (never less than 1).</returns>
    public static int RowsPerPage(Rectangle bounds)
    {
        var bodyBottom = bounds.Height - 32 - 2;	//	body (height-128, from y=96) ends at height-32; keep 2 px inside the frame
        var dataTop = 96 + 2 + 18 + 2;	//	header row + separator
        return Math.Max(1, (bodyBottom - dataTop) / 18);
    }

    /// <summary>Paints the report table inside the body: header row then data rows in fixed-height rows, clipped to the frame.</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="body">the body rectangle.</param>
    /// <param name="data">the table data.</param>
    /// <param name="font">the cell font.</param>
    private static void DrawTable(IPainter painter, Rectangle body, ReportTableData data, CFont font)
    {
        const int rowHeight = 18;
        var columnWidths = ColumnWidths(body.Width - 8, data);
        var y = body.Y + 2;
        var x = body.X + 4;
        for (var column = 0; column < data.Columns.Count; column++)
        {
            painter.DrawText(data.Columns[column], font, CompierePalette.Black,
                new Rectangle(x, y, Math.Max(0, columnWidths[column] - 2), rowHeight), CTextAlign.Left);
            x += columnWidths[column];
        }

        painter.DrawLine(CompierePalette.Secondary2, new Point(body.X + 2, y + rowHeight),
            new Point(body.Right - 2, y + rowHeight));
        y += rowHeight + 2;
        foreach (var row in data.Rows)
        {
            if (y + rowHeight > body.Bottom - 2)
            {
                break;
            }

            x = body.X + 4;
            for (var column = 0; column < data.Columns.Count; column++)
            {
                var text = column < row.Count ? row[column] ?? string.Empty : string.Empty;
                if (text.Length > 0)
                {
                    painter.DrawText(text, font, CompierePalette.Black,
                        new Rectangle(x, y, Math.Max(0, columnWidths[column] - 2), rowHeight), CTextAlign.Left);
                }

                x += columnWidths[column];
            }

            y += rowHeight;
        }

        //	Totals row for the numeric columns (Java's report function rows are format-defined; the page computes the sums from the
        //	displayed table so every report shows its totals).
        var totals = new Dictionary<int, decimal>();
        for (var column = 0; column < data.Columns.Count; column++)
        {
            var numeric = true;
            var any = false;
            var sum = 0m;
            foreach (var row in data.Rows)
            {
                var text = column < row.Count ? row[column] ?? string.Empty : string.Empty;
                if (text.Length == 0)
                {
                    continue;
                }

                if (!decimal.TryParse(text, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var value))
                {
                    numeric = false;
                    break;
                }

                any = true;
                sum += value;
            }

            if (numeric && any)
            {
                totals[column] = sum;
            }
        }

        if (totals.Count == 0 || y + rowHeight > body.Bottom - 2)
        {
            return;
        }

        painter.DrawLine(CompierePalette.Secondary2, new Point(body.X + 2, y), new Point(body.Right - 2, y));
        x = body.X + 4;
        for (var column = 0; column < data.Columns.Count; column++)
        {
            if (totals.TryGetValue(column, out var total))
            {
                painter.DrawText(total.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), font,
                    CompierePalette.Black, new Rectangle(x, y + 2, Math.Max(0, columnWidths[column] - 2), rowHeight),
                    CTextAlign.Right);
            }
            else if (column == 0)
            {
                painter.DrawText("Total", font, CompierePalette.Black,
                    new Rectangle(x, y + 2, Math.Max(0, columnWidths[column] - 2), rowHeight), CTextAlign.Left);
            }

            x += columnWidths[column];
        }
    }

    /// <summary>
    /// Computes the column widths from the content: each column's weight is the longest text it shows (header or cells, clamped to
    /// 6..40 characters), scaled to the available width; every column keeps at least 24 px.
    /// </summary>
    /// <param name="available">the available table width.</param>
    /// <param name="data">the table.</param>
    /// <returns>one width per column.</returns>
    private static int[] ColumnWidths(int available, ReportTableData data)
    {
        var count = data.Columns.Count;
        var weights = new double[count];
        for (var column = 0; column < count; column++)
        {
            var longest = data.Columns[column].Length;
            foreach (var row in data.Rows)
            {
                if (column < row.Count)
                {
                    longest = Math.Max(longest, row[column]?.Length ?? 0);
                }
            }

            weights[column] = Math.Clamp(longest, 6, 40);
        }

        var total = 0.0;
        foreach (var weight in weights)
        {
            total += weight;
        }

        var widths = new int[count];
        var used = 0;
        for (var column = 0; column < count; column++)
        {
            widths[column] = total <= 0
                ? Math.Max(24, available / count)
                : Math.Max(24, (int)(available * weights[column] / total));
            used += widths[column];
        }

        //	Trim the last column if the minimum widths overflowed the available width.
        if (used > available && count > 0)
        {
            widths[count - 1] = Math.Max(0, widths[count - 1] - (used - available));
        }

        return widths;
    }
}

/// <summary>Report table data for the page: the column titles and the displayed rows.</summary>
/// <param name="Columns">the column titles.</param>
/// <param name="Rows">the row cells.</param>
public sealed record ReportTableData(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows);
