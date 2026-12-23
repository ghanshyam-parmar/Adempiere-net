using Compiere.Swing;

namespace Compiere.Plaf;

/// <summary>
/// Combo-box UI: makes the combo box non-opaque and installs the Compiere popup. Port of
/// <c>org.compiere.plaf.CompiereComboBoxUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalComboBoxUI</c>, which builds the combo box's arrow button and its popup, and this class
/// replaces the popup, makes the arrow button non-opaque and works around a Metal bug (the arrow button swallowed the mouse
/// events registered on the combo box). WinForms combo boxes paint themselves and the look-and-feel installs no delegates
/// (see <see cref="CompiereLookAndFeel"/>), so the port keeps the class as the combo box's configuration/painting helper:
/// the opaque flag, the popup object and the arrow-button icon are expressed on the control; the arrow button and the
/// mouse forwarding have no WinForms counterpart and are documented as such.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalComboBoxUI</c>/<c>BasicComboBoxUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class
/// derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JComboBox</c> → <see cref="ComboBox"/> (the ported
/// <see cref="CComboBox"/>); <c>Icon</c> → <see cref="Image"/>.</item>
/// <item><c>createUI</c> returns a new instance (Java does not share this UI); the port returns this class because there is
/// no <c>ComponentUI</c> type to return.</item>
/// <item><c>installUI</c>: Java copies the combo box's <c>MouseListener</c>s, calls the base install (which creates the arrow
/// button and the popup), clears the opaque flag and re-adds the listeners to the arrow button. WinForms exposes no handler
/// list (events cannot be enumerated) and the combo box has no separate arrow-button component, so the forwarding step has
/// no counterpart; the port keeps the opaque flag, the installed control and the popup creation.</item>
/// <item><c>setOpaque(false)</c> → no statement: a WinForms <see cref="ComboBox"/> paints its own edit field and does not
/// support a transparent <see cref="Control.BackColor"/> (assigning one raises <see cref="ArgumentException"/> because it does
/// not set <c>ControlStyles.SupportsTransparentBackColor</c>), so Swing's opaque flag cannot be expressed on the control; the
/// combo box keeps its own background (documented gap — the Java class comment calls the combo box opaque anyway).</item>
/// <item><c>MetalComboBoxButton</c> and the base class's <c>arrowButton</c> field → no counterpart: a WinForms combo box
/// paints its drop-down button internally and exposes no component to replace (see <see cref="CreateArrowButton"/> and
/// <see cref="GetArrowButton"/>).</item>
/// <item><c>setIcon(Icon)</c>: Java sets the icon on the Metal arrow button; the port forwards it to the installed
/// <see cref="CComboBox"/>, which stores the arrow-button icon for the same reason (a WinForms combo box has no
/// arrow-button icon to set).</item>
/// <item><c>BasicComboPopup</c>/<c>ComboPopup</c> → <see cref="CompiereComboPopup"/>; <c>getAccessibleContext().
/// setAccessibleParent(comboBox)</c> → no counterpart (WinForms has no accessible-parent plumbing for a popup; the popup
/// keeps the combo box it was created for).</item>
/// <item><c>s_no</c> is package-private in Java → <see langword="internal"/>; it is a debug counter that Java never
/// reads.</item>
/// </list>
/// <para><b>Port gaps (documented, nothing faked):</b> the arrow button (creation, accessor, icon target) and the
/// mouse-listener forwarding exist only inside Swing's Metal combo box; <see cref="CreateArrowButton"/> documents that
/// nothing can be created and returns <see langword="null"/> rather than inventing a WinForms plug-in point. The
/// <c>popup</c>/<c>comboBox</c> fields Java inherited from <c>BasicComboBoxUI</c> are declared here because the port has no
/// base class to hold them.</para>
/// </remarks>
public class CompiereComboBoxUI
{
    /// <summary>Creates the combo-box UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereComboBoxUI CreateUI(Control c) => new();

    /// <summary>Debug counter (Java <c>s_no</c>, package-private; never read there either).</summary>
    internal static int s_no = 0;

    /// <summary>The combo box the UI was installed on (the Java base class's protected <c>comboBox</c> field).</summary>
    private ComboBox? m_comboBox;

    /// <summary>The popup of the combo box (the Java base class's protected <c>popup</c> field).</summary>
    private CompiereComboPopup? m_popup;

    /// <summary>
    /// Installs the UI on a combo box (Java <c>installUI(JComponent)</c>): the control is remembered and its popup is
    /// created. Java also cleared the opaque flag, which a WinForms combo box cannot express (see the class remarks).
    /// </summary>
    /// <param name="c">the combo box being installed.</param>
    /// <exception cref="ArgumentException"><paramref name="c"/> is not a <see cref="ComboBox"/> (Java cast the component to
    /// <c>JComboBox</c> and threw <c>ClassCastException</c> at the same place).</exception>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) casts the JComponent to JComboBox; anything else was a ClassCastException.
        if (c is not ComboBox combo)
        {
            throw new ArgumentException("CompiereComboBoxUI can only be installed on a ComboBox.", nameof(c));
        }

        //	Java: MouseListener[] ml = c.getMouseListeners(); — a WinForms control exposes no handler list (events cannot
        //	be enumerated), so the listeners cannot be captured; see the class remarks.
        m_comboBox = combo;

        //	Java: super.installUI(c) — installs the arrow button and creates the popup (MetalComboBoxUI).
        m_popup = CreatePopup();

        //	Java: c.setOpaque(false).
        //	A WinForms ComboBox paints its own edit field and does not support a transparent background — assigning
        //	Color.Transparent raises ArgumentException for it (it does not set ControlStyles.SupportsTransparentBackColor) —
        //	so Swing's opaque flag cannot be expressed on the control and the port leaves the combo box's own background
        //	alone (documented gap). The java comment on the class ("The ComboBox is opaque") shows the flag was cosmetic.

        //	Java: for each captured MouseListener arrowButton.addMouseListener(ml[i]); — a WinForms combo box has no
        //	arrow button to forward to and raises its own mouse events.
    }

    /// <summary>
    /// Creates the arrow button (Java <c>createArrowButton()</c>). Java takes the Metal arrow button and clears its content
    /// area and opaque flags. A WinForms combo box paints its drop-down button internally and exposes no component, so there
    /// is nothing to create and the method returns <see langword="null"/> — the documented gap, not a stand-in.
    /// </summary>
    /// <returns><see langword="null"/>; the arrow button cannot be replaced in WinForms.</returns>
    public Button? CreateArrowButton() => null;

    /// <summary>
    /// The arrow button (Java <c>getArrowButton()</c>). The WinForms combo box has no arrow-button component, so the port
    /// has none to return.
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    public Button? GetArrowButton() => null;

    /// <summary>
    /// Sets the icon of the arrow button (Java <c>setIcon(Icon)</c>, which sets it on the Metal combo button). The port
    /// forwards the image to the installed <see cref="CComboBox"/>, the port's storage for the arrow-button icon.
    /// </summary>
    /// <param name="defaultIcon">the icon, or <see langword="null"/>.</param>
    public void SetIcon(Image? defaultIcon)
    {
        if (m_comboBox is CComboBox combo)
        {
            combo.SetIcon(defaultIcon);
        }
    }

    /// <summary>
    /// Creates the popup of the combo box (Java <c>createPopup()</c>): a <see cref="CompiereComboPopup"/> for the installed
    /// combo box. Java also sets the popup's accessible parent, which has no WinForms counterpart.
    /// </summary>
    /// <returns>the popup.</returns>
    /// <exception cref="InvalidOperationException">the UI has not been installed on a combo box yet (Java would throw a
    /// <c>NullPointerException</c> at the same place).</exception>
    public CompiereComboPopup CreatePopup()
    {
        var comboBox = m_comboBox ?? throw new InvalidOperationException(
            "CompiereComboBoxUI.CreatePopup: the UI is not installed on a ComboBox (installUI first).");
        return new CompiereComboPopup(comboBox);
    }

    /// <summary>
    /// The installed combo box, or <see langword="null"/> (port-only read accessor for the Java base class's protected
    /// <c>comboBox</c> field).
    /// </summary>
    /// <returns>the combo box.</returns>
    public ComboBox? GetComboBox() => m_comboBox;

    /// <summary>
    /// The popup created at install time, or <see langword="null"/> (port-only read accessor for the Java base class's
    /// protected <c>popup</c> field).
    /// </summary>
    /// <returns>the popup.</returns>
    public CompiereComboPopup? GetPopup() => m_popup;
}
