using Compiere.Plaf;
using Compiere.Swing;

namespace Adempiere.Plaf;

/// <summary>
/// Adempiere label UI: the <c>Ctrl+Shift+&lt;mnemonic&gt;</c> accelerator that focuses the component a label describes. Port
/// of <c>org.adempiere.plaf.AdempiereLabelUI</c> (the JDK 10 focus-traversal variant).
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalLabelUI</c> and installs, for a label with a displayed mnemonic and a <c>labelFor</c> target,
/// an action bound to <c>Shift+Ctrl+&lt;mnemonic&gt;</c> in the <c>WHEN_IN_FOCUSED_WINDOW</c> input map. The action focuses
/// the target — walking the focus traversal policy when the target is a focus cycle root — and falls back to focusing the
/// target itself. WinForms labels have no input map, no action map and no <c>labelFor</c> property (the port keeps the target
/// in <see cref="ClientProperties"/> through <see cref="CLabel.SetLabelFor"/>), so the port keeps the class, the action and
/// the complete focus algorithm, and documents the map installation it cannot perform; the visible half of the Java
/// behaviour — clicking the label focuses its target — is already in <see cref="CLabel"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalLabelUI</c>/<c>BasicLabelUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives
/// from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JLabel</c> → the ported <see cref="CLabel"/>.</item>
/// <item><c>getDisplayedMnemonic()</c> → <see cref="CLabel.GetSavedMnemonic"/> (the port's label stores the mnemonic
/// character; WinForms has no displayed-mnemonic keycode).</item>
/// <item><c>getLabelFor()</c> → <see cref="CLabel.GetLabelFor"/>.</item>
/// <item><c>ActionMap</c>/<c>InputMap</c>/<c>ComponentInputMapUIResource</c>/<c>KeyStroke</c>/
/// <c>SwingUtilities.replaceUIInputMap</c> → no counterpart; see <see cref="InstallKeyboardActions"/>. <c>ActionEvent</c>'s
/// source becomes the label argument of <see cref="PressAction.ActionPerformed"/>.</item>
/// <item><c>AbstractAction</c> → the nested <see cref="PressAction"/> class (the port's idiom for a Swing action, cf.
/// <c>CTabbedPane.CTAction</c> and <c>CDialog.DialogAction</c>); <c>getValue(NAME)</c> → <see cref="PressAction.ActionName"/>.
/// </item>
/// <item><c>Container.isFocusCycleRoot()</c> and <c>FocusTraversalPolicy</c> → no counterpart: WinForms focus traversal is
/// the flat tab order of a container. <c>policy.getDefaultComponent(container)</c> becomes
/// <see cref="Container.SelectNextControl"/> from the container (its first focusable child) and
/// <c>policy.getComponentAfter(rootAncestor, container)</c> becomes <see cref="Container.SelectNextControl"/> from the
/// container's parent; <c>SwingUtilities.isDescendingFrom(comp, container)</c> is implied because the selected control is a
/// child of the container. <c>requestFocus()</c> → <see cref="Control.Focus"/>; <c>isFocusable()</c> →
/// <see cref="Control.CanFocus"/>; <c>isEnabled()</c> → <see cref="Control.Enabled"/>.</item>
/// <item><c>adempiereLabelUI</c> is a protected static singleton in Java; the port keeps the same field, name and
/// accessibility.</item>
/// </list>
/// <para><b>Port gap (documented):</b> the Java method installs the accelerator through Swing maps; a WinForms control has
/// none, so <see cref="InstallKeyboardActions"/> keeps the Java guards and reads the same state but has nothing to install.
/// <see cref="Press"/> is the port's entry point for the same action: a form that handles <c>Ctrl+Shift+&lt;mnemonic&gt;</c>
/// in its own key handling can run it. Java's <c>super.installKeyboardActions(l)</c> is commented out in the Java source,
/// so there is no base call to reproduce either.</para>
/// </remarks>
public class AdempiereLabelUI
{
    /// <summary>The singleton label UI (Java <c>adempiereLabelUI</c>).</summary>
    protected static AdempiereLabelUI adempiereLabelUI = new();

    /// <summary>Creates (or returns the shared) label UI (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>the singleton.</returns>
    public static AdempiereLabelUI CreateUI(Control c) => adempiereLabelUI;

    /// <summary>
    /// Installs the keyboard actions of the label (Java <c>installKeyboardActions(JLabel)</c>): for a label that displays a
    /// mnemonic and describes a component, the press action is bound to <c>Ctrl+Shift+&lt;mnemonic&gt;</c>.
    /// </summary>
    /// <remarks>
    /// The Java guards are kept and read the same state; the action/input maps they feed have no WinForms counterpart (see
    /// the class remarks), so nothing is installed. Use <see cref="Press"/> where the accelerator is handled.
    /// </remarks>
    /// <param name="l">the label.</param>
    protected virtual void InstallKeyboardActions(CLabel l)
    {
        ArgumentNullException.ThrowIfNull(l);

        //	Java: int dka = l.getDisplayedMnemonic(); if (dka != 0) { Component lf = l.getLabelFor(); if (lf != null) { ... } }
        var displayedMnemonic = l.GetSavedMnemonic();
        if (displayedMnemonic == 0)
        {
            return;
        }

        var labelFor = l.GetLabelFor();
        if (labelFor is null)
        {
            return;
        }

        //	Java: actionMap.put(PRESS, ACTION_PRESS) and inputMap.put(Shift+Ctrl+dka, PRESS) on the
        //	WHEN_IN_FOCUSED_WINDOW input map (after clearing it). A WinForms control has neither map: the accelerator has to
        //	be handled by the form (see Press).
    }

    /// <summary>
    /// Runs the label's press action (port-only entry point replacing the Java key binding): the label's target component
    /// receives the focus.
    /// </summary>
    /// <param name="label">the label.</param>
    public void Press(CLabel label)
    {
        ArgumentNullException.ThrowIfNull(label);
        ACTION_PRESS.ActionPerformed(label);
    }

    /// <summary>Action name of the press action (Java <c>PRESS</c>).</summary>
    private const string PRESS = "press";

    /// <summary>The press action (Java <c>ACTION_PRESS</c>).</summary>
    private static readonly PressAction ACTION_PRESS = new();

    /// <summary>
    /// The press action (Java's private inner class <c>PressAction</c>, an <c>AbstractAction</c>): it focuses the component
    /// the label describes.
    /// </summary>
    private sealed class PressAction
    {
        /// <summary>Creates the action with its name (Java <c>super(PRESS)</c>).</summary>
        public PressAction()
        {
            ActionName = PRESS;
        }

        /// <summary>The action name (Java <c>getValue(NAME)</c>).</summary>
        public string ActionName { get; }

        /// <summary>
        /// Performs the action (Java <c>actionPerformed(ActionEvent)</c>): for the press command the label's target gets the
        /// focus.
        /// </summary>
        /// <param name="label">the label the action was triggered on (Java <c>e.getSource()</c>).</param>
        public void ActionPerformed(CLabel label)
        {
            ArgumentNullException.ThrowIfNull(label);

            if (string.Equals(ActionName, PRESS, StringComparison.Ordinal))
            {
                DoPress(label);
            }
        }

        /// <summary>
        /// Focuses the component the label describes (Java <c>doPress(JLabel)</c>).
        /// </summary>
        /// <remarks>
        /// Java's focus-cycle-root detection cannot be expressed in WinForms (there is no cycle root); the container branch
        /// therefore selects the container's first focusable child, then the next control after the container, and finally
        /// focuses the target itself — the same order of attempts as Java.
        /// </remarks>
        /// <param name="label">the label.</param>
        private static void DoPress(CLabel label)
        {
            var labelFor = label.GetLabelFor();
            if (labelFor is null || !labelFor.Enabled)
            {
                return;
            }

            //	Java: Component owner = label.getLabelFor();
            var owner = label.GetLabelFor();
            if (owner is null)
            {
                return;
            }

            if (owner is ScrollableControl container)
            {
                //	Java: if (owner instanceof Container && ((Container)owner).isFocusCycleRoot()) owner.requestFocus().
                //	WinForms has no focus cycle root; focusing the container means focusing its first focusable child, which
                //	SelectNextControl does when it starts from a null control.
                if (container.SelectNextControl(null, true, true, true, true))
                {
                    return;
                }

                //	Java: FocusTraversalPolicy.getComponentAfter(rootAncestor, container) — the next control after the
                //	container in its parent's tab order.
                if (container.Parent is ScrollableControl parent
                    && parent.SelectNextControl(container, true, true, true, true))
                {
                    return;
                }
            }

            //	Java: if (owner.isFocusable()) owner.requestFocus();
            if (owner.CanFocus)
            {
                owner.Focus();
            }
        }
    }
}
