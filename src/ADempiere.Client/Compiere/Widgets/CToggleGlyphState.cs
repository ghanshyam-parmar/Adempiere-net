using System.Drawing;
using Compiere.Drawing;
using Compiere.Plaf;

namespace Compiere.Widgets;

/// <summary>
/// State and painting of a Java check box / radio button glyph, shared by the WinForms and Avalonia clients.
/// </summary>
/// <remarks>
/// Java's <c>CCheckBox</c>/<c>CRadioButton</c> paint their glyphs through <c>MetalCheckBoxIcon</c>/<c>MetalRadioButtonIcon</c>. The glyph
/// state (checked/selected, enabled, radio vs check) and the paint call are shared here; each toolkit's control keeps its own input
/// and text layout.
/// </remarks>
public sealed class CToggleGlyphState
{
    /// <summary>Whether this is a radio glyph rather than a check glyph.</summary>
    public bool IsRadio { get; set; }

    /// <summary>Whether the box/radio is checked/selected (Java <c>ButtonModel.isSelected</c>).</summary>
    public bool IsSelected { get; set; }

    /// <summary>Whether the control is enabled (Java <c>setEnabled</c>).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The glyph size in pixels (Java Metal's icon size, <see cref="CompiereWidgetPainter.ToggleGlyphSize"/>).</summary>
    public int GlyphSize { get; set; } = CompiereWidgetPainter.ToggleGlyphSize;

    /// <summary>Paints the glyph at the top-left of the given rectangle.</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="origin">the glyph origin rectangle (its top-left corner is used).</param>
    public void Paint(IPainter painter, Rectangle origin)
    {
        ArgumentNullException.ThrowIfNull(painter);
        var glyph = new Rectangle(origin.X, origin.Y, GlyphSize, GlyphSize);
        if (IsRadio)
        {
            CompiereWidgetPainter.PaintRadioGlyph(painter, glyph, IsSelected, Enabled);
        }
        else
        {
            CompiereWidgetPainter.PaintCheckBoxGlyph(painter, glyph, IsSelected, Enabled);
        }
    }
}
