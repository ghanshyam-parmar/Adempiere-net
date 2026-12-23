namespace Compiere.Plaf;

/// <summary>
/// Viewport UI: makes the viewport non-opaque. Port of <c>org.compiere.plaf.CompiereViewportUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicViewportUI</c> and only clears the viewport's opaque flag at install time (it works around the
/// flag being reset after the constructor's <c>updateUI</c>, Sun bug 4677611). WinForms scrollable containers paint themselves
/// and the look-and-feel installs no delegates (see <see cref="CompiereLookAndFeel"/>), so the port keeps the class with that
/// one contribution, expressed on the control.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicViewportUI</c>/<c>ViewportUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives
/// from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JViewport</c> → a scrollable container's client area (the ported
/// <see cref="Compiere.Swing.CScrollPane"/> is its own viewport, and it is a <see cref="Panel"/>).</item>
/// <item><c>createUI</c> created the shared instance lazily in Java; the port keeps the lazy singleton and returns this class
/// because there is no <c>ComponentUI</c> type to return.</item>
/// <item><c>setOpaque(false)</c> → a transparent <see cref="Control.BackColor"/>, the port's representation of Swing's opaque
/// flag; WinForms only accepts it on a control that supports transparent backgrounds (a <see cref="Panel"/> and its
/// subclasses, which is what a viewport is here). For any other control the flag cannot be expressed — assigning
/// <see cref="Color.Transparent"/> raises <see cref="ArgumentException"/> — so the background is left untouched there
/// (documented gap).</item>
/// </list>
/// </remarks>
public class CompiereViewportUI
{
    /// <summary>The shared UI instance (Java <c>viewportUI</c>; created on first use).</summary>
    private static CompiereViewportUI? s_viewportUI;

    /// <summary>Creates (or returns the shared) viewport UI (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>the shared instance.</returns>
    public static CompiereViewportUI CreateUI(Control c)
    {
        if (s_viewportUI is null)
        {
            s_viewportUI = new CompiereViewportUI();
        }

        return s_viewportUI;
    }

    /// <summary>
    /// Installs the viewport (Java <c>installUI(JComponent)</c>): the viewport is made non-opaque.
    /// </summary>
    /// <param name="c">the viewport being installed.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) — a WinForms scrollable control owns its client area (no delegate counterpart).
        //	Java: c.setOpaque(false) — "will be ignored as set in constructor after updateUI - Sun bug: 4677611". A Panel (the
        //	port's viewport) accepts a transparent background; another control type may reject it (see the class remarks).
        if (c is Panel)
        {
            c.BackColor = Color.Transparent;
        }
    }
}
