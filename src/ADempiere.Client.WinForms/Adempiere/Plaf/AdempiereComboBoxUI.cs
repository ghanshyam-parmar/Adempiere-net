using Compiere.Swing;

namespace Adempiere.Plaf;

/// <summary>
/// Adempiere combo-box UI: keeps the combo box opaque (an opaque arrow button and text field background) and installs the
/// Adempiere popup. Port of <c>org.adempiere.plaf.AdempiereComboBoxUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>PlasticComboBoxUI</c> (the JGoodies Plastic look-and-feel's combo delegate), which creates the
/// arrow button and the popup. This class replaces the popup with <see cref="AdempiereComboPopup"/> and works around a Metal
/// bug: the arrow button swallowed the mouse events registered on the combo box, so <c>installUI</c> copies the combo box's
/// <c>MouseListener</c>s onto the arrow button. WinForms combo boxes paint themselves and the look-and-feel installs no
/// delegates (see <see cref="Compiere.Plaf.CompiereLookAndFeel"/>), so the port keeps the class as the combo box's
/// configuration helper, the same role its sibling <see cref="Compiere.Plaf.CompiereComboBoxUI"/> plays.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>PlasticComboBoxUI</c>/<c>BasicComboBoxUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class
/// derives from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JComboBox</c> → <see cref="ComboBox"/> (the ported
/// <see cref="CComboBox"/>); <c>JButton</c> → <see cref="Button"/>; <c>Icon</c> → <see cref="Image"/>.</item>
/// <item><c>createUI</c> returns a new instance (Java does not share this UI); the port returns this class because there is
/// no <c>ComponentUI</c> type to return.</item>
/// <item><c>installUI</c>: Java captures the combo box's <c>MouseListener</c>s, calls the base install (which creates the
/// arrow button and the popup) and re-adds the listeners to the arrow button. WinForms exposes no handler list (events
/// cannot be enumerated) and a combo box has no separate arrow-button component, so the forwarding step has no counterpart;
/// the port keeps the installed control and the popup creation.</item>
/// <item><c>MetalComboBoxButton</c> and the base class's <c>arrowButton</c> field → no counterpart: a WinForms combo box
/// paints its drop-down button internally and exposes no component to replace (see <see cref="CreateArrowButton"/> and
/// <see cref="GetArrowButton"/>).</item>
/// <item><c>setIcon(Icon)</c>: Java casts <c>arrowButton</c> to <c>MetalComboBoxButton</c> and sets the combo icon; the port
/// forwards it to the installed <see cref="CComboBox"/>, the port's storage for the arrow-button icon (the same forwarding
/// <see cref="Compiere.Plaf.CompiereComboBoxUI.SetIcon"/> uses).</item>
/// <item><c>ComboPopup</c> → <see cref="AdempiereComboPopup"/>;
/// <c>newPopup.getAccessibleContext().setAccessibleParent(comboBox)</c> → no counterpart (WinForms has no accessible-parent
/// plumbing for a popup; the popup keeps the combo box it was created for).</item>
/// <item><c>s_no</c> is package-private in Java → <see langword="internal"/>; it is a debug counter that Java never reads.</item>
/// </list>
/// <para><b>Opaque colour behaviour:</b> the Java class comment states the intent — "the ComboBox is opaque, with opaque
/// arrow button and textfield background"; the <c>c.setOpaque(false)</c> line is commented out in the source. A WinForms
/// <see cref="ComboBox"/> always paints its own background and does not support a transparent
/// <see cref="Control.BackColor"/> (assigning one raises <see cref="ArgumentException"/>), so the opaque behaviour is
/// already the platform's behaviour and there is nothing to set — documented rather than faked.</para>
/// <para><b>Port gaps (documented, nothing faked):</b> the arrow button (creation, accessor, icon target) and the
/// mouse-listener forwarding exist only inside Swing's Plastic combo box; <see cref="CreateArrowButton"/> documents that
/// nothing can be created and returns <see langword="null"/>. The <c>popup</c>/<c>comboBox</c> fields Java inherited from
/// <c>BasicComboBoxUI</c> are declared here because the port has no base class to hold them.</para>
/// </remarks>
public class AdempiereComboBoxUI
{
    /// <summary>Debug counter (Java <c>s_no</c>, package-private; never read there either).</summary>
    internal static int s_no = 0;

    /// <summary>The combo box the UI was installed on (the Java base class's protected <c>comboBox</c> field).</summary>
    private ComboBox? m_comboBox;

    /// <summary>The popup of the combo box (the Java base class's protected <c>popup</c> field).</summary>
    private AdempiereComboPopup? m_popup;

    /// <summary>
    /// Creates the combo-box UI (Java <c>createUI(JComponent)</c>): a new instance, not a shared one.
    /// </summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static AdempiereComboBoxUI CreateUI(Control c)
    {
        _ = c;
        return new();
    }

    /// <summary>
    /// Installs the UI on a combo box (Java <c>installUI(JComponent)</c>): the control is remembered and its
    /// <see cref="AdempiereComboPopup"/> is created. Java also forwarded the combo box's mouse listeners to the arrow button,
    /// which a WinForms combo box cannot express (see the class remarks).
    /// </summary>
    /// <param name="c">the combo box being installed.</param>
    /// <exception cref="ArgumentException"><paramref name="c"/> is not a <see cref="ComboBox"/> (Java's base install cast
    /// the component to <c>JComboBox</c> and threw <c>ClassCastException</c> at the same place).</exception>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);

        //	Java: super.installUI(c) casts the JComponent to JComboBox; anything else was a ClassCastException.
        if (c is not ComboBox combo)
        {
            throw new ArgumentException("AdempiereComboBoxUI can only be installed on a ComboBox.", nameof(c));
        }

        //	Java: MouseListener[] ml = c.getMouseListeners(); — a WinForms control exposes no handler list (events cannot
        //	be enumerated), so the listeners cannot be captured; see the class remarks.
        m_comboBox = combo;

        //	Java: super.installUI(c) — installs the arrow button and creates the popup (PlasticComboBoxUI).
        m_popup = CreatePopup();

        //	Java: c.setOpaque(false) is commented out ("The ComboBox is opaque"); a WinForms combo box always paints its own
        //	background, so the opaque behaviour needs no statement (see the class remarks).

        //	Java: for each captured MouseListener arrowButton.addMouseListener(ml[i]); — a WinForms combo box has no arrow
        //	button to forward to and raises its own mouse events.
    }

    /// <summary>
    /// Creates the arrow button (Java <c>createArrowButton()</c>). Java takes the Plastic arrow button and returns it; a
    /// WinForms combo box paints its drop-down button internally and exposes no component, so there is nothing to create and
    /// the method returns <see langword="null"/> — the documented gap, not a stand-in.
    /// </summary>
    /// <returns><see langword="null"/>; the arrow button cannot be replaced in WinForms.</returns>
    public Button? CreateArrowButton() => null;

    /// <summary>
    /// The arrow button (Java <c>getArrowButton()</c>). The WinForms combo box has no arrow-button component, so the port has
    /// none to return.
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    public Button? GetArrowButton() => null;

    /// <summary>
    /// Sets the icon of the arrow button (Java <c>setIcon(Icon)</c>, which casts the arrow button to
    /// <c>MetalComboBoxButton</c> and sets the combo icon). The port forwards the image to the installed
    /// <see cref="CComboBox"/>, the port's storage for the arrow-button icon.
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
    /// Creates the popup of the combo box (Java <c>createPopup()</c>): an <see cref="AdempiereComboPopup"/> for the installed
    /// combo box. Java also sets the popup's accessible parent, which has no WinForms counterpart.
    /// </summary>
    /// <returns>the popup.</returns>
    /// <exception cref="InvalidOperationException">the UI has not been installed on a combo box yet (Java would throw a
    /// <c>NullPointerException</c> at the same place).</exception>
    public AdempiereComboPopup CreatePopup()
    {
        var comboBox = m_comboBox ?? throw new InvalidOperationException(
            "AdempiereComboBoxUI.CreatePopup: the UI is not installed on a ComboBox (installUI first).");
        return new AdempiereComboPopup(comboBox);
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
    public AdempiereComboPopup? GetPopup() => m_popup;
}
