using System.Drawing;
using Compiere.Drawing;
using Compiere.Plaf;

namespace Compiere.Grid;

/// <summary>One column of a ported grid: title, width and alignment.</summary>
/// <param name="Title">the header title.</param>
/// <param name="Width">the column width in pixels.</param>
/// <param name="Align">the text alignment inside the cell.</param>
public sealed record GridColumnDefinition(string Title, int Width, CTextAlign Align = CTextAlign.Left,
    bool Visible = true, bool IsBoolean = false, IReadOnlyList<string>? Choices = null, bool IsDate = false);

/// <summary>
/// Platform-independent painting of a ported table: header band, rows and cells, the Java way.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why:</b> the Java grid (<c>JTable</c>) is painted by the look-and-feel and its renderers
/// (<c>MetalBorders.TableHeaderBorder</c>, <c>VHeaderRenderer</c>, <c>VCellRenderer</c>): a raised 3D header band, white row
/// background with a light alternating fill, the theme selection colour, one-pixel column/row lines and the cell text. The WinForms
/// grids already paint through their ported renderers; this class gives the Avalonia grid (P3) the same pixels from one
/// implementation, against <see cref="IPainter"/>.
/// </para>
/// <para>
/// Colours come from <see cref="CompierePalette"/>: white row surface, <c>secondary3</c> zebra/header base, <c>secondary1</c> lines,
/// <c>primary2</c> selection and <c>black</c> text â€” the Java theme constants, not literals.
/// </para>
/// </remarks>
public static class GridPainter
{
    /// <summary>The header height in pixels (Metal's table header).</summary>
    public const int HeaderHeight = 23;

    /// <summary>The row height in pixels (GridController's <c>setRowHeight(getFont().getSize() + 8)</c> family).</summary>
    public const int RowHeight = 27;

    /// <summary>Paints the header band (raised 3D cells with the column titles).</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="area">the header band rectangle.</param>
    /// <param name="columns">the columns.</param>
    /// <param name="font">the header font.</param>
    /// <param name="sortColumn">the sorted column index, or -1.</param>
    public static void PaintHeader(IPainter painter, Rectangle area, IReadOnlyList<GridColumnDefinition> columns,
        CFont font, int sortColumn = -1)
    {
        ArgumentNullException.ThrowIfNull(painter);
        ArgumentNullException.ThrowIfNull(columns);
        if (area.Width <= 0 || area.Height <= 0 || columns.Count == 0)
        {
            return;
        }

        painter.FillRectangle(CompierePalette.Secondary3, area);
        var x = area.X;
        for (var index = 0; index < columns.Count; index++)
        {
            var column = columns[index];
            if (!column.Visible)
            {
                continue;	//	Hidden columns (the Java column control button) paint nothing.
            }

            var width = Math.Min(column.Width, area.Right - x);
            if (width <= 0)
            {
                break;
            }

            var cell = new Rectangle(x, area.Y, width, area.Height);
            CompiereEffects.Paint3Deffect(painter, cell, @out: true);
            painter.DrawRectangle(CompierePalette.Secondary1, cell);
            var textBounds = new Rectangle(cell.X + 4, cell.Y, Math.Max(0, cell.Width - 8), cell.Height);
            painter.DrawText(column.Title + (index == sortColumn ? " â–²" : string.Empty), font, CompierePalette.Black,
                textBounds, column.Align);
            x += width;
        }
    }

    /// <summary>Paints one row's cells (background, selection and text).</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="area">the row rectangle.</param>
    /// <param name="columns">the columns.</param>
    /// <param name="cells">the row's cell texts (missing/empty texts paint nothing).</param>
    /// <param name="font">the cell font.</param>
    /// <param name="rowIndex">the display row index (drives the zebra fill).</param>
    /// <param name="selected">whether this row is the selected one.</param>
    public static void PaintRow(IPainter painter, Rectangle area, IReadOnlyList<GridColumnDefinition> columns,
        IReadOnlyList<string?> cells, CFont font, int rowIndex, bool selected = false)
    {
        ArgumentNullException.ThrowIfNull(painter);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(cells);
        if (area.Width <= 0 || area.Height <= 0)
        {
            return;
        }

        var background = selected
            ? CompierePalette.Primary2
            : rowIndex % 2 == 0 ? CompierePalette.White : CompierePalette.Secondary4;
        painter.FillRectangle(background, area);

        var x = area.X;
        for (var index = 0; index < columns.Count && index < cells.Count; index++)
        {
            var column = columns[index];
            if (!column.Visible)
            {
                continue;
            }

            var width = Math.Min(column.Width, area.Right - x);
            if (width <= 0)
            {
                break;
            }

            var text = cells[index];
            if (column.IsBoolean)
            {
                //	Java JTable Boolean column: the check glyph centred in the cell instead of the Y/N text.
                var glyphSize = CompiereWidgetPainter.ToggleGlyphSize;
                var glyph = new Rectangle(x + Math.Max(2, (width - glyphSize) / 2),
                    area.Y + Math.Max(0, (area.Height - glyphSize) / 2), glyphSize, glyphSize);
                CompiereWidgetPainter.PaintCheckBoxGlyph(painter, glyph,
                    isChecked: string.Equals(text, "Y", StringComparison.OrdinalIgnoreCase), enabled: true);
            }
            else if (!string.IsNullOrEmpty(text))
            {
                painter.DrawText(text, font, selected ? CompierePalette.White : CompierePalette.Black,
                    new Rectangle(x + 3, area.Y, Math.Max(0, width - 6), area.Height), column.Align);
            }

            //	One-pixel column separator, as the Java table paints it between columns.
            painter.DrawLine(CompierePalette.Secondary2, new Point(x + width - 1, area.Y),
                new Point(x + width - 1, area.Bottom - 1));
            x += width;
        }
    }
}
