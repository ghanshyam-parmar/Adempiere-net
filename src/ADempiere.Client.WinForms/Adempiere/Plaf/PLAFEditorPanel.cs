using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Plaf;

/// <summary>
/// Look-and-feel selection panel: two lists (look-and-feel and theme) above a live preview of the theme's controls. Port of
/// <c>org.adempiere.plaf.PLAFEditorPanel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and is used by <c>org.compiere.apps.Preference</c> as the "Look &amp; Feel" page: a
/// selection panel (the two lists) in the centre and the preview below it. The port keeps that structure and is a fully
/// functional panel: every field, the constructor, <c>init</c>, <c>setupUI</c>, <c>setupPreview</c>,
/// <c>setLFSelection</c>, both selection handlers, <c>updatePreviewComponents</c> and the two getters are ported, including
/// the two package-private helper classes the Java file declares next to the panel
/// (<see cref="GlassPane"/>, <see cref="PreviewPanel"/>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JButton</c> → <see cref="CButton"/>; <c>JLabel</c> →
/// <see cref="CLabel"/>; <c>JTextField</c> → <see cref="CTextField"/>; <c>JComboBox</c> → <see cref="CComboBox"/>;
/// <c>JCheckBox</c> → <see cref="CCheckBox"/>; <c>JRadioButton</c> → <see cref="CRadioButton"/>; <c>JTabbedPane</c> →
/// <see cref="CTabbedPane"/>; <c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JList</c> → <see cref="ListBox"/>;
/// <c>JTree</c> → <see cref="TreeView"/>; <c>JTable</c> → <see cref="CTable"/>.</item>
/// <item><c>BorderLayout</c> and <c>GridLayout</c> have no layout-manager counterpart (the same omission the ported
/// <c>PLAFEditor</c> makes): the border layout is expressed by docking (the selection panel fills, the preview part docks
/// bottom) and <c>GridLayout(1,3)</c> with <c>setHgap(4)</c> becomes a <see cref="TableLayoutPanel"/> with three equal
/// columns whose cell margins are 2 pixels (the half of the Java gap that falls on each side).</item>
/// <item><c>GridBagLayout</c>/<c>GridBagConstraints</c> → <see cref="TableLayoutPanel"/> with the same grid coordinates:
/// <c>gridx/gridy</c> → the cell, <c>gridwidth</c> → <see cref="TableLayoutPanel.SetColumnSpan"/>, <c>weightx/weighty</c> →
/// the column/row styles, <c>fill</c> → <see cref="Control.Dock"/> for <c>BOTH</c> and
/// <see cref="AnchorStyles"/> for <c>HORIZONTAL</c>, and <c>Insets</c> → <see cref="Control.Margin"/> through
/// <see cref="CellPadding"/> (the argument order differs: <c>Insets(top,left,bottom,right)</c> versus
/// <c>Padding(left,top,right,bottom)</c>).</item>
/// <item><c>JRootPane</c> → a plain <see cref="Panel"/>: its content pane becomes the three-column grid and its glass pane
/// becomes a <see cref="GlassPane"/> docked over the whole root pane (added last and brought to the front, which is what
/// "visible glass pane above the content pane" means in WinForms).</item>
/// <item><c>BoxLayout(tabPage1, Y_AXIS)</c> → a top-down <see cref="FlowLayoutPanel"/>.</item>
/// <item><c>setBorder(...)</c> is a <c>JComponent</c> call: <see cref="CPanel.SetBorder"/> exists, but
/// <see cref="CScrollPane"/>, <see cref="TreeView"/>, <see cref="CTable"/> and <see cref="CTabbedPane"/> have no border
/// property in WinForms, so their border is applied through the port's <c>BorderSupport</c> (the same mechanism
/// <c>PLAFEditor</c> uses for its tabbed pane).</item>
/// <item><c>JList.setVisibleRowCount(12)</c> has no WinForms counterpart: the list is created with
/// <see cref="ListBox.IntegralHeight"/> off and a height of twelve list rows, which is the visible result Java produced.</item>
/// <item><c>JTree()</c> builds Swing's sample tree in Java; the port builds the same classic sample nodes (colors, sports,
/// food) so the preview shows a populated tree.</item>
/// <item><c>JTable(s_data, s_columns)</c> → <see cref="CTable"/> whose columns and rows are filled from the same static
/// data; <c>scrollPane.setPreferredSize(jtable.getPreferredSize())</c> has no counterpart (a WinForms preferred size is
/// read-only) — the table's cell fills the grid, so no size hint is needed.</item>
/// <item><c>setFocusable(false)</c> → <see cref="Control.TabStop"/> = <see langword="false"/> (the control cannot be
/// reached with the keyboard, the visible effect of Java's flag); <c>setOpaque(...)</c> → the transparent
/// <see cref="Control.BackColor"/> for the radio button, while <c>button.setOpaque(true)</c> and
/// <c>tabPage1.setOpaque(false)</c> need no statement (a WinForms button always paints its background and a
/// <see cref="CPanel"/> is transparent unless a background is assigned).</item>
/// <item><c>setMargin(Insets)</c> → <see cref="Control.Padding"/>.</item>
/// <item><c>ListSelectionListener.valueChanged(ListSelectionEvent)</c> → <see cref="ListControl.SelectedIndexChanged"/>
/// with an argument-less handler (there is no <c>ListSelectionEvent</c> port); the <c>m_setting</c> flag keeps the
/// programmatic model updates from re-entering the handlers, exactly as in Java.</item>
/// <item><c>UIManager.getLookAndFeel()</c>/<c>setLookAndFeel</c> → the ported <see cref="UIManager"/>;
/// <c>lookFeel.getClass().getName()</c> → <see cref="Type.FullName"/>; <c>MetalLookAndFeel.getCurrentTheme()</c> →
/// <see cref="CompiereLookAndFeel.GetCurrentTheme"/>; <c>instanceof MetalLookAndFeel</c> → <c>is
/// <see cref="CompiereLookAndFeel"/></c> (the port's metal look-and-feel).</item>
/// <item><c>AdempierePLAF.setPLAF(laf, theme, false)</c>, <c>getPLAFs()</c>, <c>getThemes()</c>,
/// <c>getPrimary1()</c>, <c>getSecondary1()</c>, <c>setCurrentMetalTheme(...)</c> → the ported
/// <see cref="AdempierePLAF"/> members with the same names.</item>
/// <item><c>SwingUtilities.updateComponentTreeUI(component)</c> → <see cref="UpdateComponentTreeUI"/>: WinForms controls
/// are not painted by a look-and-feel delegate, so the substitute re-lays the tree out and repaints it (the port's controls
/// read their colours from <see cref="AdempierePLAF"/>).</item>
/// <item><c>previewPanel.paint(previewPanel.getGraphics())</c> → <see cref="Control.Refresh"/> on the preview panel, which
/// forces the immediate repaint Java requested.</item>
/// <item><c>setCursor(Cursor.getPredefinedCursor(...))</c> → <see cref="Control.Cursor"/> with
/// <see cref="Cursors.WaitCursor"/>/<see cref="Cursors.Default"/>.</item>
/// <item><c>DefaultComboBoxModel(getThemes())</c> on the <c>JList</c> → <see cref="ListBox.ObjectCollection"/> cleared and
/// refilled from <see cref="AdempierePLAF.GetThemes"/>.</item>
/// <item><c>java.util.logging.Logger.getLogger(PLAFEditor.class.getName())</c> → <see cref="CLogger"/> for
/// <see cref="PLAFEditor"/> (the same logger name); <c>ResourceBundle.getBundle("org.compiere.plaf.PlafRes")</c> → the
/// ported <see cref="PlafRes"/> bundle.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item>The Java package-private members keep their visibility: the fields <c>button</c>/<c>tabPage1</c> and the two
/// package-private classes at the end of the Java file are <see langword="internal"/> (the same visibility in one
/// assembly); all other fields are private as in Java.</item>
/// </list>
/// </remarks>
public class PLAFEditorPanel : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 3991197818429424319L;

    /// <summary>Logger (Java <c>log</c>; named after <see cref="PLAFEditor"/>, as in Java).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(PLAFEditor));

    /// <summary>Look-and-feel resource bundle (Java <c>s_res</c>).</summary>
    private static readonly PlafRes s_res = new();

    /// <summary>The preview table's column headers (Java <c>s_columns</c>).</summary>
    private static readonly object?[] s_columns = ["-0-", "-1-"];

    /// <summary>The preview table's data (Java <c>s_data</c>).</summary>
    private static readonly object?[][] s_data =
    [
        ["-00-", "-01-"],
        ["-10-", "-11-"],
        ["-20-", "-21-"],
        ["-30-", "-31-"],
        ["-O0-", "-O1-"],
        ["-l0-", "-l1-"],
    ];

    /// <summary>The preview panel (Java <c>previewPanel</c>).</summary>
    private readonly PreviewPanel previewPanel = new();

    /// <summary>The look-and-feel list; its items are <see cref="ValueNamePair"/>s (Java
    /// <c>new JList(AdempierePLAF.getPLAFs())</c>).</summary>
    private readonly ListBox lookList = CreateValueList(AdempierePLAF.GetPLAFs());

    /// <summary>The theme list, filled in <see cref="SetLFSelection"/> (Java <c>new JList()</c>).</summary>
    private readonly ListBox themeList = new();

    /// <summary>
    /// Disables the list event handling while the lists are updated from the <see cref="UIManager"/> (Java
    /// <c>m_setting</c>).
    /// </summary>
    private bool m_setting;

    //	Preview components.

    /// <summary>The error-background preview field (Java <c>error</c>).</summary>
    private readonly CTextField error = new(s_res.GetString("Error"));

    /// <summary>The mandatory-background preview field (Java <c>mandatory</c>).</summary>
    private readonly CTextField mandatory = new(s_res.GetString("Mandatory"));

    /// <summary>The preview button (Java <c>button</c>, package-private → <see langword="internal"/>).</summary>
    internal readonly CButton button = new("Button");

    /// <summary>The first preview tab page (Java <c>tabPage1</c>, package-private → <see langword="internal"/>).</summary>
    internal readonly CPanel tabPage1 = new();

    /// <summary>Creates the panel (Java <c>PLAFEditorPanel()</c>).</summary>
    public PLAFEditorPanel()
    {
        Init();
    }

    /// <summary>Initialises the panel (Java <c>init</c>): layout, preview and the current selection.</summary>
    private void Init()
    {
        SetupUI();
        SetupPreview();
        SetLFSelection();
    }

    /// <summary>
    /// Creates and lays out the selection and preview containers (Java <c>setupUI</c>).
    /// </summary>
    private void SetupUI()
    {
        //	Java: this.setLayout(new BorderLayout()).
        var selectionPanel = new CPanel { Dock = DockStyle.Fill };
        var previewPart = new CPanel { Dock = DockStyle.Bottom };

        //	Java: add(selectionPanel, BorderLayout.CENTER); add(previewPart, BorderLayout.SOUTH). The Fill child is added
        //	first so the bottom child keeps its edge space (WinForms dock layout order).
        Controls.Add(selectionPanel);
        Controls.Add(previewPart);

        //	Setup the look-and-feel/theme selection components (Java: selectionPanel.setLayout(new GridBagLayout())).
        var selectionGrid = CreateGrid(2, 2);
        selectionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F));
        selectionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        selectionGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        selectionGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        selectionPanel.Controls.Add(selectionGrid);

        var label = new CLabel(s_res.GetString("LookAndFeel"))
        {
            ForeColor = AdempierePLAF.GetPrimary1(),
            Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label(),
            Anchor = AnchorStyles.Left,
            AutoSize = true,
            Margin = CellPadding(5, 5, 0, 0),
        };
        selectionGrid.Controls.Add(label, 0, 0);

        label = new CLabel(s_res.GetString("Theme"))
        {
            ForeColor = AdempierePLAF.GetPrimary1(),
            Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label(),
            Anchor = AnchorStyles.Left,
            AutoSize = true,
            Margin = CellPadding(5, 0, 0, 0),
        };
        selectionGrid.Controls.Add(label, 1, 0);

        //	Java: lookList.setVisibleRowCount(12); JScrollPane scrollPane = new JScrollPane(lookList);
        //	scrollPane.setBorder(BorderFactory.createLineBorder(AdempierePLAF.getSecondary1(), 1));
        SetVisibleRowCount(lookList, 12);
        var scrollPane = WrapInScrollPane(lookList, AdempierePLAF.GetSecondary1());
        scrollPane.Margin = CellPadding(0, 5, 2, 2);
        //	Java: the GridBag ipadx = 100 widens the scroll pane.
        scrollPane.MinimumSize = new Size(100, 0);
        selectionGrid.Controls.Add(scrollPane, 0, 1);

        //	Java: themeList.setVisibleRowCount(12); a second JScrollPane with the same border.
        SetVisibleRowCount(themeList, 12);
        scrollPane = WrapInScrollPane(themeList, AdempierePLAF.GetSecondary1());
        scrollPane.Margin = CellPadding(0, 2, 2, 5);
        selectionGrid.Controls.Add(scrollPane, 1, 1);

        //	Java: previewPart.setBorder(BorderFactory.createEmptyBorder()); previewPart.setLayout(new GridBagLayout()).
        previewPart.SetBorder(BorderFactory.CreateEmptyBorder());
        previewPart.AutoSize = true;
        previewPart.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        var previewGrid = CreateGrid(2, 2);
        previewGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        previewGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        previewGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        previewPart.Controls.Add(previewGrid);

        label = new CLabel(s_res.GetString("Preview"))
        {
            ForeColor = AdempierePLAF.GetPrimary1(),
            Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label(),
            Anchor = AnchorStyles.Left,
            AutoSize = true,
            Margin = CellPadding(5, 5, 0, 0),
        };
        previewGrid.Controls.Add(label, 0, 0);

        //	Java: previewPart.add(previewPanel, new GridBagConstraints(0, 1, 2, 1, …)) — the panel spans both columns.
        previewPanel.Dock = DockStyle.Fill;
        previewPanel.Margin = CellPadding(0, 5, 5, 5);
        previewGrid.Controls.Add(previewPanel, 0, 1);
        previewGrid.SetColumnSpan(previewPanel, 2);

        //	Java: the two list selection listeners.
        lookList.SelectedIndexChanged += (_, _) => LookAndFeelSelectionChanged();
        themeList.SelectedIndexChanged += (_, _) => ThemeSelectionChanged();
    }

    /// <summary>
    /// Handles a theme selection change (Java <c>themeSelectionChanged(ListSelectionEvent)</c>): the look-and-feel and theme
    /// are applied, the preview is captured with the new theme and the look-and-feel settings are restored.
    /// </summary>
    protected void ThemeSelectionChanged()
    {
        if (m_setting)
        {
            return;
        }

        Cursor = Cursors.WaitCursor;
        var laf = lookList.SelectedItem as ValueNamePair;
        var theme = themeList.SelectedItem as ValueNamePair;
        var currentLaf = UIManager.GetLookAndFeel();
        var currentTheme = CompiereLookAndFeel.GetCurrentTheme();
        AdempierePLAF.SetPLAF(laf, theme, false);
        previewPanel.Refresh(currentLaf, currentTheme);
        UpdateComponentTreeUI(previewPanel);
        UpdatePreviewComponents();
        SetLFSelection();
        Cursor = Cursors.Default;
        previewPanel.Refresh();
    }

    /// <summary>
    /// Handles a look-and-feel selection change (Java <c>lookAndFeelSelectionChanged(ListSelectionEvent)</c>): the
    /// look-and-feel is applied with its default theme, the preview is captured with the new look and the look-and-feel
    /// settings are restored.
    /// </summary>
    protected void LookAndFeelSelectionChanged()
    {
        if (m_setting)
        {
            return;
        }

        Cursor = Cursors.WaitCursor;
        var laf = lookList.SelectedItem as ValueNamePair;
        var currentLaf = UIManager.GetLookAndFeel();
        var currentTheme = CompiereLookAndFeel.GetCurrentTheme();
        AdempierePLAF.SetPLAF(laf, null, false);
        previewPanel.Refresh(currentLaf, currentTheme);
        UpdateComponentTreeUI(previewPanel);
        UpdatePreviewComponents();
        SetLFSelection();
        Cursor = Cursors.Default;
        previewPanel.Refresh();
    }

    /// <summary>
    /// Re-applies the preview components' states after a look-and-feel change (Java <c>updatePreviewComponents</c>).
    /// </summary>
    private void UpdatePreviewComponents()
    {
        //	Java: error.setBackground(true) — the error background.
        error.SetBackground(true);
        //	Java: mandatory.setMandatory(true) — the mandatory background.
        mandatory.SetMandatory(true);
        //	Java: button.setOpaque(true) — a WinForms button always paints its own background, so there is nothing to set.
        //	Java: tabPage1.setOpaque(false) — a ported CPanel is transparent unless a background is assigned (its default).
    }

    /// <summary>
    /// Creates the preview controls (Java <c>setupPreview</c>): three columns with a tree, a table and a tabbed page.
    /// </summary>
    private void SetupPreview()
    {
        //	Java: JRootPane rootPane = new JRootPane(); the port's root pane is a panel whose children are the content pane
        //	and the glass pane.
        var rootPane = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        previewPanel.Dock = DockStyle.Fill;
        previewPanel.SetBorder(BorderFactory.CreateLineBorder(AdempierePLAF.GetSecondary1(), 1));
        //	Java relies on the surrounding container for the preview height (the GridBag row has weighty 1); the minimum size
        //	keeps the preview visible when the panel is docked to the bottom — a documented port choice, not a Java member.
        previewPanel.MinimumSize = new Size(0, 120);
        previewPanel.Controls.Add(rootPane);

        //	Java: rootPane.getContentPane().setLayout(new GridLayout(1, 3)) with an horizontal gap of 4.
        var contentPane = CreateGrid(3, 1);
        contentPane.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        for (var column = 0; column < 3; column++)
        {
            contentPane.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3));
        }

        rootPane.Controls.Add(contentPane);

        //	Java: rootPane.setGlassPane(new GlassPane()); rootPane.getGlassPane().setVisible(true).
        var glassPane = new GlassPane { Dock = DockStyle.Fill };
        rootPane.Controls.Add(glassPane);
        glassPane.BringToFront();

        var column1 = new CPanel { Dock = DockStyle.Fill };
        contentPane.Controls.Add(column1, 0, 0);
        var column2 = new CPanel { Dock = DockStyle.Fill };
        contentPane.Controls.Add(column2, 1, 0);
        var column3 = new CPanel { Dock = DockStyle.Fill };
        contentPane.Controls.Add(column3, 2, 0);

        //	Column 1: a tree above a normal and an error text field.
        var column1Grid = CreateGrid(2, 2);
        column1Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        column1Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        column1Grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        column1Grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        column1.Controls.Add(column1Grid);

        var jtree = CreateSampleTree();
        jtree.Dock = DockStyle.Fill;
        jtree.Margin = CellPadding(5, 5, 2, 2);
        ApplyBorder(jtree, BorderFactory.CreateLineBorder(AdempierePLAF.GetSecondary1(), 1));
        column1Grid.Controls.Add(jtree, 0, 0);
        column1Grid.SetColumnSpan(jtree, 2);

        var normal = new CTextField("Text Field")
        {
            TabStop = false,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Margin = CellPadding(2, 5, 5, 2),
        };
        column1Grid.Controls.Add(normal, 0, 1);

        error.SetBackground(true);
        error.TabStop = false;
        error.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        error.Margin = CellPadding(2, 2, 5, 2);
        column1Grid.Controls.Add(error, 1, 1);

        //	Column 2: a table above the mandatory and inactive text fields.
        var column2Grid = CreateGrid(2, 2);
        column2Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        column2Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        column2Grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        column2Grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        column2.Controls.Add(column2Grid);

        var jtable = new CTable { Dock = DockStyle.Fill };
        foreach (var column in s_columns)
        {
            jtable.Columns.Add(column?.ToString() ?? string.Empty, column?.ToString() ?? string.Empty);
        }

        foreach (var row in s_data)
        {
            //	The ported CTable wraps a DataGridView, whose row collection needs non-null values (the Java table accepted
            //	the nullable cells; the sample data has none that are null).
            jtable.Rows.Add(Array.ConvertAll(row, value => (object)(value ?? string.Empty)));
        }

        var tableScroll = new CScrollPane(jtable) { Dock = DockStyle.Fill };
        tableScroll.Margin = CellPadding(5, 2, 2, 2);
        jtable.Dock = DockStyle.Fill;
        column2Grid.Controls.Add(tableScroll, 0, 0);
        column2Grid.SetColumnSpan(tableScroll, 2);

        mandatory.SetMandatory(true);
        mandatory.TabStop = false;
        mandatory.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        mandatory.Margin = CellPadding(2, 2, 5, 2);
        column2Grid.Controls.Add(mandatory, 0, 1);

        var inactive = new CTextField(s_res.GetString("Inactive"))
        {
            Enabled = false,
            TabStop = false,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Margin = CellPadding(2, 2, 5, 2),
        };
        column2Grid.Controls.Add(inactive, 1, 1);

        //	Column 3: the tabbed pane above the editable and fixed combo boxes.
        var column3Grid = CreateGrid(2, 2);
        column3Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        column3Grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        column3Grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        column3Grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        column3.Controls.Add(column3Grid);

        var tab = new CTabbedPane { Dock = DockStyle.Fill };
        tab.Margin = CellPadding(5, 2, 2, 5);
        column3Grid.Controls.Add(tab, 0, 0);
        column3Grid.SetColumnSpan(tab, 2);

        var editable = new CComboBox(new object?[] { "Editable" })
        {
            TabStop = false,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Margin = CellPadding(2, 2, 5, 2),
        };
        editable.SetEditable(true);
        column3Grid.Controls.Add(editable, 0, 1);

        var choice = new CComboBox(new object?[] { "Choice" })
        {
            TabStop = false,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Margin = CellPadding(2, 2, 5, 5),
        };
        choice.SetEditable(false);
        column3Grid.Controls.Add(choice, 1, 1);

        //	Java: tabPage1.setLayout(new BoxLayout(tabPage1, BoxLayout.Y_AXIS)) — a top-down flow.
        var tabPageLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
        };
        tabPage1.Controls.Add(tabPageLayout);

        var radio = new CRadioButton("Radio")
        {
            Checked = true,
            Padding = new Padding(5),
            TabStop = false,
            BackColor = Color.Transparent,
        };
        tabPageLayout.Controls.Add(radio);

        var checkBox = new CCheckBox("Checkbox")
        {
            Checked = true,
            Padding = new Padding(5),
            TabStop = false,
        };
        tabPageLayout.Controls.Add(checkBox);

        var label = new CLabel("Label")
        {
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = true,
            TabStop = false,
        };
        label.SetBorder(BorderFactory.CreateEmptyBorder(5, 5, 5, 5));
        tabPageLayout.Controls.Add(label);

        button.Padding = new Padding(5);
        button.TabStop = false;
        tabPageLayout.Controls.Add(button);

        tab.InsertTab("tab1", null, tabPage1, null, 0);
        tab.InsertTab("tab2", null, new CPanel(), null, 1);
    }

    /// <summary>
    /// Updates both lists to show the current selection (Java <c>setLFSelection</c>).
    /// </summary>
    private void SetLFSelection()
    {
        m_setting = true;
        //	Search for the look-and-feel.
        ValueNamePair? plaf = null;
        var lookFeel = UIManager.GetLookAndFeel();
        var look = lookFeel.GetType().FullName;
        var lookAndFeels = AdempierePLAF.GetPLAFs();
        foreach (var vp in lookAndFeels)
        {
            if (string.Equals(vp.Value, look, StringComparison.Ordinal))
            {
                plaf = vp;
                break;
            }
        }

        if (plaf is not null)
        {
            lookList.SelectedItem = plaf;
        }

        //	Search for the theme.
        CompiereTheme? metalTheme = null;
        ValueNamePair? theme = null;
        var metal = UIManager.GetLookAndFeel() is CompiereLookAndFeel;
        //	Java: themeList.setModel(new DefaultComboBoxModel(AdempierePLAF.getThemes())).
        var themes = AdempierePLAF.GetThemes();
        themeList.BeginUpdate();
        try
        {
            themeList.Items.Clear();
            foreach (var vp in themes)
            {
                themeList.Items.Add(vp);
            }
        }
        finally
        {
            themeList.EndUpdate();
        }

        if (metal)
        {
            theme = null;
            metalTheme = CompiereLookAndFeel.GetCurrentTheme();
            if (metalTheme is not null)
            {
                var lookTheme = metalTheme.GetName();
                foreach (var vp in themes)
                {
                    if (string.Equals(vp.Name, lookTheme, StringComparison.Ordinal))
                    {
                        theme = vp;
                        break;
                    }
                }
            }

            if (theme is not null)
            {
                themeList.SelectedItem = theme;
            }
        }

        m_setting = false;
        log.Info(lookFeel + " - " + metalTheme);
    }

    /// <summary>
    /// The look-and-feel selected by the user (Java <c>getSelectedLook</c>).
    /// </summary>
    /// <returns>the selected pair, or <see langword="null"/> when nothing is selected.</returns>
    public ValueNamePair? GetSelectedLook() => lookList.SelectedItem as ValueNamePair;

    /// <summary>
    /// The theme selected by the user (Java <c>getSelectedTheme</c>).
    /// </summary>
    /// <returns>the selected pair, or <see langword="null"/> when nothing is selected.</returns>
    public ValueNamePair? GetSelectedTheme() => themeList.SelectedItem as ValueNamePair;

    /// <summary>
    /// Substitute for <c>SwingUtilities.updateComponentTreeUI(Component)</c>: Swing re-installs every component's UI
    /// delegate; WinForms controls paint themselves, so the tree is laid out again and repainted (the port's controls read
    /// their colours from <see cref="AdempierePLAF"/>).
    /// </summary>
    /// <param name="control">the root of the tree.</param>
    internal static void UpdateComponentTreeUI(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        control.SuspendLayout();
        try
        {
            control.PerformLayout();
            foreach (Control child in control.Controls)
            {
                UpdateComponentTreeUI(child);
            }
        }
        finally
        {
            control.ResumeLayout();
        }

        control.Invalidate(true);
    }

    /// <summary>
    /// Creates a fill-docked, transparent table layout with the same number of columns and rows as the Java
    /// <c>GridBagLayout</c>; the column/row styles are added by the caller.
    /// </summary>
    /// <param name="columnCount">the number of columns.</param>
    /// <param name="rowCount">the number of rows.</param>
    /// <returns>the grid.</returns>
    private static TableLayoutPanel CreateGrid(int columnCount, int rowCount) => new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = columnCount,
        RowCount = rowCount,
        BackColor = Color.Transparent,
    };

    /// <summary>
    /// Converts Java <c>Insets(top, left, bottom, right)</c> to WinForms <c>Padding(left, top, right, bottom)</c>.
    /// </summary>
    /// <param name="top">the top inset.</param>
    /// <param name="left">the left inset.</param>
    /// <param name="bottom">the bottom inset.</param>
    /// <param name="right">the right inset.</param>
    /// <returns>the padding.</returns>
    private static Padding CellPadding(int top, int left, int bottom, int right) => new(left, top, right, bottom);

    /// <summary>
    /// Sets the visible row count of a list (Java <c>JList.setVisibleRowCount</c>): a WinForms list box has no such
    /// property, so the height is set to that many list rows.
    /// </summary>
    /// <param name="list">the list.</param>
    /// <param name="rows">the number of rows.</param>
    private static void SetVisibleRowCount(ListBox list, int rows)
    {
        list.IntegralHeight = false;
        list.Height = Math.Max(1, list.ItemHeight) * rows;
    }

    /// <summary>
    /// Wraps a list in a scroll pane with the Java line border (Java <c>new JScrollPane(list)</c> plus
    /// <c>setBorder(createLineBorder(...))</c>).
    /// </summary>
    /// <param name="list">the list to wrap.</param>
    /// <param name="borderColor">the border colour.</param>
    /// <returns>the scroll pane.</returns>
    private static CScrollPane WrapInScrollPane(Control list, Color borderColor)
    {
        var scrollPane = new CScrollPane(list) { Dock = DockStyle.Fill };
        list.Dock = DockStyle.Fill;
        ApplyBorder(scrollPane, BorderFactory.CreateLineBorder(borderColor, 1));
        return scrollPane;
    }

    /// <summary>
    /// Applies a border to a control that has no border property in WinForms (the port's <c>BorderSupport</c> mechanism).
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="border">the border.</param>
    private static void ApplyBorder(Control control, Border? border)
    {
        BorderSupport.Attach(control, () => border);
        BorderSupport.Apply(control, border);
    }

    /// <summary>
    /// Creates a tree with Swing's classic <c>JTree()</c> sample nodes (Java's default tree model), so the preview shows a
    /// populated tree.
    /// </summary>
    /// <returns>the tree.</returns>
    private static TreeView CreateSampleTree()
    {
        var tree = new TreeView { TabStop = false, BorderStyle = BorderStyle.None };
        var root = tree.Nodes.Add("JTree");
        var colors = root.Nodes.Add("colors");
        colors.Nodes.Add("blue");
        colors.Nodes.Add("violet");
        colors.Nodes.Add("red");
        colors.Nodes.Add("yellow");
        var sports = root.Nodes.Add("sports");
        sports.Nodes.Add("baseball");
        sports.Nodes.Add("soccer");
        sports.Nodes.Add("football");
        sports.Nodes.Add("hockey");
        var food = root.Nodes.Add("food");
        food.Nodes.Add("hot dogs");
        food.Nodes.Add("pizza");
        food.Nodes.Add("ravioli");
        root.Expand();
        return tree;
    }

    /// <summary>
    /// Creates a list box holding <see cref="ValueNamePair"/> items (Java <c>new JList(Object[])</c>); a pair renders its
    /// name through <see cref="NamePair.ToString"/>, as in Java.
    /// </summary>
    /// <param name="pairs">the items.</param>
    /// <returns>the list.</returns>
    private static ListBox CreateValueList(IEnumerable<ValueNamePair> pairs)
    {
        var list = new ListBox();
        foreach (var pair in pairs)
        {
            list.Items.Add(pair);
        }

        return list;
    }
}

/// <summary>
/// Glass pane that blocks the input of the preview components (port of the Java class <c>GlassPane</c> that the
/// <c>PLAFEditorPanel.java</c> file declares next to the panel).
/// </summary>
/// <remarks>
/// <para>Java extends <c>JComponent</c> and installs empty mouse, key and focus listeners; a visible glass pane receives every
/// input event, so the preview controls below it are inert. The port is a transparent <see cref="CPanel"/> docked over the
/// preview's root pane and brought to the front: as the topmost child window it receives the mouse clicks that would
/// otherwise reach the preview controls, and the empty handlers keep the Java intent visible.</para>
/// <para><b>Documented substitution:</b> <c>JComponent</c> → <see cref="CPanel"/> (the port's container); <c>MouseAdapter</c>,
/// <c>KeyAdapter</c> and <c>FocusAdapter</c> → the controls' own events. Like the Java glass pane it does not block keyboard
/// traversal (Swing's does not either); it blocks the pointer. The Java class is package-private → <see langword="internal"/>
/// here, the same visibility.</para>
/// </remarks>
internal sealed class GlassPane : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -4416920279272513L;

    /// <summary>
    /// Creates the glass pane (Java <c>GlassPane()</c>): empty input listeners and no tab stop.
    /// </summary>
    internal GlassPane()
    {
        TabStop = false;
        //	Java: addMouseListener(new MouseAdapter() {}); addKeyListener(new KeyAdapter() {});
        //	addFocusListener(new FocusAdapter() {}) — empty listeners that consume the input.
        MouseDown += ConsumeMouse;
        KeyDown += ConsumeKey;
        Enter += ConsumeFocus;
    }

    /// <summary>Consumes a mouse event (the Java anonymous <c>MouseAdapter</c>).</summary>
    /// <param name="sender">the pane.</param>
    /// <param name="e">the mouse event arguments.</param>
    private static void ConsumeMouse(object? sender, MouseEventArgs e)
    {
        _ = sender;
        _ = e;
    }

    /// <summary>Consumes a key event (the Java anonymous <c>KeyAdapter</c>).</summary>
    /// <param name="sender">the pane.</param>
    /// <param name="e">the key event arguments.</param>
    private static void ConsumeKey(object? sender, KeyEventArgs e)
    {
        _ = sender;
        _ = e;
    }

    /// <summary>Consumes a focus event (the Java anonymous <c>FocusAdapter</c>).</summary>
    /// <param name="sender">the pane.</param>
    /// <param name="e">the event arguments.</param>
    private static void ConsumeFocus(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
    }
}

/// <summary>
/// Preview panel that only repaints when the look-and-feel or the theme changed (port of the Java class
/// <c>PreviewPanel</c> that the <c>PLAFEditorPanel.java</c> file declares next to the panel).
/// </summary>
/// <remarks>
/// <para>Java overrides <c>JPanel.paint(Graphics)</c>: on the first paint after <see cref="Refresh(LookAndFeel,
/// CompiereTheme)"/> it renders the current control tree into an image, then restores the previous look-and-feel (which the
/// selection handlers changed temporarily to capture the preview) and afterwards only draws the captured image. The port
/// keeps that behaviour: the override <see cref="OnPaint"/> captures with <see cref="Control.DrawToBitmap"/> (the WinForms
/// way to render a control tree into a bitmap), then draws it, and restores the look-and-feel through
/// <see cref="AdempierePLAF.SetCurrentMetalTheme"/> and <see cref="UIManager.SetLookAndFeel(LookAndFeel)"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BufferedImage</c>/<c>createImage(w,h)</c> → <see cref="Bitmap"/>; <c>super.paint(image.createGraphics())</c> →
/// <see cref="Control.DrawToBitmap"/> (a private re-entrancy flag makes the inner paint pass draw the normal background
/// instead of recursing); <c>g.drawImage(image, 0, 0, null)</c> →
/// <see cref="Graphics.DrawImage(Image, int, int)"/>.</item>
/// <item><c>paint(Graphics)</c> → <see cref="OnPaint"/>; when the captured image is drawn the port — like the Java override
/// — does not call the base paint, so the captured pixels are what the user sees.</item>
/// <item><c>refresh(LookAndFeel, MetalTheme)</c> → <see cref="Refresh(LookAndFeel, CompiereTheme)"/>, an overload of the
/// WinForms <see cref="Control.Refresh"/> (the Java name is kept). <c>MetalTheme</c> → <see cref="CompiereTheme"/>;
/// <c>instanceof MetalLookAndFeel</c> → <c>is <see cref="CompiereLookAndFeel"/></c>;
/// <c>UnsupportedLookAndFeelException</c> has no counterpart and the port's <see cref="UIManager.SetLookAndFeel(LookAndFeel)"/>
/// does not throw, so the Java catch is kept only as the documented empty branch.</item>
/// <item><c>SwingUtilities.updateComponentTreeUI(this)</c> → <see cref="PLAFEditorPanel.UpdateComponentTreeUI"/>.</item>
/// <item>The Java class is package-private → <see langword="internal"/> here, the same visibility.</item>
/// </list>
/// </remarks>
internal sealed class PreviewPanel : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 6028614986952449622L;

    /// <summary>Whether the next paint captures the preview (Java <c>capture = true</c>).</summary>
    private bool capture = true;

    /// <summary>The look-and-feel to restore after the capture (Java <c>laf</c>).</summary>
    private LookAndFeel? laf;

    /// <summary>The theme to restore after the capture (Java <c>theme</c>).</summary>
    private CompiereTheme? theme;

    /// <summary>The captured image (Java <c>image</c>).</summary>
    private Bitmap? image;

    /// <summary>Port-only guard so the capture's own paint pass does not recurse.</summary>
    private bool capturing;

    /// <summary>
    /// Paints the preview (Java <c>paint(Graphics)</c>): captures the control tree with the temporarily applied
    /// look-and-feel, restores the previous one, and afterwards only draws the captured image.
    /// </summary>
    /// <param name="e">the paint event arguments.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        if (capturing)
        {
            //	The paint pass of the capture itself: draw the panel normally into the bitmap.
            base.OnPaint(e);
            return;
        }

        if (capture)
        {
            //	Capture preview image.
            image?.Dispose();
            var bitmap = Width > 0 && Height > 0 ? new Bitmap(Width, Height) : null;
            image = bitmap;
            if (bitmap is not null)
            {
                capturing = true;
                try
                {
                    DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }
                finally
                {
                    capturing = false;
                }

                e.Graphics.DrawImage(bitmap, 0, 0);
            }

            capture = false;
            if (laf is not null)
            {
                //	Reset to the original setting.
                if (laf is CompiereLookAndFeel)
                {
                    AdempierePLAF.SetCurrentMetalTheme(laf, theme);
                }

                try
                {
                    UIManager.SetLookAndFeel(laf);
                }
                catch (Exception)
                {
                    //	Java caught UnsupportedLookAndFeelException here; the ported UIManager does not throw.
                }

                PLAFEditorPanel.UpdateComponentTreeUI(this);
                laf = null;
                theme = null;
            }
        }
        else if (image is not null)
        {
            //	Draw the captured preview image.
            e.Graphics.DrawImage(image, 0, 0);
        }
    }

    /// <summary>
    /// Refreshes the look-and-feel preview, restoring the original setting after the refresh (Java
    /// <c>refresh(LookAndFeel, MetalTheme)</c>). Overloads the WinForms <see cref="Control.Refresh"/>.
    /// </summary>
    /// <param name="currentLaf">the current look-and-feel to restore after the capture.</param>
    /// <param name="currentTheme">the current theme to restore after the capture.</param>
    public void Refresh(LookAndFeel? currentLaf, CompiereTheme? currentTheme)
    {
        laf = currentLaf;
        theme = currentTheme;
        capture = true;
    }
}
