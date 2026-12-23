using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere text pane: a scrolling pane around a rich text pane that manages background, opacity and colour consistently.
/// Port of <c>org.compiere.swing.CTextPane</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JScrollPane</c> and wraps a <c>JTextPane</c>, whose default content type is changed to
/// <c>text/html</c>. The port derives from <see cref="Panel"/> with <see cref="ScrollableControl.AutoScroll"/> around a
/// <see cref="RichTextBox"/> and forwards the colour/state calls to it, exactly like <see cref="CTextArea"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextPane</c> → <see cref="RichTextBox"/>: the WinForms rich-text control renders RTF/plain text, <b>not</b>
/// HTML. The content type is kept (<see cref="GetContentType"/>/<see cref="SetContentType"/>) and the text is delivered to
/// the control as plain text; a caller that needs HTML rendering has to host a browser control. This is the one visible
/// fidelity gap of the class and it is recorded here rather than hidden.</item>
/// <item><c>StyledDocument</c> has no counterpart; the document constructor keeps an <see cref="object"/> parameter and
/// applies no content.</item>
/// <item><c>setMargin(Insets)</c> → <see cref="Control.Padding"/>; <c>getCaretPosition</c>/<c>setCaretPosition</c> →
/// <see cref="TextBoxBase.SelectionStart"/>; the listener registrations map to the corresponding .NET events (see
/// <see cref="CTextArea"/> for the same mapping).</item>
/// </list>
/// </remarks>
public class CTextPane : Panel, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -6702310899755509377L;

    private readonly RichTextBox m_textPane;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The content type (Java <c>JTextPane.setContentType</c>); <c>text/html</c> by default, as in Java.</summary>
    private string m_contentType = "text/html";

    /// <summary>Registered input-method handlers (Java <c>InputMethodListener</c>; kept for API completeness).</summary>
    private EventHandler? m_inputMethodListener;

    /// <summary>The input verifier (Java <c>InputVerifier</c>; kept for API completeness).</summary>
    private object? m_inputVerifier;

    /// <summary>Creates a text pane (Java <c>CTextPane()</c>).</summary>
    public CTextPane()
        : this(new RichTextBox())
    {
    }

    /// <summary>Creates a text pane with a styled document (Java <c>CTextPane(StyledDocument)</c>; no counterpart).</summary>
    /// <param name="document">the document (unused).</param>
    public CTextPane(object? document)
        : this()
    {
        _ = document;
    }

    /// <summary>Creates the pane around the given rich text pane (Java <c>CTextPane(JTextPane)</c>).</summary>
    /// <param name="textPane">the inner rich text control.</param>
    public CTextPane(RichTextBox textPane)
    {
        UIManager.ApplyControlDefaults(this);
        m_textPane = textPane;
        base.BackColor = Color.Transparent;
        AutoScroll = true;
        m_textPane.Multiline = true;
        m_textPane.ScrollBars = RichTextBoxScrollBars.Vertical;
        m_textPane.Dock = DockStyle.Fill;
        m_textPane.BorderStyle = BorderStyle.None;
        m_textPane.WordWrap = true;
        Controls.Add(m_textPane);
        //	Java: m_textPane.setContentType("text/html").
        SetContentType("text/html");
    }

    /// <summary>The inner rich text control (Java <c>m_textPane</c>).</summary>
    /// <returns>the control.</returns>
    public RichTextBox GetTextPane() => m_textPane;

    /// <summary>Sets the content type (Java <c>setContentType</c>; see the class remarks about HTML).</summary>
    /// <param name="type">the content type, for example <c>text/html</c>.</param>
    public void SetContentType(string? type) => m_contentType = type ?? string.Empty;

    /// <summary>The content type (Java <c>getContentType</c>).</summary>
    /// <returns>the content type.</returns>
    public string GetContentType() => m_contentType;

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
        if (m_textPane.ReadOnly == readWrite)
        {
            m_textPane.ReadOnly = !readWrite;
        }

        SetBackground(false);
    }

    /// <summary>Whether the field is editable (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => !m_textPane.ReadOnly;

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

    /// <summary>The background colour: forwarded to the inner pane (Java <c>setBackground(Color)</c>).</summary>
    public override Color BackColor
    {
        get => m_textPane?.BackColor ?? base.BackColor;
        set
        {
            if (m_textPane is null)
            {
                base.BackColor = value;
                return;
            }

            if (value.Equals(m_textPane.BackColor))
            {
                return;
            }

            m_textPane.BackColor = value;
        }
    }

    /// <summary>The foreground colour: forwarded to the inner pane (Java <c>setForeground</c>).</summary>
    public override Color ForeColor
    {
        get => m_textPane?.ForeColor ?? base.ForeColor;
        set
        {
            if (m_textPane is null)
            {
                base.ForeColor = value;
                return;
            }

            m_textPane.ForeColor = value;
        }
    }

    /// <summary>Sets the editor value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value) => m_textPane.Text = value?.ToString() ?? string.Empty;

    /// <summary>The editor value (Java <c>getValue</c>).</summary>
    /// <returns>the text.</returns>
    public object? GetValue() => m_textPane.Text;

    /// <summary>The displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => m_textPane.Text;

    /// <summary>Sets the text and moves the caret to the top (Java <c>setText</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetText(string? text)
    {
        m_textPane.Text = text ?? string.Empty;
        m_textPane.SelectionStart = 0;
    }

    /// <summary>The text (Java <c>getText</c>).</summary>
    /// <returns>the text.</returns>
    public string GetText() => m_textPane.Text;

    /// <summary>Sets the caret position (Java <c>setCaretPosition</c>).</summary>
    /// <param name="pos">the position.</param>
    public void SetCaretPosition(int pos)
    {
        m_textPane.SelectionStart = Math.Clamp(pos, 0, m_textPane.TextLength);
        m_textPane.SelectionLength = 0;
    }

    /// <summary>The caret position (Java <c>getCaretPosition</c>).</summary>
    /// <returns>the position.</returns>
    public int GetCaretPosition() => m_textPane.SelectionStart;

    /// <summary>Sets editability (Java <c>setEditable</c>).</summary>
    /// <param name="edit">whether the text is editable.</param>
    public void SetEditable(bool edit) => m_textPane.ReadOnly = !edit;

    /// <summary>Whether the text is editable (Java <c>isEditable</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsEditable() => !m_textPane.ReadOnly;

    /// <summary>Sets the text margin (Java <c>setMargin(Insets)</c>; <c>Insets</c> is <see cref="Padding"/>).</summary>
    /// <param name="m">the insets.</param>
    public void SetMargin(Padding m) => m_textPane.Padding = m;

    /// <summary>Sets opacity of the inner pane (Java <c>setOpaque</c>).</summary>
    /// <param name="isOpaque">the flag.</param>
    public void SetOpaque(bool isOpaque)
    {
        if (m_textPane is null)
        {
            base.BackColor = isOpaque ? SystemColors.Window : Color.Transparent;
            return;
        }

        m_textPane.BackColor = isOpaque ? SystemColors.Window : Color.Transparent;
    }

    /// <summary>Registers a focus handler on the inner pane (Java <c>addFocusListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddFocusListener(EventHandler listener) => m_textPane.GotFocus += listener;

    /// <summary>Registers a mouse handler on the inner pane (Java <c>addMouseListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddMouseListener(MouseEventHandler listener) => m_textPane.MouseClick += listener;

    /// <summary>Registers a key handler on the inner pane (Java <c>addKeyListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void AddKeyListener(KeyEventHandler listener) => m_textPane.KeyDown += listener;

    /// <summary>Registers an input-method handler (Java <c>addInputMethodListener</c>; stored only).</summary>
    /// <param name="listener">the handler.</param>
    public void AddInputMethodListener(EventHandler listener) => m_inputMethodListener += listener;

    /// <summary>The input-method requests: none (Java <c>getInputMethodRequests</c>).</summary>
    /// <returns><see langword="null"/>.</returns>
    public object? GetInputMethodRequests() => null;

    /// <summary>Stores the input verifier (Java <c>setInputVerifier</c>).</summary>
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
