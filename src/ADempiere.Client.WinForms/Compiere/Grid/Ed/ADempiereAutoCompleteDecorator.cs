using System.Collections;
using System.Media;
using Compiere.Swing;

namespace Compiere.Grid.Ed;

/// <summary>
/// Adds a Ctrl+Tab action that runs through all potential auto-completion values, on top of the (unported, SwingX)
/// auto-completion decorator: enables inline completion of a text field from a list of strings, marks the whole text when
/// the field gains the focus and remaps the editing keys. Port of
/// <c>org.compiere.grid.ed.ADempiereAutoCompleteDecorator</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the SwingX <c>AutoCompleteDecorator</c> and only declares the overloads plus two nested
/// <c>TextAction</c> classes and the <c>errorFeedbackAction</c>; the actual completion document/adaptor come from
/// <c>org.jdesktop.swingx.autocomplete</c>. <b>The port does not have those SwingX classes</b> (the client port ships no
/// SwingX; the ported <see cref="AutoCompletion"/> records the same gap for the combo-box completion), so this file
/// declares port-only stand-ins for the four SwingX types its <c>decorate</c> methods call — <see cref="ObjectToStringConverter"/>,
/// <see cref="AbstractAutoCompleteAdaptor"/>, <see cref="TextComponentAdaptor"/> and <see cref="AutoCompleteDocument"/> — and
/// reproduces the completion behaviour on the ported controls. The two nested actions and the error-feedback action, which
/// <i>are</i> this Java file's own code, are ported member-for-member.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>extends AutoCompleteDecorator</c> → no base type: the SwingX base class contributes only the static
/// <c>decorate</c> overloads this class overrides, and it does not exist in the port. The three Java overloads keep their
/// signatures and call chain: (items, strictMatching) → (items, strictMatching, stringConverter) → (document, adaptor).</item>
/// <item><c>JTextComponent</c> → the ported <see cref="CTextField"/> (the client installs the decorator on a
/// <c>VString</c>, which derives from it); <c>setText</c>/<c>getText</c> → <see cref="Control.Text"/>,
/// <c>setCaretPosition</c>/<c>moveCaretPosition</c> → <see cref="TextBoxBase.SelectionStart"/>/
/// <see cref="TextBoxBase.SelectionLength"/>, <c>selectAll</c> → <see cref="TextBoxBase.SelectAll"/>,
/// <c>isEditable</c> → <see cref="CEditor.IsReadWrite"/> (the ported text field's editable state),
/// <c>isEnabled</c> → <see cref="Control.Enabled"/>.</item>
/// <item><c>Document</c>/<c>PlainDocument</c> have no WinForms counterpart (a <see cref="TextBox"/> owns its buffer), so
/// <c>AutoCompleteDocument</c> cannot be installed as a document: it installs itself on the field's key events
/// (<see cref="Control.KeyPress"/> for characters, <see cref="Control.KeyDown"/> for the remapped keys) and performs the
/// document edits itself — the mechanism the ported <see cref="AutoCompletion"/> establishes for the same gap.</item>
/// <item><c>InputMap</c>/<c>ActionMap</c> have no WinForms counterpart (a control owns its key events); the Java
/// <c>editorInputMap.put(...)</c>/<c>editorActionMap.put(...)</c> calls become the key dispatch installed by
/// <see cref="AutoCompleteDocument.Install"/>: Backspace is selection-backward in strict mode and the
/// <see cref="NonStrictBackspaceAction"/> otherwise, Delete and Ctrl+X beep in strict mode and stay native otherwise, and
/// Ctrl+Tab runs <see cref="NextMatchAction"/>. Java's action names ("nonstrict-backspace"/"NextMatchAction") are kept as
/// the port's property names where they have a counterpart.</item>
/// <item><c>FocusAdapter.focusGained</c> → the <see cref="Control.Enter"/> event calling
/// <see cref="AbstractAutoCompleteAdaptor.MarkEntireText"/>, and <see cref="AutoCompleteDocument"/>'s own focus handling
/// (SwingX re-highlights on focus) is the <c>Enter</c> path too, so both Java listeners collapse into one event.</item>
/// <item><c>javax.swing.Action</c>/<c>TextAction</c> → no counterpart: an action becomes a <see cref="System.Action"/>
/// delegate for the two default editor actions (<c>DefaultEditorKit.deletePrevCharAction</c>/
/// <c>selectionBackwardAction</c>, provided by the private helpers of the decorator) and a method with the Java parameter
/// list for the two nested actions (<see cref="NonStrictBackspaceAction.ActionPerformed"/> and
/// <see cref="NextMatchAction.ActionPerformed"/>), which are no longer driven by an <c>ActionMap</c> but from the document's
/// key dispatch.</item>
/// <item><c>AbstractAutoCompleteAdaptor</c>/<c>TextComponentAdaptor</c> (SwingX) → the port-only nested types with the same
/// member set. A plain text component exposes no "selected item", so <see cref="TextComponentAdaptor"/> keeps the item last
/// selected by the completion (the field's own <see cref="Control.Text"/> is the typed text) and
/// <see cref="TextComponentAdaptor.ListContainsSelectedItem"/> reports whether the current text still equals the converted
/// text of that item — the predicate the non-strict Backspace rule needs. These two pieces are reconstructions of an
/// external contract, not ports of ADempiere sources, and are marked as such.</item>
/// <item><c>ObjectToStringConverter.DEFAULT_IMPLEMENTATION</c> → <see cref="ObjectToStringConverter.DefaultImplementation"/>
/// with <c>getStringForObject</c> → <see cref="ObjectToStringConverter.GetStringForObject"/> (Java's default implementation
/// is <c>object.toString()</c>).</item>
/// <item><c>UIManager.getLookAndFeel().provideErrorFeedback(component)</c> → <see cref="SystemSounds.Beep"/> (the port's
/// stand-in, the same one <see cref="AutoCompletion"/> uses).</item>
/// <item><c>Collections.sort(items)</c> (natural <c>String.compareTo</c> ordering) →
/// <see cref="List{T}.Sort(IComparer{T})"/> with <see cref="StringComparer.Ordinal"/>; <c>toLowerCase()</c> (default locale)
/// → <see cref="string.ToLowerInvariant"/>; <c>startsWith</c> → <see cref="string.StartsWith(string, StringComparison)"/>
/// with <see cref="StringComparison.Ordinal"/>, after the port's diacritic/case folding
/// (<see cref="Compiere.Util.Util.StripDiacritics"/>), which is what <see cref="AutoCompletion"/> also does.</item>
/// <item><c>StringBuffer</c>/<c>ArrayList</c> → <see cref="System.Text.StringBuilder"/>/
/// <see cref="List{T}"/>; Java's raw <c>List items</c> → <see cref="IList"/> (a raw Java collection has no generic type).</item>
/// <item><c>serialVersionUID</c> of the two nested classes → <see cref="NonStrictBackspaceAction.SerialVersionUid"/> and
/// <see cref="NextMatchAction.SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// <para><b>Reconstructed SwingX behaviour (port-only, documented rather than claimed verbatim):</b> a typed character is
/// combined with the field text and completed to the first item that starts with it (case- and diacritic-insensitive, the
/// port's <c>startsWithIgnoreCase</c>); the completed remainder is left selected so the next keystroke overwrites it;
/// strict mode rejects a character that produces no match with a beep, while non-strict mode keeps the free text; Backspace
/// runs <see cref="NonStrictBackspaceAction"/> in non-strict mode and moves the selection backwards in strict mode; Delete
/// and Ctrl+X beep in strict mode and keep their native behaviour otherwise; Ctrl+Tab walks the sorted item texts with
/// <see cref="NextMatchAction"/>; gaining the focus marks the entire text. These are the observable results of the Java
/// <c>decorate</c> chain for the one client call site (<c>VEditorFactory</c>: <c>decorate(VString, entries, false)</c>); the
/// internal call order of the unported SwingX classes cannot be reproduced from this repository, so it is not claimed.</para>
/// </remarks>
public class ADempiereAutoCompleteDecorator
{
    /// <summary>
    /// The Java <c>static Object errorFeedbackAction</c>: a <c>TextAction</c> that only provides the look-and-feel's error
    /// feedback (a beep) for the text component that invoked it.
    /// </summary>
    private static readonly ProvideErrorFeedbackAction s_errorFeedbackAction = new();

    /// <summary>
    /// Enables automatic completion for the given text component based on the items contained in the given list (Java
    /// <c>decorate(JTextComponent, List, boolean)</c>).
    /// </summary>
    /// <param name="textComponent">the text component that will be used for automatic completion.</param>
    /// <param name="items">contains the items that are used for auto-completion.</param>
    /// <param name="strictMatching"><see langword="true"/> if only the given items should be allowed to be entered.</param>
    public static void Decorate(CTextField textComponent, IList? items, bool strictMatching)
        => Decorate(textComponent, items, strictMatching, ObjectToStringConverter.DefaultImplementation);

    /// <summary>
    /// Enables automatic completion for the given text component based on the items contained in the given list (Java
    /// <c>decorate(JTextComponent, List, boolean, ObjectToStringConverter)</c>).
    /// </summary>
    /// <param name="textComponent">the text component that will be used for automatic completion.</param>
    /// <param name="items">contains the items that are used for auto-completion.</param>
    /// <param name="strictMatching"><see langword="true"/> if only the given items should be allowed to be entered.</param>
    /// <param name="stringConverter">the converter used to transform items to strings.</param>
    public static void Decorate(CTextField textComponent, IList? items, bool strictMatching,
        ObjectToStringConverter stringConverter)
    {
        var adaptor = new TextComponentAdaptor(textComponent, items, stringConverter);
        var document = new AutoCompleteDocument(adaptor, strictMatching, stringConverter);
        Decorate(textComponent, document, adaptor);
    }

    /// <summary>
    /// Decorates a given text component for automatic completion using the given document and adaptor (Java
    /// <c>decorate(JTextComponent, AutoCompleteDocument, AbstractAutoCompleteAdaptor)</c>).
    /// </summary>
    /// <param name="textComponent">a text component that should be decorated.</param>
    /// <param name="document">the document to be installed on the text component.</param>
    /// <param name="adaptor">the adaptor to be used.</param>
    public static void Decorate(CTextField textComponent, AutoCompleteDocument document,
        AbstractAutoCompleteAdaptor adaptor)
    {
        // install the document on the text component (Java: textComponent.setDocument(document)).
        document.Install();

        // mark entire text when the text component gains focus — otherwise the last mark would have been retained,
        // which is quite confusing.
        textComponent.Enter += (_, _) => adaptor.MarkEntireText();

        // Tweak some key bindings.
        if (document.IsStrictMatching)
        {
            // move the selection to the left on VK_BACK_SPACE (Java: editorInputMap.put(BACK_SPACE, selectionBackwardAction)).
            document.StrictKeyBindings = true;
            // ignore VK_DELETE and CTRL+VK_X and beep instead when strict matching.
            document.ErrorFeedbackAction = s_errorFeedbackAction;
        }
        else
        {
            // leave VK_DELETE and CTRL+VK_X as is.
            // VK_BACKSPACE will move the selection to the left if the selected item is in the list; it will delete the
            // previous character otherwise.
            document.NonStrictBackspace = new NonStrictBackspaceAction(
                () => DeletePreviousCharacter(textComponent),
                () => MoveSelectionBackward(textComponent),
                adaptor);
            // Ctrl+Tab runs through all potential auto completion values (Java: editorInputMap.put(VK_TAB with CTRL,
            // "NextMatchAction")).
            document.NextMatch = new NextMatchAction(textComponent, document, adaptor);
        }
    }

    /// <summary>
    /// Provides the look-and-feel's error feedback (a beep) for a text component — the port's counterpart of
    /// <c>UIManager.getLookAndFeel().provideErrorFeedback(...)</c>.
    /// </summary>
    /// <param name="target">the component that caused the feedback (not used by the port — the beep is not per-component).</param>
    internal static void ProvideErrorFeedback(Control? target)
    {
        _ = target;
        SystemSounds.Beep.Play();
    }

    /// <summary>
    /// The <c>DefaultEditorKit.deletePrevCharAction</c> the non-strict Backspace falls back to: deletes the selection, or the
    /// character before the caret.
    /// </summary>
    /// <param name="textComponent">the text component.</param>
    private static void DeletePreviousCharacter(CTextField textComponent)
    {
        var text = textComponent.Text ?? string.Empty;
        if (textComponent.SelectionLength > 0)
        {
            var start = Math.Clamp(textComponent.SelectionStart, 0, text.Length);
            var length = Math.Clamp(textComponent.SelectionLength, 0, text.Length - start);
            textComponent.Text = text.Remove(start, length);
            textComponent.SelectionStart = start;
            return;
        }

        var position = Math.Clamp(textComponent.SelectionStart, 0, text.Length);
        if (position == 0)
        {
            return;
        }

        textComponent.Text = text.Remove(position - 1, 1);
        textComponent.SelectionStart = position - 1;
    }

    /// <summary>
    /// The <c>DefaultEditorKit.selectionBackwardAction</c>: moves the selection one character to the left, or clears it.
    /// </summary>
    /// <param name="textComponent">the text component.</param>
    private static void MoveSelectionBackward(CTextField textComponent)
    {
        if (textComponent.SelectionLength > 0)
        {
            textComponent.SelectionLength = 0;
            return;
        }

        if (textComponent.SelectionStart > 0)
        {
            textComponent.SelectionStart--;
        }
    }

    /// <summary>
    /// Converts an item of the completion list to the string shown/entered in the text component. Port-only stand-in for
    /// the SwingX <c>ObjectToStringConverter</c> (its default implementation is <c>object.toString()</c>).
    /// </summary>
    public sealed class ObjectToStringConverter
    {
        /// <summary>The shared default implementation (Java <c>ObjectToStringConverter.DEFAULT_IMPLEMENTATION</c>).</summary>
        public static readonly ObjectToStringConverter DefaultImplementation = new();

        /// <summary>Creates a converter (Java's class has the implicit public constructor).</summary>
        private ObjectToStringConverter()
        {
        }

        /// <summary>Returns the string for an item (Java <c>getStringForObject(Object)</c>).</summary>
        /// <param name="o">the item, or <see langword="null"/>.</param>
        /// <returns>the item's text, or <see langword="null"/> for a <see langword="null"/> item.</returns>
        public string? GetStringForObject(object? o) => o?.ToString();
    }

    /// <summary>
    /// The port of the SwingX <c>AbstractAutoCompleteAdaptor</c> contract used by the completion document: it hides where the
    /// items come from and how the text component is marked/selected. Port-only type (SwingX is not part of the port).
    /// </summary>
    public abstract class AbstractAutoCompleteAdaptor
    {
        /// <summary>The text component the completion works on (Java <c>getTextComponent</c>).</summary>
        /// <returns>the text component.</returns>
        public abstract CTextField GetTextComponent();

        /// <summary>The number of completion items (Java <c>getItemCount</c>).</summary>
        /// <returns>the item count.</returns>
        public abstract int GetItemCount();

        /// <summary>The item at an index (Java <c>getItem(int)</c>).</summary>
        /// <param name="index">the index.</param>
        /// <returns>the item, or <see langword="null"/>.</returns>
        public abstract object? GetItem(int index);

        /// <summary>The currently selected item (Java <c>getSelectedItem</c>).</summary>
        /// <returns>the item, or <see langword="null"/>.</returns>
        public abstract object? GetSelectedItem();

        /// <summary>Selects an item (Java <c>setSelectedItem(Object)</c>).</summary>
        /// <param name="item">the item, or <see langword="null"/>.</param>
        public abstract void SetSelectedItem(object? item);

        /// <summary>Marks the entire text of the component (Java <c>markEntireText</c>).</summary>
        public abstract void MarkEntireText();

        /// <summary>Marks the text from a position to the end (Java <c>markText(int)</c>).</summary>
        /// <param name="position">the start of the marked range.</param>
        public abstract void MarkText(int position);

        /// <summary>Whether the component's text still equals the selected item (Java <c>listContainsSelectedItem</c>).</summary>
        /// <returns>the flag.</returns>
        public abstract bool ListContainsSelectedItem();
    }

    /// <summary>
    /// The adaptor of a plain text component: the items come from a list and the component's own text is the entered value.
    /// Port-only stand-in for the SwingX <c>TextComponentAdaptor</c> (its source is not part of the port).
    /// </summary>
    public sealed class TextComponentAdaptor : AbstractAutoCompleteAdaptor
    {
        /// <summary>The text component (Java <c>textComponent</c>).</summary>
        private readonly CTextField m_textComponent;

        /// <summary>The completion items (Java <c>items</c>); may be <see langword="null"/>.</summary>
        private readonly IList? m_items;

        /// <summary>The item-to-string converter (Java <c>stringConverter</c>).</summary>
        private readonly ObjectToStringConverter m_stringConverter;

        /// <summary>The item last selected by the completion (port-only: a plain text component has no selection model).</summary>
        private object? m_selectedItem;

        /// <summary>
        /// Creates the adaptor for a text component (Java
        /// <c>TextComponentAdaptor(JTextComponent, List)</c>).
        /// </summary>
        /// <param name="textComponent">the text component.</param>
        /// <param name="items">the completion items, or <see langword="null"/>.</param>
        public TextComponentAdaptor(CTextField textComponent, IList? items)
            : this(textComponent, items, ObjectToStringConverter.DefaultImplementation)
        {
        }

        /// <summary>
        /// Creates the adaptor for a text component with an item-to-string converter (Java
        /// <c>TextComponentAdaptor(JTextComponent, List, ObjectToStringConverter)</c>).
        /// </summary>
        /// <param name="textComponent">the text component.</param>
        /// <param name="items">the completion items, or <see langword="null"/>.</param>
        /// <param name="stringConverter">the converter used to transform items to strings.</param>
        public TextComponentAdaptor(CTextField textComponent, IList? items, ObjectToStringConverter stringConverter)
        {
            m_textComponent = textComponent ?? throw new ArgumentNullException(nameof(textComponent));
            m_items = items;
            m_stringConverter = stringConverter ?? ObjectToStringConverter.DefaultImplementation;
        }

        /// <summary>The text component (Java <c>getTextComponent</c>).</summary>
        /// <returns>the text component.</returns>
        public override CTextField GetTextComponent() => m_textComponent;

        /// <summary>The number of items (Java <c>getItemCount</c>).</summary>
        /// <returns>the item count.</returns>
        public override int GetItemCount() => m_items?.Count ?? 0;

        /// <summary>The item at an index (Java <c>getItem(int)</c>).</summary>
        /// <param name="index">the index.</param>
        /// <returns>the item, or <see langword="null"/>.</returns>
        public override object? GetItem(int index)
        {
            if (m_items is null || index < 0 || index >= m_items.Count)
            {
                return null;
            }

            return m_items[index];
        }

        /// <summary>The item last selected by the completion (Java <c>getSelectedItem</c>).</summary>
        /// <returns>the item, or <see langword="null"/>.</returns>
        public override object? GetSelectedItem() => m_selectedItem;

        /// <summary>Records the selected item and writes its text into the component (Java <c>setSelectedItem(Object)</c>).</summary>
        /// <param name="item">the item, or <see langword="null"/>.</param>
        public override void SetSelectedItem(object? item)
        {
            m_selectedItem = item;
            if (item is not null)
            {
                m_textComponent.Text = m_stringConverter.GetStringForObject(item) ?? string.Empty;
            }
        }

        /// <summary>Marks (selects) the entire text (Java <c>markEntireText</c>).</summary>
        public override void MarkEntireText() => m_textComponent.SelectAll();

        /// <summary>Marks (selects) the text from a position to the end (Java <c>markText(int)</c>).</summary>
        /// <param name="position">the start of the marked range.</param>
        public override void MarkText(int position)
        {
            var text = m_textComponent.Text ?? string.Empty;
            var start = Math.Clamp(position, 0, text.Length);
            m_textComponent.SelectionStart = start;
            m_textComponent.SelectionLength = text.Length - start;
        }

        /// <summary>
        /// Whether the component's text still equals the selected item's text (Java <c>listContainsSelectedItem</c>).
        /// </summary>
        /// <returns>the flag.</returns>
        /// <remarks>
        /// A plain text component has no list selection, so the SwingX implementation cannot be compared literally; the port
        /// reports whether the completion selected an item and the field text is still that item's text — the meaning the
        /// non-strict Backspace rule needs (see the type remarks).
        /// </remarks>
        public override bool ListContainsSelectedItem()
        {
            var item = m_selectedItem;
            if (item is null)
            {
                return false;
            }

            var itemText = m_stringConverter.GetStringForObject(item);
            return string.Equals(itemText, m_textComponent.Text, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The completion document: as characters are typed the text is completed to the first matching item and the completed
    /// remainder is left selected. Port-only stand-in for the SwingX <c>AutoCompleteDocument</c>, driven from the text
    /// component's key events because a WinForms control owns its text buffer (see the type remarks).
    /// </summary>
    public sealed class AutoCompleteDocument
    {
        /// <summary>The adaptor of the component and its items (Java <c>adaptor</c>).</summary>
        private readonly AbstractAutoCompleteAdaptor m_adaptor;

        /// <summary>The item-to-string converter (Java <c>stringConverter</c>).</summary>
        private readonly ObjectToStringConverter m_stringConverter;

        /// <summary>Strict mode: only list items may be entered (Java <c>strictMatching</c>).</summary>
        private bool m_strictMatching;

        /// <summary>Flag set while the completion selects an item, so the resulting edits are ignored (Java
        /// <c>selecting</c>).</summary>
        private bool m_selecting;

        /// <summary>Whether the last key was a Backspace (Java <c>hitBackspace</c>).</summary>
        private bool m_hitBackspace;

        /// <summary>Whether that Backspace deleted a selection (Java <c>hitBackspaceOnSelection</c>).</summary>
        private bool m_hitBackspaceOnSelection;

        /// <summary>Guards the port's own text writes (port-only; Java's document was written directly).</summary>
        private bool m_settingText;

        /// <summary>Whether the component's key events are installed (port-only).</summary>
        private bool m_installed;

        /// <summary>
        /// Creates the document for an adaptor (Java
        /// <c>AutoCompleteDocument(AbstractAutoCompleteAdaptor, boolean, ObjectToStringConverter)</c>).
        /// </summary>
        /// <param name="adaptor">the adaptor of the text component and its items.</param>
        /// <param name="strictMatching"><see langword="true"/> if only list items may be entered.</param>
        /// <param name="stringConverter">the converter used to transform items to strings.</param>
        public AutoCompleteDocument(AbstractAutoCompleteAdaptor adaptor, bool strictMatching,
            ObjectToStringConverter stringConverter)
        {
            m_adaptor = adaptor ?? throw new ArgumentNullException(nameof(adaptor));
            m_strictMatching = strictMatching;
            m_stringConverter = stringConverter ?? ObjectToStringConverter.DefaultImplementation;

            // Handle initially selected object.
            var selected = m_adaptor.GetSelectedItem();
            if (selected is not null)
            {
                SetText(m_stringConverter.GetStringForObject(selected));
            }
        }

        /// <summary>
        /// Creates the document with the default item-to-string converter (Java
        /// <c>AutoCompleteDocument(AbstractAutoCompleteAdaptor, boolean)</c>).
        /// </summary>
        /// <param name="adaptor">the adaptor of the text component and its items.</param>
        /// <param name="strictMatching"><see langword="true"/> if only list items may be entered.</param>
        public AutoCompleteDocument(AbstractAutoCompleteAdaptor adaptor, bool strictMatching)
            : this(adaptor, strictMatching, ObjectToStringConverter.DefaultImplementation)
        {
        }

        /// <summary>Whether only list items may be entered (Java <c>isStrictMatching</c>).</summary>
        public bool IsStrictMatching => m_strictMatching;

        /// <summary>The adaptor the document works with (Java <c>adaptor</c>).</summary>
        public AbstractAutoCompleteAdaptor Adaptor => m_adaptor;

        /// <summary>
        /// Whether Backspace moves the selection instead of deleting, and Delete/Ctrl+X provide error feedback (port-only
        /// flag standing in for the Java input-map rebinding of the strict branch; see the type remarks).
        /// </summary>
        public bool StrictKeyBindings { get; set; }

        /// <summary>The action for the strict-mode Delete/Ctrl+X keys (Java <c>errorFeedbackAction</c> in the input map).</summary>
        public ProvideErrorFeedbackAction? ErrorFeedbackAction { get; set; }

        /// <summary>The action for Backspace in non-strict mode (Java's <c>"nonstrict-backspace"</c> mapping).</summary>
        public NonStrictBackspaceAction? NonStrictBackspace { get; set; }

        /// <summary>The action for Ctrl+Tab (Java's <c>"NextMatchAction"</c> mapping).</summary>
        public NextMatchAction? NextMatch { get; set; }

        /// <summary>
        /// Sets strict mode (Java's document exposes the flag; the port keeps the setter for signature parity).
        /// </summary>
        /// <param name="strictMatching">whether only list items may be entered.</param>
        public void SetStrictMatching(bool strictMatching) => m_strictMatching = strictMatching;

        /// <summary>
        /// Installs the document behaviour on the adaptor's text component (the port's replacement for Java's
        /// <c>textComponent.setDocument(document)</c>).
        /// </summary>
        /// <remarks>
        /// A WinForms <see cref="TextBox"/> owns its text buffer, so the document cannot be installed as a model; instead the
        /// completion listens to <see cref="Control.KeyPress"/> (characters) and <see cref="Control.KeyDown"/> (the remapped
        /// keys) and performs the edits itself — the substitution the ported <see cref="AutoCompletion"/> uses.
        /// </remarks>
        public void Install()
        {
            if (m_installed)
            {
                return;
            }

            m_installed = true;
            var textComponent = m_adaptor.GetTextComponent();
            textComponent.KeyPress += OnKeyPress;
            textComponent.KeyDown += OnKeyDown;
        }

        /// <summary>
        /// Combines an inserted string with the current text and completes it to the matching item (Java
        /// <c>insertString(int, String, AttributeSet)</c>).
        /// </summary>
        /// <param name="offs">the insertion offset.</param>
        /// <param name="str">the inserted text, or <see langword="null"/>.</param>
        public void InsertString(int offs, string? str)
        {
            // Return immediately when selecting an item.
            if (m_selecting)
            {
                return;
            }

            var insert = str ?? string.Empty;
            var textComponent = m_adaptor.GetTextComponent();
            var text = textComponent.Text ?? string.Empty;

            // The document replaced a selection with the typed text; do the same before inserting at the caret.
            if (textComponent.SelectionLength > 0)
            {
                var selectionStart = Math.Clamp(textComponent.SelectionStart, 0, text.Length);
                var selectionLength = Math.Clamp(textComponent.SelectionLength, 0, text.Length - selectionStart);
                text = text.Remove(selectionStart, selectionLength);
                offs = selectionStart;
            }

            offs = Math.Clamp(offs, 0, text.Length);
            var candidate = text.Insert(offs, insert);

            // Look up and select a matching item.
            var item = LookupItem(candidate);
            if (item is null && m_strictMatching)
            {
                // Strict matching: only list items may be entered — undo the insertion and beep.
                ProvideErrorFeedback(textComponent);
                SetText(text);
                HighlightCompletedText(offs);
                return;
            }

            // Non-strict: the typed text itself is the selected "item" when nothing matches.
            item ??= candidate;
            SetSelectedItem(item);
            SetText(m_stringConverter.GetStringForObject(item));

            // Select the completed part so it can be overwritten easily.
            HighlightCompletedText(offs + insert.Length);
        }

        /// <summary>
        /// Removes text; a Backspace does not delete in strict mode, it only moves the selection of the completed text
        /// backwards (Java <c>remove(int, int)</c>).
        /// </summary>
        /// <param name="offs">the removal offset.</param>
        /// <param name="len">the number of characters.</param>
        public void Remove(int offs, int len)
        {
            // Return immediately when selecting an item.
            if (m_selecting)
            {
                return;
            }

            if (m_hitBackspace)
            {
                // User hit Backspace => move the selection backwards; the old item keeps being selected.
                if (offs > 0)
                {
                    if (m_hitBackspaceOnSelection)
                    {
                        offs--;
                    }
                }
                else
                {
                    // User hit Backspace with the cursor positioned on the start => beep.
                    ProvideErrorFeedback(m_adaptor.GetTextComponent());
                }

                HighlightCompletedText(offs);
            }
            else
            {
                // Java: super.remove(offs, len).
                var textComponent = m_adaptor.GetTextComponent();
                var text = textComponent.Text ?? string.Empty;
                var position = Math.Clamp(offs, 0, text.Length);
                var count = Math.Clamp(len, 0, text.Length - position);
                var resulting = count == 0 ? text : text.Remove(position, count);
                SetText(resulting);
                textComponent.SelectionStart = Math.Clamp(position, 0, resulting.Length);
            }
        }

        /// <summary>The current text of the component (Java's document <c>getText()</c>).</summary>
        /// <returns>the text.</returns>
        public string GetText() => m_adaptor.GetTextComponent().Text ?? string.Empty;

        /// <summary>
        /// Writes the text into the component without re-entering the completion (the port's replacement for the document
        /// write Java's <c>super</c> calls performed).
        /// </summary>
        /// <param name="text">the text, or <see langword="null"/>.</param>
        public void SetText(string? text)
        {
            if (m_settingText)
            {
                return;
            }

            m_settingText = true;
            try
            {
                m_adaptor.GetTextComponent().Text = text ?? string.Empty;
            }
            finally
            {
                m_settingText = false;
            }
        }

        /// <summary>
        /// Selects the completed part of the text: the caret goes to the end and then back to
        /// <paramref name="start"/>, leaving the text from there to the end selected (Java
        /// <c>highlightCompletedText</c>).
        /// </summary>
        /// <param name="start">the start of the completed part.</param>
        private void HighlightCompletedText(int start)
        {
            var textComponent = m_adaptor.GetTextComponent();
            var length = GetText().Length;
            // Java: editor.setCaretPosition(getLength()); if (getLength() < start) start = getLength().
            if (length < start)
            {
                start = length;
            }

            // Java: editor.moveCaretPosition(start) — select from start to the end.
            var selectionStart = Math.Clamp(start, 0, length);
            textComponent.SelectionStart = selectionStart;
            textComponent.SelectionLength = length - selectionStart;
        }

        /// <summary>
        /// Selects an item without re-entering the completion (Java <c>setSelectedItem</c>).
        /// </summary>
        /// <param name="item">the item, or <see langword="null"/>.</param>
        private void SetSelectedItem(object? item)
        {
            m_selecting = true;
            try
            {
                m_adaptor.SetSelectedItem(item);
            }
            finally
            {
                m_selecting = false;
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
            var selectedItem = m_adaptor.GetSelectedItem();

            // Only search for a different item if the currently selected one does not match.
            if (selectedItem is not null
                && StartsWithIgnoreCase(m_stringConverter.GetStringForObject(selectedItem), pattern))
            {
                return selectedItem;
            }

            // Iterate over all items.
            for (var i = 0; i < m_adaptor.GetItemCount(); i++)
            {
                var currentItem = m_adaptor.GetItem(i);
                // Does the current item start with the pattern?
                if (currentItem is not null
                    && StartsWithIgnoreCase(m_stringConverter.GetStringForObject(currentItem), pattern))
                {
                    return currentItem;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether <paramref name="str1"/> starts with <paramref name="str2"/>, ignoring case, leading whitespace and
        /// diacritics (the port's <c>startsWithIgnoreCase</c>, as <see cref="AutoCompletion"/> uses it).
        /// </summary>
        /// <param name="str1">the text to test.</param>
        /// <param name="str2">the prefix.</param>
        /// <returns>the flag.</returns>
        private static bool StartsWithIgnoreCase(string? str1, string? str2)
        {
            var s1 = (Compiere.Util.Util.StripDiacritics((str1 ?? string.Empty).ToUpperInvariant()) ?? string.Empty)
                .TrimStart();
            var s2 = (Compiere.Util.Util.StripDiacritics((str2 ?? string.Empty).ToUpperInvariant()) ?? string.Empty)
                .TrimStart();
            return s1.StartsWith(s2, StringComparison.Ordinal);
        }

        /// <summary>
        /// Key-press handler: inserts the typed character through <see cref="InsertString"/> (the port's replacement for the
        /// document insertion hook).
        /// </summary>
        /// <param name="sender">the text component.</param>
        /// <param name="e">the key-press event.</param>
        private void OnKeyPress(object? sender, KeyPressEventArgs e)
        {
            _ = sender;
            // Ignore keys that do not alter the text.
            if (e.Handled || char.IsControl(e.KeyChar))
            {
                return;
            }

            // The port performs the document insert itself, then runs the completion algorithm.
            e.Handled = true;
            m_hitBackspace = false;
            InsertString(m_adaptor.GetTextComponent().SelectionStart, e.KeyChar.ToString());
        }

        /// <summary>
        /// Key-down handler: implements the Java input-map rebindings — Backspace (selection-backward in strict mode, the
        /// non-strict action otherwise), Delete and Ctrl+X (error feedback in strict mode) and Ctrl+Tab
        /// (<see cref="NextMatchAction"/>).
        /// </summary>
        /// <param name="sender">the text component.</param>
        /// <param name="e">the key event.</param>
        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            _ = sender;
            var textComponent = m_adaptor.GetTextComponent();

            // Ctrl+Tab runs through all potential auto completion values (Java: VK_TAB with CTRL_DOWN_MASK).
            if (e.KeyCode == Keys.Tab && e.Control && NextMatch is not null)
            {
                e.SuppressKeyPress = true;
                NextMatch.ActionPerformed();
                return;
            }

            if (StrictKeyBindings)
            {
                switch (e.KeyCode)
                {
                    // Move the selection to the left on VK_BACK_SPACE.
                    case Keys.Back:
                        e.SuppressKeyPress = true;
                        m_hitBackspace = true;
                        m_hitBackspaceOnSelection = textComponent.SelectionLength != 0;
                        if (textComponent.SelectionLength > 0)
                        {
                            textComponent.SelectionLength = 0;
                        }
                        else if (textComponent.SelectionStart > 0)
                        {
                            textComponent.SelectionStart--;
                        }

                        return;

                    // Ignore VK_DELETE and CTRL+VK_X and beep instead when strict matching.
                    case Keys.Delete:
                        e.SuppressKeyPress = true;
                        (ErrorFeedbackAction ?? s_errorFeedbackAction).ActionPerformed(textComponent);
                        return;

                    case Keys.X when e.Control:
                        e.SuppressKeyPress = true;
                        (ErrorFeedbackAction ?? s_errorFeedbackAction).ActionPerformed(textComponent);
                        return;
                }

                return;
            }

            // Leave VK_DELETE and CTRL+VK_X as is.
            if (e.KeyCode != Keys.Back)
            {
                return;
            }

            m_hitBackspace = true;
            m_hitBackspaceOnSelection = textComponent.SelectionLength != 0;
            if (NonStrictBackspace is not null)
            {
                e.SuppressKeyPress = true;
                NonStrictBackspace.ActionPerformed();
                return;
            }

            // Port fallback when the document is used without the decorator: the document's own removal hook.
            e.SuppressKeyPress = true;
            var length = Math.Max(1, textComponent.SelectionLength);
            var offset = textComponent.SelectionLength == 0
                ? Math.Max(0, textComponent.SelectionStart - 1)
                : textComponent.SelectionStart;
            Remove(offset, length);
        }
    }

    /// <summary>
    /// Backspace action of the non-strict mode: moves the selection to the left when the selected item is in the list and
    /// deletes the previous character otherwise. Port of the Java nested class <c>NonStrictBackspaceAction</c> (a
    /// <c>TextAction</c>).
    /// </summary>
    public sealed class NonStrictBackspaceAction
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = 7260685268274438388L;

        /// <summary>The delete-previous-character action (Java <c>backspace</c>).</summary>
        private readonly Action m_backspace;

        /// <summary>The selection-backward action (Java <c>selectionBackward</c>).</summary>
        private readonly Action m_selectionBackward;

        /// <summary>The adaptor (Java <c>adaptor</c>).</summary>
        private readonly AbstractAutoCompleteAdaptor m_adaptor;

        /// <summary>
        /// Creates the action (Java <c>NonStrictBackspaceAction(Action, Action, AbstractAutoCompleteAdaptor)</c>).
        /// </summary>
        /// <param name="backspace">the action that deletes the previous character.</param>
        /// <param name="selectionBackward">the action that moves the selection backwards.</param>
        /// <param name="adaptor">the adaptor of the text component.</param>
        public NonStrictBackspaceAction(Action backspace, Action selectionBackward,
            AbstractAutoCompleteAdaptor adaptor)
        {
            m_backspace = backspace;
            m_selectionBackward = selectionBackward;
            m_adaptor = adaptor;
        }

        /// <summary>
        /// Runs the appropriate action (Java <c>actionPerformed(ActionEvent)</c>).
        /// </summary>
        public void ActionPerformed()
        {
            if (m_adaptor.ListContainsSelectedItem())
            {
                m_selectionBackward();
            }
            else
            {
                m_backspace();
            }
        }
    }

    /// <summary>
    /// Ctrl+Tab action: walks through all potential auto-completion values, filling the field with the next item that starts
    /// with the text before the selection. Port of the Java nested class <c>NextMatchAction</c> (a <c>TextAction</c>).
    /// </summary>
    public sealed class NextMatchAction
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = 2987063701364646859L;

        /// <summary>The text component (Java <c>textComponent</c>).</summary>
        private readonly CTextField m_textComponent;

        /// <summary>The completion document (Java <c>document</c>).</summary>
        private readonly AutoCompleteDocument m_document;

        /// <summary>The adaptor (Java <c>adaptor</c>, <c>final</c>).</summary>
        private readonly AbstractAutoCompleteAdaptor m_adaptor;

        /// <summary>The sorted item texts (Java <c>items</c>).</summary>
        private readonly List<string> m_items;

        /// <summary>The index of the next item to try (Java <c>currentIndex</c>).</summary>
        private int m_currentIndex;

        /// <summary>
        /// Creates the action and snapshots the adaptor's items (Java
        /// <c>NextMatchAction(JTextComponent, AutoCompleteDocument, AbstractAutoCompleteAdaptor)</c>).
        /// </summary>
        /// <param name="textComponent">the text component.</param>
        /// <param name="document">the completion document.</param>
        /// <param name="adaptor">the adaptor of the text component.</param>
        public NextMatchAction(CTextField textComponent, AutoCompleteDocument document,
            AbstractAutoCompleteAdaptor adaptor)
        {
            m_textComponent = textComponent;
            m_document = document;
            m_adaptor = adaptor;
            m_items = new List<string>(adaptor.GetItemCount());
            for (var i = 0; i < adaptor.GetItemCount(); i++)
            {
                var o = adaptor.GetItem(i);
                //	Java casts the item to String; a non-string item would throw there, the port uses its text.
                if (o is null)
                {
                    m_items.Add(string.Empty);
                }
                else
                {
                    m_items.Add(o.ToString() ?? string.Empty);
                }
            }

            //	Java: Collections.sort(items) — the natural String ordering.
            m_items.Sort(StringComparer.Ordinal);
        }

        /// <summary>The item texts the action walks through (Java <c>items</c>).</summary>
        public IReadOnlyList<string> Items => m_items;

        /// <summary>The index of the next item to try (Java <c>currentIndex</c>).</summary>
        public int CurrentIndex => m_currentIndex;

        /// <summary>The completion document the action belongs to (Java <c>document</c>).</summary>
        public AutoCompleteDocument Document => m_document;

        /// <summary>
        /// Returns the next item that starts with <paramref name="start"/>, or <paramref name="start"/> itself when there is
        /// none (Java <c>getNextMatch</c>).
        /// </summary>
        /// <param name="start">the text typed so far.</param>
        /// <returns>the next match, or <paramref name="start"/>.</returns>
        private string GetNextMatch(string start)
        {
            for (var i = m_currentIndex; i < m_items.Count; i++)
            {
                if (m_items[i].ToLowerInvariant().StartsWith(start.ToLowerInvariant(), StringComparison.Ordinal))
                {
                    m_currentIndex = i + 1;
                    return m_items[i];
                }
            }

            m_currentIndex = 0;
            return start;
        }

        /// <summary>
        /// Shows the next match (Java <c>actionPerformed(ActionEvent)</c>).
        /// </summary>
        public void ActionPerformed()
        {
            var target = m_textComponent;
            //	Java's guards: if ((!target.isEditable()) || (!target.isEnabled())) provideErrorFeedback(target); return.
            if (!target.IsReadWrite() || !target.Enabled)
            {
                ProvideErrorFeedback(target);
                return;
            }

            var content = target.Text;
            if (content is not null && target.SelectionStart > 0)
            {
                content = content[..target.SelectionStart];
            }

            if (content is not null)
            {
                target.Text = GetNextMatch(content);
                //	Java: adaptor.markText(content.length()) — the field document's setText is not documented here; the port
                //	writes the text directly and marks the remainder through the adaptor.
                m_adaptor.MarkText(content.Length);
            }
        }
    }

    /// <summary>
    /// The error-feedback action: provides the look-and-feel's error feedback (a beep) for the text component that invoked it.
    /// Port of the Java <c>errorFeedbackAction</c> anonymous <c>TextAction</c>.
    /// </summary>
    public sealed class ProvideErrorFeedbackAction
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = 6251452041316544686L;

        /// <summary>Creates the action (Java's anonymous class had the implicit constructor).</summary>
        public ProvideErrorFeedbackAction()
        {
        }

        /// <summary>
        /// Provides the error feedback for a text component (Java <c>actionPerformed(ActionEvent)</c>).
        /// </summary>
        /// <param name="target">the component that invoked the action, or <see langword="null"/>.</param>
        public void ActionPerformed(Control? target) => ProvideErrorFeedback(target);
    }
}
