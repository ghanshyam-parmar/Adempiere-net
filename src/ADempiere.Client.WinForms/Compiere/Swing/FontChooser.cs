using System.Drawing.Text;
using System.Globalization;
using Compiere.Plaf;

namespace Compiere.Swing;

/// <summary>
/// Font chooser dialog: pick a family, a style and a size, preview the result and return the chosen
/// <see cref="Font"/>. Port of <c>org.compiere.swing.FontChooser</c>.
/// </summary>
/// <remarks>
/// <para>The class keeps Java's structure: a static <c>ShowDialog</c> helper, the full constructor and the IDE
/// constructor, the static style table <see cref="s_list"/>, the font/selection fields, <c>jbInit</c>/<c>dynInit</c>,
/// <see cref="SetFont"/>, <see cref="GetFont"/> and <c>ActionPerformed</c>, plus the same-file
/// <c>FontStyle</c> value object.</para>
/// <para><b>Self-showing constructor.</b> As in Java the constructor ends with
/// <c>AdempierePLAF.showCenterScreen(this)</c>. In Java that call's <c>setVisible(true)</c> blocks for a modal
/// <c>JDialog</c>, so <c>ShowDialog</c> returns only after the user closed the chooser. The ported
/// <see cref="global::Adempiere.Plaf.AdempierePLAF.ShowCenterScreen"/> only makes the form visible (see its remarks), so
/// the constructor and <c>ShowDialog</c> return while the dialog is open, and <see cref="GetFont"/> still returns
/// the initial font. The port keeps Java's call instead of changing the constructor contract; a caller that needs the
/// blocking behaviour has to show the chooser with <c>ShowDialog()</c> on the form instance.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → <see cref="Form"/> through <see cref="CDialog"/>; a Swing <c>Dialog</c> owner is a
/// <see cref="Form"/> owner. <c>dispose()</c> → <see cref="Control.Dispose()"/>.</item>
/// <item><c>java.awt.GraphicsEnvironment.getLocalGraphicsEnvironment().getAvailableFontFamilyNames()</c> (AWT, absent) →
/// <see cref="InstalledFontCollection"/>, the installed font families of <c>System.Drawing.Text</c>; the names are sorted
/// with <see cref="StringComparer.Ordinal"/>, which is Java's <c>Arrays.sort(String[])</c> order.</item>
/// <item><c>java.awt.Font</c> → <see cref="Font"/>. Java's <c>Font.PLAIN/BOLD/ITALIC</c> have the same numeric values as
/// <see cref="System.Drawing.FontStyle.Regular"/>/<see cref="System.Drawing.FontStyle.Bold"/>/
/// <see cref="System.Drawing.FontStyle.Italic"/>, so <c>getStyle()</c> and <c>new Font(name, style, size)</c> map
/// directly; Java's integer point size becomes the <see cref="Font"/> em size in points.</item>
/// <item><c>setFont(Font)</c> becomes <see cref="SetFont"/>: Java overrides <c>Component.setFont</c>, while WinForms'
/// <see cref="Control.Font"/> is a property, and the method deliberately sets the chooser's preview/info fonts (not the
/// dialog's own font), exactly as Java's override does.</item>
/// <item><c>JTextArea</c> → <see cref="CTextArea"/>; <c>setLineWrap</c>/<c>setWrapStyleWord</c>/<c>setEditable</c>/
/// <c>setBackground</c> are ported members. <c>setBorder</c> is not exposed by <see cref="CTextArea"/> (it is a plain
/// <see cref="Panel"/>), so the Java border is applied through the port's own border support, which is what
/// <see cref="CPanel.SetBorder"/> does internally. <c>fontInfo.setOpaque(false)</c> cannot be reproduced: the ported
/// text area's inner <see cref="TextBox"/> rejects <see cref="Color.Transparent"/> as a background, so the info line is
/// painted with the form background — the colour Java's non-opaque text area lets through.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>JComboBox</c> → <see cref="CComboBox"/>; <c>JButton</c> →
/// <see cref="CButton"/> created by <see cref="global::Adempiere.Plaf.AdempierePLAF.GetCancelButton"/>/
/// <see cref="global::Adempiere.Plaf.AdempierePLAF.GetOKButton"/>; <c>JPanel</c> → <see cref="CPanel"/>.</item>
/// <item><c>BorderLayout</c>, <c>GridBagLayout</c> and <c>FlowLayout</c> (and the receiver fields <c>mainLayout</c>,
/// <c>selectLayout</c>, <c>confirmLayout</c>) have no layout-manager counterpart in the port — the same omission the
/// ported dialogs such as <c>Compiere.Apps.GroovyEditor</c> make. The BorderLayout is expressed by docking, the GridBag
/// by a two-column <see cref="TableLayoutPanel"/> with the same grid coordinates and insets (a Java <c>Insets</c> is a
/// <see cref="Padding"/>: Java's top/left/bottom/right order becomes WinForms' left/top/right/bottom), and the
/// right-aligned FlowLayout by a <see cref="FlowLayoutPanel"/> whose buttons are added in reverse order.</item>
/// <item><c>setPreferredSize(new Dimension(220, 100))</c> on the test area → <see cref="Control.MinimumSize"/> plus the
/// test row's absolute height; <c>pack()</c> → <see cref="Control.PerformLayout()"/> with an explicit
/// <see cref="Form.ClientSize"/>, because WinForms has no pack.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <c>ActionPerformed</c>; Java compares
/// <c>e.getSource()</c> with its button/field fields, so the source control is passed in and compared the same way.
/// Java fires the combo action on a selection change and on Enter; the port listens to
/// <see cref="ListControl.SelectedIndexChanged"/> and to Enter in the editable combo boxes.</item>
/// <item>Java's same-file, package-private class <c>FontStyle</c> is the nested public class
/// <see cref="FontStyle"/>: the Java type appears in the public field <see cref="s_list"/>, and nesting it keeps it out
/// of the <c>Compiere.Swing</c> namespace where it would shadow <see cref="System.Drawing.FontStyle"/> for the other
/// ported controls.</item>
/// <item><c>ResourceBundle</c> of <c>org.compiere.plaf.PlafRes</c> → the ported <see cref="PlafRes"/> bundle (English
/// content only, see its remarks).</item>
/// <item><c>fontInfo.setText(font.toString())</c> → <see cref="ToJavaFontString"/>: Java prints
/// <c>java.awt.Font[family=…,name=…,style=…,size=…]</c> and .NET's <c>Font.ToString</c> is a different
/// diagnostic string, so the same Java fields are formatted from the ported font.</item>
/// </list>
/// </remarks>
public class FontChooser : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -755094979517882166L;

    /// <summary>Look-and-feel resource bundle used for the labels (Java <c>s_res</c>).</summary>
    private static readonly PlafRes s_res = new();

    /// <summary>Static list of styles (Java <c>s_list</c>). The numeric ids are Java's <c>Font.PLAIN</c> (0),
    /// <c>Font.ITALIC</c> (2), <c>Font.BOLD</c> (1) and <c>Font.BOLD|Font.ITALIC</c> (3), which are the same values as the
    /// <see cref="System.Drawing.FontStyle"/> members.</summary>
    public static FontStyle[] s_list =
    [
        new FontStyle(s_res.GetString("Plain"), (int)System.Drawing.FontStyle.Regular),
        new FontStyle(s_res.GetString("Italic"), (int)System.Drawing.FontStyle.Italic),
        new FontStyle(s_res.GetString("Bold"), (int)System.Drawing.FontStyle.Bold),
        new FontStyle(s_res.GetString("BoldItalic"), (int)(System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic))
    ];

    /// <summary>The font being edited; the initial value is the chooser's component font (Java
    /// <c>m_font = super.getFont()</c>).</summary>
    private Font m_font;

    /// <summary>The font returned to the caller (Java <c>m_retFont</c>).</summary>
    private Font? m_retFont;

    /// <summary>Guards the selection listeners while the dialog sets the controls (Java <c>m_setting</c>).</summary>
    private bool m_setting;

    private readonly CPanel mainPanel = new();
    private readonly TableLayoutPanel selectPanel = new();
    private readonly CLabel nameLabel = new();
    private readonly CComboBox fontName = new();
    private readonly CLabel sizeLabel = new();
    private readonly CLabel styleLabel = new();
    private readonly CComboBox fontStyle = new();
    private readonly CComboBox fontSize = new();
    private readonly CTextArea fontTest = new();
    private readonly CTextArea fontInfo = new();
    private readonly FlowLayoutPanel confirmPanel = new();
    private readonly CButton bCancel = global::Adempiere.Plaf.AdempierePLAF.GetCancelButton();
    private readonly CButton bOK = global::Adempiere.Plaf.AdempierePLAF.GetOKButton();

    /// <summary>
    /// Shows the chooser with an initial font and returns the selected font (Java <c>showDialog(Dialog, String,
    /// Font)</c>).
    /// </summary>
    /// <param name="owner">the owner window.</param>
    /// <param name="title">the chooser title.</param>
    /// <param name="initFont">the initial font.</param>
    /// <returns>the selected font; see the class remarks for the non-blocking WinForms behaviour.</returns>
    public static Font? ShowDialog(Form? owner, string? title, Font? initFont)
    {
        Font? retValue = initFont;
        var fc = new FontChooser(owner, title, initFont);
        retValue = fc.GetFont();
        return retValue;
    }

    /// <summary>
    /// Creates and shows the chooser (Java <c>FontChooser(Dialog, String, Font)</c>). The constructor performs Java's
    /// static/dynamic init, applies the initial font and centres the dialog; layout exceptions are logged, as in Java.
    /// </summary>
    /// <param name="owner">the owner window.</param>
    /// <param name="title">the chooser title.</param>
    /// <param name="initFont">the initial font, or <see langword="null"/>.</param>
    public FontChooser(Form? owner, string? title, Font? initFont)
        : base(owner, title, true)
    {
        //	Java: private Font m_font = super.getFont() — a field initializer cannot call the base instance member in C#.
        m_font = Font;
        try
        {
            JbInit();
            DynInit();
            SetFont(initFont);
            global::Adempiere.Plaf.AdempierePLAF.ShowCenterScreen(this);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FontChooser");
            Console.Error.WriteLine(ex.ToString());
        }
    }

    /// <summary>Creates the chooser with the standard title and no initial font (Java <c>FontChooser()</c>).</summary>
    public FontChooser()
        : this(null, s_res.GetString("FontChooser"), null)
    {
    }

    /// <summary>Static layout (Java <c>jbInit</c>). Java declares <c>throws Exception</c>; C# has no checked
    /// exceptions, so the constructor keeps the try/catch.</summary>
    private void JbInit()
    {
        //	Java: mainPanel.setLayout(mainLayout) — BorderLayout becomes two docked children.
        //	Java: nameLabel.setText(...).
        nameLabel.Text = s_res.GetString("Name");
        nameLabel.AutoSize = true;
        nameLabel.Anchor = AnchorStyles.Right;
        nameLabel.Margin = new Padding(5);

        //	Java: selectPanel.setLayout(selectLayout) — GridBagLayout becomes a 2x5 TableLayoutPanel with the same
        //	grid coordinates (fontSize and fontStyle span the two columns).
        selectPanel.Dock = DockStyle.Fill;
        selectPanel.ColumnCount = 2;
        selectPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        selectPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        selectPanel.RowCount = 5;
        selectPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        selectPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        selectPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        //	Java: fontTest's preferred height of 100.
        selectPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
        selectPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        //	Java: sizeLabel/styleLabel texts and the test/ info strings.
        sizeLabel.Text = s_res.GetString("Size");
        sizeLabel.AutoSize = true;
        sizeLabel.Anchor = AnchorStyles.Right;
        sizeLabel.Margin = new Padding(5);
        styleLabel.Text = s_res.GetString("Style");
        styleLabel.AutoSize = true;
        styleLabel.Anchor = AnchorStyles.Right;
        styleLabel.Margin = new Padding(5);

        fontName.Margin = new Padding(5);
        fontName.Anchor = AnchorStyles.Left;
        fontStyle.Margin = new Padding(5);
        fontStyle.Anchor = AnchorStyles.Left;
        fontSize.Margin = new Padding(5);
        fontSize.Anchor = AnchorStyles.Left;

        fontTest.SetText(s_res.GetString("TestString"));
        fontTest.SetLineWrap(true);
        fontTest.SetWrapStyleWord(true);
        fontTest.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
        //	Java: fontTest.setBorder(BorderFactory.createLoweredBevelBorder()) — CTextArea has no SetBorder, so the
        //	border is applied through the port's border support (see the class remarks).
        ApplyBorder(fontTest, BorderFactory.CreateLoweredBevelBorder());
        //	Java: fontTest.setPreferredSize(new Dimension(220, 100)).
        fontTest.MinimumSize = new Size(220, 100);
        fontTest.Dock = DockStyle.Fill;
        //	Java: the GridBag insets are (20, 5, 5, 5) top/left/bottom/right.
        fontTest.Margin = new Padding(5, 20, 5, 5);

        fontInfo.SetText(s_res.GetString("FontString"));
        fontInfo.SetLineWrap(true);
        fontInfo.SetWrapStyleWord(true);
        fontInfo.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
        //	Java: fontInfo.setOpaque(false) — the ported inner TextBox cannot be transparent, so the form background is
        //	painted instead (see the class remarks).
        fontInfo.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();
        fontInfo.SetEditable(false);
        fontInfo.Dock = DockStyle.Fill;
        //	Java: the GridBag insets are (10, 5, 10, 5) top/left/bottom/right.
        fontInfo.Margin = new Padding(5, 10, 5, 10);

        //	Java: confirmPanel.setLayout(confirmLayout) with FlowLayout.RIGHT and setOpaque(false).
        confirmPanel.FlowDirection = FlowDirection.RightToLeft;
        confirmPanel.WrapContents = false;
        confirmPanel.AutoSize = true;
        confirmPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.BackColor = Color.Transparent;
        //	Java adds bCancel then bOK to a right-aligned FlowLayout; the right-to-left flow places them in that order.
        confirmPanel.Controls.Add(bOK);
        confirmPanel.Controls.Add(bCancel);

        //	Java: getContentPane().add(mainPanel); mainPanel.add(selectPanel, CENTER); add(confirmPanel, SOUTH).
        selectPanel.BackColor = Color.Transparent;
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(selectPanel);
        mainPanel.Controls.Add(confirmPanel);
        Controls.Add(mainPanel);

        selectPanel.Controls.Add(nameLabel, 0, 0);
        selectPanel.Controls.Add(fontName, 1, 0);
        selectPanel.Controls.Add(sizeLabel, 0, 1);
        selectPanel.Controls.Add(styleLabel, 0, 2);
        selectPanel.Controls.Add(fontStyle, 1, 2);
        selectPanel.SetColumnSpan(fontStyle, 2);
        selectPanel.Controls.Add(fontSize, 1, 1);
        selectPanel.SetColumnSpan(fontSize, 2);
        selectPanel.Controls.Add(fontTest, 0, 3);
        selectPanel.SetColumnSpan(fontTest, 2);
        selectPanel.Controls.Add(fontInfo, 0, 4);
        selectPanel.SetColumnSpan(fontInfo, 2);

        //	Java: the dialog is packed around the GridBag's preferred size; WinForms has no pack.
        ClientSize = new Size(360, 340);

        bCancel.Click += (_, _) => ActionPerformed(bCancel);
        bOK.Click += (_, _) => ActionPerformed(bOK);
    }

    /// <summary>Dynamic init (Java <c>dynInit</c>): fills the family, size and style combo boxes.</summary>
    private void DynInit()
    {
        //	Java: GraphicsEnvironment.getLocalGraphicsEnvironment().getAvailableFontFamilyNames(), then Arrays.sort.
        using var fontCollection = new InstalledFontCollection();
        var names = fontCollection.Families.Select(family => family.Name).ToArray();
        Array.Sort(names, StringComparer.Ordinal);
        foreach (var name in names)
        {
            fontName.AddElement(name);
        }

        fontName.SelectedIndexChanged += (_, _) => ActionPerformed(fontName);
        fontName.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ActionPerformed(fontName);
            }
        };

        //	Java: for (int i = 6; i < 32; i++) fontSize.addItem(String.valueOf(i)).
        for (var i = 6; i < 32; i++)
        {
            fontSize.AddElement(i.ToString(CultureInfo.InvariantCulture));
        }

        fontSize.SelectedIndexChanged += (_, _) => ActionPerformed(fontSize);
        fontSize.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ActionPerformed(fontSize);
            }
        };

        for (var i = 0; i < s_list.Length; i++)
        {
            fontStyle.AddElement(s_list[i]);
        }

        fontStyle.SelectedIndexChanged += (_, _) => ActionPerformed(fontStyle);
    }

    /// <summary>
    /// Sets the font shown by the chooser and selects family, size and style (Java <c>setFont(Font)</c> — the chooser's
    /// font, not the dialog's component font; see the class remarks). A <see langword="null"/> font is ignored, as in
    /// Java.
    /// </summary>
    /// <param name="font">the font, or <see langword="null"/>.</param>
    public void SetFont(Font? font)
    {
        if (font is null)
        {
            return;
        }

        if (m_retFont is null)
        {
            m_retFont = font;
        }

        //
        fontTest.Font = font;
        fontInfo.Font = font;
        fontInfo.SetText(ToJavaFontString(font));
        //
        m_setting = true;
        fontName.SetSelectedItem(font.Name);
        if (!fontName.GetCompleteComboBoxModel().Contains(font.Name))
        {
            //	Java's editable JComboBox keeps an unknown name in its editor.
            fontName.Text = font.Name;
        }

        if (!string.Equals(fontName.SelectedItem?.ToString(), font.Name, StringComparison.Ordinal))
        {
            Console.Error.WriteLine("FontChooser.setFont" + (fontName.SelectedItem?.ToString() ?? string.Empty) + " <> " + font.Name);
        }

        //
        var sizeText = ((int)font.SizeInPoints).ToString(CultureInfo.InvariantCulture);
        fontSize.SetSelectedItem(sizeText);
        if (!fontSize.GetCompleteComboBoxModel().Contains(sizeText))
        {
            fontSize.Text = sizeText;
        }

        if (!string.Equals(fontSize.SelectedItem?.ToString(), sizeText, StringComparison.Ordinal))
        {
            Console.Error.WriteLine("FontChooser.setFont" + (fontSize.SelectedItem?.ToString() ?? string.Empty) + " <> " + sizeText);
        }

        //	Find style.
        var style = (int)font.Style;
        for (var i = 0; i < s_list.Length; i++)
        {
            if (s_list[i].GetID() == style)
            {
                fontStyle.SetSelectedItem(s_list[i]);
            }
        }

        if (fontStyle.SelectedItem is not FontStyle selectedStyle || selectedStyle.GetID() != style)
        {
            Console.Error.WriteLine("FontChooser.setFont" + (fontStyle.SelectedItem is FontStyle current ? current.GetID().ToString(CultureInfo.InvariantCulture) : string.Empty) + " <> " + style.ToString(CultureInfo.InvariantCulture));
        }

        //
        m_font = font;
        PerformLayout();	//	Java: this.pack()
        m_setting = false;
    }

    /// <summary>The selected font (Java <c>getFont</c>).</summary>
    /// <returns>the selected font, or <see langword="null"/> when none was set.</returns>
    public Font? GetFont() => m_retFont;

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>). Java compares <c>e.getSource()</c> with its fields, so
    /// the source control is passed in and compared the same way.
    /// </summary>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        if (m_setting)
        {
            return;
        }

        if (ReferenceEquals(source, bOK))
        {
            m_retFont = m_font;
            Dispose();
        }
        else if (ReferenceEquals(source, bCancel))
        {
            Dispose();
        }
        else if (ReferenceEquals(source, fontName))
        {
            //	Java: fontName.getSelectedItem().toString() — an editable JComboBox answers with the typed text.
            var s = fontName.SelectedItem?.ToString() ?? fontName.Text;
            if (string.IsNullOrEmpty(s))
            {
                return;
            }

            //	Java: new Font(name, style, size) — the .NET constructor takes (family, size, style).
            m_font = new Font(s, m_font.Size, m_font.Style);
        }
        else if (ReferenceEquals(source, fontSize))
        {
            var s = fontSize.SelectedItem?.ToString() ?? fontSize.Text;
            if (!int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var size))
            {
                return;
            }

            //	Java: new Font(name, style, size) — the .NET constructor takes (family, size, style).
            m_font = new Font(m_font.Name, size, m_font.Style);
        }
        else if (ReferenceEquals(source, fontStyle))
        {
            if (fontStyle.SelectedItem is not FontStyle fs)
            {
                return;
            }

            //	Java: new Font(name, style, size) — the .NET constructor takes (family, size, style).
            m_font = new Font(m_font.Name, m_font.Size, (System.Drawing.FontStyle)fs.GetID());
        }

        //	Java falls through to setFont(m_font) even after dispose(); a disposed WinForms control must not be touched.
        if (!IsDisposed)
        {
            SetFont(m_font);
        }
    }

    /// <summary>
    /// Applies a Swing border to a control that has no <c>SetBorder</c> of its own: the ported
    /// <see cref="CTextArea"/> is a plain <see cref="Panel"/>, while Java calls <c>fontTest.setBorder(...)</c>. The
    /// insets become the control's padding and the border is painted through the port's border support — exactly what
    /// <see cref="CPanel.SetBorder"/> does for the panels that expose it.
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    private static void ApplyBorder(Control control, Border? border)
    {
        BorderSupport.Attach(control, () => border);
        BorderSupport.Apply(control, border);
    }

    /// <summary>
    /// Formats a font the way Java's <c>Font.toString</c> does for the info line (Java
    /// <c>java.awt.Font[family=…,name=…,style=…,size=…]</c>); .NET's <c>Font.ToString</c> is a different
    /// diagnostic string.
    /// </summary>
    /// <param name="font">the font.</param>
    /// <returns>the text.</returns>
    private static string ToJavaFontString(Font font)
    {
        var style = (int)font.Style;
        var styleName = style switch
        {
            0 => "plain",
            1 => "bold",
            2 => "italic",
            3 => "bolditalic",
            _ => "plain",
        };

        return "java.awt.Font[family=" + font.FontFamily.Name + ",name=" + font.Name + ",style=" + styleName +
               ",size=" + ((int)font.SizeInPoints).ToString(CultureInfo.InvariantCulture) + "]";
    }

    /// <summary>
    /// Font style value object. Port of the same-file, package-private class <c>org.compiere.swing.FontStyle</c>;
    /// nested here so that the Java type name does not shadow <see cref="System.Drawing.FontStyle"/> in the
    /// <c>Compiere.Swing</c> namespace (it appears in the public field <see cref="s_list"/>, so it is public).
    /// </summary>
    public sealed class FontStyle
    {
        /// <summary>Creates a font style value object (Java <c>FontStyle(String, int)</c>).</summary>
        /// <param name="name">the display name.</param>
        /// <param name="id">the Java <c>Font</c> style constant.</param>
        public FontStyle(string? name, int id)
        {
            m_name = name;
            m_id = id;
        }

        private readonly string? m_name;

        private readonly int m_id;

        /// <summary>The display name (Java <c>toString</c>).</summary>
        /// <returns>the name.</returns>
        public override string ToString() => m_name ?? string.Empty;

        /// <summary>The numeric font style (Java <c>getID</c>).</summary>
        /// <returns>the id.</returns>
        public int GetID() => m_id;
    }
}
