using Compiere.Swing;

namespace Compiere.Plaf;

/// <summary>
/// Tool-tip UI: shows the accelerator of the component a tool tip describes. Port of
/// <c>org.compiere.plaf.CompiereToolTipUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalToolTipUI</c>. The base class formats the accelerator of a menu item and hides it when the
/// <c>ToolTip.hideAccelerator</c> UI default is set; this class remembers the tip component on every
/// <c>getPreferredSize</c>/<c>paint</c> call and, for a component that is not a tabbed pane or a menu item, looks for a
/// <c>WHEN_IN_FOCUSED_WINDOW</c> keystroke registered on it and shows the first one instead. WinForms tool tips are a
/// <see cref="ToolTip"/> provider that draws itself and the look-and-feel installs no delegates (see
/// <see cref="CompiereLookAndFeel"/>), so the port keeps the class as the <b>accelerator-string builder</b>: the described
/// item is remembered by the same two methods (and can be set directly, see <see cref="SetTipComponent"/>), and
/// <see cref="GetAcceleratorString"/> returns the text a caller appends to the tool-tip text.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalToolTipUI</c>/<c>BasicToolTipUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives
/// from nothing.</item>
/// <item><c>JToolTip</c> (the tool-tip component) → no counterpart: a WinForms tool tip is a provider, not a control, so the
/// Java field that held the <c>JToolTip</c> holds the <b>described item</b> instead, and <c>tip.getComponent()</c> is that
/// value. <c>getPreferredSize(JComponent)</c> → <see cref="GetPreferredSize"/>(<see cref="Control"/>), <c>Size</c>/
/// <c>Dimension</c> → <see cref="Size"/>; <c>paint(Graphics, JComponent)</c> → <see cref="Paint"/>, which records the tip
/// because the provider paints itself.</item>
/// <item><c>tip.getComponent()</c> may be any <c>JComponent</c>, and WinForms describes either a <see cref="Control"/> or a
/// <see cref="ToolStripItem"/> (a menu item is not a control in WinForms), so the remembered item is an
/// <see cref="object"/>; <see cref="SetTipComponent"/> is the port-only way to point the UI at a menu item.</item>
/// <item><c>JTabbedPane</c> → <see cref="TabControl"/>; <c>JMenuItem</c> → <see cref="ToolStripMenuItem"/>.</item>
/// <item><c>super.getAcceleratorString()</c> (the part <c>MetalToolTipUI</c> contributes) → the port derives it from the
/// described <see cref="ToolStripMenuItem.ShortcutKeys"/>, formatting modifiers, a dash and the key: the shape the Metal base
/// class shows for a menu item's accelerator.</item>
/// <item><c>isAcceleratorHidden()</c> → <see cref="UIManager.Get"/>("<c>ToolTip.hideAccelerator</c>"), the same UI default the
/// Metal base class reads (the port's <see cref="UIDefaults"/> holds it when a theme sets it).</item>
/// <item><c>KeyEvent.getKeyModifiersText(mod)</c> → <see cref="GetKeyModifiersText"/> (Ctrl/Alt/Shift, "+"-joined);
/// <c>KeyEvent.getKeyText(code)</c> → <see cref="GetKeyText"/> (the <see cref="Keys"/> name, which is the same text for
/// letters, Tab, function keys and arrows).</item>
/// <item><c>getRegisteredKeyStrokes()</c>/<c>getConditionForKeyStroke()</c> and the <c>WHEN_IN_FOCUSED_WINDOW</c> scan → no
/// counterpart: a WinForms control has no input map and exposes no registered keystrokes (its keys are handled by its own key
/// events or the form's <c>ProcessCmdKey</c>). The scan therefore finds nothing and the method returns the empty string, which
/// is what the Java loop returns when no binding qualifies.</item>
/// <item><c>sharedInstance</c> is package-private in Java → <see langword="internal"/> here.</item>
/// </list>
/// <para><b>Port gap (documented):</b> the Java scan of registered keystrokes cannot be reproduced (see above); menu-item
/// accelerators, which are the visible tool-tip accelerators in the client, are. Java's quirk of discarding the base string for
/// a non-menu component is kept.</para>
/// </remarks>
public class CompiereToolTipUI
{
    /// <summary>Creates (or returns the shared) tool-tip UI (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>the shared instance.</returns>
    public static CompiereToolTipUI CreateUI(Control c) => s_sharedInstance;

    /// <summary>The shared UI instance (Java <c>sharedInstance</c>, package-private).</summary>
    internal static CompiereToolTipUI s_sharedInstance = new();

    /// <summary>
    /// The described item (Java <c>tip</c> plus <c>tip.getComponent()</c>): a <see cref="Control"/> or a
    /// <see cref="ToolStripItem"/>, or <see langword="null"/>.
    /// </summary>
    private object? m_tip;

    /// <summary>
    /// Returns the preferred size of the described component (Java <c>getPreferredSize(JComponent)</c>): the tip component is
    /// remembered, then its size asked for. A WinForms tool tip measures its own text, so the described control's preferred
    /// size is the port's answer.
    /// </summary>
    /// <param name="c">the described control (Java <c>(JToolTip)c</c>).</param>
    /// <returns>the preferred size.</returns>
    public Size GetPreferredSize(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);
        m_tip = c;
        return c.GetPreferredSize(Size.Empty);
    }

    /// <summary>
    /// Paints the tool tip (Java <c>paint(Graphics, JComponent)</c>): the tip component is remembered; the painting itself is
    /// done by the WinForms <see cref="ToolTip"/> provider, so there is nothing to draw here.
    /// </summary>
    /// <param name="g">the graphics context (unused: the provider draws the tip).</param>
    /// <param name="c">the described control (Java <c>(JToolTip)c</c>).</param>
    public void Paint(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);
        m_tip = c;
    }

    /// <summary>
    /// Sets the item the tool tip describes (port-only: Java read it from <c>JToolTip.getComponent()</c>; a WinForms tool tip
    /// provider has no component reference, and a menu item is a <see cref="ToolStripItem"/>, not a
    /// <see cref="Control"/>).
    /// </summary>
    /// <param name="component">the described control or tool-strip item, or <see langword="null"/> to clear it.</param>
    public void SetTipComponent(object? component) => m_tip = component;

    /// <summary>
    /// Returns the accelerator string of the remembered tool tip (Java <c>getAcceleratorString()</c>): the described menu
    /// item's accelerator, unless the accelerator is hidden or the component is a tabbed pane or menu item; the registered
    /// keystroke scan of the Java override has no WinForms counterpart (see the class remarks).
    /// </summary>
    /// <returns>the accelerator text, or the empty string.</returns>
    public string GetAcceleratorString()
    {
        //	Java: String str = super.getAcceleratorString();
        var str = GetMenuItemAcceleratorString();

        //	Java: if (tip == null || isAcceleratorHidden()) return str;
        if (m_tip is null || IsAcceleratorHidden())
        {
            return str;
        }

        //	Java: JComponent comp = tip.getComponent(); if (comp == null || comp instanceof JTabbedPane ||
        //	comp instanceof JMenuItem) return str;
        var component = m_tip;
        if (component is TabControl or ToolStripMenuItem)
        {
            return str;
        }

        //	Java: scan comp.getRegisteredKeyStrokes() for the first WHEN_IN_FOCUSED_WINDOW stroke. A WinForms control exposes
        //	no registered keystrokes, so — as the Java loop does when nothing qualifies — the result is empty. Note that Java
        //	discards the base string on this path and returns only the scanned binding.
        return string.Empty;
    }

    /// <summary>
    /// The accelerator string the Metal base class contributes for a menu item (port reconstruction of
    /// <c>MetalToolTipUI.getAcceleratorString</c>): the modifier text, a dash and the key text of the item's accelerator.
    /// </summary>
    /// <returns>the text, or the empty string when there is no accelerator.</returns>
    private string GetMenuItemAcceleratorString()
    {
        if (m_tip is not ToolStripMenuItem item || IsAcceleratorHidden())
        {
            return string.Empty;
        }

        var keys = item.ShortcutKeys;
        if (keys == Keys.None)
        {
            return string.Empty;
        }

        var modifiers = keys & Keys.Modifiers;
        if (modifiers == Keys.None)
        {
            return string.Empty;
        }

        //	Java: if (prefix.length() > 1) — a single-character modifier text means "no modifier".
        var prefix = GetKeyModifiersText(modifiers);
        if (prefix.Length <= 1)
        {
            return string.Empty;
        }

        return prefix + "-" + GetKeyText(keys & Keys.KeyCode);
    }

    /// <summary>
    /// Whether the accelerator is hidden (Java <c>isAcceleratorHidden()</c>): the <c>ToolTip.hideAccelerator</c> UI default,
    /// as the Metal base class reads it (<c>UIManager.get(key) instanceof Boolean</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the accelerator must not be shown.</returns>
    private static bool IsAcceleratorHidden() => UIManager.Get("ToolTip.hideAccelerator") is bool hidden && hidden;

    /// <summary>
    /// Formats key modifiers the way <c>KeyEvent.getKeyModifiersText</c> does: the modifier names joined with <c>+</c>.
    /// </summary>
    /// <param name="modifiers">the modifier bits.</param>
    /// <returns>the text, or the empty string when no modifier is set.</returns>
    private static string GetKeyModifiersText(Keys modifiers)
    {
        var parts = new List<string>(3);
        if ((modifiers & Keys.Control) != Keys.None)
        {
            parts.Add("Ctrl");
        }

        if ((modifiers & Keys.Alt) != Keys.None)
        {
            parts.Add("Alt");
        }

        if ((modifiers & Keys.Shift) != Keys.None)
        {
            parts.Add("Shift");
        }

        return string.Join("+", parts);
    }

    /// <summary>
    /// Formats a key the way <c>KeyEvent.getKeyText</c> does: the key's name (<c>S</c>, <c>Tab</c>, <c>F4</c>, …).
    /// </summary>
    /// <param name="keyCode">the key code, without modifiers.</param>
    /// <returns>the text.</returns>
    private static string GetKeyText(Keys keyCode) => keyCode.ToString();
}
