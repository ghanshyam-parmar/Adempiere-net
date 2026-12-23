using System.Drawing;
using Compiere.Drawing;

namespace Compiere.Plaf;

/// <summary>
/// Platform-independent painting of the ported Swing widgets: label, push/toggle button and tab strip.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why:</b> the Java look-and-feel paints every widget from <c>ComponentUI.paint</c>. The port keeps those painters, but each
/// UI back end (WinForms today, Avalonia from P1) would otherwise duplicate the same draw sequence. The sequence only needs the
/// <see cref="IPainter"/> primitives, so it lives here once and both clients call it: the WinForms <c>CButton</c>/<c>CToggleButton</c>
/// and the Avalonia <c>CAvaloniaButton</c>/<c>CAvaloniaLabel</c>/<c>CTabbedPaneControl</c> share this code.
/// </para>
/// <para>
/// <b>Fidelity:</b> the sequences follow the Java order. Button: background fill, <c>CompiereUtils.paint3Deffect</c> (in while
/// pressed), border, centred text, and BasicButtonUI's focus rectangle. Label: text only (transparent background). Tab: tab-area
/// background, per-tab background (<c>paintTabBackground</c>: the 3D effect on the selected tab), border and centred title.
/// </para>
/// <para>
/// <b>Colours</b> come from <see cref="CompierePalette"/> (the Java theme constants), never from hard-coded literals at the call
/// site, so a theme change is a one-place edit.
/// </para>
/// </remarks>
public static class CompiereWidgetPainter
{
    /// <summary>The Swing <c>textIconGap</c> (BasicButtonUI).</summary>
    public const int TextIconGap = 4;

    /// <summary>Paints a label (Java <c>BasicLabelUI.paint</c>): the text with the given alignment, no background.</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the label rectangle.</param>
    /// <param name="text">the text.</param>
    /// <param name="font">the font.</param>
    /// <param name="foreground">the text colour.</param>
    /// <param name="align">the horizontal alignment.</param>
    /// <param name="enabled">whether the label is enabled.</param>
    public static void PaintLabel(IPainter painter, Rectangle bounds, string? text, CFont font, Color foreground,
        CTextAlign align = CTextAlign.Left, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (string.IsNullOrEmpty(text) || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        painter.DrawText(text, font, foreground, bounds, align, enabled);
    }

    /// <summary>
    /// Paints a push/toggle button (Java <c>CompiereButtonUI.update</c> + <c>MetalButtonUI.paint</c>): background, the Compiere
    /// 3D effect (in while pressed or selected), the theme border, the centred text and the focus rectangle.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the button rectangle.</param>
    /// <param name="text">the button text (may be empty for an icon-only button).</param>
    /// <param name="font">the font.</param>
    /// <param name="pressed">whether the button is held down.</param>
    /// <param name="selected">whether the toggle button is selected.</param>
    /// <param name="focused">whether the button has the focus.</param>
    /// <param name="enabled">whether the button is enabled.</param>
    public static void PaintButton(IPainter painter, Rectangle bounds, string? text, CFont font, bool pressed = false,
        bool selected = false, bool focused = false, bool enabled = true)
        => PaintButton(painter, bounds, text, font, null, pressed, selected, focused, enabled);

    /// <summary>
    /// Paints a push/toggle button with an optional icon before its text (Java <c>AbstractButton</c>'s
    /// <c>setIcon</c>/<c>setText</c> pair, laid out with BasicButtonUI's <c>textIconGap</c>).
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the button rectangle.</param>
    /// <param name="text">the button text (may be empty for an icon-only button).</param>
    /// <param name="font">the font.</param>
    /// <param name="icon">the icon, or <see langword="null"/>.</param>
    /// <param name="pressed">whether the button is held down.</param>
    /// <param name="selected">whether the toggle button is selected.</param>
    /// <param name="focused">whether the button has the focus.</param>
    /// <param name="enabled">whether the button is enabled.</param>
    public static void PaintButton(IPainter painter, Rectangle bounds, string? text, CFont font, CImage? icon,
        bool pressed = false, bool selected = false, bool focused = false, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        //	Java: update() fills the (opaque) background, then paint() draws the 3D bevel.
        painter.FillRectangle(CompierePalette.Secondary3, bounds);
        CompiereEffects.Paint3Deffect(painter, bounds, @out: !(pressed || selected));
        //	No hard border line: the pre-fold WinForms button (CompiereButtonUI) painted only the background and the bevel;
        //	the extra 1-px Secondary1 rectangle showed up as a dark horizontal line across the top of every button.

        //	Java BasicButtonUI.layout: icon then text, both centred, separated by the text/icon gap.
        var label = text ?? string.Empty;
        var textSize = label.Length == 0 ? Size.Empty : painter.MeasureText(label, font);
        var iconSize = icon?.Size ?? Size.Empty;
        var gap = textSize.Width > 0 && iconSize.Width > 0 ? TextIconGap : 0;
        var contentWidth = textSize.Width + iconSize.Width + gap;
        var x = bounds.X + Math.Max(0, (bounds.Width - contentWidth) / 2);

        if (icon is not null)
        {
            painter.DrawImage(icon, new Rectangle(x, bounds.Y + ((bounds.Height - iconSize.Height) / 2),
                iconSize.Width, iconSize.Height));
            x += iconSize.Width + gap;
        }

        if (textSize.Width > 0)
        {
            painter.DrawText(label, font, CompierePalette.Black,
                new Rectangle(x, bounds.Y, textSize.Width, bounds.Height), CTextAlign.Left, enabled);
        }

        if (focused)
        {
            //	Java BasicButtonUI.paintFocus: the dashed rectangle inset from the border.
            var focus = new Rectangle(bounds.X + 3, bounds.Y + 3, Math.Max(0, bounds.Width - 6),
                Math.Max(0, bounds.Height - 6));
            painter.DrawRectangle(CompierePalette.Black, focus);
        }

        _ = TextIconGap;
    }

    /// <summary>
    /// Paints a tab strip (Java <c>CompiereTabbedPaneUI.paintTabArea</c>/<c>paintTab</c>) and returns the tab rectangle it used.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="area">the tab-area rectangle (control-relative).</param>
    /// <param name="titles">the tab titles.</param>
    /// <param name="selectedIndex">the selected tab index.</param>
    /// <param name="font">the tab font.</param>
    /// <param name="tabHeight">the tab height in pixels.</param>
    /// <returns>the rectangle of the selected tab.</returns>
    public static Rectangle PaintTabStrip(IPainter painter, Rectangle area, IReadOnlyList<string> titles,
        int selectedIndex, CFont font, int tabHeight)
    {
        ArgumentNullException.ThrowIfNull(painter);
        ArgumentNullException.ThrowIfNull(titles);
        if (titles.Count == 0 || area.Width <= 0 || tabHeight <= 0)
        {
            return Rectangle.Empty;
        }

        //	Java: the tab-area background first, then the tabs, then the content border line.
        painter.FillRectangle(CompierePalette.Secondary3, area);

        var selected = Rectangle.Empty;
        var x = area.X + 4;
        for (var index = 0; index < titles.Count; index++)
        {
            var measured = painter.MeasureText(titles[index], font);
            var width = Math.Max(60, measured.Width + 24);
            var tabBounds = new Rectangle(x, area.Y + 4, width, tabHeight - 6);
            var isSelected = index == selectedIndex;
            PaintTabItem(painter, tabBounds, titles[index], font, isSelected);
            if (isSelected)
            {
                selected = tabBounds;
            }

            x += width;
        }

        painter.DrawLine(CompierePalette.Secondary1, new Point(area.X, area.Y + tabHeight - 1),
            new Point(area.Right, area.Y + tabHeight - 1));
        return selected;
    }

    /// <summary>
    /// Paints one tab (Java <c>paintTab</c>): background (the selected tab carries the "in" 3D effect, the others the flat body
    /// colour), the theme border and the centred title.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="tabBounds">the tab rectangle.</param>
    /// <param name="title">the tab title.</param>
    /// <param name="font">the tab font.</param>
    /// <param name="selected">whether the tab is selected.</param>
    public static void PaintTabItem(IPainter painter, Rectangle tabBounds, string? title, CFont font, bool selected)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (tabBounds.Width <= 0 || tabBounds.Height <= 0)
        {
            return;
        }

        if (selected)
        {
            CompiereEffects.Paint3Deffect(painter, tabBounds, @out: false);
        }
        else
        {
            painter.FillRectangle(CompierePalette.Secondary3, tabBounds);
        }

        painter.DrawRectangle(CompierePalette.Secondary1, tabBounds);
        if (!string.IsNullOrEmpty(title))
        {
            painter.DrawText(title, font, CompierePalette.Black, tabBounds, CTextAlign.Center);
        }
    }

    /// <summary>The size of the Java check-box/radio glyph in pixels (Metal's icon size).</summary>
    public const int ToggleGlyphSize = 13;

    /// <summary>
    /// Paints a check-box glyph (Java <c>MetalCheckBoxIcon</c>): the 3D box and the tick when checked.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="glyph">the glyph rectangle (13x13 in Java).</param>
    /// <param name="isChecked">whether the box is checked.</param>
    /// <param name="enabled">whether the control is enabled.</param>
    public static void PaintCheckBoxGlyph(IPainter painter, Rectangle glyph, bool isChecked, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (glyph.Width <= 0 || glyph.Height <= 0)
        {
            return;
        }

        //	Java: the box is a raised 3D rectangle over the control colour.
        painter.FillRectangle(CompierePalette.Secondary3, glyph);
        CompiereEffects.Paint3Deffect(painter, glyph, @out: true);
        painter.DrawRectangle(CompierePalette.Secondary1, glyph);

        if (!isChecked)
        {
            return;
        }

        //	The tick: two strokes, as MetalCheckBoxIcon draws it.
        var tickColor = enabled ? CompierePalette.Black : CompierePalette.Secondary1;
        var left = glyph.X + (glyph.Width / 4);
        var middle = glyph.X + (glyph.Width / 2);
        var right = glyph.Right - (glyph.Width / 4);
        var top = glyph.Y + (glyph.Height / 3);
        var bottom = glyph.Bottom - (glyph.Height / 4);
        painter.DrawLine(tickColor, new Point(left, glyph.Y + (glyph.Height / 2)), new Point(middle, bottom));
        painter.DrawLine(tickColor, new Point(middle, bottom), new Point(right, top));
    }

    /// <summary>
    /// Paints a radio-button glyph (Java <c>MetalRadioButtonIcon</c>): the 3D disc and the centre dot when selected.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="glyph">the glyph rectangle (13x13 in Java).</param>
    /// <param name="isSelected">whether the button is selected.</param>
    /// <param name="enabled">whether the control is enabled.</param>
    public static void PaintRadioGlyph(IPainter painter, Rectangle glyph, bool isSelected, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (glyph.Width <= 0 || glyph.Height <= 0)
        {
            return;
        }

        //	The Java icon paints a disc with a 3D rim; at 13 px the rim is four strokes over the effect-filled square.
        painter.FillRectangle(CompierePalette.Secondary3, glyph);
        CompiereEffects.Paint3Deffect(painter, glyph, @out: true);
        painter.DrawLine(CompierePalette.Secondary1, new Point(glyph.X + 2, glyph.Y + 2),
            new Point(glyph.Right - 3, glyph.Y + 2));
        painter.DrawLine(CompierePalette.Secondary1, new Point(glyph.X + 2, glyph.Bottom - 3),
            new Point(glyph.Right - 3, glyph.Bottom - 3));
        painter.DrawLine(CompierePalette.Secondary1, new Point(glyph.X + 2, glyph.Y + 2),
            new Point(glyph.X + 2, glyph.Bottom - 3));
        painter.DrawLine(CompierePalette.Secondary1, new Point(glyph.Right - 3, glyph.Y + 2),
            new Point(glyph.Right - 3, glyph.Bottom - 3));

        if (!isSelected)
        {
            return;
        }

        var dotColor = enabled ? CompierePalette.Black : CompierePalette.Secondary1;
        painter.FillRectangle(dotColor,
            new Rectangle(glyph.X + (glyph.Width / 2) - 2, glyph.Y + (glyph.Height / 2) - 2, 4, 4));
    }

    /// <summary>
    /// Paints a combo-box arrow button (Java <c>MetalComboBoxButton</c>): the raised 3D button with a downward triangle.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the button rectangle.</param>
    /// <param name="pressed">whether the pop-up is open or the button is held.</param>
    /// <param name="enabled">whether the combo box is enabled.</param>
    public static void PaintComboArrow(IPainter painter, Rectangle bounds, bool pressed = false, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        painter.FillRectangle(CompierePalette.Secondary3, bounds);
        CompiereEffects.Paint3Deffect(painter, bounds, @out: !pressed);
        painter.DrawRectangle(CompierePalette.Secondary1, bounds);

        var half = Math.Max(3, bounds.Width / 4);
        var centerX = bounds.Left + (bounds.Width / 2);
        var centerY = bounds.Top + (bounds.Height / 2);
        Point[] points =
        [
            new Point(centerX - half, centerY - (half / 2)),
            new Point(centerX + half, centerY - (half / 2)),
            new Point(centerX, centerY + (half / 2)),
        ];
        painter.FillPolygon(enabled ? CompierePalette.Black : CompierePalette.Secondary1, points);
    }

    /// <summary>
    /// Paints a menu bar (Java <c>JMenuBar</c> painted by <c>CompiereMenuBarUI</c>/Metal): the theme bar background and the menu
    /// titles with the menu font and the standard left/right padding.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the bar rectangle.</param>
    /// <param name="titles">the menu titles.</param>
    /// <param name="font">the menu font.</param>
    /// <param name="selectedIndex">the open menu index, or -1.</param>
    /// <returns>the rectangle of each menu title, in order.</returns>
    public static Rectangle[] PaintMenuBar(IPainter painter, Rectangle bounds, IReadOnlyList<string> titles, CFont font,
        int selectedIndex = -1)
    {
        ArgumentNullException.ThrowIfNull(painter);
        ArgumentNullException.ThrowIfNull(titles);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return [];
        }

        painter.FillRectangle(CompierePalette.Secondary3, bounds);
        painter.DrawLine(CompierePalette.Secondary2, new Point(bounds.X, bounds.Bottom - 1),
            new Point(bounds.Right, bounds.Bottom - 1));

        var rects = new Rectangle[titles.Count];
        var x = bounds.X + 4;
        for (var index = 0; index < titles.Count; index++)
        {
            var measured = painter.MeasureText(titles[index], font);
            var width = measured.Width + 20;	//	Java's menu item insets (10 px each side)
            var item = new Rectangle(x, bounds.Y, width, Math.Max(0, bounds.Height - 1));
            if (index == selectedIndex)
            {
                painter.FillRectangle(CompierePalette.Primary2, item);
            }

            painter.DrawText(titles[index], font, CompierePalette.Black, item, CTextAlign.Center);
            rects[index] = item;
            x += width;
        }

        return rects;
    }

    /// <summary>
    /// Paints a status bar (Java <c>StatusBar</c>): the theme bar with a top separator line and the status text.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the bar rectangle.</param>
    /// <param name="text">the status text.</param>
    /// <param name="font">the status font.</param>
    /// <param name="busy">whether the client is busy (Java shows "<c>...</c>").</param>
    public static void PaintStatusBar(IPainter painter, Rectangle bounds, string? text, CFont font, bool busy = false)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        painter.FillRectangle(CompierePalette.Secondary3, bounds);
        painter.DrawLine(CompierePalette.Secondary2, new Point(bounds.X, bounds.Y),
            new Point(bounds.Right, bounds.Y));
        var message = busy ? "..." : text ?? string.Empty;
        if (message.Length > 0)
        {
            painter.DrawText(message, font, CompierePalette.Black,
                new Rectangle(bounds.X + 4, bounds.Y, Math.Max(0, bounds.Width - 8), bounds.Height - 1));
        }
    }

    /// <summary>Height of one popup menu row (Java's menu item height with the theme font).</summary>
    public const int MenuItemHeight = 22;

    /// <summary>
    /// Paints a popup menu (Java <c>JPopupMenu</c> with <c>CompiereMenuUI</c>): the raised theme border, the item rows, the
    /// selected row highlight and the disabled text colour.
    /// </summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the popup rectangle.</param>
    /// <param name="items">the item texts (a <see langword="null"/> entry paints a separator).</param>
    /// <param name="font">the item font.</param>
    /// <param name="selectedIndex">the highlighted item index, or -1.</param>
    /// <param name="enabledItems">optional enabled flags per item; missing entries are enabled.</param>
    public static void PaintPopupMenu(IPainter painter, Rectangle bounds, IReadOnlyList<string?> items, CFont font,
        int selectedIndex = -1, IReadOnlyList<bool>? enabledItems = null)
    {
        ArgumentNullException.ThrowIfNull(painter);
        ArgumentNullException.ThrowIfNull(items);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        painter.FillRectangle(CompierePalette.Secondary3, bounds);
        painter.DrawRectangle(CompierePalette.Secondary1, bounds);
        CompiereEffects.Paint3Deffect(painter, bounds, @out: true);

        var y = bounds.Y + 2;
        for (var index = 0; index < items.Count && y < bounds.Bottom - 2; index++)
        {
            var item = items[index];
            if (item is null)
            {
                //	Separator: Java's JSeparator row.
                painter.DrawLine(CompierePalette.Secondary2, new Point(bounds.X + 4, y + 3),
                    new Point(bounds.Right - 4, y + 3));
                y += 6;
                continue;
            }

            var row = new Rectangle(bounds.X + 2, y, Math.Max(0, bounds.Width - 4), MenuItemHeight);
            if (index == selectedIndex)
            {
                painter.FillRectangle(CompierePalette.Primary2, row);
            }

            var enabled = enabledItems is null || index >= enabledItems.Count || enabledItems[index];
            painter.DrawText(item, font, enabled ? CompierePalette.Black : CompierePalette.Secondary1,
                new Rectangle(row.X + 8, row.Y, Math.Max(0, row.Width - 16), row.Height), CTextAlign.Left, enabled);
            y += MenuItemHeight;
        }
    }
}
