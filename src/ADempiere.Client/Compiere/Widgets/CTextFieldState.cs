using System.Drawing;
using Compiere.Drawing;
using Compiere.Plaf;

namespace Compiere.Widgets;

/// <summary>Field state used by the ported text field (Java <c>CTextField</c>'s background rules).</summary>
public enum CFieldState
{
    /// <summary>Normal editable field (theme <c>text</c> background).</summary>
    Normal,

    /// <summary>Mandatory field (theme <c>mandatory</c> background).</summary>
    Mandatory,

    /// <summary>Field in error (theme <c>error</c> background).</summary>
    Error,

    /// <summary>Read-only/inactive field (theme <c>inactive</c> background).</summary>
    Inactive,
}

/// <summary>
/// State and painting of a Java text field's chrome, shared by the WinForms and Avalonia clients.
/// </summary>
/// <remarks>
/// <para>
/// Java's <c>CTextField</c> is a <c>JTextField</c> painted by the look-and-feel: the field background depends on the field state
/// (<see cref="CFieldState"/>) and the border is the theme's one-pixel line. Both UI toolkits have their own editable control, so the
/// shared part is the state and the chrome painting: the Avalonia field uses <see cref="Background"/>/<see cref="Foreground"/>, the
/// WinForms field uses the same values in its <c>SetBackground</c>.
/// </para>
/// <para>
/// The editing internals (caret, selection, clipboard, IME) stay with each toolkit's control — the documented substitution for
/// inheriting <c>JTextField</c>.
/// </para>
/// </remarks>
public sealed class CTextFieldState
{
    /// <summary>The field state (Java <c>setBackground(boolean)</c> family).</summary>
    public CFieldState State { get; set; } = CFieldState.Normal;

    /// <summary>The text (Java <c>getText</c>).</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>The font (Java <c>setFont</c>).</summary>
    public CFont Font { get; set; } = new(CFont.Dialog, 12, CFontStyle.Regular);

    /// <summary>Whether the field is enabled (Java <c>setEnabled</c>).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The background the state selects (Java <c>getFieldBackground_*</c>).</summary>
    public Color Background => State switch
    {
        CFieldState.Mandatory => CompierePalette.Mandatory,
        CFieldState.Error => CompierePalette.Error,
        CFieldState.Inactive => CompierePalette.Inactive,
        _ => CompierePalette.White,
    };

    /// <summary>The text colour (theme <c>textText</c>).</summary>
    public Color Foreground => CompierePalette.Black;

    /// <summary>Paints the field chrome and its text (Java's field paint: background, border, text).</summary>
    /// <param name="painter">the painting surface.</param>
    /// <param name="bounds">the field rectangle.</param>
    public void Paint(IPainter painter, Rectangle bounds)
    {
        ArgumentNullException.ThrowIfNull(painter);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        painter.FillRectangle(Background, bounds);
        painter.DrawRectangle(CompierePalette.Secondary1, bounds);
        if (Text.Length > 0)
        {
            painter.DrawText(Text, Font, Foreground,
                new Rectangle(bounds.X + 4, bounds.Y, Math.Max(0, bounds.Width - 8), bounds.Height), CTextAlign.Left,
                Enabled);
        }
    }
}
