namespace Compiere.Plaf;

/// <summary>
/// Tool-bar UI: makes the tool bar non-opaque. Port of <c>org.compiere.plaf.CompiereToolBarUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalToolBarUI</c> and overrides <c>installUI</c> only, to clear the tool bar's opaque flag. Its class
/// comment records a Swing repaint defect (a tool bar repainted through <c>SwingUtilities.updateTreeView</c> shows larger
/// buttons) and notes that the painting itself is Metal's. WinForms tool strips paint themselves and the look-and-feel
/// installs no delegates (see <see cref="CompiereLookAndFeel"/>), so the port keeps the class with the one contribution Java
/// made, expressed on the control.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalToolBarUI</c>/<c>BasicToolBarUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives
/// from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JToolBar</c> → <see cref="ToolStrip"/>.</item>
/// <item><c>createUI</c> returns a new instance in Java (this UI is not shared); the port returns this class because there is
/// no <c>ComponentUI</c> type to return.</item>
/// <item><c>installUI</c>: Java calls the base install (the tool bar's defaults, listeners and border) and sets <c>opaque</c> to
/// <see langword="false"/>; the port represents that flag as a transparent <see cref="Control.BackColor"/>.</item>
/// <item>Java's repaint-defect comment is about the Metal painting, which WinForms does not perform; nothing is ported from it
/// because it describes no code.</item>
/// </list>
/// </remarks>
public class CompiereToolBarUI
{
    /// <summary>Creates the tool-bar UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereToolBarUI CreateUI(Control c) => new();

    /// <summary>
    /// Installs the tool bar (Java <c>installUI(JComponent)</c>): the tool bar is made non-opaque.
    /// </summary>
    /// <param name="c">the tool bar being installed.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) — a WinForms ToolStrip owns its items and painting (no delegate counterpart).
        //	Java: c.setOpaque(false).
        c.BackColor = Color.Transparent;
    }
}
