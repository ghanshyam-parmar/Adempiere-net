using System.Drawing;
using Compiere.Drawing;
using Compiere.Plaf;

namespace Compiere.Widgets;

/// <summary>
/// State and painting of a Java label, shared by the WinForms and Avalonia clients.
/// </summary>
/// <remarks>
/// <para>
/// The real Java <c>CLabel</c> is a <c>JLabel</c>; a WinForms/Avalonia label cannot inherit from it, so the port shares the part that
/// matters for parity: the widget's state (text, font, alignment, colours, enabled) and its paint entry point. Both UI controls embed
/// one of these and delegate <c>Render</c>/<c>OnPaint</c> to <see cref="Paint"/>, so a label paints identically on both clients.
/// </para>
/// <para>
/// This is the "shared widget class" the migration plan asks for: the state/painting is one type in <c>ADempiere.Client</c>, the UI
/// toolkits only host it (documented substitution for inheriting <c>JLabel</c>).
/// </para>
/// </remarks>
public sealed class CLabelState
{
    /// <summary>The text (Java <c>setText</c>).</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>The font (Java <c>setFont</c>).</summary>
    public CFont Font { get; set; } = new(CFont.Dialog, 12, CFontStyle.Regular);

    /// <summary>The foreground colour (Java <c>setForeground</c>).</summary>
    public Color Foreground { get; set; } = CompierePalette.Black;

    /// <summary>The horizontal alignment (Java <c>setHorizontalAlignment</c>).</summary>
    public CTextAlign Align { get; set; } = CTextAlign.Left;

    /// <summary>Whether the label is enabled (Java <c>setEnabled</c>).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Paints the label text (Java <c>BasicLabelUI.paint</c>): no background, theme text.</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the label rectangle.</param>
    public void Paint(IPainter painter, Rectangle bounds)
        => CompiereWidgetPainter.PaintLabel(painter, bounds, Text, Font, Foreground, Align, Enabled);
}
