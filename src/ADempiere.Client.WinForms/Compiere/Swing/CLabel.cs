using System.Diagnostics.CodeAnalysis;

namespace Compiere.Swing;

/// <summary>
/// Label with mnemonic interpretation. Port of <c>org.compiere.swing.CLabel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>JLabel</c>; the port derives from <see cref="Label"/> and keeps every constructor and method.
/// The label is transparent and not focusable, and its text is the tooltip when none is given â€” exactly the Java
/// <c>init()</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Icon</c> â†’ <see cref="Control.Image"/>; <c>JLabel.TRAILING</c> â†’ the numeric
/// <see cref="SwingConstants.TRAILING"/> value (11) mapped to a <see cref="ContentAlignment"/>.</item>
/// <item>Java strips the <c>&amp;</c>, sets the displayed mnemonic and lets the JTextComponent of
/// <c>setLabelFor</c> take a focus accelerator. WinForms has no focus accelerator; the port strips the
/// <c>&amp;</c> and stores the mnemonic in <see cref="GetSavedMnemonic"/>, and turns <see cref="Control.UseMnemonic"/>
/// off so the stripped text is displayed literally.</item>
/// <item><c>setLabelFor</c>/<c>getLabelFor</c> have no WinForms counterpart; the target is kept in
/// <see cref="ClientProperties"/> and clicking the label focuses it (the visible purpose of label-for).</item>
/// <item><c>getToolTipText</c>/<c>setToolTipText</c> become the <see cref="ToolTipText"/> property (WinForms needs a
/// <see cref="ToolTip"/> provider to display it).</item>
/// </list>
/// </remarks>
public class CLabel : Label
{
    /// <summary>Default horizontal alignment (Java <c>DEFAULT_ALIGNMENT</c> = <c>JLabel.TRAILING</c>).</summary>
    public static int DEFAULT_ALIGNMENT = SwingConstants.TRAILING;

    private const string LabelForKey = "LabelFor";

    /// <summary>Saved mnemonic (Java <c>m_savedMnemonic</c>).</summary>
    private char m_savedMnemonic;

    /// <summary>The tooltip text (Java <c>getToolTipText</c>).</summary>
    private string? m_toolTipText;

    /// <summary>The border (Java <c>JComponent.border</c>).</summary>
    private Border? m_border;

    /// <summary>Sets the border; its insets become the label padding (Java <c>setBorder</c>).</summary>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    public void SetBorder(Border? border)
    {
        m_border = border;
        BorderSupport.Apply(this, border);
    }

    /// <summary>The border, or <see langword="null"/> (Java <c>getBorder</c>).</summary>
    /// <returns>the border.</returns>
    public Border? GetBorder() => m_border;

    /// <summary>Creates a label with text, icon and alignment (Java <c>CLabel(String, Icon, int)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon.</param>
    /// <param name="horizontalAlignment">the alignment.</param>
    public CLabel(string? text, Image? icon, int horizontalAlignment)
    {
        TextAlign = ToContentAlignment(horizontalAlignment);
        Image = icon;
        SetTextInternal(text);
        Init();
    }

    /// <summary>Creates a label with text and alignment (Java <c>CLabel(String, int)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="horizontalAlignment">the alignment.</param>
    public CLabel(string? text, int horizontalAlignment)
        : this(text, null, horizontalAlignment)
    {
    }

    /// <summary>Creates a label with text (Java <c>CLabel(String)</c>).</summary>
    /// <param name="text">the text.</param>
    public CLabel(string? text)
        : this(text, null, DEFAULT_ALIGNMENT)
    {
    }

    /// <summary>Creates a label with an icon and alignment (Java <c>CLabel(Icon, int)</c>).</summary>
    /// <param name="image">the icon.</param>
    /// <param name="horizontalAlignment">the alignment.</param>
    public CLabel(Image? image, int horizontalAlignment)
        : this(null, image, horizontalAlignment)
    {
    }

    /// <summary>Creates a label with an icon (Java <c>CLabel(Icon)</c>).</summary>
    /// <param name="image">the icon.</param>
    public CLabel(Image? image)
        : this(null, image, DEFAULT_ALIGNMENT)
    {
    }

    /// <summary>Creates an empty label (Java <c>CLabel()</c>).</summary>
    public CLabel()
        : this(string.Empty, null, DEFAULT_ALIGNMENT)
    {
    }

    /// <summary>Creates a label with a tooltip (Java <c>CLabel(String, String)</c>).</summary>
    /// <param name="label">the text.</param>
    /// <param name="toolTip">the tooltip.</param>
    public CLabel(string? label, string? toolTip)
        : this(label, null, DEFAULT_ALIGNMENT)
    {
        if (!string.IsNullOrEmpty(toolTip))
        {
            m_toolTipText = toolTip;
        }
    }

    /// <summary>Creates a trailing label for a field (Java <c>CLabel(String, Component)</c>).</summary>
    /// <param name="label">the text.</param>
    /// <param name="field">the field.</param>
    public CLabel(string? label, Control? field)
        : this(label, null, SwingConstants.TRAILING)
    {
        SetLabelFor(field);
    }

    /// <summary>The tooltip text (Java <c>getToolTipText</c>/<c>setToolTipText</c>).</summary>
    public string? ToolTipText
    {
        get => m_toolTipText;
        set => m_toolTipText = value;
    }

    /// <summary>Common init: not focusable, transparent, tooltip defaults to the text (Java <c>init</c>).</summary>
    private void Init()
    {
        UIManager.ApplyControlDefaults(this);
        TabStop = false;
        SetStyle(ControlStyles.Selectable, false);
        UseMnemonic = false;
        base.BackColor = Color.Transparent;
        if (m_toolTipText is null)
        {
            m_toolTipText = base.Text;
        }

        Click += (_, _) => GetLabelFor()?.Focus();
        BorderSupport.Attach(this, () => m_border);
    }

    /// <summary>
    /// The background colour (Java <c>setBackground(Color)</c> ignores an unchanged value; the port also exposes it as
    /// <see cref="Control.BackColor"/>).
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
        }
    }

    /// <summary>Sets the font to bold or normal (Java <c>setFontBold</c>).</summary>
    /// <param name="bold">whether the font is bold.</param>
    public void SetFontBold(bool bold)
    {
        //	The client uses one font: the theme default. The Java call is kept as an API, but it does not restyle the label.
        _ = bold;
        Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
    }

    /// <summary>
    /// Sets the label text; a <c>&amp;</c> marks the mnemonic (Java <c>setText</c>).
    /// </summary>
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            var text = CreateMnemonic(value);
            base.Text = text ?? string.Empty;
            if (string.IsNullOrEmpty(Name) && text is not null)
            {
                Name = text;
            }

            //	The Java focus accelerator lives on a JTextComponent; WinForms TextBox has none (see class remarks).
        }
    }

    /// <summary>
    /// Extracts the mnemonic from the text (Java <c>createMnemonic</c>).
    /// </summary>
    /// <param name="text">the text.</param>
    /// <returns>the text without the <c>&amp;</c>.</returns>
    private string? CreateMnemonic(string? text)
    {
        m_savedMnemonic = '\0';
        if (text is null)
        {
            return null;
        }

        var pos = text.IndexOf('&');
        if (pos != -1 && pos + 1 < text.Length)
        {
            var ch = text[pos + 1];
            if (ch != ' ')
            {
                //	Displayed/saved mnemonic (Java setDisplayedMnemonic/setSavedMnemonic).
                m_savedMnemonic = ch;
                return text.Remove(pos, 1);
            }
        }

        return text;
    }

    /// <summary>Sets the text without re-entering the override (Java constructor path).</summary>
    /// <param name="text">the text.</param>
    private void SetTextInternal(string? text)
    {
        //	Java renders HTML labels through BasicHTML (JLabel.setText("<html>...")): the ported label shows the text
        //	Swing renders, using the shared converter that already serves the tab titles.
        base.Text = CreateMnemonic(Compiere.Swing.HtmlText.ToPlainText(text)) ?? string.Empty;
        if (string.IsNullOrEmpty(Name) && text is not null)
        {
            Name = text;
        }
    }

    /// <summary>Enables or disables the label (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">whether the label is enabled.</param>
    public void SetReadWrite(bool readWrite) => Enabled = readWrite;

    /// <summary>Sets the component this label describes (Java <c>setLabelFor</c>).</summary>
    /// <param name="c">the component, or <see langword="null"/>.</param>
    public void SetLabelFor(Control? c)
    {
        ClientProperties.Remove(this, LabelForKey);
        if (c is null)
        {
            return;
        }

        ClientProperties.Put(this, LabelForKey, c);
        if (string.IsNullOrEmpty(c.Name))
        {
            c.Name = Name;
        }
    }

    /// <summary>The component this label describes, or <see langword="null"/> (Java <c>getLabelFor</c>).</summary>
    /// <returns>the component.</returns>
    public Control? GetLabelFor() => ClientProperties.Get<Control>(this, LabelForKey);

    /// <summary>The saved mnemonic (Java <c>getSavedMnemonic</c>).</summary>
    /// <returns>the mnemonic character, or <c>'\0'</c>.</returns>
    public char GetSavedMnemonic() => m_savedMnemonic;

    /// <summary>Sets the saved mnemonic (Java <c>setSavedMnemonic</c>).</summary>
    /// <param name="savedMnemonic">the mnemonic character.</param>
    public void SetSavedMnemonic(char savedMnemonic) => m_savedMnemonic = savedMnemonic;

    /// <summary>Maps a Swing horizontal alignment to a WinForms content alignment.</summary>
    /// <param name="horizontalAlignment">the alignment.</param>
    /// <returns>the content alignment.</returns>
    private static ContentAlignment ToContentAlignment(int horizontalAlignment)
        => horizontalAlignment switch
        {
            SwingConstants.LEFT or SwingConstants.LEADING => ContentAlignment.MiddleLeft,
            SwingConstants.CENTER => ContentAlignment.MiddleCenter,
            SwingConstants.RIGHT or SwingConstants.TRAILING => ContentAlignment.MiddleRight,
            _ => ContentAlignment.MiddleLeft,
        };
}