using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere button: a <see cref="Button"/> that also carries a <see cref="CompiereColor"/> background and satisfies the
/// <see cref="CEditor"/> contract. Port of <c>org.compiere.swing.CButton</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JButton</c> â†’ <see cref="Button"/>. Java's <c>setBackground(Color)</c> override becomes an override of
/// <see cref="Control.BackColor"/>; <c>getBackground()</c> becomes <see cref="Control.BackColor"/>.</item>
/// <item><c>setText(String)</c> keeps Java's mnemonic handling in spirit: WinForms already treats <c>&amp;x</c> in
/// <see cref="Control.Text"/> as the mnemonic, so the <c>&amp;</c> is left in place (Java stripped it and called
/// <c>setMnemonic</c>) and the character is also stored in <see cref="Mnemonic"/>.</item>
/// <item><c>setMnemonic(int)</c> cannot register the Java <c>Ctrl+Alt+key</c> input map (that is Swing's
/// <c>InputMap</c>/<c>ActionMap</c>); the port stores the mnemonic character and applies it as the <c>&amp;</c> prefix.</item>
/// <item><c>Icon</c> â†’ <see cref="Control.Image"/>, <c>Action</c> â†’ no counterpart (the WinForms equivalent is an event
/// handler), so the Java <c>Action</c> constructor is not carried over; the other four constructors are.</item>
/// <item><c>setName</c>/<c>getName</c> â†’ <see cref="Control.Name"/>.</item>
/// </list>
/// </remarks>
public class CButton : Button, CEditor
{
    /// <summary>Creates a button with no text or icon (Java <c>CButton()</c>).</summary>
    public CButton()
        : this(null, null)
    {
    }

    /// <summary>Creates a button with an icon (Java <c>CButton(Icon)</c>).</summary>
    /// <param name="icon">the icon.</param>
    public CButton(Image? icon)
        : this(null, icon)
    {
    }

    /// <summary>Creates a button with text (Java <c>CButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CButton(string? text)
        : this(text, null)
    {
    }

    /// <summary>Creates a button with text and icon (Java <c>CButton(String, Icon)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon.</param>
    public CButton(string? text, Image? icon)
    {
        UIManager.ApplyControlDefaults(this);
        //	Java's JButton is painted by its ComponentUI (CompiereButtonUI extends MetalButtonUI) and derives its size from
        //	the text/icon plus the border insets and its margin. The port paints the sameway: owner-drawn through the
        //	ported CompiereButtonUI (background + 3D bevel) and the Swing text/icon layout, with AutoSize replacing the
        //	AWT preferred-size computation.
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        TextImageRelation = TextImageRelation.ImageBeforeText;
        ImageAlign = ContentAlignment.MiddleLeft;
        TextAlign = ContentAlignment.MiddleCenter;
        Image = icon;
        SetTextInternal(text, false);
        BorderSupport.Attach(this, () => m_border);
    }

    /// <summary>
    /// Paints the button like Swing's <c>CompiereButtonUI.update</c> + <c>MetalButtonUI.paint</c>: the theme background and
    /// the 3D bevel come from the ported look-and-feel delegate, then the icon and the text are laid out centred with the
    /// Swing gap, followed by the focus rectangle.
    /// </summary>
    /// <param name="e">the paint arguments.</param>
    /// <summary>
    /// Preferred size clamped to the control's <see cref="Control.MinimumSize"/>/<see cref="Control.MaximumSize"/>: WinForms only applies
    /// those clamps to the base implementation, and an owner-drawn <c>CButton</c> that reports the icon size would otherwise ignore a
    /// fixed <c>BUTTON_SIZE</c> in a <see cref="ToolStripControlHost"/>.
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the clamped preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        var width = Math.Max(size.Width, MinimumSize.Width);
        var height = Math.Max(size.Height, MinimumSize.Height);
        if (MaximumSize.Width > 0)
        {
            width = Math.Min(width, MaximumSize.Width);
        }

        if (MaximumSize.Height > 0)
        {
            height = Math.Min(height, MaximumSize.Height);
        }

        return new Size(width, height);
    }


    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        //	The Java paint chain comes from the shared widget state (Compiere.Widgets.CButtonState), the same type the
        //	Avalonia button embeds: background, 3D bevel, icon + text, focus rectangle.
        var painter = new WinFormsPainter(e.Graphics);
        using var icon = Image is null ? null : WinFormsImage.FromImage(Image);
        m_state.Text = Text;
        m_state.Font = WinFormsPainter.FromFont(Font);
        m_state.Icon = icon;
        m_state.Pressed = Capture;
        m_state.Focused = Focused && ShowFocusCues;
        m_state.Enabled = Enabled;
        m_state.Paint(painter, ClientRectangle);
    }

    /// <summary>The shared widget state (the same type the Avalonia button uses).</summary>
    private readonly Compiere.Widgets.CButtonState m_state = new();

    /// <summary>The border (Java <c>JComponent.border</c>).</summary>
    private Border? m_border;

    /// <summary>Sets the border; its insets become the button padding (Java <c>setBorder</c>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public void SetBorder(Border? border)
    {
        m_border = border;
        BorderSupport.Apply(this, border);
    }

    /// <summary>The border, or <see langword="null"/> (Java <c>getBorder</c>).</summary>
    /// <returns>the border.</returns>
    public Border? GetBorder() => m_border;

    /// <summary>
    /// The background colour. Setting it also updates the <see cref="CompiereColor"/> background, like Java's
    /// <c>setBackground(Color)</c>.
    /// </summary>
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
            SetBackgroundColor(new CompiereColor(value));
            Invalidate();
        }
    }

    /// <summary>Sets the background according to the error state â€” a no-op, as in Java (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state.</param>
    public void SetBackground(bool error)
    {
        _ = error;
    }

    /// <summary>Sets the standard background (Java <c>setBackgroundColor()</c>).</summary>
    public void SetBackgroundColor() => SetBackgroundColor(null);

    /// <summary>
    /// Sets the <see cref="CompiereColor"/> background; <see langword="null"/> restores the standard one (Java
    /// <c>setBackgroundColor(CompiereColor)</c>).
    /// </summary>
    /// <param name="bg">the background, or <see langword="null"/>.</param>
    public void SetBackgroundColor(CompiereColor? bg)
    {
        bg ??= new CompiereColor(global::Adempiere.Plaf.AdempierePLAF.GetFormBackground());
        ClientProperties.Put(this, CompiereLookAndFeel.BACKGROUND, bg);
        base.BackColor = bg.GetFlatColor();
        Invalidate();
    }

    /// <summary>The <see cref="CompiereColor"/> background, or <see langword="null"/> (Java <c>getBackgroundColor</c>).</summary>
    /// <returns>the background.</returns>
    public CompiereColor? GetBackgroundColor()
    {
        try
        {
            return ClientProperties.Get<CompiereColor>(this, CompiereLookAndFeel.BACKGROUND);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("CButton - ClientProperty: " + exception.Message);
        }

        return null;
    }

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>Whether the button is read-write (Java <c>m_readWrite</c>).</summary>
    private bool m_readWrite = true;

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

    /// <summary>Enables or disables the button (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">whether it accepts input.</param>
    public void SetReadWrite(bool readWrite)
    {
        if (Enabled != readWrite)
        {
            Enabled = readWrite;
        }

        m_readWrite = readWrite;
    }

    /// <summary>Whether the button accepts input (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => m_readWrite;

    /// <summary>Sets the value as the button text (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value) => SetTextInternal(value?.ToString(), false);

    /// <summary>The button text as the value (Java <c>getValue</c>).</summary>
    /// <returns>the text.</returns>
    public object? GetValue() => Text;

    /// <summary>The display text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => Text;

    /// <summary>The mnemonic character, or <c>'\0'</c> when none (Java's mnemonic; WinForms uses the <c>&amp;</c> prefix).</summary>
    public char Mnemonic { get; private set; }

    /// <summary>The action command (Java <c>setActionCommand</c>); the port stores it and defaults the name to it.</summary>
    public string ActionCommand
    {
        get => m_actionCommand;
        set
        {
            m_actionCommand = value;
            if (Name.Length == 0 && !string.IsNullOrEmpty(value))
            {
                Name = value;
            }
        }
    }

    private string m_actionCommand = string.Empty;

    /// <summary>Sets the text and extracts the mnemonic (Java <c>setText</c>).</summary>
    /// <param name="text">the text.</param>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set => SetTextInternal(value, true);
    }

    /// <summary>Sets the tooltip text and extracts the mnemonic (Java <c>setToolTipText</c>).</summary>
    /// <remarks>
    /// <see cref="Control"/> has no tooltip property of its own (WinForms uses a <see cref="ToolTip"/> provider), so the
    /// port stores the text and keeps the same mnemonic handling and name defaulting as Java.
    /// </remarks>
    public string ToolTipText
    {
        get => m_toolTipText;
        set
        {
            var text = value;
            if (text is not null)
            {
                var pos = text.IndexOf('&');
                if (pos != -1 && pos + 1 < text.Length)
                {
                    var mnemonic = char.ToUpperInvariant(text[pos + 1]);
                    if (mnemonic != ' ')
                    {
                        SetMnemonic(mnemonic);
                        text = text.Remove(pos, 1);
                    }
                }
            }

            m_toolTipText = text ?? string.Empty;
            if (Name.Length == 0 && text is not null)
            {
                Name = text;
            }
        }
    }

    private string m_toolTipText = string.Empty;

    /// <summary>
    /// Sets the mnemonic character (Java <c>setMnemonic(int)</c>). WinForms has no input map for <c>Ctrl+Alt+key</c>, so
    /// the character is stored and reflected in the text by <see cref="ApplyMnemonic"/>.
    /// </summary>
    /// <param name="mnemonic">the mnemonic character code.</param>
    public void SetMnemonic(int mnemonic)
    {
        if (mnemonic == 0)
        {
            return;
        }

        SetMnemonic((char)mnemonic);
    }

    /// <summary>Sets the mnemonic character (Java <c>setMnemonic(char)</c>).</summary>
    /// <param name="mnemonic">the character.</param>
    public void SetMnemonic(char mnemonic)
    {
        Mnemonic = mnemonic;
    }

    /// <summary>Sets the value-change listener â€” not used, as in Java.</summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>Registers a vetoable-change listener (Java <c>propertyChange</c> is a no-op; the handler is kept for the contract).</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>Not used (Java <c>propertyChange</c> override is empty).</summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(Compiere.Util.PropertyChangeEvent evt)
    {
        _ = evt;
    }

    /// <summary>The field this editor shows: none, as in Java (Java <c>getField</c> returns <see langword="null"/>).</summary>
    /// <returns><see langword="null"/>.</returns>
    public GridField? GetField() => null;

    /// <summary>
    /// Sets the text without re-entering the override, optionally extracting the mnemonic (Java <c>setText</c>).
    /// </summary>
    /// <param name="text">the text.</param>
    /// <param name="extractMnemonic">whether to read the <c>&amp;</c> mnemonic.</param>
    private void SetTextInternal(string? text, bool extractMnemonic)
    {
        //	Java renders HTML button text through BasicHTML too (JButton.setText("<html>...")): convert first, like Swing does.
        text = Compiere.Swing.HtmlText.ToPlainText(text);
        if (string.IsNullOrEmpty(text))
        {
            base.Text = string.Empty;
            return;
        }

        if (extractMnemonic)
        {
            var pos = text.IndexOf('&');
            if (pos != -1 && pos + 1 < text.Length)
            {
                var mnemonic = char.ToUpperInvariant(text[pos + 1]);
                if (mnemonic != ' ')
                {
                    SetMnemonic(mnemonic);
                }
            }
        }

        base.Text = text;
        if (Name.Length == 0)
        {
            Name = text;
        }
    }
}