using Adempiere.Plaf;
using Compiere.Plaf;
using Compiere.Swing;

namespace Compiere.Plaf;

/// <summary>
/// Compiere theme editor: a dialog that shows the metal colours, the Adempiere field colours and the fonts of the current
/// theme, and writes the changes the user picks back into <see cref="CompiereTheme"/>. Port of
/// <c>org.compiere.plaf.CompiereThemeEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CDialog</c> and implements <c>ActionListener</c>; every button opens a <c>JColorChooser</c> or the
/// client's <c>FontChooser</c>, stores the result in the matching <see cref="CompiereTheme"/> field and then refreshes the
/// dialog (<c>dynInit</c>). The port keeps that structure and is a fully functional WinForms dialog: the colour swatches are
/// the ported <see cref="CButton"/> controls, the colour chooser is the WinForms <see cref="ColorDialog"/> and the font
/// chooser is the ported <see cref="FontChooser"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → <see cref="Form"/> through <see cref="CDialog"/>; <c>getContentPane()</c> disappears because a
/// WinForms form is its own content pane. Java's <c>dispose()</c> is the form's <see cref="Control.Dispose()"/>.</item>
/// <item><c>BorderLayout</c>/<c>FlowLayout</c>/<c>GridLayout</c> and the receiver fields <c>confirmLayout</c>,
/// <c>centerLayout</c>, <c>metalColorLayout</c>, <c>adempiereColorLayout</c>, <c>fontLayout</c> have no layout-manager
/// counterpart (the same omission the ported <see cref="FontChooser"/> makes). The BorderLayout is expressed by docking, the
/// two grid layouts by <see cref="TableLayoutPanel"/> with the same row/column counts and gaps (9 metal-colour cells, 8
/// Adempiere-colour cells, 6 font cells) and the right-aligned FlowLayout by a right-to-left
/// <see cref="FlowLayoutPanel"/>.</item>
/// <item><c>JColorChooser.showDialog(parent, title, initial)</c> → <see cref="ColorDialog"/> (see
/// <see cref="ShowColorDialog"/>). Java's chooser is modal and returns <see langword="null"/> when cancelled; the port does the
/// same. The chooser <i>title</i> cannot be set on a WinForms <see cref="ColorDialog"/> (a documented gap).</item>
/// <item><c>new ColorUIResource(...)</c> and <c>new FontUIResource(...)</c> → <see cref="Color"/> and <see cref="Font"/>, which
/// are what the ported theme stores.</item>
/// <item><c>CompiereTheme.primary1</c> … <c>txt_error</c> are package-private <c>static</c> fields in Java; the port declares
/// them <see langword="protected"/> <c>static</c>, which another class cannot write. The nested <see cref="ThemeFields"/> class
/// derives from <see cref="CompiereTheme"/> and exposes the same fields, which is the port's local stand-in for the Java
/// package access (reported as a dependency gap: widening the port fields to <see langword="internal"/> would remove the
/// shim).</item>
/// <item><c>UIManager.getLookAndFeel() instanceof MetalLookAndFeel</c> → the port's
/// <see cref="CompiereLookAndFeel"/> (the look-and-feel that owns the metal theme); the Java body itself only contains a
/// commented-out <c>AdempiereTheme.setTheme()</c> in that branch, so the port has nothing to execute there either.</item>
/// <item><c>AdempierePLAF.showCenterScreen(this)</c> → <see cref="AdempierePLAF.ShowCenterScreen(Form?)"/>; the ported helper
/// makes the form visible and does not block, so a caller that needs the modal behaviour shows the editor with
/// <see cref="Form.ShowDialog()"/> (the same note the ported <see cref="FontChooser"/> carries).</item>
/// <item><c>s_res = ResourceBundle.getBundle("org.compiere.plaf.PlafRes")</c> → the ported <see cref="PlafRes"/> bundle.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item>Java's commented-out save call (<c>//CompiereTheme.saveEx()</c> under OK) stays commented out: the port does not
/// invent a persistence path.</item>
/// </list>
/// </remarks>
public class CompiereThemeEditor : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 6865599987532875192L;

    /// <summary>Look-and-feel resource bundle (Java <c>s_res</c>).</summary>
    private static readonly PlafRes s_res = new();

    /// <summary>The primary-1 colour button (Java <c>primary1</c>).</summary>
    private readonly CButton primary1 = new();

    /// <summary>The primary-2 colour button (Java <c>primary2</c>).</summary>
    private readonly CButton primary2 = new();

    /// <summary>The primary-3 colour button (Java <c>primary3</c>).</summary>
    private readonly CButton primary3 = new();

    /// <summary>The secondary-1 colour button (Java <c>secondary1</c>).</summary>
    private readonly CButton secondary1 = new();

    /// <summary>The secondary-2 colour button (Java <c>secondary2</c>).</summary>
    private readonly CButton secondary2 = new();

    /// <summary>The secondary-3 colour button (Java <c>secondary3</c>).</summary>
    private readonly CButton secondary3 = new();

    /// <summary>The control-font button (Java <c>controlFont</c>).</summary>
    private readonly CButton controlFont = new();

    /// <summary>The system-font button (Java <c>systemFont</c>).</summary>
    private readonly CButton systemFont = new();

    /// <summary>The user-font button (Java <c>userFont</c>).</summary>
    private readonly CButton userFont = new();

    /// <summary>The small-font button (Java <c>smallFont</c>).</summary>
    private readonly CButton smallFont = new();

    /// <summary>The mandatory-field colour button (Java <c>mandatory</c>).</summary>
    private readonly CButton mandatory = new();

    /// <summary>The error-field colour button (Java <c>error</c>).</summary>
    private readonly CButton error = new();

    /// <summary>The window-title-font button (Java <c>windowFont</c>).</summary>
    private readonly CButton windowFont = new();

    /// <summary>The menu-font button (Java <c>menuFont</c>).</summary>
    private readonly CButton menuFont = new();

    /// <summary>The white colour button (Java <c>white</c>).</summary>
    private readonly CButton white = new();

    /// <summary>The black colour button (Java <c>black</c>).</summary>
    private readonly CButton black = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly FlowLayoutPanel confirmPanel = new();

    /// <summary>The inactive-field colour button (Java <c>inactive</c>).</summary>
    private readonly CButton inactive = new();

    /// <summary>The OK-text colour button (Java <c>txt_ok</c>).</summary>
    private readonly CButton txt_ok = new();

    /// <summary>The error-text colour button (Java <c>txt_error</c>).</summary>
    private readonly CButton txt_error = new();

    /// <summary>The cancel button (Java <c>bCancel</c>).</summary>
    private readonly CButton bCancel = AdempierePLAF.GetCancelButton();

    /// <summary>The OK button (Java <c>bOK</c>).</summary>
    private readonly CButton bOK = AdempierePLAF.GetOKButton();

    /// <summary>The centre panel (Java <c>centerPanel</c>).</summary>
    private readonly CPanel centerPanel = new();

    /// <summary>The metal-colour panel (Java <c>metalColorPanel</c>).</summary>
    private readonly CPanel metalColorPanel = new();

    /// <summary>The Adempiere-colour panel (Java <c>adempiereColorPanel</c>).</summary>
    private readonly CPanel adempiereColorPanel = new();

    /// <summary>The metal-colour border (Java <c>metalColorBorder</c>).</summary>
    private readonly TitledBorder metalColorBorder = new(s_res.GetString("MetalColors"));

    /// <summary>The Adempiere-colour border (Java <c>adempiereColorBorder</c>).</summary>
    private readonly TitledBorder adempiereColorBorder = new(s_res.GetString("AdempiereColors"));

    /// <summary>The font panel (Java <c>fontPanel</c>).</summary>
    private readonly CPanel fontPanel = new();

    /// <summary>
    /// The font border (Java <c>fontBorder</c>). Java creates it with the "AdempiereFonts" title and then replaces that title
    /// with "Fonts" in <c>jbInit</c> before the panel is shown; the port creates it with the final title because the ported
    /// <see cref="TitledBorder"/> has no <c>SetTitle</c> (reported as a dependency gap).
    /// </summary>
    private readonly TitledBorder fontBorder = new(s_res.GetString("Fonts"));

    /// <summary>The info-field colour button (Java <c>info</c>).</summary>
    private readonly CButton info = new();

    /// <summary>
    /// Creates and shows the theme editor (Java <c>CompiereThemeEditor(JDialog owner)</c>): the title comes from the resource
    /// bundle, the dialog is modal, and the layout, the current theme values and the listeners are initialised before it is
    /// centred. Layout exceptions are logged, as in Java.
    /// </summary>
    /// <param name="owner">the owner window.</param>
    public CompiereThemeEditor(Form? owner)
        : base(owner, s_res.GetString("AdempiereThemeEditor"), true)
    {
        try
        {
            JbInit();
            LoadTheme();
            DynInit();
            AdempierePLAF.ShowCenterScreen(this);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("AdempiereThemeEditor");
            Console.Error.WriteLine(exception.ToString());
        }
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>): the panel structure and borders, the button texts, tooltips and listeners, and the
    /// OK/cancel row. Java declares <c>throws Exception</c>; C# has no checked exceptions, so the constructor keeps the
    /// try/catch.
    /// </summary>
    private void JbInit()
    {
        //	Java creates the borders here; the port's are created with the strings in their field initializers.
        fontPanel.SetBorder(fontBorder);
        fontPanel.BackColor = Color.Transparent;
        metalColorPanel.SetBorder(metalColorBorder);
        metalColorPanel.BackColor = Color.Transparent;
        adempiereColorPanel.SetBorder(adempiereColorBorder);
        adempiereColorPanel.BackColor = Color.Transparent;

        //	Java: setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE) — the ported CDialog closes and disposes itself.

        //	Colour swatches.
        ConfigureColourButton(primary1, "Primary1", "Primary1Info");
        ConfigureColourButton(primary2, "Primary2", "Primary2Info");
        ConfigureColourButton(primary3, "Primary3", "Primary3Info");
        ConfigureColourButton(secondary1, "Secondary1", "Secondary1Info");
        ConfigureColourButton(secondary2, "Secondary2", "Secondary2Info");
        ConfigureColourButton(secondary3, "Secondary3", "Secondary3Info");
        ConfigureColourButton(white, "White", "WhiteInfo");
        ConfigureColourButton(black, "Black", "BlackInfo");
        ConfigureColourButton(error, "Error", "ErrorInfo");
        ConfigureColourButton(mandatory, "Mandatory", "MandatoryInfo");
        ConfigureColourButton(inactive, "Inactive", "InactiveInfo");
        ConfigureColourButton(info, "Info", "InfoInfo");
        ConfigureColourButton(txt_ok, "TextOK", "TextOKInfo");
        ConfigureColourButton(txt_error, "TextIssue", "TextIssueInfo");

        //	Fonts.
        ConfigureColourButton(controlFont, "ControlFont", "ControlFontInfo");
        ConfigureColourButton(systemFont, "SystemFont", "SystemFontInfo");
        ConfigureColourButton(userFont, "UserFont", "UserFontInfo");
        ConfigureColourButton(smallFont, "SmallFont", null);
        ConfigureColourButton(menuFont, "MenuFont", null);
        ConfigureColourButton(windowFont, "WindowTitleFont", null);

        //	Java: the theme pages sit in a vertical stack (the three GridLayout pages of 120 px, 100 %, 120 px); the ported
        //	BorderLayout with NORTH/CENTER/SOUTH expresses exactly those three bands.
        centerPanel.Dock = DockStyle.Fill;
        centerPanel.BackColor = Color.Transparent;
        var centerLayout = new Compiere.Swing.Layout.BorderLayout();
        centerPanel.SetLayout(centerLayout);

        //	Java: metalColorLayout = GridLayout(3 rows, 3 columns, hgap 5, vgap 5).
        var (metalColorHost, metalColorLayout) = NewGrid(3, 3);
        metalColorPanel.Dock = DockStyle.Fill;
        metalColorPanel.Controls.Add(metalColorHost);
        AddToGrid(metalColorHost, metalColorLayout, primary1);
        AddToGrid(metalColorHost, metalColorLayout, primary2);
        AddToGrid(metalColorHost, metalColorLayout, primary3);
        AddToGrid(metalColorHost, metalColorLayout, secondary1);
        AddToGrid(metalColorHost, metalColorLayout, secondary2);
        AddToGrid(metalColorHost, metalColorLayout, secondary3);
        AddToGrid(metalColorHost, metalColorLayout, white);
        AddToGrid(metalColorHost, metalColorLayout, black);

        //	Java: adempiereColorLayout = GridLayout(2 rows, 4 columns, hgap 5, vgap 5).
        var (adempiereColorHost, adempiereColorLayout) = NewGrid(2, 4);
        adempiereColorPanel.Dock = DockStyle.Fill;
        adempiereColorPanel.Controls.Add(adempiereColorHost);
        AddToGrid(adempiereColorHost, adempiereColorLayout, txt_error);
        AddToGrid(adempiereColorHost, adempiereColorLayout, error);
        AddToGrid(adempiereColorHost, adempiereColorLayout, inactive);
        AddToGrid(adempiereColorHost, adempiereColorLayout, txt_ok);
        AddToGrid(adempiereColorHost, adempiereColorLayout, mandatory);
        AddToGrid(adempiereColorHost, adempiereColorLayout, info);

        //	Java: fontLayout = GridLayout(2 rows, 3 columns, hgap 5, vgap 5); the border title is already "Fonts" (see the
        //	field remarks).
        var (fontHost, fontLayout) = NewGrid(2, 3);
        fontPanel.Dock = DockStyle.Fill;
        fontPanel.Controls.Add(fontHost);
        AddToGrid(fontHost, fontLayout, controlFont);
        AddToGrid(fontHost, fontLayout, systemFont);
        AddToGrid(fontHost, fontLayout, menuFont);
        AddToGrid(fontHost, fontLayout, userFont);
        AddToGrid(fontHost, fontLayout, windowFont);
        AddToGrid(fontHost, fontLayout, smallFont);

        centerLayout.Add(centerPanel, metalColorPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        centerLayout.Add(centerPanel, adempiereColorPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        centerLayout.Add(centerPanel, fontPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);

        //	Java: confirmPanel.setLayout(confirmLayout) with FlowLayout.RIGHT and setOpaque(false).
        confirmPanel.FlowDirection = FlowDirection.RightToLeft;
        confirmPanel.WrapContents = false;
        confirmPanel.AutoSize = true;
        confirmPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.BackColor = Color.Transparent;
        confirmPanel.Controls.Add(bOK);
        confirmPanel.Controls.Add(bCancel);

        Controls.Add(centerPanel);
        Controls.Add(confirmPanel);

        //	Java: confirmPanel.add(bCancel); confirmPanel.add(bOK) — the right-to-left flow places OK at the right.
        bCancel.Click += (_, _) => ActionPerformed(bCancel);
        bOK.Click += (_, _) => ActionPerformed(bOK);

        //	Java: pack() has no counterpart; the client size is the preferred size of the grid rows plus the confirm row.
        ClientSize = new Size(620, 470);
    }

    /// <summary>
    /// Loads the theme from the current settings (Java <c>loadTheme</c>): when the active look-and-feel is not the metal one,
    /// the primary/secondary colour buttons are disabled. The Java branch for the metal look-and-feel contains only a
    /// commented-out <c>AdempiereTheme.setTheme()</c>, so there is nothing to execute there.
    /// </summary>
    private void LoadTheme()
    {
        if (UIManager.GetLookAndFeel() is CompiereLookAndFeel)
        {
            //	Java: //	AdempiereTheme.setTheme();
        }
        else	//	Not a Metal theme.
        {
            primary1.Enabled = false;
            primary2.Enabled = false;
            primary3.Enabled = false;
            secondary1.Enabled = false;
            secondary2.Enabled = false;
            secondary3.Enabled = false;
        }
    }

    /// <summary>
    /// Dynamic init (Java <c>dynInit</c>): shows the current theme colours on the swatches and the current theme fonts on the
    /// font buttons.
    /// </summary>
    private void DynInit()
    {
        //	Colours.
        primary1.BackColor = ThemeFields.Primary1;
        primary2.BackColor = ThemeFields.Primary2;
        primary3.BackColor = ThemeFields.Primary3;
        secondary1.BackColor = ThemeFields.Secondary1;
        secondary2.BackColor = ThemeFields.Secondary2;
        secondary3.BackColor = ThemeFields.Secondary3;
        //
        white.BackColor = ThemeFields.White;
        black.BackColor = ThemeFields.Secondary3;
        black.ForeColor = ThemeFields.Black;
        //
        error.BackColor = ThemeFields.Error;
        mandatory.BackColor = ThemeFields.Mandatory;
        inactive.BackColor = ThemeFields.Inactive;
        info.BackColor = ThemeFields.Info;
        //
        txt_ok.BackColor = ThemeFields.White;
        txt_ok.ForeColor = ThemeFields.TextOk;
        txt_error.BackColor = ThemeFields.White;	//	AdempierePLAF.getFieldBackground_Normal()
        txt_error.ForeColor = ThemeFields.TextError;

        //	Fonts.
        controlFont.Font = ThemeFields.ControlFont;
        systemFont.Font = ThemeFields.SystemFont;
        userFont.Font = ThemeFields.UserFont;
        smallFont.Font = ThemeFields.SmallFont;
        menuFont.Font = ThemeFields.MenuFont;
        windowFont.Font = ThemeFields.WindowFont;
    }

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>). Java compares <c>e.getSource()</c> with its fields, so the
    /// source control is passed in and compared the same way. OK and cancel close the dialog; every other button opens a
    /// colour or font chooser and stores the result in the theme, then refreshes the dialog.
    /// </summary>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        //	Confirm.
        if (ReferenceEquals(source, bOK))
        {
            //	Java: //CompiereTheme.saveEx();
            Dispose();
            return;
        }

        //	Cancel.
        if (ReferenceEquals(source, bCancel))
        {
            Dispose();
            return;
        }

        try	//	To capture errors when cancelling the JColorChooser.
        {
            if (ReferenceEquals(source, primary1))
            {
                ThemeFields.Primary1 = PickColour("Primary1", ThemeFields.Primary1);
            }
            else if (ReferenceEquals(source, primary2))
            {
                ThemeFields.Primary2 = PickColour("Primary2", ThemeFields.Primary2);
            }
            else if (ReferenceEquals(source, primary3))
            {
                ThemeFields.Primary3 = PickColour("Primary3", ThemeFields.Primary3);
            }
            else if (ReferenceEquals(source, secondary1))
            {
                ThemeFields.Secondary1 = PickColour("Secondary1", ThemeFields.Secondary1);
            }
            else if (ReferenceEquals(source, secondary2))
            {
                ThemeFields.Secondary2 = PickColour("Secondary2", ThemeFields.Secondary2);
            }
            else if (ReferenceEquals(source, secondary3))
            {
                ThemeFields.Secondary3 = PickColour("Secondary3", ThemeFields.Secondary3);
            }
            else if (ReferenceEquals(source, error))
            {
                ThemeFields.Error = PickColour("Error", ThemeFields.Error);
            }
            else if (ReferenceEquals(source, mandatory))
            {
                ThemeFields.Mandatory = PickColour("Mandatory", ThemeFields.Mandatory);
            }
            else if (ReferenceEquals(source, inactive))
            {
                ThemeFields.Inactive = PickColour("Inactive", ThemeFields.Inactive);
            }
            else if (ReferenceEquals(source, info))
            {
                ThemeFields.Info = PickColour("Info", ThemeFields.Info);
            }
            else if (ReferenceEquals(source, black))
            {
                ThemeFields.Black = PickColour("Black", ThemeFields.Black);
            }
            else if (ReferenceEquals(source, white))
            {
                ThemeFields.White = PickColour("White", ThemeFields.White);
            }
            else if (ReferenceEquals(source, txt_ok))
            {
                ThemeFields.TextOk = PickColour("TextOK", ThemeFields.TextOk);
            }
            else if (ReferenceEquals(source, txt_error))
            {
                ThemeFields.TextError = PickColour("TextIssue", ThemeFields.TextError);
            }
            else if (ReferenceEquals(source, controlFont))
            {
                ThemeFields.ControlFont = PickFont("ControlFont", ThemeFields.ControlFont);
            }
            else if (ReferenceEquals(source, systemFont))
            {
                ThemeFields.SystemFont = PickFont("SystemFont", ThemeFields.SystemFont);
            }
            else if (ReferenceEquals(source, userFont))
            {
                ThemeFields.UserFont = PickFont("UserFont", ThemeFields.UserFont);
            }
            else if (ReferenceEquals(source, smallFont))
            {
                ThemeFields.SmallFont = PickFont("SmallFont", ThemeFields.SmallFont);
            }
            else if (ReferenceEquals(source, menuFont))
            {
                ThemeFields.MenuFont = PickFont("MenuFont", ThemeFields.MenuFont);
            }
            else if (ReferenceEquals(source, windowFont))
            {
                ThemeFields.WindowFont = PickFont("WindowTitleFont", ThemeFields.WindowFont);
            }
        }
        catch (Exception)
        {
            //	To capture errors when cancelling the colour chooser.
        }

        DynInit();
    }

    /// <summary>
    /// Opens the colour chooser and returns the chosen colour, or the current one when the dialog is cancelled (Java's
    /// <c>JColorChooser.showDialog</c> returns <see langword="null"/> on cancel, which Java's surrounding <c>try</c> turns
    /// into "keep the current value").
    /// </summary>
    /// <param name="titleKey">the resource key of the chooser title.</param>
    /// <param name="initial">the current colour.</param>
    /// <returns>the chosen colour.</returns>
    private Color PickColour(string titleKey, Color initial)
    {
        var chosen = ShowColorDialog(this, s_res.GetString(titleKey), initial);
        return chosen ?? initial;
    }

    /// <summary>
    /// Opens the ported font chooser and returns the chosen font, or the current one when the chooser returns nothing (Java's
    /// <c>new FontUIResource(null)</c> would throw, and its surrounding <c>try</c> keeps the current value).
    /// </summary>
    /// <param name="titleKey">the resource key of the chooser title.</param>
    /// <param name="initial">the current font.</param>
    /// <returns>the chosen font.</returns>
    private Font PickFont(string titleKey, Font initial)
        => FontChooser.ShowDialog(this, s_res.GetString(titleKey), initial) ?? initial;

    /// <summary>
    /// Shows the WinForms colour chooser (the substitute for <c>JColorChooser.showDialog(parent, title, initial)</c>).
    /// </summary>
    /// <param name="owner">the owner window.</param>
    /// <param name="title">the chooser title (documented gap: a <see cref="ColorDialog"/> has no title property).</param>
    /// <param name="initial">the initial colour.</param>
    /// <returns>the chosen colour, or <see langword="null"/> when cancelled.</returns>
    private static Color? ShowColorDialog(Form owner, string title, Color initial)
    {
        _ = title;
        using var dialog = new ColorDialog
        {
            Color = initial,
            FullOpen = true,
            AnyColor = true,
        };

        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Color : null;
    }

    /// <summary>
    /// Configures a swatch button (the statements Java repeats for every button in <c>jbInit</c>): its text and tooltip from
    /// the resource bundle and this dialog as its action listener.
    /// </summary>
    /// <param name="button">the button.</param>
    /// <param name="textKey">the resource key of the button text.</param>
    /// <param name="toolTipKey">the resource key of the tooltip, or <see langword="null"/> when Java sets none.</param>
    private void ConfigureColourButton(CButton button, string textKey, string? toolTipKey)
    {
        if (toolTipKey is not null)
        {
            button.ToolTipText = s_res.GetString(toolTipKey);
        }

        button.Text = s_res.GetString(textKey);
        button.Dock = DockStyle.Fill;
        button.Click += (_, _) => ActionPerformed(button);
    }

    /// <summary>
    /// Creates the host panel and the ported <c>GridLayout</c> of a theme page (Java's <c>new CPanel(new GridLayout(rows, cols, 5, 5))</c>).
    /// </summary>
    /// <param name="rows">the row count.</param>
    /// <param name="columns">the column count.</param>
    /// <returns>the panel and its layout; cells are appended in reading order, as Java's GridLayout fills them.</returns>
    private static (CPanel Host, Compiere.Swing.Layout.GridLayout Layout) NewGrid(int rows, int columns)
    {
        var host = new CPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
        };
        var layout = new Compiere.Swing.Layout.GridLayout(rows, columns, 5, 5);
        host.SetLayout(layout);
        return (host, layout);
    }

    /// <summary>Adds a control to the next cell of a theme page grid.</summary>
    /// <param name="host">the page's host panel.</param>
    /// <param name="layout">the page's ported GridLayout.</param>
    /// <param name="control">the control.</param>
    private static void AddToGrid(CPanel host, Compiere.Swing.Layout.GridLayout layout, Control control)
        => layout.Add(host, control);

    /// <summary>
    /// Access to the theme's colour and font fields (Java's package-private <c>static</c> fields of
    /// <see cref="CompiereTheme"/>). The port declares those fields <see langword="protected"/>, so a derived class is the only
    /// way to read and write them without touching the theme class (reported as a dependency gap: an
    /// <see langword="internal"/> accessibility would remove this shim).
    /// </summary>
    private sealed class ThemeFields : CompiereTheme
    {
        /// <summary>Primary 1 (Java <c>primary1</c>).</summary>
        public static Color Primary1
        {
            get => primary1;
            set => primary1 = value;
        }

        /// <summary>Primary 2 (Java <c>primary2</c>).</summary>
        public static Color Primary2
        {
            get => primary2;
            set => primary2 = value;
        }

        /// <summary>Primary 3 (Java <c>primary3</c>).</summary>
        public static Color Primary3
        {
            get => primary3;
            set => primary3 = value;
        }

        /// <summary>Secondary 1 (Java <c>secondary1</c>).</summary>
        public static Color Secondary1
        {
            get => secondary1;
            set => secondary1 = value;
        }

        /// <summary>Secondary 2 (Java <c>secondary2</c>).</summary>
        public static Color Secondary2
        {
            get => secondary2;
            set => secondary2 = value;
        }

        /// <summary>Secondary 3 (Java <c>secondary3</c>).</summary>
        public static Color Secondary3
        {
            get => secondary3;
            set => secondary3 = value;
        }

        /// <summary>White (Java <c>white</c>).</summary>
        public static Color White
        {
            get => white;
            set => white = value;
        }

        /// <summary>Black (Java <c>black</c>).</summary>
        public static Color Black
        {
            get => black;
            set => black = value;
        }

        /// <summary>Mandatory-field background (Java <c>mandatory</c>).</summary>
        public static Color Mandatory
        {
            get => mandatory;
            set => mandatory = value;
        }

        /// <summary>Error-field background (Java <c>error</c>).</summary>
        public static Color Error
        {
            get => error;
            set => error = value;
        }

        /// <summary>Inactive-field background (Java <c>inactive</c>).</summary>
        public static Color Inactive
        {
            get => inactive;
            set => inactive = value;
        }

        /// <summary>Info-field background (Java <c>info</c>).</summary>
        public static Color Info
        {
            get => info;
            set => info = value;
        }

        /// <summary>OK text colour (Java <c>txt_ok</c>).</summary>
        public static Color TextOk
        {
            get => txt_ok;
            set => txt_ok = value;
        }

        /// <summary>Error text colour (Java <c>txt_error</c>).</summary>
        public static Color TextError
        {
            get => txt_error;
            set => txt_error = value;
        }

        /// <summary>Control font (Java <c>controlFont</c>).</summary>
        public static Font ControlFont
        {
            get => controlFont ??= GetControlTextFontValue();
            set => controlFont = value;
        }

        /// <summary>System font (Java <c>systemFont</c>).</summary>
        public static Font SystemFont
        {
            get => systemFont ??= GetSystemTextFontValue();
            set => systemFont = value;
        }

        /// <summary>User font (Java <c>userFont</c>).</summary>
        public static Font UserFont
        {
            get => userFont ??= GetUserTextFontValue();
            set => userFont = value;
        }

        /// <summary>Small font (Java <c>smallFont</c>).</summary>
        public static Font SmallFont
        {
            get => smallFont ??= GetSubTextFontValue();
            set => smallFont = value;
        }

        /// <summary>Menu font (Java <c>menuFont</c>).</summary>
        public static Font MenuFont
        {
            get => menuFont ??= GetMenuTextFontValue();
            set => menuFont = value;
        }

        /// <summary>Window title font (Java <c>windowFont</c>).</summary>
        public static Font WindowFont
        {
            get => windowFont ??= GetWindowTitleFontValue();
            set => windowFont = value;
        }
    }
}
