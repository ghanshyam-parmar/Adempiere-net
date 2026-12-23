using Adempiere.Exceptions;
using Compiere.Drawing;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere check box: a <see cref="CheckBox"/> that implements the <see cref="CEditor"/> contract. Port of
/// <c>org.compiere.swing.CCheckBox</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JCheckBox</c> â†’ <see cref="CheckBox"/>; <c>setBackground(Color)</c> â†’ the <see cref="Control.BackColor"/>
/// override; <c>isSelected</c>/<c>setSelected</c> â†’ <see cref="CheckBox.Checked"/>.</item>
/// <item>Java strips the <c>&amp;</c> mnemonic from the text and registers a <c>Ctrl+Shift+key</c> input map. WinForms
/// renders <c>&amp;x</c> natively, so the text is kept and the character is stored in <see cref="Mnemonic"/>
/// (the same policy as <see cref="CButton"/>); no custom input map is installed.</item>
/// <item>The Java <c>Action</c> constructor has no counterpart (WinForms uses event handlers) and is not carried over.</item>
/// </list>
/// </remarks>
public class CCheckBox : CheckBox, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6115543971487470944L;

    /// <summary>Creates an unselected check box (Java <c>CCheckBox()</c>).</summary>
    public CCheckBox()
    {
        Init();
    }

    /// <summary>Creates an unselected check box with an icon (Java <c>CCheckBox(Icon)</c>).</summary>
    /// <param name="icon">the icon.</param>
    public CCheckBox(Image? icon)
        : this()
    {
        Image = icon;
    }

    /// <summary>Creates a check box with an icon and selection state (Java <c>CCheckBox(Icon, boolean)</c>).</summary>
    /// <param name="icon">the icon.</param>
    /// <param name="selected">the initial state.</param>
    public CCheckBox(Image? icon, bool selected)
        : this(icon)
    {
        Checked = selected;
    }

    /// <summary>Creates an unselected check box with text (Java <c>CCheckBox(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CCheckBox(string? text)
        : this()
    {
        Text = text ?? string.Empty;
    }

    /// <summary>Creates a check box with text and selection state (Java <c>CCheckBox(String, boolean)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="selected">the initial state.</param>
    public CCheckBox(string? text, bool selected)
        : this(text)
    {
        Checked = selected;
    }

    /// <summary>Creates an unselected check box with text and icon (Java <c>CCheckBox(String, Icon)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon.</param>
    public CCheckBox(string? text, Image? icon)
        : this(text)
    {
        Image = icon;
    }

    /// <summary>Creates a check box with text, icon and selection state (Java <c>CCheckBox(String, Icon, boolean)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon.</param>
    /// <param name="selected">the initial state.</param>
    public CCheckBox(string? text, Image? icon, bool selected)
        : this(text, icon)
    {
        Checked = selected;
    }

    /// <summary>Common init: transparent (Java <c>init</c>).</summary>
    private void Init()
    {
        UIManager.ApplyControlDefaults(this);
        //	Java's check box is installed by CompiereCheckBoxUI (look-and-feel defaults, transparent background).
        Compiere.Plaf.CompiereCheckBoxUI.CreateUI(this).InstallDefaults(this);
        //	Java's check box paints its own Metal glyph; WinForms paints a themed box, so the control is owner-drawn and the
        //	glyph/tick come from the shared CompiereWidgetPainter (same sequence the Avalonia client will use).
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        base.BackColor = Color.Transparent;
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        //	Java b.setOpaque(false): the control is UserPaint + AllPaintingInWmPaint, so WinForms does not paint its background and the
        //	surface would stay black. Paint the parent's background first (the check box/radio is transparent over its panel).
        var backgroundColor = Parent?.BackColor ?? BackColor;
        if (backgroundColor == Color.Transparent)
        {
            backgroundColor = SystemColors.Control;
        }

        using (var backgroundBrush = new SolidBrush(backgroundColor))
        {
            e.Graphics.FillRectangle(backgroundBrush, ClientRectangle);
        }

        ArgumentNullException.ThrowIfNull(e);

        //	The glyph state/painting comes from the shared toggle-glyph state (the same type the Avalonia check box will use).
        var painter = new WinFormsPainter(e.Graphics);
        var glyphSize = m_glyph.GlyphSize;
        var glyph = new Rectangle(1, Math.Max(0, (Height - glyphSize) / 2), glyphSize, glyphSize);
        m_glyph.IsRadio = false;
        m_glyph.IsSelected = Checked;
        m_glyph.Enabled = Enabled;
        m_glyph.Paint(painter, glyph);

        var text = Text ?? string.Empty;
        if (text.Length > 0)
        {
            var textBounds = new Rectangle(glyph.Right + 4, 0, Math.Max(0, Width - glyph.Right - 4), Height);
            painter.DrawText(text, WinFormsPainter.FromFont(Font), ForeColor, textBounds, CTextAlign.Left, Enabled);
        }

        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(glyph, -1, -1));
        }
    }

    /// <summary>The shared toggle-glyph state (the same type the Avalonia check box will use).</summary>
    private readonly Compiere.Widgets.CToggleGlyphState m_glyph = new();

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>Whether the control is read-write (Java <c>m_readWrite</c>).</summary>
    private bool m_readWrite = true;

    /// <summary>The last value set, used to decide the "Y"/"N" vs Boolean output (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>The mnemonic character, or <c>'\0'</c> (Java's mnemonic; WinForms uses the <c>&amp;</c> prefix).</summary>
    public char Mnemonic { get; private set; }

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

    /// <summary>Enables or disables the control (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">the flag.</param>
    public void SetReadWrite(bool readWrite)
    {
        if (Enabled != readWrite)
        {
            Enabled = readWrite;
        }

        SetBackground(false);
        m_readWrite = readWrite;
    }

    /// <summary>Whether the control is read-write (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => m_readWrite;

    /// <summary>Ignores the error state, as in Java (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state.</param>
    public void SetBackground(bool error) => _ = error;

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

    /// <summary>Sets the value, interpreting <c>"Y"</c>/<c>"N"</c> and boolean (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value)
    {
        m_value = value;
        var selected = false;
        switch (value)
        {
            case null:
                selected = false;
                break;
            case bool flag:
                selected = flag;
                break;
            default:
                var text = value.ToString();
                if (string.Equals(text, "Y", StringComparison.Ordinal))
                {
                    selected = true;
                }
                else if (string.Equals(text, "N", StringComparison.Ordinal))
                {
                    selected = false;
                }
                else
                {
                    selected = bool.TryParse(text, out var parsed) && parsed;
                }

                break;
        }

        Checked = selected;
    }

    /// <summary>Returns the value as <c>"Y"</c>/<c>"N"</c> or a boolean (Java <c>getValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? GetValue() => m_value is string ? Checked ? "Y" : "N" : Checked;

    /// <summary>Returns the displayed value (Java <c>getDisplay</c>).</summary>
    /// <returns>the display text.</returns>
    public string GetDisplay() => m_value is string ? Checked ? "Y" : "N" : Checked.ToString();

    /// <summary>Sets the text and extracts its mnemonic (Java <c>setText</c>).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value ?? string.Empty;
            var pos = base.Text.IndexOf('&');
            if (pos != -1 && pos + 1 < base.Text.Length)
            {
                var mnemonic = char.ToUpperInvariant(base.Text[pos + 1]);
                if (mnemonic != ' ')
                {
                    Mnemonic = mnemonic;
                }
            }

            if (string.IsNullOrEmpty(Name) && value is not null)
            {
                Name = value;
            }
        }
    }

    /// <summary>Sets the mnemonic character code (Java <c>setMnemonic(int)</c>).</summary>
    /// <param name="mnemonic">the character code.</param>
    public void SetMnemonic(int mnemonic)
    {
        if (mnemonic != 0)
        {
            Mnemonic = (char)mnemonic;
        }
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