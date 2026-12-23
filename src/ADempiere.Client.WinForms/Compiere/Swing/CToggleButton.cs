using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere colour toggle button: a push-button style toggle that carries a <see cref="CompiereColor"/> background and
/// implements the <see cref="CEditor"/> contract. Port of <c>org.compiere.swing.CToggleButton</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JToggleButton</c> → <see cref="CheckBox"/> with <see cref="Appearance.Button"/> (the WinForms toggle-button
/// rendering); <c>isSelected</c>/<c>setSelected</c> → <see cref="CheckBox.Checked"/>.</item>
/// <item><c>setBackground(Color)</c> → the <see cref="Control.BackColor"/> override; the Java <c>Action</c> constructor has
/// no counterpart and is not carried over.</item>
/// <item><c>putClientProperty</c> → <see cref="ClientProperties"/>; <c>setOpaque(true)</c> → an opaque background (the flat
/// colour of the <see cref="CompiereColor"/>).</item>
/// </list>
/// </remarks>
public class CToggleButton : CheckBox, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -3527812520795669992L;

    /// <summary>Creates an unselected toggle button with no text or icon (Java <c>CToggleButton()</c>).</summary>
    public CToggleButton()
        : this(null, null, false)
    {
    }

    /// <summary>Creates an unselected toggle button with an icon (Java <c>CToggleButton(Icon)</c>).</summary>
    /// <param name="icon">the icon.</param>
    public CToggleButton(Image? icon)
        : this(null, icon, false)
    {
    }

    /// <summary>Creates a toggle button with an icon and selection state (Java <c>CToggleButton(Icon, boolean)</c>).</summary>
    /// <param name="icon">the icon.</param>
    /// <param name="selected">the initial state.</param>
    public CToggleButton(Image? icon, bool selected)
        : this(null, icon, selected)
    {
    }

    /// <summary>Creates an unselected toggle button with text (Java <c>CToggleButton(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CToggleButton(string? text)
        : this(text, null, false)
    {
    }

    /// <summary>Creates a toggle button with text and selection state (Java <c>CToggleButton(String, boolean)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="selected">the initial state.</param>
    public CToggleButton(string? text, bool selected)
        : this(text, null, selected)
    {
    }

    /// <summary>Creates a toggle button with text and icon (Java <c>CToggleButton(String, Icon)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon.</param>
    public CToggleButton(string? text, Image? icon)
        : this(text, icon, false)
    {
    }

    /// <summary>Creates a toggle button with text, icon and selection state (Java <c>CToggleButton(String, Icon, boolean)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon.</param>
    /// <param name="selected">the initial state.</param>
    public CToggleButton(string? text, Image? icon, bool selected)
    {
        UIManager.ApplyControlDefaults(this);
        Appearance = Appearance.Button;
        //	Java's CToggleButton is painted by CompiereToggleButtonUI (MetalToggleButtonUI + the Compiere 3D effect); a
        //	WinForms check box used as a button draws its own box, so the control is owner-drawn through that ported UI.
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        SetTextInternal(text);
        Image = icon;
        Checked = selected;
    }

    /// <summary>
    /// Paints the toggle button like Swing's <c>CompiereToggleButtonUI.update</c> + <c>MetalToggleButtonUI.paint</c>: the
    /// theme background/3D effect, then the icon (and the pressed icon when selected) and the text, centred.
    /// </summary>
    /// <param name="e">the paint arguments.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        //	Shared Java chain (CompiereToggleButtonUI.update + MetalToggleButtonUI.paint): the 3D effect points in while the
        //	toggle is checked or held, and the selected icon replaces the normal one, as Java's setSelectedIcon does.
        var painter = new WinFormsPainter(e.Graphics);
        var image = Checked && SelectedImage is not null ? SelectedImage : Image;
        using var icon = image is null ? null : WinFormsImage.FromImage(image);
        CompiereWidgetPainter.PaintButton(painter, ClientRectangle, Text, WinFormsPainter.FromFont(Font), icon,
            pressed: Capture, selected: Checked, focused: Focused && ShowFocusCues, enabled: Enabled);
    }

    /// <summary>
    /// The image shown while the button is pressed (Java <c>setSelectedIcon</c>). WinForms' button has no pressed-image
    /// slot, so the port stores it; the caller paints it on <see cref="CheckBox.Checked"/> change when it wants the cue.
    /// </summary>
    public Image? SelectedImage { get; set; }

    /// <summary>Sets the text without re-entering the override.</summary>
    /// <param name="text">the text.</param>
    private void SetTextInternal(string? text)    {
        base.Text = text ?? string.Empty;
        if (string.IsNullOrEmpty(Name) && text is not null)
        {
            Name = text;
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

    /// <summary>Ignores the error state, as in Java (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state.</param>
    public void SetBackground(bool error) => _ = error;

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
            Console.Error.WriteLine("CToggleButton - ClientProperty: " + exception.Message);
        }

        return null;
    }

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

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
    /// <param name="readWrite">the flag.</param>
    public void SetReadWrite(bool readWrite)
    {
        if (Enabled != readWrite)
        {
            Enabled = readWrite;
        }
    }

    /// <summary>Whether the button is enabled (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => Enabled;

    /// <summary>Sets the value as the button text (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value) => SetTextInternal(value?.ToString());

    /// <summary>The button text as the value (Java <c>getValue</c>).</summary>
    /// <returns>the text.</returns>
    public object? GetValue() => Text;

    /// <summary>The displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => Text;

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
