using Compiere.Util;

namespace Compiere.Plaf;

/// <summary>
/// Text-area UI: keeps <c>Tab</c> as the focus-traversal key and binds <c>Ctrl+Tab</c> to inserting a tab, so a multi-line
/// text area can still be left with the keyboard. Port of <c>org.compiere.plaf.CompiereTextAreaUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicTextAreaUI</c>, builds a keymap on top of the base one (binding <c>Ctrl+Tab</c> to
/// <c>DefaultEditorKit.InsertTabAction</c>) and, when the editor's <c>editable</c> property changes, rewrites the focus
/// traversal keys so <c>Tab</c> moves the focus and <c>Ctrl+Tab</c> reaches the keymap. WinForms text boxes have no keymap and
/// no per-control traversal-key set (focus traversal is the container's tab order), so the port keeps the class's two
/// contributions in their WinForms form: the keymap becomes a key→action table with a dispatch method, and the traversal
/// update becomes the text box's <see cref="TextBoxBase.AcceptsTab"/> setting.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicTextAreaUI</c>/<c>BasicTextUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class derives
/// from nothing.</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>JTextComponent</c> → <see cref="TextBoxBase"/> (the port's text
/// <c>CTextArea</c> wraps a <see cref="TextBox"/>); <c>JTextArea</c> → a multi-line <see cref="TextBox"/>.</item>
/// <item><c>KeyStroke.getKeyStroke(VK_TAB, CTRL_MASK)</c> → <see cref="Keys.Control"/> | <see cref="Keys.Tab"/>; the keymap's
/// <c>addActionForKeyStroke</c> → the dictionary returned by <see cref="CreateKeymap"/>.</item>
/// <item><c>DefaultEditorKit.InsertTabAction</c> → the nested <see cref="InsertTabAction"/>, which inserts a tab at the caret
/// (the same effect); <c>Action</c> → that class.</item>
/// <item><c>Keymap</c>/<c>createKeymap</c> → no WinForms counterpart; the port returns the keymap as a read-only
/// <see cref="IReadOnlyDictionary{TKey,TValue}"/> and <see cref="ProcessKey"/> dispatches a key through it (Java's dispatch
/// lived in the text component). <c>getEditorKit(comp)</c> → the editor's runtime type: a <see cref="TextBox"/> is the plain
/// <c>DefaultEditorKit</c> editor, a <see cref="RichTextBox"/> the styled one (the <c>HTMLEditorKit</c> equivalent), which
/// keeps the Java <c>instanceof DefaultEditorKit</c> guard.</item>
/// <item><c>PropertyChangeEvent</c>/<c>PropertyChangeListener</c> → the ported
/// <see cref="Compiere.Util.PropertyChangeEvent"/>; a WinForms text box raises no property events, so the caller passes the
/// event it has (the same method the ported text containers expose).</item>
/// <item><c>getFocusTraversalKeys</c>/<c>LookAndFeel.installProperty(comp, "focusTraversalKeysForward"/"Backward", …)</c> → no
/// counterpart: WinForms has no per-control traversal key set. The Java intent is expressed with
/// <see cref="TextBoxBase.AcceptsTab"/> — <see langword="false"/> keeps <c>Tab</c> for focus traversal, and WinForms does not
/// consume <c>Ctrl+Tab</c> for traversal, which leaves it for the keymap action.</item>
/// <item><c>updateFocusTraversalKeysX</c> is package-private in Java → <see langword="internal"/> here; <c>propertyChange</c>
/// is protected and virtual, as it is overridable in Java.</item>
/// </list>
/// </remarks>
public class CompiereTextAreaUI
{
    /// <summary>Creates a text-area UI for a text component (Java <c>createUI(JComponent)</c>).</summary>
    /// <param name="ta">the text area being installed.</param>
    /// <returns>a new UI.</returns>
    public static CompiereTextAreaUI CreateUI(Control ta) => new(ta);

    /// <summary>The editor (Java <c>m_editor</c>).</summary>
    private TextBoxBase? m_editor;

    /// <summary>Creates the UI for a text component (Java <c>CompiereTextAreaUI(JComponent)</c>); only a text component is
    /// remembered, as in Java.</summary>
    /// <param name="ta">the text area.</param>
    public CompiereTextAreaUI(Control ta)
    {
        ArgumentNullException.ThrowIfNull(ta);

        //	Java: if (ta instanceof JTextComponent) m_editor = (JTextComponent)ta;
        if (ta is TextBoxBase editor)
        {
            m_editor = editor;
        }
    }

    /// <summary>The tab key stroke (Java <c>s_stroke</c>: <c>Ctrl+Tab</c>).</summary>
    private static readonly Keys s_stroke = Keys.Control | Keys.Tab;

    /// <summary>The tab action (Java <c>s_action</c>).</summary>
    private static readonly InsertTabAction s_action = new();

    /// <summary>
    /// Creates the keymap (Java <c>createKeymap()</c>): the base keymap with <c>Ctrl+Tab</c> bound to the insert-tab action. The
    /// port returns the bindings instead of a <c>Keymap</c> object (see the class remarks); the caller dispatches them through
    /// <see cref="ProcessKey"/> or installs its own key handling.
    /// </summary>
    /// <returns>the keymap.</returns>
    protected virtual IReadOnlyDictionary<Keys, InsertTabAction> CreateKeymap()
        => new Dictionary<Keys, InsertTabAction> { [s_stroke] = s_action };

    /// <summary>
    /// Handles a property change (Java <c>propertyChange(PropertyChangeEvent)</c>): an editability change updates the focus
    /// traversal keys, everything else went to the base text UI (which keeps the view and the caret in sync — WinForms does
    /// that itself).
    /// </summary>
    /// <param name="evt">the event.</param>
    protected virtual void PropertyChange(PropertyChangeEvent evt)
    {
        ArgumentNullException.ThrowIfNull(evt);

        if (string.Equals(evt.PropertyName, "editable", StringComparison.Ordinal))
        {
            UpdateFocusTraversalKeysX();
        }

        //	Java: else super.propertyChange(evt) — the base text UI updates the view; a WinForms text box maintains itself.
    }

    /// <summary>
    /// Makes <c>Tab</c> the focus-traversal key and leaves <c>Ctrl+Tab</c> for the insert-tab action (Java
    /// <c>updateFocusTraversalKeysX()</c>, package-private).
    /// </summary>
    internal void UpdateFocusTraversalKeysX()
    {
        if (m_editor is null)
        {
            return;
        }

        //	Java: EditorKit editorKit = getEditorKit(m_editor); if (editorKit != null && editorKit instanceof
        //	DefaultEditorKit) — the plain text editor is the port's TextBox; a RichTextBox is the styled editor.
        if (m_editor is not TextBox textBox)
        {
            return;
        }

        //	Java adds Tab to the forward traversal keys, removes Ctrl+Tab from them and adds Shift+Tab to the backward keys.
        //	A WinForms text box has no traversal-key set: AcceptsTab = false keeps Tab (and Shift+Tab) for focus traversal, and
        //	Ctrl+Tab is not consumed by the traversal, so it reaches the keymap action.
        textBox.AcceptsTab = false;
    }

    /// <summary>
    /// Dispatches a key through the keymap (port-only; the Java keymap dispatch lived in the text component): when the key data
    /// matches a binding of <see cref="CreateKeymap"/>, the bound action runs.
    /// </summary>
    /// <param name="editor">the editor the action applies to.</param>
    /// <param name="keyData">the key data, including modifiers (a <see cref="KeyEventArgs.KeyData"/> value).</param>
    /// <returns><see langword="true"/> when a binding handled the key.</returns>
    public bool ProcessKey(TextBoxBase editor, Keys keyData)
    {
        ArgumentNullException.ThrowIfNull(editor);

        foreach (var binding in CreateKeymap())
        {
            if (binding.Key == keyData)
            {
                binding.Value.ActionPerformed(editor);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The insert-tab action (Java <c>DefaultEditorKit.InsertTabAction</c>): inserts a tab character at the caret, replacing
    /// the selection.
    /// </summary>
    public sealed class InsertTabAction
    {
        /// <summary>
        /// Inserts a tab at the caret (Java <c>actionPerformed(ActionEvent)</c>).
        /// </summary>
        /// <param name="editor">the editor (Java <c>e.getSource()</c>).</param>
        public void ActionPerformed(TextBoxBase editor)
        {
            ArgumentNullException.ThrowIfNull(editor);

            //	Java's insertTab replaces the selection with a tab and leaves the caret after it.
            editor.SelectedText = "\t";
        }
    }
}
