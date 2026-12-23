using System.Media;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Auto-completion behaviour for a combo box: as the user types, the editor text is completed to the first matching item
/// of the combo box list, and in strict mode only items of that list can be entered. Port of
/// <c>org.compiere.grid.ed.AutoCompletion</c> (284 Java lines, from <c>http://www.orbital-computer.de/JComboBox</c>, with the
/// Adempiere revisions of Teo Sarca and tobi42/metas.de).
/// </summary>
/// <remarks>
/// <para>Java extends the Swing <c>PlainDocument</c> and installs itself as the <i>document</i> of the combo box's editor
/// component, so every insertion/removal the editor performs is routed through <see cref="InsertString"/>/
/// <see cref="Remove"/>, where the completion algorithm runs. The ported <see cref="CTextField"/> and WinForms combo boxes
/// have <b>no</b> document model (a <see cref="TextBox"/> owns its text buffer — the substitution the ported
/// <c>CTextField</c> records), so the port keeps the same state machine and the same two document hooks but drives them
/// from the editor key events of the combo box itself; the remarks below record every difference.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>PlainDocument</c> has no WinForms counterpart. This class therefore derives from <see cref="object"/>, not from a
/// document; the text that Java stored in the document is the combo box's own <see cref="Control.Text"/>, and
/// <see cref="InsertString"/>/<see cref="Remove"/> edit that text directly (they are the same two hooks Java's document
/// callbacks needed, kept public with the Java parameter lists).</item>
/// <item><c>ComboBoxModel</c> → the combo box's <see cref="ComboBox.ObjectCollection"/> (<see cref="ComboBox.Items"/>): a
/// WinForms combo box is model and view in one, and the ported <see cref="CComboBox"/> binds its (filtered) item list
/// directly to <see cref="ComboBox.Items"/>. <c>model.getSelectedItem/setSelectedItem</c> →
/// <see cref="ListControl.SelectedItem"/>/<see cref="CComboBox.SetSelectedItem"/>; the Java property-change listener that
/// re-read the <c>"model"</c> property has no counterpart (the item collection is never replaced, only refilled), so the
/// <c>model</c> field is bound once.</item>
/// <item><c>JTextComponent editor</c> → the <see cref="CComboBox"/> itself. A WinForms combo box exposes no editor
/// component (the edit control is a native child window), so the port treats the combo box as its own editor and uses
/// <see cref="Control.Text"/>, <see cref="TextBoxBase.SelectionStart"/> and <see cref="TextBoxBase.SelectionLength"/> —
/// the members Java read from the editor component.</item>
/// <item><c>editor.addKeyListener(KeyListener)</c> → <see cref="Control.KeyDown"/> and <see cref="Control.KeyPress"/>;
/// Java's <c>keyPressed</c> tests both the key code (BACK_SPACE/DELETE) and the key char (CHAR_UNDEFINED/ESCAPE), which
/// WinForms splits over the two events. <c>editor.addFocusListener</c> → <see cref="Control.GotFocus"/>/
/// <see cref="Control.LostFocus"/>; <c>setPopupVisible</c> → <see cref="ComboBox.DroppedDown"/>;
/// <c>isDisplayable()</c> → <see cref="Control.IsHandleCreated"/>.</item>
/// <item><c>comboBox.addActionListener</c> (<c>actionPerformed</c> → <c>highlightCompletedText(0)</c>) →
/// <see cref="ComboBox.SelectionChangeCommitted"/>: Java's combo action fires when the user commits a selection, which is
/// exactly what this WinForms event reports (the programmatic <see cref="ListControl.SelectedIndexChanged"/> is
/// deliberately not used, because Java's action listener does not fire for programmatic selection either).</item>
/// <item><c>UIManager.getLookAndFeel().provideErrorFeedback(comboBox)</c> → <see cref="SystemSounds.Beep"/> (the port's
/// stand-in, the same one <c>VText.EditorDialog</c> uses).</item>
/// <item><c>editor.setDocument(this)</c> cannot be installed: the port performs the edit of the pressed character itself
/// (the key is consumed — <see cref="KeyPressEventArgs.Handled"/>) and calls <see cref="InsertString"/>/
/// <see cref="Remove"/>, which is what the document would have done. Backspace in strict mode is the Java rule: the text is
/// <b>not</b> deleted, the selection of the completed part is moved one character back.</item>
/// <item><c>System.getProperty("java.version").startsWith("1.5")</c> (the <c>hidePopupOnFocusLoss</c> work-around for the
/// Java 1.5 combo popup bug) → a constant <see langword="false"/>: the bug does not exist in WinForms, so the work-around
/// branch is kept but never enabled.</item>
/// <item><c>remove(int, int)</c> and <c>insertString(int, String, AttributeSet)</c> declare
/// <see cref="BadLocationException"/> in Java; the port clamps the offsets to the current text (a
/// <see cref="TextBoxBase"/> cannot throw a bad-location exception), so the checked exception disappears.</item>
/// <item><c>AttributeSet</c> → <see cref="object"/> (there is no styled-document attribute set in WinForms); the argument is
/// accepted for signature parity and ignored, as a plain document ignored the attributes.</item>
/// <item><c>startsWithIgnoreCase</c>: <c>Util.stripDiacritics</c> → <see cref="Compiere.Util.Util.StripDiacritics"/>,
/// <c>toUpperCase</c> → <see cref="string.ToUpperInvariant"/>, and the regular expression <c>replaceAll("^\\s+", "")</c> →
/// <see cref="string.TrimStart()"/> (it removes leading whitespace only, exactly like the Java regex);
/// <c>startsWith</c> → <see cref="string.StartsWith(string, StringComparison)"/> with
/// <see cref="StringComparison.Ordinal"/>.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (no Java serialization in .NET).</item>
/// <item><b>Known behaviour gaps.</b> Because there is no document, edits that do not arrive as key presses (a paste, a
/// programmatic <see cref="Control.Text"/> assignment, the auto-reduction filter of <see cref="CComboBox"/>) do not run the
/// insertion algorithm; Java's document hook did. Typing, backspace and delete — the interactions the Java class was
/// written for — are reproduced.</item>
/// </list>
/// </remarks>
public class AutoCompletion
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 1449135613844313889L;

    /// <summary>The combo box this completion is installed on (Java <c>comboBox</c>).</summary>
    private readonly CComboBox comboBox;

    /// <summary>The item collection that stands in for the Swing model (Java <c>model</c>).</summary>
    private readonly ComboBox.ObjectCollection model;

    /// <summary>The editor component — the combo box itself in the port (Java <c>editor</c>, a <c>JTextComponent</c>).</summary>
    private ComboBox? editor;

    /// <summary>
    /// Flag to indicate that <c>setSelectedItem</c> has been called; subsequent calls to remove/insertString are ignored
    /// (Java <c>selecting</c>).
    /// </summary>
    private bool selecting;

    /// <summary>
    /// Whether the popup is hidden on focus loss — Java's Java-1.5 work-around; see the type remarks (Java
    /// <c>hidePopupOnFocusLoss</c>).
    /// </summary>
    private bool hidePopupOnFocusLoss;

    /// <summary>Whether the last key was a backspace (Java <c>hitBackspace</c>).</summary>
    private bool hitBackspace;

    /// <summary>Whether that backspace deleted a selection (Java <c>hitBackspaceOnSelection</c>).</summary>
    private bool hitBackspaceOnSelection;

    /// <summary>Strict mode: only list items may be entered (Java <c>m_strictMode</c>).</summary>
    private bool m_strictMode = true;

    /// <summary>
    /// Guards the port's own text writes so the combo box notification they produce is not mistaken for a user edit (there
    /// was no such guard in Java; the document was written directly by <c>setText</c>).
    /// </summary>
    private bool m_settingText;

    /// <summary>The editor key handler for key presses (Java <c>editorKeyListener</c>).</summary>
    private readonly KeyPressEventHandler editorKeyListener;

    /// <summary>
    /// The editor key handler for key codes (port-only split of Java's <c>editorKeyListener</c>: BACK_SPACE/DELETE are key
    /// codes in <see cref="Control.KeyDown"/>, while characters are delivered through <see cref="Control.KeyPress"/>).
    /// </summary>
    private readonly KeyEventHandler editorKeyDownListener;

    /// <summary>The editor focus-gained handler (Java <c>editorFocusListener</c>).</summary>
    private readonly EventHandler editorFocusListener;

    /// <summary>The editor focus-lost handler (Java <c>editorFocusListener</c>).</summary>
    private readonly EventHandler editorFocusLostListener;

    /// <summary>
    /// Creates and installs the auto-completion for a combo box (Java <c>AutoCompletion(CComboBox)</c>).
    /// </summary>
    /// <param name="comboBox">the combo box to complete.</param>
    /// <remarks>
    /// Java also registers an anonymous property-change listener that reconfigures the editor when the <c>"editor"</c>
    /// property changes and re-binds the model when the <c>"model"</c> property changes; WinForms has neither property
    /// (one editor, one item collection), which is recorded in the type remarks.
    /// </remarks>
    public AutoCompletion(CComboBox comboBox)
    {
        this.comboBox = comboBox ?? throw new ArgumentNullException(nameof(comboBox));
        model = comboBox.Items;

        //	Java: comboBox.addActionListener(new ActionListener() { actionPerformed -> if (!selecting) highlightCompletedText(0); }).
        comboBox.SelectionChangeCommitted += OnComboSelectionCommitted;

        editorKeyListener = OnEditorKeyPressed;
        editorKeyDownListener = OnEditorKeyDown;
        //	Java: hidePopupOnFocusLoss = System.getProperty("java.version").startsWith("1.5").
        hidePopupOnFocusLoss = false;
        editorFocusListener = OnEditorGotFocus;
        editorFocusLostListener = OnEditorLostFocus;

        ConfigureEditor(comboBox);

        //	Handle initially selected object.
        var selected = comboBox.SelectedItem;
        if (selected != null)
        {
            SetText(selected.ToString() ?? string.Empty);
        }

        HighlightCompletedText(0);
    }

    /// <summary>
    /// Enables auto completion for a combo box in strict mode (Java <c>enable(CComboBox)</c>).
    /// </summary>
    /// <param name="comboBox">the combo box.</param>
    public static void Enable(CComboBox comboBox) => Enable(comboBox, true);

    /// <summary>
    /// Enables auto completion for a combo box (Java <c>enable(CComboBox, boolean)</c>).
    /// </summary>
    /// <param name="comboBox">the combo box.</param>
    /// <param name="strictMode">whether only list items may be entered.</param>
    public static void Enable(CComboBox comboBox, bool strictMode)
    {
        ArgumentNullException.ThrowIfNull(comboBox);
        //	Has to be editable.
        comboBox.SetEditable(true);
        //	Change the editor's document — in the port the key handlers of the new instance do that (see the type remarks).
        var ac = new AutoCompletion(comboBox);
        //	Set strict mode.
        ac.SetStrictMode(strictMode);
    }

    /// <summary>
    /// Sets strict mode: when enabled, a value that is not in the list cannot be entered (Java <c>setStrictMode</c>).
    /// </summary>
    /// <param name="mode">whether strict mode is on.</param>
    public void SetStrictMode(bool mode) => m_strictMode = mode;

    /// <summary>
    /// Replaces the editor text and installs the completion (Java <c>setText(String)</c>, which removed and re-inserted the
    /// text through the document).
    /// </summary>
    /// <param name="text">the new text; <see langword="null"/> becomes the empty string.</param>
    public void SetText(string? text) => SetTextCore(text);

    /// <summary>
    /// Whether <paramref name="str1"/> starts with <paramref name="str2"/>, ignoring case, leading whitespace and
    /// diacritics (Java <c>startsWithIgnoreCase</c>).
    /// </summary>
    /// <param name="str1">the text to test.</param>
    /// <param name="str2">the prefix.</param>
    /// <returns>the flag.</returns>
    protected bool StartsWithIgnoreCase(string? str1, string? str2)
    {
        var s1 = (Compiere.Util.Util.StripDiacritics((str1 ?? string.Empty).ToUpperInvariant()) ?? string.Empty)
            .TrimStart();
        var s2 = (Compiere.Util.Util.StripDiacritics((str2 ?? string.Empty).ToUpperInvariant()) ?? string.Empty)
            .TrimStart();
        return s1.StartsWith(s2, StringComparison.Ordinal);
    }

    /// <summary>
    /// Combines an inserted string with the current text, selects the matching item and highlights the completed remainder
    /// (Java <c>insertString(int, String, AttributeSet)</c>).
    /// </summary>
    /// <param name="offs">the insertion offset.</param>
    /// <param name="str">the inserted text, or <see langword="null"/>.</param>
    /// <param name="attributes">the document attributes (unused).</param>
    public void InsertString(int offs, string? str, object? attributes)
    {
        _ = attributes;
        //	Return immediately when selecting an item.
        if (selecting)
        {
            return;
        }

        var text = comboBox.Text ?? string.Empty;

        //	The document replaced a selection with the typed text; do the same before inserting at the caret.
        if (comboBox.SelectionLength > 0)
        {
            var selectionStart = Math.Clamp(comboBox.SelectionStart, 0, text.Length);
            var selectionLength = Math.Clamp(comboBox.SelectionLength, 0, text.Length - selectionStart);
            text = text.Remove(selectionStart, selectionLength);
            offs = selectionStart;
        }

        offs = Math.Clamp(offs, 0, text.Length);
        if (!string.IsNullOrEmpty(str))
        {
            text = text.Insert(offs, str);
        }

        //	Java: super.insertString(offs, str, a).
        SetTextCore(text);

        //	Lookup and select a matching item.
        var item = LookupItem(comboBox.Text ?? string.Empty);

        if (item != null)
        {
            SetSelectedItem(item);
        }
        else
        {
            if (m_strictMode)
            {
                if (offs == 0)
                {
                    SetSelectedItem(null); //	null is valid for non-mandatory fields
                }
                else
                {
                    //	So if cursor is at start of line allow it, otherwise keep old item selected if there is no better match.
                    item = comboBox.SelectedItem;
                }

                //	Undo the insertion as there isn't a valid match.
                offs -= str?.Length ?? 0;
                ProvideErrorFeedback();
            }
            else
            {
                return;
            }
        }

        if (item != null)
        {
            SetText(item.ToString() ?? string.Empty);
        }
        else
        {
            SetText(string.Empty);
        }

        //	Select the completed part so it can be overwritten easily.
        HighlightCompletedText(offs + (str?.Length ?? 0));
    }

    /// <summary>
    /// Removes text; a backspace does not delete in strict mode, it only moves the selection of the completed text backwards
    /// (Java <c>remove(int, int)</c>).
    /// </summary>
    /// <param name="offs">the removal offset.</param>
    /// <param name="len">the number of characters.</param>
    public void Remove(int offs, int len)
    {
        //	Return immediately when selecting an item.
        if (selecting)
        {
            return;
        }

        if (hitBackspace)
        {
            //	User hit backspace => move the selection backwards; the old item keeps being selected.
            if (offs > 0)
            {
                if (hitBackspaceOnSelection)
                {
                    offs--;
                }
            }
            else
            {
                //	User hit backspace with the cursor positioned on the start => beep.
                ProvideErrorFeedback();
            }

            HighlightCompletedText(offs);
        }
        else
        {
            //	Java: super.remove(offs, len).
            var text = comboBox.Text ?? string.Empty;
            offs = Math.Clamp(offs, 0, text.Length);
            len = Math.Clamp(len, 0, text.Length - offs);
            SetTextCore(text.Remove(offs, len));
        }
    }

    /// <summary>
    /// Reconfigures the editor component that receives the key/focus handlers (Java <c>configureEditor</c>).
    /// </summary>
    /// <param name="newEditor">the new editor component, or <see langword="null"/> to detach.</param>
    /// <remarks>
    /// Java also installed the document here (<c>editor.setDocument(this)</c>); the port cannot, so the edit itself is
    /// performed by the key handlers (see the type remarks).
    /// </remarks>
    private void ConfigureEditor(ComboBox? newEditor)
    {
        if (editor != null)
        {
            editor.KeyPress -= editorKeyListener;
            editor.KeyDown -= editorKeyDownListener;
            editor.GotFocus -= editorFocusListener;
            editor.LostFocus -= editorFocusLostListener;
        }

        if (newEditor != null)
        {
            editor = newEditor;
            editor.KeyPress += editorKeyListener;
            editor.KeyDown += editorKeyDownListener;
            editor.GotFocus += editorFocusListener;
            editor.LostFocus += editorFocusLostListener;
        }
    }

    /// <summary>
    /// Selects the completed part of the text: the caret goes to the end and then back to <paramref name="start"/>, leaving
    /// text from there to the end selected (Java <c>highlightCompletedText</c>).
    /// </summary>
    /// <param name="start">the start of the completed part.</param>
    private void HighlightCompletedText(int start)
    {
        var length = (comboBox.Text ?? string.Empty).Length;
        //	Java: editor.setCaretPosition(getLength()); if (getLength() < start) start = getLength();
        if (length < start)
        {
            start = length;
        }

        //	Java: editor.moveCaretPosition(start) — select from start to the end.
        comboBox.SelectionStart = Math.Clamp(start, 0, length);
        comboBox.SelectionLength = length - Math.Clamp(start, 0, length);
    }

    /// <summary>
    /// Selects an item programmatically without re-entering the completion (Java <c>setSelectedItem</c>).
    /// </summary>
    /// <param name="item">the item, or <see langword="null"/>.</param>
    private void SetSelectedItem(object? item)
    {
        selecting = true;
        try
        {
            //	Java: model.setSelectedItem(item).
            comboBox.SetSelectedItem(item);
        }
        finally
        {
            selecting = false;
        }
    }

    /// <summary>
    /// Returns the first item whose text starts with the pattern, preferring the currently selected one (Java
    /// <c>lookupItem</c>).
    /// </summary>
    /// <param name="pattern">the typed text.</param>
    /// <returns>the matching item, or <see langword="null"/>.</returns>
    private object? LookupItem(string pattern)
    {
        var selectedItem = comboBox.SelectedItem;
        //	Only search for a different item if the currently selected one does not match.
        if (selectedItem != null && StartsWithIgnoreCase(selectedItem.ToString(), pattern))
        {
            return selectedItem;
        }

        //	Iterate over all items.
        for (var i = 0; i < model.Count; i++)
        {
            var currentItem = model[i];
            //	Does the current item start with the pattern?
            if (currentItem != null && StartsWithIgnoreCase(currentItem.ToString(), pattern))
            {
                return currentItem;
            }
        }

        return null;
    }

    /// <summary>
    /// Writes the text into the combo box without re-entering the completion (the port's replacement for the document
    /// write, which Java's <c>super</c> calls performed).
    /// </summary>
    /// <param name="text">the text; <see langword="null"/> becomes the empty string.</param>
    private void SetTextCore(string? text)
    {
        if (m_settingText)
        {
            return;
        }

        m_settingText = true;
        try
        {
            comboBox.Text = text ?? string.Empty;
        }
        finally
        {
            m_settingText = false;
        }
    }

    /// <summary>Signals a rejected keystroke (Java <c>UIManager.getLookAndFeel().provideErrorFeedback(comboBox)</c>).</summary>
    private static void ProvideErrorFeedback() => SystemSounds.Beep.Play();

    /// <summary>
    /// Key-code handler: detects BACK_SPACE/DELETE and the ESC key, matching the key-code part of Java's
    /// <c>keyPressed</c>.
    /// </summary>
    /// <param name="sender">the editor.</param>
    /// <param name="e">the key event.</param>
    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        //	Ignore ESC key - teo_sarca BF [ 1820778 ].
        if (e.KeyCode == Keys.Escape)
        {
            return;
        }

        //	The popup is shown for every key that alters the text.
        if (comboBox.IsHandleCreated
            && e.KeyCode is not (Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End
                or Keys.PageUp or Keys.PageDown or Keys.Insert or Keys.Tab))
        {
            comboBox.DroppedDown = true;
        }

        if (!m_strictMode)
        {
            return;
        }

        hitBackspace = false;
        switch (e.KeyCode)
        {
            //	Determine if the pressed key is backspace (needed by the remove method).
            case Keys.Back:
                hitBackspace = true;
                hitBackspaceOnSelection = comboBox.SelectionLength != 0;
                break;

            //	Ignore delete key.
            case Keys.Delete:
                e.SuppressKeyPress = true;
                ProvideErrorFeedback();
                break;
        }
    }

    /// <summary>
    /// Key-press handler: inserts the typed character through <see cref="InsertString"/>, and implements the strict-mode
    /// backspace rule through <see cref="Remove"/>.
    /// </summary>
    /// <param name="sender">the editor.</param>
    /// <param name="e">the key-press event.</param>
    private void OnEditorKeyPressed(object? sender, KeyPressEventArgs e)
    {
        _ = sender;
        var keyChar = e.KeyChar;

        //	Ignore keys that do not alter the text - teo_sarca [ 1735043 ].
        if (keyChar == '\0')
        {
            return;
        }

        //	Ignore ESC key - teo_sarca BF [ 1820778 ].
        if (keyChar == (char)Keys.Escape)
        {
            return;
        }

        if (comboBox.IsHandleCreated)
        {
            comboBox.DroppedDown = true;
        }

        if (keyChar == '\b')
        {
            //	In non-strict mode Java let the document delete the character (the remove override was not hit by its flag
            //	reset); WinForms' own editing does that.
            if (!m_strictMode)
            {
                return;
            }

            //	Strict mode: the port performs the document edit itself.
            e.Handled = true;
            hitBackspace = true;
            hitBackspaceOnSelection = comboBox.SelectionLength != 0;

            var offs = comboBox.SelectionStart;
            var len = comboBox.SelectionLength;
            if (len == 0)
            {
                offs = Math.Max(0, offs - 1);
                len = 1;
            }

            Remove(offs, len);
            return;
        }

        //	Java's keyPressed ignored keys without a character; every remaining key is a text character.
        if (char.IsControl(keyChar))
        {
            return;
        }

        //	The port performs the document insert itself, then runs the completion algorithm.
        e.Handled = true;
        hitBackspace = false;
        InsertString(comboBox.SelectionStart, keyChar.ToString(), null);
    }

    /// <summary>Highlights the whole text when the editor gains the focus (Java <c>focusGained</c>).</summary>
    /// <param name="sender">the editor.</param>
    /// <param name="e">the event arguments.</param>
    private void OnEditorGotFocus(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        HighlightCompletedText(0);
    }

    /// <summary>
    /// Hides the popup when the focus is lost if the Java-1.5 work-around is enabled (Java <c>focusLost</c>).
    /// </summary>
    /// <param name="sender">the editor.</param>
    /// <param name="e">the event arguments.</param>
    private void OnEditorLostFocus(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        //	Workaround for Bug 5100422 - Hide Popup on focus loss.
        if (hidePopupOnFocusLoss)
        {
            comboBox.DroppedDown = false;
        }
    }

    /// <summary>
    /// The combo box's committed selection: highlight the completed text unless the selection is being set programmatically
    /// (Java's anonymous action listener).
    /// </summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the event arguments.</param>
    private void OnComboSelectionCommitted(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        if (!selecting)
        {
            HighlightCompletedText(0);
        }
    }
}
