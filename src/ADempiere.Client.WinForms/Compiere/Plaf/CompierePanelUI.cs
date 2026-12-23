using Compiere.Swing;

namespace Compiere.Plaf;

/// <summary>
/// Panel UI: fills a panel with its Compiere background (or its flat background colour). Port of
/// <c>org.compiere.plaf.CompierePanelUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicPanelUI</c>: <c>installDefaults</c> installs the <c>Panel.*</c> colours/font, and
/// <c>update</c> paints the panel background — an <c>AdempiereColor</c> from the <c>BACKGROUND</c> client property when one
/// is set, otherwise the flat background colour. WinForms panels paint themselves and the look-and-feel installs no delegates
/// (see <see cref="CompiereLookAndFeel"/>), so the port keeps the class as the panel's <b>painting helper</b>: the same
/// colour resolution and the same geometry, run by the caller (for example from a <see cref="Control.Paint"/> handler with
/// <c>ui.Update(e.Graphics, panel)</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicPanelUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JPanel</c> → <see cref="Panel"/>; <c>JComponent.update</c>/
/// <c>paint</c> → <see cref="Update"/> (the base <c>paint</c> is empty in <c>BasicPanelUI</c>, so there is nothing to keep).</item>
/// <item><c>UIDefaults</c>/<c>UIManager</c> → the ported <see cref="Compiere.Swing.UIManager"/> and
/// <see cref="Compiere.Swing.UIDefaults"/>.</item>
/// <item><c>LookAndFeel.installColorsAndFont(p, "Panel.background", "Panel.foreground", "Panel.font")</c> (the body of the
/// Java super call) → the same three lookups on <see cref="UIManager"/>, applied only when the table has the key (the port's
/// look-and-feel publishes them). <c>LookAndFeel.installProperty(p, "opaque", TRUE)</c> → the background colour just
/// installed: Swing's opaque flag <em>is</em> the background in the port. <see cref="Compiere.Swing.CPanel"/> sets itself
/// transparent after construction, exactly as the Java constructor did after <c>updateUI</c>.</item>
/// <item><c>putClientProperty</c>/<c>getClientProperty</c> → <see cref="ClientProperties"/>; the key is
/// <see cref="CompiereLookAndFeel.BACKGROUND"/>.</item>
/// <item><c>updateIt</c> is package-private and static in Java → <see langword="internal"/> static here.</item>
/// <item>Java's commented-out block that would install a default background (<c>s_setDefault</c>/<c>s_default</c>) is not
/// ported: the two fields are not declared anywhere in the Java class either, so the block cannot compile and was disabled
/// on purpose. Nothing is invented in its place.</item>
/// </list>
/// </remarks>
public class CompierePanelUI
{
    /// <summary>Creates (or returns the shared) panel UI (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>the shared instance.</returns>
    public static CompierePanelUI CreateUI(Control c) => s_panelUI;

    /// <summary>The shared UI instance (Java <c>s_panelUI</c>).</summary>
    private static readonly CompierePanelUI s_panelUI = new();

    /// <summary>
    /// Installs the panel defaults (Java <c>installDefaults(JPanel)</c>): the <c>Panel.*</c> colours and font from the
    /// look-and-feel table, and — through the installed background — Swing's opaque flag.
    /// </summary>
    /// <param name="p">the panel.</param>
    protected virtual void InstallDefaults(Panel p)
    {
        ArgumentNullException.ThrowIfNull(p);

        //	Java: super.installDefaults(p) — LookAndFeel.installColorsAndFont(p, "Panel.background", "Panel.foreground",
        //	"Panel.font") then installProperty(p, "opaque", Boolean.TRUE).
        var background = UIManager.GetColor("Panel.background");
        if (background is not null)
        {
            p.BackColor = background.Value;
        }

        var foreground = UIManager.GetColor("Panel.foreground");
        if (foreground is not null)
        {
            p.ForeColor = foreground.Value;
        }

        var font = UIManager.GetFont("Panel.font");
        if (font is not null)
        {
            p.Font = font;
        }

        //	Java's commented-out block (s_setDefault/s_default) is not ported — see the class remarks.
    }

    /// <summary>
    /// Paints the panel (Java <c>update(Graphics, JComponent)</c>): the Compiere or flat background when the panel is opaque.
    /// </summary>
    /// <param name="g">the graphics context, translated to the control origin (a WinForms paint event provides this).</param>
    /// <param name="c">the panel being painted.</param>
    public void Update(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        if (IsOpaque(c))
        {
            UpdateIt(g, c);
        }

        //	Java: paint(g, c) — BasicPanelUI.paint is empty.
    }

    /// <summary>
    /// Paints the background from the panel's <see cref="CompiereLookAndFeel.BACKGROUND"/> client property, or the flat
    /// background colour when the property is absent or not a <see cref="CompiereColor"/> (Java <c>updateIt</c>,
    /// package-private).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="c">the panel.</param>
    internal static void UpdateIt(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        //	Get the CompiereColor.
        CompiereColor? background = null;
        try
        {
            background = ClientProperties.Get<CompiereColor>(c, CompiereLookAndFeel.BACKGROUND);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("CompierePanelUI - ClientProperty: " + exception.Message);
        }

        if (background is not null)
        {
            //	Paint the Compiere background.
            background.Paint(g, c);
        }
        else
        {
            //	Paint the flat background colour.
            using var brush = new SolidBrush(c.BackColor);
            g.FillRectangle(brush, 0, 0, c.Width, c.Height);
        }
    }

    /// <summary>
    /// Whether the control paints its own background (Java <c>JComponent.isOpaque()</c>): the port represents Swing's opaque
    /// flag as a non-transparent <see cref="Control.BackColor"/>.
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns><see langword="true"/> when the background is not transparent.</returns>
    private static bool IsOpaque(Control c) => c.BackColor != Color.Transparent;
}
