using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Password field: a <see cref="TextBox"/> that echoes a mask character and implements the <see cref="CEditor"/>
/// contract. Port of <c>org.compiere.swing.CPassword</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPasswordField</c> → <see cref="TextBox"/> with <see cref="TextBoxBase.UseSystemPasswordChar"/> and
/// <see cref="TextBox.PasswordChar"/> set to <c>'*'</c> (the Java echo character); <c>getPassword</c> →
/// <see cref="Control.Text"/> (WinForms returns the real text).</item>
/// <item><c>setEditable</c>/<c>isEditable</c> → the inverse of <see cref="TextBoxBase.ReadOnly"/>;
/// <c>setBackground(Color)</c> → the <see cref="Control.BackColor"/> override.</item>
/// <item><c>Document</c> has no counterpart (a <see cref="TextBox"/> owns its buffer), so the document constructor keeps
/// an <see cref="object"/> parameter and applies only text/columns.</item>
/// <item><c>columns</c> sets the preferred width through <see cref="TextRenderer"/> (Java's font-metric width).</item>
/// </list>
/// </remarks>
public class CPassword : TextBox, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6516269177469866775L;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The column count (Java constructor parameter).</summary>
    private int m_columns;

    /// <summary>The preferred width derived from the column count, or 0.</summary>
    private int m_preferredWidth;

    /// <summary>Creates an empty password field (Java <c>CPassword()</c>).</summary>
    public CPassword()
    {
        Init();
    }

    /// <summary>Creates a password field with text (Java <c>CPassword(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CPassword(string? text)
    {
        Text = text ?? string.Empty;
        Init();
    }

    /// <summary>Creates an empty password field with a column count (Java <c>CPassword(int)</c>).</summary>
    /// <param name="columns">the column count.</param>
    public CPassword(int columns)
        : this(null, columns)
    {
    }

    /// <summary>Creates a password field with text and a column count (Java <c>CPassword(String, int)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="columns">the column count.</param>
    public CPassword(string? text, int columns)
    {
        Text = text ?? string.Empty;
        SetColumnsInternal(columns);
        Init();
    }

    /// <summary>
    /// Creates a password field with a text model, text and column count (Java <c>CPassword(Document, String, int)</c>).
    /// The model is accepted for signature parity; WinForms forms own their text storage.
    /// </summary>
    /// <param name="document">the Swing document (unused).</param>
    /// <param name="text">the text.</param>
    /// <param name="columns">the column count.</param>
    public CPassword(object? document, string? text, int columns)
    {
        _ = document;
        Text = text ?? string.Empty;
        SetColumnsInternal(columns);
        Init();
    }

    /// <summary>Common init: the Java echo character (Java <c>init</c> is empty in the source; the echo char comes from
    /// <c>JPasswordField</c>, which the port reproduces here).</summary>
    private void Init()
    {
        UIManager.ApplyControlDefaults(this);
        UseSystemPasswordChar = false;
        PasswordChar = '*';
    }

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
        if (ReadOnly == readWrite)
        {
            ReadOnly = !readWrite;
        }

        SetBackground(false);
    }

    /// <summary>Whether the field is editable (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => !ReadOnly;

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

    /// <summary>Sets the value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value) => Text = value?.ToString() ?? string.Empty;

    /// <summary>The value — the real text (Java <c>getValue</c> returns <c>new String(getPassword())</c>).</summary>
    /// <returns>the text.</returns>
    public object? GetValue() => Text;

    /// <summary>The displayed value — the real text, as in Java (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => Text;

    /// <summary>The column count (Java constructor parameter).</summary>
    /// <returns>the columns.</returns>
    public int GetColumns() => m_columns;

    /// <summary>Sets the column count and the preferred width.</summary>
    /// <param name="columns">the columns.</param>
    public void SetColumns(int columns) => SetColumnsInternal(columns);

    private void SetColumnsInternal(int columns)
    {
        m_columns = Math.Max(0, columns);
        if (m_columns <= 0)
        {
            m_preferredWidth = 0;
            return;
        }

        var size = TextRenderer.MeasureText(new string('0', m_columns), Font);
        m_preferredWidth = size.Width + SystemInformation.BorderSize.Width * 2 + 4;
    }

    /// <summary>Returns the preferred size, widened to the column count when one was supplied.</summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        return m_preferredWidth > 0 ? new Size(Math.Max(size.Width, m_preferredWidth), size.Height) : size;
    }

    /// <summary>Keeps the preferred width in step with the font.</summary>
    /// <param name="e">the event.</param>
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        SetColumnsInternal(m_columns);
    }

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
