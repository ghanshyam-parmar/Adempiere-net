using System.Drawing;
using Compiere.Drawing;
using Compiere.Plaf;

namespace Compiere.Widgets;

/// <summary>
/// State and painting of a Java tab strip (the <c>CTabbedPane</c> tab headers), shared by the WinForms and Avalonia clients.
/// </summary>
/// <remarks>
/// <para>
/// The tab strip is one of the ported widgets both clients draw themselves: Java's <c>CompiereTabbedPaneUI.paintTabArea</c>/<c>paintTab</c>.
/// The state (titles, selected index, font, tab height) and the layout/paint helpers live here so the Avalonia tab control and the
/// WinForms owner-drawn <c>CTabbedPane</c> compute the same rectangles and draw the same pixels.
/// </para>
/// <para>
/// <see cref="Paint"/> paints the whole strip (Avalonia), <see cref="PaintItem"/> one tab at a time (WinForms' <c>DrawItem</c>), and
/// <see cref="Layout"/> returns the rectangles so callers can hit-test exactly what was painted.
/// </para>
/// </remarks>
public sealed class CTabStripState
{
    /// <summary>The tab titles.</summary>
    public IList<string> Titles { get; } = new List<string>();

    /// <summary>The selected tab index (Java <c>getSelectedIndex</c>).</summary>
    public int SelectedIndex { get; set; }

    /// <summary>The tab font (Java <c>TabbedPane.font</c>).</summary>
    public CFont Font { get; set; } = new(CFont.Dialog, 12, CFontStyle.Regular);

    /// <summary>The tab height in pixels (the measured Java strip height).</summary>
    public int TabHeight { get; set; } = 38;

    /// <summary>Computes the tab rectangles exactly as the shared strip painter lays them out.</summary>
    /// <param name="painter">the painting surface (used for the font metrics).</param>
    /// <param name="area">the tab-area rectangle.</param>
    /// <returns>one rectangle per tab.</returns>
    public Rectangle[] Layout(IPainter painter, Rectangle area)
    {
        ArgumentNullException.ThrowIfNull(painter);
        var bounds = new Rectangle[Titles.Count];
        var x = area.X + 4;
        for (var index = 0; index < Titles.Count; index++)
        {
            var measured = painter.MeasureText(Titles[index], Font);
            var width = Math.Max(60, measured.Width + 24);
            bounds[index] = new Rectangle(x, area.Y + 4, width, TabHeight - 6);
            x += width;
        }

        return bounds;
    }

    /// <summary>Paints the whole tab strip (Java <c>paintTabArea</c>).</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="area">the tab-area rectangle.</param>
    /// <returns>the tab rectangles.</returns>
    public Rectangle[] Paint(IPainter painter, Rectangle area)
    {
        ArgumentNullException.ThrowIfNull(painter);
        var titles = new string[Titles.Count];
        for (var index = 0; index < Titles.Count; index++)
        {
            titles[index] = Titles[index];
        }

        _ = CompiereWidgetPainter.PaintTabStrip(painter, area, titles, SelectedIndex, Font, TabHeight);
        return Layout(painter, area);
    }

    /// <summary>Paints one tab (Java <c>paintTab</c>), as the owner-drawn WinForms tab strip does per <c>DrawItem</c>.</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="tabBounds">the tab rectangle.</param>
    /// <param name="index">the tab index.</param>
    public void PaintItem(IPainter painter, Rectangle tabBounds, int index)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (index < 0 || index >= Titles.Count)
        {
            return;
        }

        CompiereWidgetPainter.PaintTabItem(painter, tabBounds, Titles[index], Font, index == SelectedIndex);
    }

    /// <summary>Returns the tab index at a point, or -1 (Java's tab hit test).</summary>
    /// <param name="painter">the painting surface (used for the font metrics).</param>
    /// <param name="area">the tab-area rectangle.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <returns>the tab index, or -1.</returns>
    public int HitTest(IPainter painter, Rectangle area, int x, int y)
    {
        var bounds = Layout(painter, area);
        for (var index = 0; index < bounds.Length; index++)
        {
            if (bounds[index].Contains(new Point(x, y)))
            {
                return index;
            }
        }

        return -1;
    }
}
