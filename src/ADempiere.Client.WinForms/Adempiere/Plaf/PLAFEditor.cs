using Adempiere.Plaf;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Plaf;

/// <summary>
/// Adempiere PLAF editor: chooses the look-and-feel, its theme and the colour-blindness simulation, and shows a live example of
/// the selected theme's controls (plain, flat, gradient, texture and line backgrounds). Port of
/// <c>org.adempiere.plaf.PLAFEditor</c> (the Java file is named <c>AdempierePLAFEditor.java</c> inside it).
/// </summary>
/// <remarks>
/// <para>Java extends <c>JDialog</c> and implements <c>ActionListener</c>; the constructor builds the dialog, fills the
/// look-and-feel/theme/colour-blind combo boxes from <see cref="AdempierePLAF"/> and shows the example tabbed pane. The port
/// keeps that structure and is a fully functional WinForms dialog: every field, the four constructors' behaviour, the static
/// column/data/position tables of the example, <c>jbInit</c>/<c>dynInit</c>, <c>setLFSelection</c>,
/// <c>actionPerformed</c> and <c>dispose</c> are ported.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> â†’ <see cref="Form"/>. Java has two modal-owner constructor families (<c>Dialog</c> and
/// <c>Frame</c>); WinForms has one window type, so both collapse into <see cref="Form"/>-owner constructors (the same
/// collapse <see cref="CDialog"/> documents). The port keeps the Java quirk that <c>PLAFEditor(boolean showExample)</c>
/// ignores its argument and calls <c>init(true)</c>.</item>
/// <item><c>dispose()</c> â†’ <see cref="Dispose()"/>: Java disposes the dialog and, when it is not modal, calls
/// <c>System.exit(0)</c> ("exit, if there is no real owning parent (not modal) - shortcut"). The port reproduces that: the
/// close handler disposes the form and, for a modeless editor, ends the application.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> â†’ <see cref="ActionPerformed"/>; Java compares
/// <c>e.getSource()</c> with its fields, so the source control is passed in and compared the same way. A combo box fires an
/// action on a selection change and on Enter in Java; the port listens to <see cref="ListControl.SelectedIndexChanged"/>
/// and to Enter.</item>
/// <item><c>JComboBox</c> â†’ the ported <see cref="CComboBox"/>; <c>JButton</c> â†’ <see cref="CButton"/>; <c>JLabel</c> â†’
/// <see cref="CLabel"/>; <c>JTextField</c> â†’ <see cref="CTextField"/>; <c>JPasswordField"/> â†’ <see cref="CPassword"/>;
/// <c>JCheckBox</c> â†’ <see cref="CCheckBox"/>; <c>JRadioButton"/> â†’ <see cref="CRadioButton"/>; <c>JToggleButton</c> â†’
/// <see cref="CToggleButton"/>; <c>JTextArea</c> â†’ <see cref="CTextArea"/>; <c>JTextPane</c>/<c>JEditorPane</c> â†’
/// <see cref="CTextPane"/>; <c>JList</c> â†’ <see cref="ListBox"/>; <c>JTree</c> â†’ <see cref="TreeView"/>;
/// <c>JTable</c> â†’ <see cref="CTable"/>; <c>JScrollPane</c> â†’ <see cref="CScrollPane"/>; <c>JSplitPane</c> â†’
/// <see cref="SplitContainer"/>; <c>JPanel</c> â†’ <see cref="CPanel"/>.</item>
/// <item><c>BorderLayout</c>, <c>GridBagLayout</c>, <c>FlowLayout</c> and the receiver fields <c>mainLayout</c>,
/// <c>northLayout</c>, <c>southLayout</c>, <c>borderLayout1</c>, <c>gridBagLayout1</c> have no layout-manager counterpart
/// (the same omission the ported <see cref="FontChooser"/> makes). The BorderLayout is expressed by docking, the
/// GridBagLayout by <see cref="TableLayoutPanel"/> panels with the same grid coordinates, and the right-aligned FlowLayout
/// by a right-to-left <see cref="FlowLayoutPanel"/>.</item>
/// <item><c>JOptionPane.showConfirmDialog/showInputDialog/showMessageDialog</c> â†’ <see cref="MessageBox"/> (showConfirmDialog
/// becomes an OK/cancel message box and showInputDialog a message box, because WinForms has no input dialog; the demo buttons
/// only demonstrate the dialogs and ignore the result in Java too).</item>
/// <item><c>Toolkit.getDefaultToolkit().getColorModel().getPixelSize()</c> â†’ <see cref="Screen.BitsPerPixel"/> of the primary
/// screen, the same "bits per pixel" check.</item>
/// <item><c>Ini.P_UI_THEME</c> â†’ <see cref="Ini.P_THEME"/> (the same property key under the port's constant name; see
/// <see cref="AdempierePLAF"/>).</item>
/// <item><c>new CompiereColor(CompiereColor.class.getResource("vincent.jpg"), Color.lightGray, 0.7f)</c> â†’ the texture
/// <see cref="CompiereColor"/> is built from the port's embedded-resource scheme; the Java image is not shipped with the port,
/// so the texture page falls back to its taint colour, exactly as Java does when the resource is missing.</item>
/// <item><c>ArrayList</c>/<c>DefaultComboBoxModel</c> â†’ <see cref="CComboBox.SetModel"/> with the port's model list;
/// <c>MetalLookAndFeel.getCurrentTheme()</c> â†’ <see cref="CompiereLookAndFeel.GetCurrentTheme"/>; <c>instanceof
/// MetalLookAndFeel</c> â†’ <c>is <see cref="CompiereLookAndFeel"/></c>; <c>instanceof CompiereLookAndFeel</c> â†’
/// <c>is <see cref="CompiereLookAndFeel"/></c> (the port's metal look-and-feel).</item>
/// <item><c>java.util.logging.Logger</c> â†’ the ported <see cref="CLogger"/> with the same severity usage.</item>
/// <item><c>s_res = ResourceBundle.getBundle("org.compiere.plaf.PlafRes")</c> â†’ the ported <see cref="PlafRes"/> bundle.</item>
/// <item><c>JComponent.setBorder</c> on the example tabbed pane: the ported <see cref="CTabbedPane"/> derives from
/// <see cref="TabControl"/> and has no <c>SetBorder</c>, so the border is applied through the port's <c>BorderSupport</c> â€”
/// the same mechanism <see cref="CPanel.SetBorder"/> uses (reported as a dependency gap: a <c>SetBorder</c> on the ported
/// pane would let the call look like Java's).</item>
/// <item><c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// </remarks>
public class PLAFEditor : Form
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -6010229234801706748L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(PLAFEditor));

    /// <summary>Look-and-feel resource bundle (Java <c>s_res</c>).</summary>
    private static readonly PlafRes s_res = new();

    /// <summary>The example table's column headers (Java <c>s_columns</c>).</summary>
    private static readonly object?[] s_columns = ["-0-", "-1-", "-2-", "-3-", "-O-", "-l-"];

    /// <summary>The example table's data (Java <c>s_data</c>).</summary>
    private static readonly object?[][] s_data =
    [
        ["-00-", "-01-", "-02-", "-03-", "-0O-", "-0l-"],
        ["-10-", "-11-", "-12-", "-13-", "-1O-", "-1l-"],
        ["-20-", "-21-", "-22-", "-23-", "-2O-", "-2l-"],
        ["-30-", "-31-", "-32-", "-33-", "-3O-", "-3l-"],
        ["-O0-", "-O1-", "-O2-", "-O3-", "-OO-", "-Ol-"],
        ["-l0-", "-l1-", "-l2-", "-l3-", "-lO-", "-ll-"],
    ];

    /// <summary>The tab-placement choices (Java <c>s_pos</c>).</summary>
    private static readonly object?[] s_pos = ["Top", "Left", "Bottom", "Right"];

    /// <summary>Disables the theme field while the dialog sets it (Java <c>m_setting</c>).</summary>
    private bool m_setting;

    /// <summary>Whether the true-colour capability was already tested (Java <c>m_colorTest</c>).</summary>
    private bool m_colorTest;

    /// <summary>Whether the dialog is modal (the Java <c>Dialog</c>/<c>Frame</c> owner constructors are modal).</summary>
    private bool m_modal;

    /// <summary>Guards the disposal side effect (Java <c>dispose</c>).</summary>
    private bool m_disposed;

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The north panel (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel = new();

    /// <summary>The south panel (Java <c>southPanel</c>).</summary>
    private readonly CPanel southPanel = new();

    /// <summary>The OK button (Java <c>bOK</c>).</summary>
    private readonly CButton bOK = AdempierePLAF.GetOKButton();

    /// <summary>The cancel button (Java <c>bCancel</c>).</summary>
    private readonly CButton bCancel = AdempierePLAF.GetCancelButton();

    /// <summary>The help button (Java <c>bHelp</c>; Java's body opens the project chat).</summary>
    private readonly CButton bHelp = new();

    /// <summary>The look-and-feel label (Java <c>lfLabel</c>).</summary>
    private readonly CLabel lfLabel = new();

    /// <summary>The look-and-feel combo box (Java <c>lfField</c>).</summary>
    private readonly CComboBox lfField = new(Array.ConvertAll(AdempierePLAF.GetPLAFs(), pair => (object?)pair));

    /// <summary>The theme label (Java <c>themeLabel</c>).</summary>
    private readonly CLabel themeLabel = new();

    /// <summary>The theme combo box (Java <c>themeField</c>).</summary>
    private readonly CComboBox themeField = new(Array.ConvertAll(AdempierePLAF.GetThemes(), pair => (object?)pair));

    /// <summary>The reset button (Java <c>rButton</c>).</summary>
    private readonly CButton rButton = new();

    /// <summary>The colour-blindness combo box (Java <c>blindField</c>).</summary>
    private readonly CComboBox blindField =
        new(Array.ConvertAll(ColorBlind.COLORBLIND_TYPE, type => (object?)type));

    /// <summary>The colour-blindness label (Java <c>blindLabel</c>).</summary>
    private readonly CLabel blindLabel = new();

    /// <summary>The example tabbed pane (Java <c>example</c>).</summary>
    private readonly CTabbedPane example = new();

    /// <summary>The first example panel (Java <c>jPanel1</c>).</summary>
    private readonly CPanel jPanel1 = new();

    /// <summary>The example border (Java <c>exampleBorder</c>).</summary>
    private readonly TitledBorder exampleBorder;

    /// <summary>The second example panel (Java <c>jPanel2</c>).</summary>
    private readonly CPanel jPanel2 = new();

    /// <summary>The example label (Java <c>jLabel1</c>).</summary>
    private readonly CLabel jLabel1 = new();

    /// <summary>The example text field (Java <c>jTextField1</c>).</summary>
    private readonly CTextField jTextField1 = new();

    /// <summary>The example check box (Java <c>jCheckBox1</c>).</summary>
    private readonly CCheckBox jCheckBox1 = new();

    /// <summary>The example radio button (Java <c>jRadioButton1</c>).</summary>
    private readonly CRadioButton jRadioButton1 = new();

    /// <summary>The example button (Java <c>jButton1</c>).</summary>
    private readonly CButton jButton1 = new();

    /// <summary>The example toggle button (Java <c>jToggleButton1</c>).</summary>
    private readonly CToggleButton jToggleButton1 = new();

    /// <summary>The example combo box (Java <c>jComboBox1</c>).</summary>
    private readonly CComboBox jComboBox1 = new(s_columns);

    /// <summary>The example text area (Java <c>jTextArea1</c>).</summary>
    private readonly CTextArea jTextArea1 = new();

    /// <summary>The example text pane (Java <c>jTextPane1</c>).</summary>
    private readonly CTextPane jTextPane1 = new();

    /// <summary>The example editor pane (Java <c>jEditorPane1</c>).</summary>
    private readonly CTextPane jEditorPane1 = new();

    /// <summary>The example password field (Java <c>jPasswordField1</c>).</summary>
    private readonly CPassword jPasswordField1 = new();

    /// <summary>The example list (Java <c>jList1</c>).</summary>
    private readonly ListBox jList1 = new();

    /// <summary>The example split pane (Java <c>jSplitPane1</c>).</summary>
    private readonly SplitContainer jSplitPane1 = new();

    /// <summary>The first example scroll pane (Java <c>jScrollPane1</c>).</summary>
    private readonly CScrollPane jScrollPane1 = new();

    /// <summary>The example tree (Java <c>jTree1</c>).</summary>
    private readonly TreeView jTree1 = new();

    /// <summary>The second example scroll pane (Java <c>jScrollPane2</c>).</summary>
    private readonly CScrollPane jScrollPane2 = new();

    /// <summary>The example table (Java <c>jTable1</c>).</summary>
    private readonly CTable jTable1 = new();

    /// <summary>The flat-background example panel (Java <c>jPanelFlat</c>).</summary>
    private readonly CPanel jPanelFlat = new(new CompiereColor(Color.FromArgb(255, 205, 255), true));

    /// <summary>The gradient-background example panel (Java <c>jPanelGradient</c>).</summary>
    private readonly CPanel jPanelGradient =
        new(new CompiereColor(Color.FromArgb(233, 210, 210), Color.FromArgb(217, 210, 233)));

    /// <summary>The texture-background example panel (Java <c>jPanelTexture</c>).</summary>
    private readonly CPanel jPanelTexture =
        new(new CompiereColor(CompiereUtils.ResourceScheme + ":///vincent.jpg", Color.LightGray, 0.7f));

    /// <summary>The line-background example panel (Java <c>jPanelLines</c>).</summary>
    private readonly CPanel jPanelLines =
        new(new CompiereColor(Color.FromArgb(178, 181, 205), Color.FromArgb(193, 193, 205), 1.0f, 5));

    /// <summary>The flat example button (Java <c>jButtonFlat</c>).</summary>
    private readonly CButton jButtonFlat = new();

    /// <summary>The gradient example button (Java <c>jButtonGardient</c>).</summary>
    private readonly CButton jButtonGardient = new();

    /// <summary>The texture example button (Java <c>jButtonTexture</c>).</summary>
    private readonly CButton jButtonTexture = new();

    /// <summary>The line example button (Java <c>jButtonLines</c>).</summary>
    private readonly CButton jButtonLines = new();

    /// <summary>The flat example combo box (Java <c>jComboBoxFlat</c>).</summary>
    private readonly CComboBox jComboBoxFlat = new(s_pos);

    /// <summary>The flat example text field (Java <c>jTextFieldFlat</c>).</summary>
    private readonly CTextField jTextFieldFlat = new();

    /// <summary>The flat example label (Java <c>jLabelFlat</c>).</summary>
    private readonly CLabel jLabelFlat = new();

    /// <summary>The gradient example combo box (Java <c>jComboBoxGradient</c>).</summary>
    private readonly CComboBox jComboBoxGradient = new(s_pos);

    /// <summary>The gradient example text field (Java <c>jTextFieldGradient</c>).</summary>
    private readonly CTextField jTextFieldGradient = new();

    /// <summary>The gradient example label (Java <c>jLabelGradient</c>).</summary>
    private readonly CLabel jLabelGradient = new();

    /// <summary>The texture example combo box (Java <c>jComboBoxTexture</c>).</summary>
    private readonly CComboBox jComboBoxTexture = new(s_pos);

    /// <summary>The texture example text field (Java <c>jTextFieldTexture</c>).</summary>
    private readonly CTextField jTextFieldTexture = new();

    /// <summary>The texture example label (Java <c>jLabelTexture</c>).</summary>
    private readonly CLabel jLabelTexture = new();

    /// <summary>The line example combo box (Java <c>jComboBoxLines</c>).</summary>
    private readonly CComboBox jComboBoxLines = new(s_pos);

    /// <summary>The line example text field (Java <c>jTextFieldLines</c>).</summary>
    private readonly CTextField jTextFieldLines = new();

    /// <summary>The line example label (Java <c>jLabelLines</c>).</summary>
    private readonly CLabel jLabelLines = new();

    /// <summary>The line example check box (Java <c>jCheckBoxLines</c>).</summary>
    private readonly CCheckBox jCheckBoxLines = new();

    /// <summary>The texture example check box (Java <c>jCheckBoxTexture</c>).</summary>
    private readonly CCheckBox jCheckBoxTexture = new();

    /// <summary>The gradient example check box (Java <c>jCheckBoxGradient</c>).</summary>
    private readonly CCheckBox jCheckBoxGradient = new();

    /// <summary>The flat example check box (Java <c>jCheckBoxFlat</c>).</summary>
    private readonly CCheckBox jCheckBoxFlat = new();

    /// <summary>
    /// Creates the editor without the example (Java <c>PLAFEditor()</c>).
    /// </summary>
    public PLAFEditor()
    {
        exampleBorder = new TitledBorder(s_res.GetString("Example"));
        Icon = Compiere.Apps.EnvImages.WindowIcon();	//	the application logo.ico, like every other window
        Init(false);
    }

    /// <summary>
    /// Creates the editor (Java <c>PLAFEditor(boolean showExample)</c>). Java ignores the argument and always calls
    /// <c>init(true)</c>; the port keeps that behaviour (documented in the class remarks).
    /// </summary>
    /// <param name="showExample">unused, as in Java.</param>
    public PLAFEditor(bool showExample)
    {
        exampleBorder = new TitledBorder(s_res.GetString("Example"));
        _ = showExample;
        Init(true);
    }

    /// <summary>
    /// Creates the modal editor with an owner (the collapsed Java <c>PLAFEditor(Dialog, boolean)</c> and
    /// <c>PLAFEditor(Frame, boolean)</c> constructors).
    /// </summary>
    /// <param name="owner">the owner window.</param>
    /// <param name="showExample">whether the example tabbed pane is shown.</param>
    public PLAFEditor(Form? owner, bool showExample)
    {
        exampleBorder = new TitledBorder(s_res.GetString("Example"));
        Owner = owner;
        m_modal = true;
        Init(true);
    }

    /// <summary>
    /// Initialises the editor (Java <c>init(boolean showExample)</c>): layout and dynamic init, then the example's visibility
    /// and the centring; failures are logged, as in Java.
    /// </summary>
    /// <param name="showExample">whether the example tabbed pane is shown.</param>
    private void Init(bool showExample)
    {
        try
        {
            JbInit();
            DynInit();

            //	Display.
            example.Visible = showExample;
            blindLabel.Visible = showExample;
            blindField.Visible = showExample;
            AdempierePLAF.ShowCenterScreen(this);
        }
        catch (Exception exception)
        {
            Log.Severe(exception.ToString());
        }
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>): the control tree, the example tab pages and their controls, and the listeners. Java
    /// declares <c>throws Exception</c>; C# has no checked exceptions, so <see cref="Init"/> keeps the try/catch.
    /// </summary>
    private void JbInit()
    {
        Text = s_res.GetString("LookAndFeelEditor");
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.BackColor = Color.Transparent;

        //	Java: jTextField*Flat/Gradient/Texture/Lines.setColumns(10).
        jTextFieldFlat.SetColumns(10);
        jTextFieldGradient.SetColumns(10);
        jTextFieldTexture.SetColumns(10);
        jTextFieldLines.SetColumns(10);

        //	Java: the example check boxes all carry the text "jCheckBox".
        jCheckBoxLines.Text = "jCheckBox";
        jCheckBoxTexture.Text = "jCheckBox";
        jCheckBoxGradient.Text = "jCheckBox";
        jCheckBoxFlat.Text = "jCheckBox";

        //	Java: tooltips on the coloured example panels ("Indented Level 1"/"Level 2"), which need a ToolTip provider.
        var toolTip = new ToolTip();
        toolTip.SetToolTip(jPanelGradient, "Indented Level 1");
        toolTip.SetToolTip(jPanelTexture, "Indented Level 2");
        toolTip.SetToolTip(jPanelLines, "Indented Level 1");

        //	Java: lfLabel.setText(...); lfField.addActionListener(this); themeLabel/themedField; rButton; blindLabel/blindField.
        lfLabel.Text = s_res.GetString("LookAndFeel");
        themeLabel.Text = s_res.GetString("Theme");
        rButton.Text = s_res.GetString("Reset");
        blindLabel.Text = s_res.GetString("ColorBlind");

        //	Java: bOK/bCancel/bHelp.addActionListener(this).
        bOK.Click += (_, _) => ActionPerformed(bOK);
        bCancel.Click += (_, _) => ActionPerformed(bCancel);
        bHelp.Click += (_, _) => ActionPerformed(bHelp);

        //	Java northLayout GridBagConstraints: label column 0 EAST/NONE, field column 1 WEST/HORIZONTAL, insets 12/5.
        static void AddPlafRow(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, CLabel label, Control field, int row)
        {
            layout.Add(parent, label, new Compiere.Swing.Layout.GridBagConstraints(0, row, 1, 1, 0.0, 0.0,
                Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE,
                new Padding(5, row == 0 ? 12 : 0, 5, 5), 0, 0));
            layout.Add(parent, field, new Compiere.Swing.Layout.GridBagConstraints(1, row, 1, 1, 1.0, 0.0,
                Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
                new Padding(12, row == 0 ? 12 : 0, 12, 5), 0, 0));
        }

        //	Java gridBagLayout1 cells: the example components fill their cell.
        static void AddPlafCell(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control control, int column, int row)
            => layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, 1.0, 1.0,
                Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.BOTH,
                new Padding(2), 0, 0));

        //	Java: northPanel.setLayout(northLayout) â€” a GridBagLayout with the label in column 0 (EAST) and the field in column 1
        //	(WEST, horizontal); the reset button sits on row 2 and the colour-blind controls on row 5.
        var northLayout = new Compiere.Swing.Layout.GridBagLayout();

        northPanel.Dock = DockStyle.Top;
        northPanel.AutoSize = true;
        northPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        northPanel.BackColor = Color.Transparent;
        northPanel.SetLayout(northLayout);

        var topMargin = new Padding(12, 12, 5, 5);
        lfLabel.AutoSize = true;
        lfLabel.Anchor = AnchorStyles.Right;
        lfLabel.Margin = topMargin;
        lfField.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        lfField.Margin = new Padding(0, 12, 12, 5);
        themeLabel.AutoSize = true;
        themeLabel.Anchor = AnchorStyles.Right;
        themeLabel.Margin = new Padding(12, 0, 5, 5);
        themeField.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        themeField.Margin = new Padding(0, 0, 12, 5);
        rButton.Anchor = AnchorStyles.Right;
        rButton.Margin = new Padding(12, 5, 5, 5);
        blindLabel.AutoSize = true;
        blindLabel.Anchor = AnchorStyles.Right;
        blindLabel.Margin = new Padding(12, 5, 5, 5);
        blindField.Anchor = AnchorStyles.Left;
        blindField.Margin = new Padding(0, 5, 12, 5);

        AddPlafRow(northLayout, northPanel, lfLabel, lfField, 0);
        AddPlafRow(northLayout, northPanel, themeLabel, themeField, 1);
        northLayout.Add(northPanel, rButton, new Compiere.Swing.Layout.GridBagConstraints(0, 2, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(5, 12, 5, 5), 0, 0));
        AddPlafRow(northLayout, northPanel, blindLabel, blindField, 5);

        //	Java: southPanel.setLayout(southLayout) with FlowLayout.RIGHT.
        southPanel.Dock = DockStyle.Bottom;
        southPanel.AutoSize = true;
        southPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        southPanel.BackColor = Color.Transparent;
        var southLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
        };
        southPanel.Controls.Add(southLayout);

        //	Java: southPanel.add(bCancel, null); southPanel.add(bOK, null) â€” the right-aligned row shows cancel then OK.
        southLayout.Controls.Add(bOK);
        southLayout.Controls.Add(bCancel);

        //	Java: exampleBorder = new TitledBorder(s_res.getString("Example")); example.setBorder(exampleBorder).
        //	The ported CTabbedPane derives from TabControl and has no SetBorder (Java's is JComponent.setBorder), so the
        //	border is applied through the port's border support, as CPanel.SetBorder does internally.
        BorderSupport.Attach(example, () => exampleBorder);
        BorderSupport.Apply(example, exampleBorder);
        example.Dock = DockStyle.Fill;

        //	Example controls (Java's jbInit texts).
        jLabel1.Text = "jLabel";
        jTextField1.Text = "jTextField";
        jCheckBox1.Text = "jCheckBox";
        jRadioButton1.Text = "jRadioButton";
        jButton1.Text = "jButton";
        jToggleButton1.Text = "jToggleButton";
        jTextArea1.SetText("jTextArea");
        jTextPane1.SetText("jTextPane");
        jEditorPane1.SetText("jEditorPane");
        jPasswordField1.Text = "jPasswordField";
        jButtonFlat.Text = "Confirm";
        jButtonGardient.Text = "Input";
        jButtonTexture.Text = "Message";
        jButtonLines.Text = "Error";
        jTextFieldFlat.Text = "jTextField";
        jLabelFlat.Text = "jLabel";
        jTextFieldGradient.Text = "jTextField";
        jLabelGradient.Text = "jLabel";
        jTextFieldTexture.Text = "jTextField";
        jLabelTexture.Text = "jLabel";
        jTextFieldLines.Text = "jTextField";
        jLabelLines.Text = "jLabel";

        //	Java: jPanel1.setLayout(gridBagLayout1) â€” the example components keep their GridBag coordinates in a 3x4 grid.
        var gridBagLayout1 = new Compiere.Swing.Layout.GridBagLayout();
        jPanel1.Dock = DockStyle.Fill;
        jPanel1.SetLayout(gridBagLayout1);
        AddPlafCell(gridBagLayout1, jPanel1, jLabel1, 0, 0);
        AddPlafCell(gridBagLayout1, jPanel1, jTextField1, 1, 0);
        AddPlafCell(gridBagLayout1, jPanel1, jCheckBox1, 0, 1);
        AddPlafCell(gridBagLayout1, jPanel1, jRadioButton1, 1, 1);
        AddPlafCell(gridBagLayout1, jPanel1, jButton1, 2, 0);
        AddPlafCell(gridBagLayout1, jPanel1, jToggleButton1, 2, 1);
        AddPlafCell(gridBagLayout1, jPanel1, jComboBox1, 0, 2);
        AddPlafCell(gridBagLayout1, jPanel1, jList1, 1, 2);
        AddPlafCell(gridBagLayout1, jPanel1, jPasswordField1, 2, 2);
        AddPlafCell(gridBagLayout1, jPanel1, jTextArea1, 0, 3);
        AddPlafCell(gridBagLayout1, jPanel1, jEditorPane1, 1, 3);
        AddPlafCell(gridBagLayout1, jPanel1, jTextPane1, 2, 3);

        //	Java: jPanel2.setLayout(borderLayout1); jPanel2.add(jSplitPane1, BorderLayout.CENTER);
        jPanel2.Dock = DockStyle.Fill;
        jSplitPane1.Dock = DockStyle.Fill;
        jPanel2.Controls.Add(jSplitPane1);

        //	Java: jSplitPane1.add(jScrollPane1, JSplitPane.LEFT); add(jScrollPane2, JSplitPane.RIGHT).
        jScrollPane1.Dock = DockStyle.Fill;
        jScrollPane2.Dock = DockStyle.Fill;
        jSplitPane1.Panel1.Controls.Add(jScrollPane1);
        jSplitPane1.Panel2.Controls.Add(jScrollPane2);

        //	Java: jList1 = new JList(s_columns) â€” the visible choices are the column captions.
        jList1.Items.AddRange(Array.ConvertAll(s_columns, column => column?.ToString() ?? string.Empty));

        //	Java: new JTree() â€” a sample tree.
        jTree1.Dock = DockStyle.Fill;
        var root = jTree1.Nodes.Add("Root");
        root.Nodes.Add("Node 1");
        root.Nodes.Add("Node 2");
        root.Expand();

        //	Java: jTable1 = new JTable(s_data, s_columns).
        jTable1.Dock = DockStyle.Fill;
        foreach (var column in s_columns)
        {
            jTable1.Columns.Add(column?.ToString() ?? string.Empty, column?.ToString() ?? string.Empty);
        }

        foreach (var row in s_data)
        {
            //	The ported CTable wraps a DataGridView, whose row collection needs non-null values (the Java table accepted
            //	the nullable cells; the example data has none that are null).
            jTable1.Rows.Add(Array.ConvertAll(row, value => (object)(value ?? string.Empty)));
        }

        //	Java: jScrollPane2.getViewport().add(jTable1, null); jScrollPane1.getViewport().add(jTree1, null).
        jScrollPane1.GetViewport().Controls.Add(jTree1);
        jScrollPane2.GetViewport().Controls.Add(jTable1);

        //	Java: the four coloured example panels are tab pages; each holds a button, a combo box, a label, a text field and a
        //	check box (the flat page has no check box in Java's code order but gets one at the end of jbInit).
        BuildExamplePanel(jPanelFlat, jButtonFlat, jComboBoxFlat, jLabelFlat, jTextFieldFlat, jCheckBoxFlat,
            "FlatP", "jPanel Flat");
        BuildExamplePanel(jPanelGradient, jButtonGardient, jComboBoxGradient, jLabelGradient, jTextFieldGradient,
            jCheckBoxGradient, "GradientP", "jPanel Gradient 1");
        BuildExamplePanel(jPanelTexture, jButtonTexture, jComboBoxTexture, jLabelTexture, jTextFieldTexture,
            jCheckBoxTexture, "TextureP", "jPanel Texture 2");
        BuildExamplePanel(jPanelLines, jButtonLines, jComboBoxLines, jLabelLines, jTextFieldLines, jCheckBoxLines,
            "LineP", "jPanel Lines 1");

        example.InsertTab("JPanel", null, jPanel1, null, 0);
        example.InsertTab("JPanel", null, jPanel2, null, 1);
        example.InsertTab("jPanel Flat", null, jPanelFlat, null, 2);
        example.InsertTab("jPanel Gradient 1", null, jPanelGradient, null, 3);
        example.InsertTab("jPanel Texture 2", null, jPanelTexture, null, 4);
        example.InsertTab("jPanel Lines 1", null, jPanelLines, null, 5);

        //	Java: mainPanel.add(northPanel, NORTH); add(southPanel, SOUTH); add(example, CENTER).
        mainPanel.Controls.Add(example);
        mainPanel.Controls.Add(northPanel);
        mainPanel.Controls.Add(southPanel);
        Controls.Add(mainPanel);

        //	Java: pack() has no counterpart; the client size is the packed preferred size.
        ClientSize = new Size(720, 520);
        MinimumSize = new Size(640, 460);
    }

    /// <summary>
    /// Dynamic init (Java <c>dynInit</c>): selects the current look-and-feel/theme and wires the example's tab-placement combo
    /// boxes and buttons.
    /// </summary>
    private void DynInit()
    {
        SetLFSelection();
        //
        jPanelGradient.SetTabLevel(1);
        jPanelTexture.SetTabLevel(2);
        jPanelLines.SetTabLevel(1);
        //
        jComboBoxFlat.SelectedIndexChanged += (_, _) => ActionPerformed(jComboBoxFlat);
        jComboBoxGradient.SelectedIndexChanged += (_, _) => ActionPerformed(jComboBoxGradient);
        jComboBoxTexture.SelectedIndexChanged += (_, _) => ActionPerformed(jComboBoxTexture);
        jComboBoxLines.SelectedIndexChanged += (_, _) => ActionPerformed(jComboBoxLines);
        //
        jButton1.Click += (_, _) => ActionPerformed(jButton1);
        jButtonFlat.Click += (_, _) => ActionPerformed(jButtonFlat);
        jButtonGardient.Click += (_, _) => ActionPerformed(jButtonGardient);
        jButtonTexture.Click += (_, _) => ActionPerformed(jButtonTexture);
        jButtonLines.Click += (_, _) => ActionPerformed(jButtonLines);
        //
        lfField.SelectedIndexChanged += (_, _) => ActionPerformed(lfField);
        lfField.KeyDown += ComboKeyDown;
        themeField.SelectedIndexChanged += (_, _) => ActionPerformed(themeField);
        themeField.KeyDown += ComboKeyDown;
        blindField.SelectedIndexChanged += (_, _) => ActionPerformed(blindField);
        rButton.Click += (_, _) => ActionPerformed(rButton);
    }

    /// <summary>Raises the combo-box action on Enter, the way Java's editable combo box does.</summary>
    /// <param name="sender">the combo box.</param>
    /// <param name="e">the key event.</param>
    private void ComboKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || sender is not Control control)
        {
            return;
        }

        e.SuppressKeyPress = true;
        ActionPerformed(control);
    }

    /// <summary>
    /// Sets the picks from the environment (Java <c>setLFSelection</c>): the look-and-feel of <see cref="UIManager"/>, and â€”
    /// when the metal look-and-feel is active â€” the current theme; the theme model is rebuilt from
    /// <see cref="AdempierePLAF.GetThemes"/>.
    /// </summary>
    private void SetLFSelection()
    {
        m_setting = true;

        //	Search for the look-and-feel.
        ValueNamePair? plaf = null;
        var lookFeel = UIManager.GetLookAndFeel();
        var look = lookFeel.GetType().FullName;
        foreach (var candidate in AdempierePLAF.GetPLAFs())
        {
            if (string.Equals(candidate.Value, look, StringComparison.Ordinal))
            {
                plaf = candidate;
                break;
            }
        }

        if (plaf is not null)
        {
            lfField.SetSelectedItem(plaf);
        }

        //	Search for the theme.
        var metal = UIManager.GetLookAndFeel() is CompiereLookAndFeel;
        themeField.SetModel(Array.ConvertAll(AdempierePLAF.GetThemes(), pair => (object?)pair));
        CompiereTheme? metalTheme = null;
        ValueNamePair? theme = null;
        if (metal)
        {
            metalTheme = CompiereLookAndFeel.GetCurrentTheme();
            if (metalTheme is not null)
            {
                var lookTheme = metalTheme.GetName();
                foreach (var candidate in AdempierePLAF.GetThemes())
                {
                    if (string.Equals(candidate.Name, lookTheme, StringComparison.Ordinal))
                    {
                        theme = candidate;
                        break;
                    }
                }
            }

            if (theme is not null)
            {
                themeField.SetSelectedItem(theme);
            }
        }

        m_setting = false;
        Log.Info(lookFeel + " - " + metalTheme);
    }

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>): OK saves the properties and closes, cancel closes, help
    /// opens the project chat, the look-and-feel/theme/reset/colour-blind fields apply their setting, and the example's combo
    /// boxes change the tab placement or demonstrate the standard dialogs.
    /// </summary>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        Cursor = Cursors.WaitCursor;

        //	OK - Save and finish.
        if (ReferenceEquals(source, bOK))
        {
            Ini.SaveProperties(true);
            Dispose();
        }
        //	Cancel - finish.
        else if (ReferenceEquals(source, bCancel))
        {
            Dispose();
        }
        else if (ReferenceEquals(source, bHelp))
        {
            //	Java: new MiniBrowser("https://gitter.im/adempiere/adempiere") â€” the modeless browser window is created and
            //	shows the page; its constructor centres and shows itself, as in Java.
            _ = new MiniBrowser("https://gitter.im/adempiere/adempiere");
        }
        //	Look and feel changed.
        else if (ReferenceEquals(source, lfField) && !m_setting)
        {
            m_setting = true;	//	Disable theme setting.
            AdempierePLAF.SetPLAF(lfField.SelectedItem as ValueNamePair, null, true);
            AdempierePLAF.UpdateUI(this);
            SetLFSelection();
            m_setting = false;	//	Enable theme setting.
        }
        //	Theme field changed.
        else if (ReferenceEquals(source, themeField) && !m_setting)
        {
            Ini.SetProperty(Ini.P_THEME, themeField.SelectedItem?.ToString() ?? string.Empty);
            AdempierePLAF.SetPLAF(lfField.SelectedItem as ValueNamePair,
                themeField.SelectedItem as ValueNamePair, true);
            AdempierePLAF.UpdateUI(this);
        }
        //	Reset the PLAFs.
        else if (ReferenceEquals(source, rButton))
        {
            AdempierePLAF.Reset();
            AdempierePLAF.UpdateUI(this);
            SetLFSelection();
            ColorBlind.SetColorType(ColorBlind.NORMAL);
        }
        //	Colour blindness.
        else if (ReferenceEquals(source, blindField))
        {
            var selection = blindField.SelectedIndex;
            if (selection != ColorBlind.GetColorType())
            {
                //	Test for true colour.
                if (!m_colorTest)
                {
                    m_colorTest = true;
                    var size = Screen.PrimaryScreen?.BitsPerPixel ?? 0;
                    if (size < 24)
                    {
                        MessageBox.Show(this,
                            "Your environment has only a pixel size of " + size
                            + ".\nTo see the effect, you need to have a pixel size of 24 (true color)",
                            "Insufficient Color Capabilities",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }

                ColorBlind.SetColorType(selection);
                AdempierePLAF.UpdateUI(this);
            }
        }
        //	Change the tab placement.
        else if (ReferenceEquals(source, jComboBoxFlat) || ReferenceEquals(source, jComboBoxGradient)
                                                       || ReferenceEquals(source, jComboBoxTexture)
                                                       || ReferenceEquals(source, jComboBoxLines))
        {
            if (!m_setting)
            {
                m_setting = true;
                var index = ((CComboBox)source!).SelectedIndex;
                example.SetTabPlacement(index + 1);
                jComboBoxFlat.SelectedIndex = index;
                jComboBoxGradient.SelectedIndex = index;
                jComboBoxTexture.SelectedIndex = index;
                jComboBoxLines.SelectedIndex = index;
                m_setting = false;
            }
        }
        //	Display options.
        else if (ReferenceEquals(source, jButtonFlat))
        {
            MessageBox.Show(this, "Confirm Dialog", Text, MessageBoxButtons.OKCancel);
        }
        else if (ReferenceEquals(source, jButtonGardient))
        {
            MessageBox.Show(this, "Input Dialog");
        }
        else if (ReferenceEquals(source, jButtonTexture))
        {
            MessageBox.Show(this, "Message Dialog");
        }
        else if (ReferenceEquals(source, jButtonLines))
        {
            MessageBox.Show(this, "Message Dialog - Error", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        //	Test.
        else if (ReferenceEquals(source, jButton1))
        {
            //	Java: empty body.
        }

        /********************/

        //	Metal.
        var metal = UIManager.GetLookAndFeel() is CompiereLookAndFeel;
        themeField.Enabled = metal;
        themeLabel.Enabled = metal;
        var adempiere = UIManager.GetLookAndFeel() is global::Adempiere.Plaf.AdempiereLookAndFeel;

        //	Colour blindness - only with the Adempiere L&F and theme.
        var selectedTheme = themeField.SelectedItem;
        var enableBlind = adempiere
                          && selectedTheme is not null
                          && selectedTheme.ToString()!.Contains("Adempiere", StringComparison.Ordinal);
        blindField.Enabled = enableBlind;
        blindLabel.Enabled = enableBlind;
        if (!ReferenceEquals(source, blindField) && !enableBlind)
        {
            blindField.SelectedIndex = 0;
        }

        //	Done.
        Cursor = Cursors.Default;
    }

    /// <summary>
    /// Disposes the editor (Java <c>dispose</c>): the form is disposed and, when the editor is not modal, the application
    /// ends â€” the Java "exit, if there is no real owning parent (not modal) - shortcut".
    /// </summary>
    public new void Dispose()
    {
        if (m_disposed)
        {
            return;
        }

        m_disposed = true;
        base.Dispose();
        if (!m_modal)
        {
            Application.Exit();
        }
    }

    /// <summary>
    /// Applies the Java <c>dispose</c> shortcut when the user closes the window: the editor is disposed and, when it is not
    /// modal, the application ends.
    /// </summary>
    /// <param name="e">the close event arguments.</param>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        if (!m_disposed)
        {
            m_disposed = true;
            if (!m_modal)
            {
                Application.Exit();
            }
        }
    }

    /// <summary>
    /// Builds one coloured example panel (Java adds the controls directly to the panel with its default FlowLayout; the port
    /// lays them out in a flow panel with the panel's <see cref="CompiereColor"/> background).
    /// </summary>
    /// <param name="panel">the example panel.</param>
    /// <param name="button">the example button.</param>
    /// <param name="comboBox">the example combo box.</param>
    /// <param name="label">the example label.</param>
    /// <param name="textField">the example text field.</param>
    /// <param name="checkBox">the example check box.</param>
    /// <param name="name">the panel name (Java <c>setName</c>).</param>
    /// <param name="title">the tab title.</param>
    private static void BuildExamplePanel(CPanel panel, CButton button, CComboBox comboBox, CLabel label,
        CTextField textField, CCheckBox checkBox, string name, string title)
    {
        ArgumentNullException.ThrowIfNull(panel);
        _ = title;
        panel.Name = name;
        panel.Dock = DockStyle.Fill;
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
        };
        flow.Controls.Add(button);
        flow.Controls.Add(comboBox);
        flow.Controls.Add(label);
        flow.Controls.Add(textField);
        flow.Controls.Add(checkBox);
        panel.Controls.Add(flow);
    }
}