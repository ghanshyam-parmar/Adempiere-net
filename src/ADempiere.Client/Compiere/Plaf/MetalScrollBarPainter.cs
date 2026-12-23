using System.Drawing;
using Compiere.Drawing;

namespace Compiere.Plaf;

/// <summary>
/// Geometry of a Java (Metal <c>MetalScrollBarUI</c>) scroll bar: the two arrow buttons, the track and the thumb.
/// </summary>
/// <param name="UpButton">the up/left arrow button rectangle.</param>
/// <param name="DownButton">the down/right arrow button rectangle.</param>
/// <param name="Track">the track rectangle between the buttons.</param>
/// <param name="Thumb">the thumb rectangle inside the track.</param>
public readonly record struct MetalScrollBarLayout(Rectangle UpButton, Rectangle DownButton, Rectangle Track,
    Rectangle Thumb);

/// <summary>
/// Platform-independent painting and geometry of a Java scroll bar (Metal <c>MetalScrollBarUI</c> look).
/// </summary>
/// <remarks>
/// <para>
/// <b>Why:</b> Java's scroll bars are painted by <c>MetalScrollBarUI</c>: control-coloured track, a 3D thumb carrying Metal's
/// raised bump dots, isosceles arrow buttons (grey when the bar is at that limit) and a dark outer border. The WinForms and
/// Avalonia clients both need that exact bar, so the geometry and the paint sequence live here against
/// <see cref="IPainter"/>; each UI hosts its own input handling (arrows page, thumb drag) around the shared painting.
/// </para>
/// <para>
/// <b>Colours</b> are the theme table values (<see cref="CompierePalette"/>): <c>secondary3</c> track, <c>secondary2</c>/
/// <c>secondary4</c> bumps, <c>secondary1</c> border and <c>black</c> arrows.
/// </para>
/// <para>
/// <b>Geometry:</b> the arrow buttons are 16 px squares (Java's button size for the Metal bar), the thumb is proportional to the
/// visible fraction (<c>largeChange / (maximum - minimum + largeChange)</c>) with a 24 px minimum, which is what Metal's
/// <c>getThumbBounds</c> computes.
/// </para>
/// </remarks>
public static class MetalScrollBarPainter
{
    /// <summary>The arrow-button size in pixels (Java Metal bar button size).</summary>
    public const int ButtonSize = 16;

    /// <summary>The minimum thumb length in pixels (Metal's minimum thumb).</summary>
    public const int MinimumThumbLength = 24;

    /// <summary>Computes the bar layout for a control size and range.</summary>
    /// <param name="bounds">the bar rectangle (control-relative).</param>
    /// <param name="value">the current value.</param>
    /// <param name="minimum">the minimum value.</param>
    /// <param name="maximum">the maximum value.</param>
    /// <param name="largeChange">the visible extent (page size).</param>
    /// <returns>the layout.</returns>
    public static MetalScrollBarLayout Layout(Rectangle bounds, int value, int minimum, int maximum, int largeChange)
    {
        var up = new Rectangle(bounds.X, bounds.Y, bounds.Width, ButtonSize);
        var down = new Rectangle(bounds.X, Math.Max(bounds.Y, bounds.Bottom - ButtonSize), bounds.Width, ButtonSize);
        var track = new Rectangle(bounds.X, bounds.Y + ButtonSize, bounds.Width,
            Math.Max(0, bounds.Height - (2 * ButtonSize)));

        var range = maximum - minimum;
        if (range <= 0 || track.Height <= 0)
        {
            return new MetalScrollBarLayout(up, down, track, Rectangle.Empty);
        }

        var visibleRatio = largeChange <= 0 ? 1.0 : Math.Min(1.0, largeChange / (double)(range + largeChange));
        var thumbLength = Math.Max(MinimumThumbLength, (int)(track.Height * visibleRatio));
        if (thumbLength > track.Height)
        {
            thumbLength = track.Height;
        }

        var travel = track.Height - thumbLength;
        var position = (int)((value - minimum) * (double)travel / range);
        var thumb = new Rectangle(track.X, track.Y + Math.Clamp(position, 0, travel), track.Width, thumbLength);
        return new MetalScrollBarLayout(up, down, track, thumb);
    }

    /// <summary>Paints the bar (Java <c>MetalScrollBarUI.paint</c>): track, thumb with bumps, arrows and border.</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="layout">the layout to paint.</param>
    /// <param name="atMinimum">whether the value is at the minimum (grey up arrow).</param>
    /// <param name="atMaximum">whether the value is at the maximum (grey down arrow).</param>
    public static void Paint(IPainter painter, MetalScrollBarLayout layout, bool atMinimum, bool atMaximum)
    {
        ArgumentNullException.ThrowIfNull(painter);

        //	Track (Java paints the whole bar background with the control colour first).
        painter.FillRectangle(CompierePalette.Secondary3, layout.Track);

        if (layout.Thumb.Height > 0)
        {
            CompiereEffects.Paint3Deffect(painter, layout.Thumb, @out: true);
            PaintBumps(painter, layout.Thumb);
        }

        PaintArrow(painter, layout.UpButton, up: true, enabled: !atMinimum);
        PaintArrow(painter, layout.DownButton, up: false, enabled: !atMaximum);

        //	Metal's one-pixel bar border.
        var border = new Rectangle(layout.Track.X, layout.UpButton.Y, layout.Track.Width,
            layout.DownButton.Bottom - layout.UpButton.Y);
        painter.DrawRectangle(CompierePalette.Secondary1, border);
    }

    private static void PaintBumps(IPainter painter, Rectangle thumb)
    {
        const int bump = 2;
        const int gap = 2;
        var columns = (thumb.Width - 6) / (bump + gap);
        if (columns < 1)
        {
            return;
        }

        var rows = Math.Min(6, Math.Max(1, (thumb.Height - 8) / (bump + gap)));
        var startX = thumb.Left + ((thumb.Width - (columns * (bump + gap) - gap)) / 2);
        var startY = thumb.Top + ((thumb.Height - (rows * (bump + gap) - gap)) / 2);
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var x = startX + (column * (bump + gap));
                var y = startY + (row * (bump + gap));
                painter.FillRectangle(CompierePalette.Secondary2, new Rectangle(x, y, bump, bump));
                painter.FillRectangle(CompierePalette.Secondary4, new Rectangle(x + 1, y + 1, 1, 1));
            }
        }
    }

    private static void PaintArrow(IPainter painter, Rectangle bounds, bool up, bool enabled)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        CompiereEffects.Paint3Deffect(painter, bounds, @out: true);
        var half = Math.Max(3, bounds.Width / 4);
        var centerX = bounds.Left + (bounds.Width / 2);
        var centerY = bounds.Top + (bounds.Height / 2);
        Point[] points = up
            ? [new Point(centerX, centerY - half), new Point(centerX - half, centerY + half), new Point(centerX + half, centerY + half)]
            : [new Point(centerX, centerY + half), new Point(centerX - half, centerY - half), new Point(centerX + half, centerY - half)];
        painter.FillPolygon(enabled ? CompierePalette.Black : CompierePalette.Secondary1, points);
    }
}
