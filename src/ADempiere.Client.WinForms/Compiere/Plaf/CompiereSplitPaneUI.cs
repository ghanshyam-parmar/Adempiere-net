namespace Compiere.Plaf;

/// <summary>
/// Split-pane UI: the Compiere split pane without its default border, with the Compiere divider. Port of
/// <c>org.compiere.plaf.CompiereSplitPaneUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicSplitPaneUI</c>, creates a <see cref="CompiereSplitPaneDivider"/> instead of the basic one, and at
/// install time clears the pane's opaque flag and its border (<c>BasicBorders$SplitPaneBorder</c> paints a gray 1pt line on the
/// divider). WinForms has no split-pane UI: a <see cref="SplitContainer"/> splits its two panels and paints its splitter
/// natively — there is no divider component, no pane border object and no UI delegate to install (see
/// <see cref="CompiereLookAndFeel"/>), so the port keeps the class as the split pane's configuration helper: the opaque flag
/// where WinForms can express it and the divider factory that still produces the divider component.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicSplitPaneUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives from nothing.
/// <c>JComponent</c> → <see cref="Control"/>; <c>JSplitPane</c> → <see cref="SplitContainer"/>.</item>
/// <item><c>createUI</c> returns a new instance in Java; the port returns this class because there is no <c>ComponentUI</c>
/// type to return.</item>
/// <item><c>createDefaultDivider</c> is public in Java returning the JDK's <c>BasicSplitPaneDivider</c>. The ported divider is
/// package-private in Java (<see langword="internal"/> in C#), and C# refuses a less accessible return type on a public
/// member, so the factory is <see langword="internal"/> as well (documented deviation; the Java type it replaced is not
/// public either).</item>
/// <item><c>installUI</c>: Java calls the base install (which casts the component to <c>JSplitPane</c>), then
/// <c>c.setOpaque(false)</c> and <c>c.setBorder(null)</c>. The port applies the transparent background only on a
/// <see cref="Panel"/>, because WinForms rejects <see cref="Color.Transparent"/> on a control without transparent-background
/// support; a <see cref="SplitContainer"/> therefore keeps its own background and no border is touched (a WinForms control
/// paints no border unless the port's <c>BorderSupport</c> is attached, and the port attaches none — the effect
/// <c>setBorder(null)</c> achieved).</item>
/// <item>Java's class comment about the divider being painted dark gray while it moves describes <c>BasicSplitPaneDivider</c>'s
/// drag feedback, which a WinForms <see cref="SplitContainer"/> paints itself.</item>
/// </list>
/// </remarks>
public class CompiereSplitPaneUI
{
    /// <summary>Creates the split-pane UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.</summary>
    /// <param name="x">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereSplitPaneUI CreateUI(Control x) => new();

    /// <summary>
    /// Creates the default divider (Java <c>createDefaultDivider()</c>): the Compiere divider for this UI.
    /// </summary>
    /// <returns>the divider.</returns>
    internal CompiereSplitPaneDivider CreateDefaultDivider() => new(this);

    /// <summary>
    /// Installs the split pane (Java <c>installUI(JComponent)</c>): the pane is made non-opaque where the WinForms control
    /// supports it, and it keeps its (absent) border.
    /// </summary>
    /// <param name="c">the split pane being installed.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) — a WinForms SplitContainer owns its divider (no delegate counterpart).
        //	Java: c.setOpaque(false). A Panel accepts a transparent background; a SplitContainer (a ContainerControl) does not
        //	necessarily support one, and WinForms raises ArgumentException for Color.Transparent on such a control, so the
        //	statement is applied only where it can be expressed (documented gap otherwise).
        if (c is Panel)
        {
            c.BackColor = Color.Transparent;
        }

        //	Java: c.setBorder(null) — "BasicBorders$SplitPaneBorder paints gray border ...". A WinForms control paints no
        //	border unless BorderSupport is attached; the port attaches none, which is the same result.
    }
}
