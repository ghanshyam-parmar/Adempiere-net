using System.Diagnostics.CodeAnalysis;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere text field: a <see cref="TextBox"/> that colours itself by edit/mandatory/error state and implements the
/// <see cref="CEditor"/> contract. Port of <c>org.compiere.swing.CTextField</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextField</c> â†’ <see cref="TextBox"/>; <c>setEditable</c>/<c>isEditable</c> â†’ the inverse of
/// <see cref="TextBoxBase.ReadOnly"/>.</item>
/// <item><c>setBackground(Color)</c> â†’ the <see cref="Control.BackColor"/> override.</item>
/// <item><c>Document</c> has no WinForms counterpart (a <see cref="TextBox"/> owns its text buffer), so the
/// <c>CTextField(Document, String, int)</c> constructor is kept with an <see cref="object"/> first parameter and applies
/// only the text and column count.</item>
/// <item><c>columns</c> sets the preferred width through <see cref="TextRenderer.MeasureText(IDeviceContext, string, Font)"/>
/// (the WinForms equivalent of the font-metric width Java computes).</item>
/// <item><c>KeyListener.keyPressed/keyReleased/keyTyped</c> become the <c>KeyPressed</c>/<c>KeyReleased</c>/<c>KeyTyped</c>
/// methods raised from the WinForms key events; they are empty, as in Java.</item>
/// <item><c>PropertyChangeEvent</c> is the ported <see cref="Compiere.Util.PropertyChangeEvent"/>;
/// <c>addValueChangeListener</c>/<c>getField</c> are no-ops that return <see langword="null"/>, as in Java.</item>
/// </list>
/// </remarks>
public class CTextField : TextBox, CEditor
{
    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The old value kept for comparison (Java <c>m_oldValue</c>).</summary>
    private object? m_oldValue;

    /// <summary>The column count (Java constructor parameter).</summary>
    private int m_columns;

    /// <summary>The border (Java <c>JComponent.border</c>).</summary>
    private Border? m_border;

    /// <summary>Sets the border; its insets become the field padding (Java <c>setBorder</c>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public void SetBorder(Border? border)
    {
        m_border = border;
        BorderSupport.Apply(this, border);
    }

    /// <summary>The border, or <see langword="null"/> (Java <c>getBorder</c>).</summary>
    /// <returns>the border.</returns>
    public Border? GetBorder() => m_border;

    /// <summary>Creates an empty text field (Java <c>CTextField()</c>).</summary>
    public CTextField()
    {
        Init();
    }

    /// <summary>Creates a text field with text (Java <c>CTextField(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CTextField(string? text)
    {
        Text = text ?? string.Empty;
        Init();
    }

    /// <summary>Creates an empty text field with a column count (Java <c>CTextField(int)</c>).</summary>
    /// <param name="columns">the column count.</param>
    public CTextField(int columns)
        : this(null, columns)
    {
    }

    /// <summary>Creates a text field with text and a column count (Java <c>CTextField(String, int)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="columns">the column count.</param>
    public CTextField(string? text, int columns)
    {
        Text = text ?? string.Empty;
        SetColumnsInternal(columns);
        Init();
    }

    /// <summary>
    /// Creates a text field with a text model, text and column count (Java <c>CTextField(Document, String, int)</c>). The
    /// model is accepted for signature parity; WinForms forms own their text storage.
    /// </summary>
    /// <param name="document">the Swing document (unused).</param>
    /// <param name="text">the text.</param>
    /// <param name="columns">the column count.</param>
    public CTextField(object? document, string? text, int columns)
    {
        _ = document;
        Text = text ?? string.Empty;
        SetColumnsInternal(columns);
        Init();
    }

    /// <summary>Common init: field background and old value (Java <c>init</c>).</summary>
    private void Init()
    {
        UIManager.ApplyControlDefaults(this);
        BorderSupport.Attach(this, () => m_border);
        SetBackground(false);
        Set_oldValue();
    }

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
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
        if (ReadOnly == readWrite)
        {
            ReadOnly = !readWrite;
        }

        SetBackground(false);
    }

    /// <summary>Whether the field is editable (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => !ReadOnly;

    /// <summary>
    /// Sets the background according to the error, read-only and mandatory state (Java <c>setBackground(boolean)</c>).
    /// </summary>
    /// <param name="error">whether the value is in error.</param>
    /// <summary>The shared field state (the same type the Avalonia field uses).</summary>
    private readonly Compiere.Widgets.CTextFieldState m_state = new();

    public void SetBackground(bool error)
    {
        //	The state->background mapping comes from the shared CTextFieldState (the same type the Avalonia field uses); the WinForms
        //	control keeps its own editing internals.
        m_state.State = error
            ? Compiere.Widgets.CFieldState.Error
            : !IsReadWrite()
                ? Compiere.Widgets.CFieldState.Inactive
                : m_mandatory ? Compiere.Widgets.CFieldState.Mandatory : Compiere.Widgets.CFieldState.Normal;
        BackColor = m_state.Background;
    }

    /// <summary>The background colour (Java <c>setBackground(Color)</c> ignores an unchanged value).</summary>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            if (value.Equals(base.BackColor))
            {
                return;
            }

            base.BackColor = value;
        }
    }

    /// <summary>Sets the editor value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value) => Text = value?.ToString() ?? string.Empty;

    /// <summary>The editor value (Java <c>getValue</c>).</summary>
    /// <returns>the text.</returns>
    public object? GetValue() => Text;

    /// <summary>The displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => Text;

    /// <summary>The column count (Java constructor parameter).</summary>
    /// <returns>the columns.</returns>
    public int GetColumns() => m_columns;

    /// <summary>Sets the column count and the preferred width (Java <c>JTextField(columns)</c>).</summary>
    /// <param name="columns">the columns.</param>
    public void SetColumns(int columns) => SetColumnsInternal(columns);

    /// <summary>Stores the column count and applies the preferred width.</summary>
    /// <param name="columns">the columns.</param>
    private void SetColumnsInternal(int columns)
    {
        m_columns = Math.Max(0, columns);
        ApplyPreferredWidth();
    }

    /// <summary>The preferred width derived from the column count, or 0.</summary>
    private int m_preferredWidth;

    /// <summary>Computes the preferred width from the column count and the current font.</summary>
    private void ApplyPreferredWidth()
    {
        if (m_columns <= 0)
        {
            m_preferredWidth = 0;
            return;
        }

        var size = TextRenderer.MeasureText(new string('0', m_columns), Font);
        m_preferredWidth = size.Width + SystemInformation.BorderSize.Width * 2 + 4;
    }

    /// <summary>
    /// Returns the preferred size, widened to the column count when one was supplied (Java's font-metric column width).
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        return m_preferredWidth > 0 ? new Size(Math.Max(size.Width, m_preferredWidth), size.Height) : size;
    }

    /// <summary>Keeps the preferred width in step with the font (Java's column width follows its font).</summary>
    /// <param name="e">the event.</param>
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplyPreferredWidth();
    }

    /// <summary>Key pressed â€” empty, as in Java.</summary>
    /// <param name="e">the event.</param>
    public void KeyPressed(KeyEventArgs e)
    {
        _ = e;
    }

    /// <summary>Key released â€” empty, as in Java.</summary>
    /// <param name="e">the event.</param>
    public void KeyReleased(KeyEventArgs e)
    {
        _ = e;
    }

    /// <summary>Key typed â€” empty, as in Java.</summary>
    /// <param name="e">the event.</param>
    public void KeyTyped(KeyPressEventArgs e)
    {
        _ = e;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        KeyPressed(e);
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        KeyReleased(e);
    }

    /// <inheritdoc />
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        KeyTyped(e);
    }

    /// <summary>Sets the old value to the current value (Java <c>set_oldValue</c>).</summary>
    public void Set_oldValue() => m_oldValue = GetValue();

    /// <summary>The old value (Java <c>get_oldValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Whether the value differs from the old value (Java <c>hasChanged</c>).</summary>
    /// <returns>the flag.</returns>
    public bool HasChanged()
    {
        var current = GetValue();
        if (current is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>Not used (Java <c>propertyChange</c> override is empty).</summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(Compiere.Util.PropertyChangeEvent evt)
    {
        _ = evt;
    }

    /// <summary>Registers a value-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>Registers a vetoable-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>The field this editor shows: none, as in Java.</summary>
    /// <returns><see langword="null"/>.</returns>
    public GridField? GetField() => null;
}
