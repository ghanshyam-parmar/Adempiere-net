using System.Drawing;
using Compiere.Drawing;
using Compiere.Plaf;

namespace Compiere.Widgets;

/// <summary>
/// State and painting of a Java push/toggle button, shared by the WinForms and Avalonia clients.
/// </summary>
/// <remarks>
/// The Java <c>CButton</c> is a <c>JButton</c> painted by <c>CompiereButtonUI</c>; the two UI toolkits cannot share a control class, so they
/// share this state + paint type instead: text, optional icon, font, pressed/selected/focused/enabled and the shared paint sequence
/// (<see cref="CompiereWidgetPainter.PaintButton"/>). Both clients embed it and delegate their paint override here.
/// </remarks>
public sealed class CButtonState
{
    /// <summary>The text (Java <c>setText</c>).</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>The font (Java <c>setFont</c>).</summary>
    public CFont Font { get; set; } = new(CFont.Dialog, 12, CFontStyle.Regular);

    /// <summary>The icon painted before the text (Java <c>setIcon</c>), or <see langword="null"/>.</summary>
    public CImage? Icon { get; set; }

    /// <summary>Whether the button is held down (Java <c>ButtonModel.isPressed</c>).</summary>
    public bool Pressed { get; set; }

    /// <summary>Whether the toggle is selected (Java <c>ButtonModel.isSelected</c>).</summary>
    public bool Selected { get; set; }

    /// <summary>Whether the button has the focus (Java <c>isFocusOwner</c>).</summary>
    public bool Focused { get; set; }

    /// <summary>Whether the button is enabled (Java <c>setEnabled</c>).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Paints the button through the shared Compiere sequence.</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the button rectangle.</param>
    public void Paint(IPainter painter, Rectangle bounds)
        => CompiereWidgetPainter.PaintButton(painter, bounds, Text, Font, Icon, Pressed, Selected, Focused, Enabled);
}
