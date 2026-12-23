using Compiere.Swing;

namespace Compiere.Plaf;

/// <summary>
/// Scroll-pane UI: makes the scroll pane and its viewport non-opaque. Port of <c>org.compiere.plaf.CompiereScrollPaneUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalScrollPaneUI</c> and, at install time, clears the opaque flag of the scroll pane and of its
/// viewport (the second call works around Sun bug 138828, where the viewport's flag was reset after the constructor's
/// <c>updateUI</c>). WinForms scroll containers paint themselves and the look-and-feel installs no delegates (see
/// <see cref="CompiereLookAndFeel"/>), so the port keeps the class with the same two statements expressed on the control.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalScrollPaneUI</c>/<c>BasicScrollPaneUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class
/// derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JScrollPane</c> → <see cref="Compiere.Swing.CScrollPane"/>, whose
/// WinForms viewport <em>is</em> the pane (see its remarks), so <c>getViewport().setOpaque(false)</c> applies to the same
/// control as <c>setOpaque(false)</c> — there is no separate viewport component.</item>
/// <item><c>installUI</c> casts the component to <c>JScrollPane</c> through the base implementation; a component of another
/// type raises an <see cref="ArgumentException"/> here (Java raised <c>ClassCastException</c> at the same place).
/// <c>setOpaque(false)</c> → <see cref="CScrollPane.SetOpaque"/>(<see langword="false"/>), the port's transparent background
/// (a <see cref="Panel"/>, so WinForms accepts it).</item>
/// <item><c>createUI</c> returns a new instance in Java (this UI is not shared); the port returns this class because there is
/// no <c>ComponentUI</c> type to return.</item>
/// </list>
/// </remarks>
public class CompiereScrollPaneUI
{
    /// <summary>Creates the scroll-pane UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.</summary>
    /// <param name="x">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereScrollPaneUI CreateUI(Control x) => new();

    /// <summary>
    /// Installs the scroll pane (Java <c>installUI(JComponent)</c>): the pane and its viewport are made non-opaque.
    /// </summary>
    /// <param name="c">the scroll pane being installed.</param>
    /// <exception cref="ArgumentException"><paramref name="c"/> is not a <see cref="CScrollPane"/> (Java's base install cast
    /// it to <c>JScrollPane</c> and threw <c>ClassCastException</c>).</exception>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: BasicScrollPaneUI.installUI casts the component to JScrollPane; anything else was a ClassCastException.
        if (c is not CScrollPane scrollPane)
        {
            throw new ArgumentException("CompiereScrollPaneUI can only be installed on a CScrollPane.", nameof(c));
        }

        //	Java: super.installUI(c) — a WinForms scroll container owns its scrollbars (no delegate counterpart).
        //	Java: c.setOpaque(false).
        scrollPane.SetOpaque(false);

        //	Java: ((JScrollPane)c).getViewport().setOpaque(false) — "was ignored as set in constructor after updateUI -
        //	Sun bug: 138828". The WinForms viewport is the scroll pane itself (see CScrollPane), so the same control is
        //	cleared again here; the separate viewport Java addressed does not exist.
        scrollPane.GetViewport().BackColor = Color.Transparent;
    }
}
