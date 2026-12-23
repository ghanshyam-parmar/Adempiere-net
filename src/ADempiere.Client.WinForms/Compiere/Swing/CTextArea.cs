using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere text area: a scrolling pane around a multi-line text area that manages background, opacity and colour
/// consistently. Port of <c>org.compiere.swing.CTextArea</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JScrollPane</c> and wraps a <c>JTextArea</c>; the port derives from <see cref="Panel"/> with
/// <see cref="ScrollableControl.AutoScroll"/> (its viewport) around a multi-line <see cref="TextBox"/>, and forwards the
/// colour/state calls to that inner text box exactly as Java does. The pane itself stays transparent (Java's
/// <c>setOpaque(false)</c> on the scroll pane and its viewport).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextArea</c> → <see cref="TextBox"/> with <see cref="TextBox.Multiline"/> and
/// <see cref="TextBox.ScrollBars"/>; <c>setLineWrap</c>/<c>setWrapStyleWord</c> → <see cref="TextBox.WordWrap"/>
/// (WinForms has a single wrap setting, so both Java flags are stored and either one enables wrapping).</item>
/// <item><c>Document</c> has no counterpart (the text box owns its buffer); the document constructors keep an
/// <see cref="object"/> parameter and apply only the text.</item>
/// <item><c>getCaretPosition</c>/<c>setCaretPosition</c> → <see cref="TextBoxBase.SelectionStart"/>;
/// <c>setMargin(Insets)</c> → <see cref="Control.Padding"/>.</item>
/// <item><c>addFocusListener</c>/<c>addMouseListener</c>/<c>addKeyListener</c> register a single .NET event handler on the
/// inner text box (Swing's <c>FocusListener</c>/<c>MouseListener</c>/<c>KeyListener</c> each bundle several callbacks;
/// callers subscribe to the specific WinForms event when they need more than one).</item>
/// <item><c>InputMethodListener</c>/<c>InputMethodRequests</c>/<c>InputVerifier</c> have no counterpart: the listener list
/// and the verifier are stored so the API is complete, and <see cref="GetInputMethodRequests"/> returns
/// <see langword="null"/> as it does for a component without an input method.</item>
/// </list>
/// </remarks>
public class CTextArea : Panel, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6208738910767859872L;

    private readonly TextBox m_textArea;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The stored column count (Java delegates it to the text area).</summary>
    private int m_columns;

    /// <summary>The stored row count (Java delegates it to the text area).</summary>
    private int m_rows;

    /// <summary>Whether line wrapping is on (Java <c>setLineWrap</c>).</summary>
    private bool m_lineWrap = true;

    /// <summary>Whether wrapping breaks at word boundaries (Java <c>setWrapStyleWord</c>).</summary>
    private bool m_wrapStyleWord = true;

    /// <summary>Registered input-method handlers (Java <c>InputMethodListener</c>; kept for API completeness).</summary>
    private EventHandler? m_inputMethodListener;

    /// <summary>The input verifier (Java <c>InputVerifier</c>; kept for API completeness).</summary>
    private object? m_inputVerifier;

    /// <summary>Creates an empty text area (Java <c>CTextArea()</c>).</summary>
    public CTextArea()
        : this(new TextBox())
    {
    }

    /// <summary>Creates a text area with text (Java <c>CTextArea(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CTextArea(string? text)
        : this(new TextBox { Text = text ?? string.Empty })
    {
    }

    /// <summary>Creates an empty text area with rows and columns (Java <c>CTextArea(int, int)</c>).</summary>
    /// <param name="rows">the row count.</param>
    /// <param name="columns">the column count.</param>
    public CTextArea(int rows, int columns)
        : this(new TextBox())
    {
        SetRows(rows);
        SetColumns(columns);
    }

    /// <summary>Creates a text area with text, rows and columns (Java <c>CTextArea(String, int, int)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="rows">the row count.</param>
    /// <param name="columns">the column count.</param>
    public CTextArea(string? text, int rows, int columns)
        : this(new TextBox { Text = text ?? string.Empty })
    {
        SetRows(rows);
        SetColumns(columns);
    }

    /// <summary>Creates a text area with a document (Java <c>CTextArea(Document)</c>; the model has no counterpart).</summary>
    /// <param name="document">the document (unused).</param>
    public CTextArea(object? document)
        : this()
    {
        _ = document;
    }

    /// <summary>Creates a text area with a document, text, rows and columns (Java <c>CTextArea(Document, String, int, int)</c>).</summary>
    /// <param name="document">the document (unused).</param>
    /// <param name="text">the text.</param>
    /// <param name="rows">the row count.</param>
    /// <param name="columns">the column count.</param>
    public CTextArea(object? document, string? text, int rows, int columns)
        : this(text, rows, columns)
    {
        _ = document;
    }

    /// <summary>Creates the pane around the given text area (Java <c>CTextArea(JTextArea)</c>).</summary>
    /// <param name="textArea">the inner text area.</param>
    public CTextArea(TextBox textArea)
    {
        UIManager.ApplyControlDefaults(this);
        m_textArea = textArea;
        base.BackColor = Color.Transparent;
        AutoScroll = true;
        m_textArea.Multiline = true;
        m_textArea.ScrollBars = ScrollBars.Vertical;
        m_textArea.Dock = DockStyle.Fill;
        m_textArea.BorderStyle = BorderStyle.None;
        m_textArea.WordWrap = true;
        Controls.Add(m_textArea);
    }

    /// <summary>The inner text area (Java <c>m_textArea</c>).</summary>
    /// <returns>the text box.</returns>
    public TextBox GetTextArea() => m_textArea;

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">the flag.</param>
    public void SetMandatory(bool mandatory)
    {
        m_mandatory = mandatory;
        SetBackground(false);
    }

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_mandatory;

    /// <summary>Enables or disables editing (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">whether the field is editable.</param>
    public void SetReadWrite(bool readWrite)
    {
        if (m_textArea.ReadOnly == readWrite)
        {
            m_textArea.ReadOnly = !readWrite;
        }

        SetBackground(false);
    }

    /// <summary>Whether the field is editable (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => !m_textArea.ReadOnly;

    /// <summary>Sets the background by edit/mandatory/error state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state.</param>
    public void SetBackground(bool error)
    {
        if (error)
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Error();
        }
        else if (!IsReadWrite())
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
        }
        else if (m_mandatory)
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Mandatory();
        }
        else
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        }
    }

    /// <summary>
    /// The background colour: forwarded to the inner text area, as in Java (Java <c>setBackground(Color)</c>); the pane's
    /// own background stays transparent.
    /// </summary>
    public override Color BackColor
    {
        get => m_textArea?.BackColor ?? base.BackColor;
        set
        {
            if (m_textArea is null)
            {
                base.BackColor = value;
                return;
            }

            if (value.Equals(m_textArea.BackColor))
            {
                return;
            }

            m_textArea.BackColor = value;
        }
    }

    /// <summary>The foreground colour: forwarded to the inner text area (Java <c>setForeground</c>).</summary>
    public override Color ForeColor
    {
        get => m_textArea?.ForeColor ?? base.ForeColor;
        set
        {
            if (m_textArea is null)
            {
                base.ForeColor = value;
                return;
            }

            m_textArea.ForeColor = value;
        }
    }

    /// <summary>Sets the editor value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value) => m_textArea.Text = value?.ToString() ?? string.Empty;

    /// <summary>The editor value (Java <c>getValue</c>).</summary>
    /// <returns>the text.</returns>
    public object? GetValue() => m_textArea.Text;

    /// <summary>The displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_textArea.Text;

    /// <summary>Sets the text and moves the caret to the top (Java <c>setText</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetText(string? text)
    {
        m_textArea.Text = text ?? string.Empty;
        m_textArea.SelectionStart = 0;
    }

    /// <summary>The text (Java <c>getText</c>).</summary>
    /// <returns>the text.</returns>
    public string GetText() => m_textArea.Text;

    /// <summary>Appends text (Java <c>append</c>).</summary>
    /// <param name="text">the text.</param>
    public void Append(string? text)
    {
        if (text is null)
        {
            return;
        }

        m_textArea.AppendText(text);
    }

    /// <summary>Sets the column count (Java <c>setColumns</c>).</summary>
    /// <param name="cols">the columns.</param>
    public void SetColumns(int cols) => m_columns = Math.Max(0, cols);

    /// <summary>The column count (Java <c>getColumns</c>).</summary>
    /// <returns>the columns.</returns>
    public int GetColumns() => m_columns;

    /// <summary>Sets the row count (Java <c>setRows</c>).</summary>
    /// <param name="rows">the rows.</param>
    public void SetRows(int rows) => m_rows = Math.Max(0, rows);

    /// <summary>The row count (Java <c>getRows</c>).</summary>
    /// <returns>the rows.</returns>
    public int GetRows() => m_rows;

    /// <summary>Sets the caret position (Java <c>setCaretPosition</c>).</summary>
    /// <param name="pos">the position.</param>
    public void SetCaretPosition(int pos)
    {
        var clamped = Math.Clamp(pos, 0, m_textArea.TextLength);
        m_textArea.SelectionStart = clamped;
        m_textArea.SelectionLength = 0;
    }

    /// <summary>The caret position (Java <c>getCaretPosition</c>).</summary>
    /// <returns>the position.</returns>
    public int GetCaretPosition() => m_textArea.SelectionStart;

    /// <summary>Sets editability (Java <c>setEditable</c>).</summary>
    /// <param name="edit">whether the text is editable.</param>
    public void SetEditable(bool edit) => m_textArea.ReadOnly = !edit;

    /// <summary>Whether the text is editable (Java <c>isEditable</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsEditable() => !m_textArea.ReadOnly;

    /// <summary>Sets line wrapping (Java <c>setLineWrap</c>).</summary>
    /// <param name="wrap">the flag.</param>
    public void SetLineWrap(bool wrap)
    {
        m_lineWrap = wrap;
        m_textArea.WordWrap = m_lineWrap || m_wrapStyleWord;
    }

    /// <summary>Whether line wrapping is on (Java <c>getLineWrap</c>).</summary>
    /// <returns>the flag.</returns>
    public bool GetLineWrap() => m_lineWrap;

    /// <summary>Sets word-boundary wrapping (Java <c>setWrapStyleWord</c>).</summary>
    /// <param name="word">the flag.</param>
    public void SetWrapStyleWord(bool word)
    {
        m_wrapStyleWord = word;
        m_textArea.WordWrap = m_lineWrap || m_wrapStyleWord;
    }

    /// <summary>Whether wrapping breaks at words (Java <c>getWrapStyleWord</c>).</summary>
    /// <returns>the flag.</returns>
    public bool GetWrapStyleWord() => m_wrapStyleWord;

    /// <summary>Sets opacity of the inner text area (Java <c>setOpaque</c>).</summary>
    /// <param name="isOpaque">the flag.</param>
    public void SetOpaque(bool isOpaque)
    {
        if (m_textArea is null)
        {
            base.BackColor = isOpaque ? SystemColors.Window : Color.Transparent;
            return;
        }

        m_textArea.BackColor = isOpaque ? SystemColors.Window : Color.Transparent;
    }

    /// <summary>Sets the text margin (Java <c>setMargin(Insets)</c>; <c>Insets</c> is <see cref="Padding"/>).</summary>
    /// <param name="m">the insets.</param>
    public void SetMargin(Padding m) => m_textArea.Padding = m;

    /// <summary>Registers a focus handler on the inner text area (Java <c>addFocusListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddFocusListener(EventHandler listener) => m_textArea.GotFocus += listener;

    /// <summary>Registers a mouse handler on the inner text area (Java <c>addMouseListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddMouseListener(MouseEventHandler listener) => m_textArea.MouseClick += listener;

    /// <summary>Registers a key handler on the inner text area (Java <c>addKeyListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddKeyListener(KeyEventHandler listener) => m_textArea.KeyDown += listener;

    /// <summary>Registers an input-method handler (Java <c>addInputMethodListener</c>; stored only).</summary>
    /// <param name="listener">the handler.</param>
    public void AddInputMethodListener(EventHandler listener) => m_inputMethodListener += listener;

    /// <summary>The input-method requests: none, as there is no input method (Java <c>getInputMethodRequests</c>).</summary>
    /// <returns><see langword="null"/>.</returns>
    public object? GetInputMethodRequests() => null;

    /// <summary>Stores the input verifier (Java <c>setInputVerifier</c>; WinForms validates through
    /// <c>Validating</c>).</summary>
    /// <param name="verifier">the verifier.</param>
    public void SetInputVerifier(object? verifier) => m_inputVerifier = verifier;

    /// <summary>Not used (Java <c>propertyChange</c> override is empty).</summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt) => _ = evt;

    /// <summary>Registers a value-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener) => _ = listener;

    /// <summary>Registers a vetoable-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => _ = listener;

    /// <summary>The field this editor shows: none, as in Java.</summary>
    /// <returns><see langword="null"/>.</returns>
    public GridField? GetField() => null;
}
