using System.Text;
using Compiere.Apps;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// HTML editor dialog: a source text pane, an import/export/bold/italic/underline toolbar, the Java HTML editor's menu
/// structure (font, align and HTML menus) and the OK/Cancel bar. Port of <c>org.compiere.grid.ed.HTMLEditor</c>
/// (Jorg Janke, after Kim Topley "Core Swing Programming" for the action-menu organisation).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CDialog</c> and builds a <c>JTextPane</c> whose content type is <c>text/html</c>, i.e. a Swing
/// <c>HTMLEditorKit</c> renders the HTML and exposes its document actions (<c>getActions()</c>) — <c>font-bold</c>,
/// <c>left-justify</c>, <c>InsertTable</c>, … — as menu items and toolbar buttons. The port keeps the whole class surface
/// (both constructors collapsed into one, <c>init</c>, <c>jbInit</c>, the toolbar, the three menus with their sub-menu
/// descriptor arrays, <c>createMenuBar</c>, <c>buildMenu</c>, <c>actionPerformed</c>, the import/export commands,
/// <c>getHtmlText</c>/<c>setHtmlText</c> and the test harness of <c>main</c>) and the second class of the Java compilation
/// unit (<c>HTMLEditor_MenuAction</c>), plus the port-only <c>HtmlEditorAction</c> that stands in for <c>javax.swing.Action</c>.</para>
/// <para><b>The HTML rendering gap — stated, not faked.</b> The ported <see cref="CTextPane"/> hosts a
/// <see cref="RichTextBox"/>: it has <b>no HTML renderer</b> (documented by <c>CTextPane</c>, <c>VTextLong</c> and
/// <c>MiniBrowser</c>). Therefore:</para>
/// <list type="bullet">
/// <item>The editor shows the HTML <b>source</b> as plain text. Java's one <c>JTextPane</c> (there is no separate source tab
/// in this Java class — the two-tab <c>Editor</c> is a different dialog) becomes this single source pane; <b>no visual or
/// preview tab is invented</b>, because a rendered view would have to be faked.</item>
/// <item>No HTML document model exists, so the Swing <c>HTMLEditorKit</c> actions cannot operate on a document. The port
/// provides the same action names as <b>source editing</b> actions (see <see cref="HtmlEditorAction"/>): the font/style/size
/// actions wrap the selection in the corresponding tags, the alignment actions wrap it in an aligned paragraph, and the
/// Insert actions insert the markup the Java action inserts. Nothing is rendered, and no Swing document attribute is
/// emulated.</item>
/// <item>Consequently <c>editorPane.getActions()</c> yields nothing in the port. Java adds those actions to a lookup table and
/// <c>buildMenu</c> disables every menu item whose action is missing, so the port fills the table with its source-edit actions
/// and keeps Java's disable fallback for anything not found — the menus are therefore complete and functional in source
/// mode. Java's <c>HTMLEditorKit.InsertHTMLTextAction[] extraActions</c> (Heading 1…5, Paragraph) is ported verbatim, including
/// Java's own defect that the Heading 3/4/5 entries insert an <c>&lt;h2&gt;</c> opening tag (reproduced, documented at
/// <see cref="extraActions"/>).</item>
/// <item><c>JTextPane.getText()</c>/<c>setText()</c> → <see cref="CTextPane.GetText"/>/<see cref="CTextPane.SetText"/>;
/// <c>setEditable</c> → <see cref="CTextPane.SetEditable"/>; <c>setContentType("text/html")</c> →
/// <see cref="CTextPane.SetContentType"/> (which stores the type but renders nothing). <c>editorPane.write(writer)</c> of
/// Java's <c>cmd_export</c> serialises the document through its <c>EditorKit</c>; the port has no kit, so the source text is
/// written unchanged — the same text the pane shows.</item>
/// </list>
/// <para><b>Other documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java has two constructors, one with a <c>Frame</c> and one with a <c>Dialog</c> owner. WinForms has one window type, so
/// they collapse into the <see cref="Form"/>-owner constructor, exactly as <see cref="CDialog"/> does. Java's constructor
/// showed the dialog itself (<c>init</c> ends with <c>AEnv.showCenterWindow(owner, this)</c>, which blocks because the dialog
/// is modal); the port keeps the two-phase Java contract — construct, then show — in the static
/// <see cref="StartEditor"/> factory, which is the idiom of the ported <c>Editor</c>/<c>VString</c> dialogs. Showing a dialog
/// from its constructor would block inside <c>new</c>, which the port's dialogs do not do.</item>
/// <item><c>JToolBar</c> → a <see cref="FlowLayoutPanel"/> (a horizontal button strip); <c>addSeparator()</c> →
/// a thin spacer <see cref="Panel"/> (a <see cref="ToolStripSeparator"/> is not a <see cref="Control"/> and cannot be added
/// to a flow panel). <c>AEnv.getButton(action)</c> has no ported counterpart (<see cref="AEnv"/> declares no button factory),
/// so each toolbar button is created through the ported <see cref="AppsAction"/> — the same factory
/// <c>WFActivity</c>/<c>Info</c> use — and its tooltip is set with <see cref="CButton.ToolTipText"/>.
/// <c>JButton</c> → the ported <see cref="CButton"/>.</item>
/// <item><c>JMenuBar</c> → <see cref="MenuStrip"/> (<see cref="Form.MainMenuStrip"/>); <c>JMenu</c> →
/// <see cref="ToolStripMenuItem"/>; <c>JMenuItem</c> → the ported <see cref="CMenuItem"/> (a
/// <see cref="ToolStripMenuItem"/>). Java's menu items carry an <c>ActionListener</c> that is the Swing action itself; in the
/// port the item's <see cref="ToolStripItem.Click"/> calls <see cref="HtmlEditorAction.Apply"/>. A disabled menu item is a
/// disabled <see cref="ToolStripMenuItem"/>.</item>
/// <item><c>BorderLayout</c> (CENTER/NORTH/SOUTH) → <see cref="Control.Dock"/>, with the centre child added before the edge
/// children (WinForms dock-layout order), so Java's <c>mainLayout</c> field has no counterpart. <c>pack()</c> →
/// an explicit <see cref="Form.ClientSize"/>; <c>setPreferredSize(new Dimension(600,600))</c> of the scroll pane →
/// <see cref="Control.MinimumSize"/> (a WinForms control's preferred size is read-only).</item>
/// <item><c>JScrollPane</c> → the ported <see cref="CScrollPane"/> around the <see cref="CTextPane"/>;
/// <c>getViewport().add(editorPane)</c> → the scroll pane's constructor view argument (the ported scroll pane is its own
/// viewport).</item>
/// <item><c>ConfirmPanel(boolean)</c> → the ported <see cref="ConfirmPanel"/>; <c>confirmPanel.addActionListener(this)</c> →
/// <see cref="ConfirmPanel.AddActionListener"/> plus <see cref="ConfirmPanel.WireButton"/> for OK and Cancel (the ported
/// panel does not wire its own buttons), and <c>e.getActionCommand().equals(ConfirmPanel.A_OK)</c> becomes the handler's
/// action-command parameter.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c>: a
/// WinForms event carries neither an action command nor a source, so both become parameters and the
/// <c>e.getSource() == bImport/bExport</c> chain is <see cref="object.ReferenceEquals"/>. The hidden
/// <see cref="CDialog.ActionPerformed(EventArgs)"/> is the empty Java base method and stays unused.</item>
/// <item><c>JFileChooser</c> → <see cref="OpenFileDialog"/>/<see cref="SaveFileDialog"/> with Java's dialog titles and
/// file-only selection. Java's <c>InputStreamReader</c>/<c>OutputStreamWriter</c> use the platform charset; the port reads and
/// writes UTF-8, the encoding the rest of the client uses. <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>log.log(Level.SEVERE, …)</c> → <see cref="CLogger"/>.</item>
/// <item><c>Msg.getMsg(Env.getCtx(), "Size"/"Heading"/…)</c> → the same <see cref="Msg"/> calls; the static menu-label fields
/// are initialised in declaration order, as Java's class initialiser did.</item>
/// <item><c>Adempiere.startupEnvironment(true)</c>/<c>JFrame</c> in <c>main</c> → <see cref="Compiere.Adempiere.StartupEnvironment"/>
/// and a modal <see cref="StartEditor"/> call in <see cref="RunTest"/>; the Java <c>main</c> was a developer smoke test with an
/// endless dialog loop, and it is ported as a static method rather than an entry point (the client project has its own
/// entry point).</item>
/// </list>
/// </remarks>
public class HTMLEditor : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>; hidden from the base <see cref="CDialog"/> constant, as in
    /// Java, where each class declares its own).</summary>
    public new const long SerialVersionUid = -7502050590234610482L;

    /// <summary>Logger (Java <c>log</c>, created from <c>getClass()</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(HTMLEditor));

    /// <summary>The HTML text handed back to the caller (Java <c>m_text</c>).</summary>
    private string? m_text;

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The scroll pane around the editor (Java <c>editorScrollPane</c>).</summary>
    private readonly CScrollPane editorScrollPane;

    /// <summary>The editor pane (Java <c>editorPane</c>, a <c>JTextPane</c> with content type <c>text/html</c>).</summary>
    private readonly CTextPane editorPane = new();

    /// <summary>The OK/Cancel bar (Java <c>confirmPanel</c>, created with <c>new ConfirmPanel(true)</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The toolbar (Java <c>toolBar</c>, a <c>JToolBar</c>).</summary>
    private readonly FlowLayoutPanel toolBar = new();

    /// <summary>The Import button (Java <c>bImport</c>).</summary>
    private readonly CButton bImport;

    /// <summary>The Export button (Java <c>bExport</c>).</summary>
    private readonly CButton bExport;

    /// <summary>The Bold button (Java <c>bBold</c>).</summary>
    private readonly CButton bBold;

    /// <summary>The Italic button (Java <c>bItalic</c>).</summary>
    private readonly CButton bItalic;

    /// <summary>The Underline button (Java <c>bUnderline</c>).</summary>
    private readonly CButton bUnderline;

    /// <summary>The menu bar (Java <c>menuBar</c>).</summary>
    private readonly MenuStrip menuBar = new();

    /// <summary>The translated "Size" label (Java <c>NAME_SIZE</c>).</summary>
    private static readonly string NAME_SIZE = Msg.GetMsg(Env.GetCtx(), "Size");

    /// <summary>The translated "Heading" label (Java <c>NAME_HEADING</c>).</summary>
    private static readonly string NAME_HEADING = Msg.GetMsg(Env.GetCtx(), "Heading");

    /// <summary>The font-size sub-menu descriptors (Java <c>sizeMenu</c>).</summary>
    private static readonly HTMLEditor_MenuAction[] sizeMenu =
    [
        new(NAME_SIZE + "  8", "font-size-8"),
        new(NAME_SIZE + " 10", "font-size-10"),
        new(NAME_SIZE + " 12", "font-size-12"),
        new(NAME_SIZE + " 14", "font-size-14"),
        new(NAME_SIZE + " 16", "font-size-16"),
        new(NAME_SIZE + " 18", "font-size-18"),
        new(NAME_SIZE + " 24", "font-size-24"),
        new(NAME_SIZE + " 36", "font-size-36"),
        new(NAME_SIZE + " 48", "font-size-48"),
    ];

    /// <summary>The font-family sub-menu descriptors (Java <c>familyMenu</c>).</summary>
    private static readonly HTMLEditor_MenuAction[] familyMenu =
    [
        new("Sans Serif", "font-family-SansSerif"),
        new("Monospaced", "font-family-Monospaced"),
        new("Serif", "font-family-Serif"),
    ];

    /// <summary>The font-style sub-menu descriptors (Java <c>styleMenu</c>).</summary>
    private static readonly HTMLEditor_MenuAction[] styleMenu =
    [
        new(Msg.GetMsg(Env.GetCtx(), "Bold"), "font-bold"),
        new(Msg.GetMsg(Env.GetCtx(), "Italic"), "font-italic"),
        new(Msg.GetMsg(Env.GetCtx(), "Underline"), "font-underline"),
    ];

    /// <summary>The heading sub-menu descriptors (Java <c>headingMenu</c>).</summary>
    private static readonly HTMLEditor_MenuAction[] headingMenu =
    [
        new(NAME_HEADING + " 1", "Heading 1"),
        new(NAME_HEADING + " 2", "Heading 2"),
        new(NAME_HEADING + " 3", "Heading 3"),
        new(NAME_HEADING + " 4", "Heading 4"),
        new(NAME_HEADING + " 5", "Heading 5"),
    ];

    /// <summary>The font menu (Java <c>fontMenu</c>): sub-menus for size, family, style and heading.</summary>
    private static readonly HTMLEditor_MenuAction[] fontMenu =
    [
        new(NAME_SIZE, sizeMenu),
        new(Msg.GetMsg(Env.GetCtx(), "FontFamily"), familyMenu),
        new(Msg.GetMsg(Env.GetCtx(), "FontStyle"), styleMenu),
        new(NAME_HEADING, headingMenu),
    ];

    /// <summary>The alignment menu (Java <c>alignMenu</c>).</summary>
    private static readonly HTMLEditor_MenuAction[] alignMenu =
    [
        new(Msg.GetMsg(Env.GetCtx(), "Left"), "left-justify"),
        new(Msg.GetMsg(Env.GetCtx(), "Center"), "center-justify"),
        new(Msg.GetMsg(Env.GetCtx(), "Right"), "right-justify"),
    ];

    /// <summary>The HTML menu (Java <c>htmlMenu</c>): paragraph and the insert actions.</summary>
    private static readonly HTMLEditor_MenuAction[] htmlMenu =
    [
        new("Paragraph", "Paragraph"),
        new("Table", "InsertTable"),
        new("Table Row", "InsertTableRow"),
        new("Table Cell", "InsertTableDataCell"),
        new("Unordered List", "InsertUnorderedList"),
        new("Unordered List Item", "InsertUnorderedListItem"),
        new("Ordered List", "InsertOrderedList"),
        new("Ordered List Item", "InsertOrderedListItem"),
        new("Preformatted Paragraph", "InsertPre"),
        new("Horizontal Rule", "InsertHR"),
    ];

    /// <summary>
    /// The heading and paragraph insert actions (Java <c>extraActions</c>, a <c>HTMLEditorKit.InsertHTMLTextAction[]</c>).
    /// The markup strings are Java's, including its defect: the Heading 3, 4 and 5 entries open with <c>&lt;h2&gt;</c> (Java
    /// copy/paste error), which is reproduced rather than silently corrected.
    /// </summary>
    private static readonly HtmlEditorAction[] extraActions =
    [
        new("Heading 1", "<h1>h1</h1>"),
        new("Heading 2", "<h2>h2</h2>"),
        new("Heading 3", "<h2>h3</h2>"),
        new("Heading 4", "<h2>h4</h2>"),
        new("Heading 5", "<h2>h5</h2>"),
        //
        new("Paragraph", "<p>p</p>"),
    ];

    /// <summary>Creates the editor dialog (Java's two owner-typed constructors collapsed, see the type remarks).</summary>
    /// <param name="owner">the owner form, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title; <see langword="null"/> or empty translates <c>Editor</c>.</param>
    /// <param name="htmlText">the initial HTML text.</param>
    /// <param name="editable">whether the text can be edited.</param>
    public HTMLEditor(Form? owner, string? title, string? htmlText, bool editable)
        : base(owner, string.IsNullOrEmpty(title) ? Msg.GetMsg(Env.GetCtx(), "Editor") : title, true)
    {
        //	Java: bImport = AEnv.getButton("Import") etc. — the port's AppsAction factory (see the type remarks).
        bImport = CreateToolBarButton("Import");
        bExport = CreateToolBarButton("Export");
        bBold = CreateToolBarButton("Bold");
        bItalic = CreateToolBarButton("Italic");
        bUnderline = CreateToolBarButton("Underline");
        editorScrollPane = new CScrollPane(editorPane);

        Init(htmlText, editable);
    }

    /// <summary>
    /// Creates the toolbar button for an action name (the port's substitute for <c>AEnv.getButton</c>): an
    /// <see cref="AppsAction"/> button, with the translated text as its tooltip.
    /// </summary>
    /// <param name="action">the action name.</param>
    /// <returns>the button.</returns>
    private static CButton CreateToolBarButton(string action)
    {
        var appsAction = new AppsAction(action, null, (string?)null);
        var button = appsAction.GetButton() as CButton ?? new CButton(Msg.GetMsg(Env.GetCtx(), action));
        button.ToolTipText = Msg.GetMsg(Env.GetCtx(), action);
        return button;
    }

    /// <summary>
    /// Initialises the content, the text and the editability (Java <c>init(Window, String, boolean)</c>). Java's
    /// <c>AEnv.showCenterWindow</c> call at the end of <c>init</c> is performed by <see cref="StartEditor"/> (see the type
    /// remarks), so the owner parameter of the Java signature is not needed here.
    /// </summary>
    /// <param name="htmlText">the initial HTML text.</param>
    /// <param name="editable">whether the text can be edited.</param>
    private void Init(string? htmlText, bool editable)
    {
        try
        {
            JbInit();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "HTMLEditor", e);
        }

        SetHtmlText(htmlText);
        editorPane.SetEditable(editable);
    }

    /// <summary>Static layout (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        //	ToolBar
        bImport.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Import");
        bImport.Click += OnImportClick;
        bExport.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Export");
        bExport.Click += OnExportClick;
        //
        bBold.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Bold");
        bItalic.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Italic");
        bUnderline.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Underline");

        toolBar.FlowDirection = FlowDirection.LeftToRight;
        toolBar.WrapContents = false;
        toolBar.AutoSize = true;
        toolBar.Dock = DockStyle.Top;
        toolBar.Padding = new Padding(0, 2, 0, 2);
        toolBar.BackColor = Color.Transparent;
        toolBar.Controls.Add(bImport);
        toolBar.Controls.Add(bExport);
        toolBar.Controls.Add(CreateSeparator());
        toolBar.Controls.Add(bBold);
        toolBar.Controls.Add(bItalic);
        toolBar.Controls.Add(bUnderline);
        toolBar.Controls.Add(CreateSeparator());

        //	Editor
        editorPane.SetContentType("text/html");
        //	Set Menu (content type must be set)
        MainMenuStrip = menuBar;
        CreateMenuBar();

        //	General Layout (the centre child first, then the docked edges — WinForms dock-layout order).
        mainPanel.Dock = DockStyle.Fill;
        Controls.Add(mainPanel);

        editorScrollPane.MinimumSize = new Size(600, 600);	//	Java: setPreferredSize(new Dimension(600,600))
        editorScrollPane.Dock = DockStyle.Fill;
        editorPane.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(editorScrollPane);
        mainPanel.Controls.Add(toolBar);
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        mainPanel.Controls.Add(confirmPanel);

        //	Java: setJMenuBar(menuBar) — the menu bar is docked like the toolbar.
        menuBar.Dock = DockStyle.Top;
        Controls.Add(menuBar);

        //	Java: pack() — a WinForms dialog has no preferred-size pass, so it is sized from the scroll pane's minimum.
        ClientSize = new Size(
            editorScrollPane.MinimumSize.Width,
            editorScrollPane.MinimumSize.Height
            + Math.Max(toolBar.Height, 32)
            + Math.Max(confirmPanel.Height, 32)
            + Math.Max(menuBar.Height, 24));
        PerformLayout();
    }

    /// <summary>
    /// Creates a thin spacer for the toolbar (Java <c>JToolBar.addSeparator()</c>; a
    /// <see cref="ToolStripSeparator"/> is not a <see cref="Control"/> and cannot be added to a flow panel).
    /// </summary>
    /// <returns>the spacer.</returns>
    private static Control CreateSeparator()
        => new Panel { Width = 8, Height = 1, Margin = new Padding(4, 0, 4, 0) };

    /// <summary>
    /// Creates the menu bar: the font, alignment and HTML menus, and binds the toolbar's style buttons to their actions
    /// (Java <c>createMenuBar</c>).
    /// </summary>
    private void CreateMenuBar()
    {
        //	Build Lookup — Java: editorPane.getActions() then extraActions. The ported pane has no action map (no HTML
        //	document model, see the type remarks), so the lookup is filled with the port's source-edit actions.
        var actions = new Dictionary<string, HtmlEditorAction>(StringComparer.Ordinal);
        foreach (var action in CreateEditorActions())
        {
            actions[action.ActionName] = action;
        }

        foreach (var action in extraActions)
        {
            actions[action.ActionName] = action;
        }

        //	Add the font menu
        var menu = BuildMenu(Msg.GetMsg(Env.GetCtx(), "Font"), fontMenu, actions);
        if (menu is not null)
        {
            menuBar.Items.Add(menu);
        }

        //	Add the alignment menu
        menu = BuildMenu(Msg.GetMsg(Env.GetCtx(), "Align"), alignMenu, actions);
        if (menu is not null)
        {
            menuBar.Items.Add(menu);
        }

        //	Add the HTML menu
        menu = BuildMenu("HTML", htmlMenu, actions);
        if (menu is not null)
        {
            menuBar.Items.Add(menu);
        }

        //	Add to Button Actions
        BindToolBarAction(bBold, actions, "font-bold");
        BindToolBarAction(bItalic, actions, "font-italic");
        BindToolBarAction(bUnderline, actions, "font-underline");
    }

    /// <summary>
    /// Returns the port's substitute for the Swing <c>HTMLEditorKit</c> actions: the same action names, editing the HTML
    /// source instead of a styled document (see the type remarks).
    /// </summary>
    /// <returns>the actions.</returns>
    private static HtmlEditorAction[] CreateEditorActions() =>
    [
        //	Font size: Java sets the font-size attribute of the document selection.
        HtmlEditorAction.Wrap("font-size-8", "<span style=\"font-size:8px\">", "</span>"),
        HtmlEditorAction.Wrap("font-size-10", "<span style=\"font-size:10px\">", "</span>"),
        HtmlEditorAction.Wrap("font-size-12", "<span style=\"font-size:12px\">", "</span>"),
        HtmlEditorAction.Wrap("font-size-14", "<span style=\"font-size:14px\">", "</span>"),
        HtmlEditorAction.Wrap("font-size-16", "<span style=\"font-size:16px\">", "</span>"),
        HtmlEditorAction.Wrap("font-size-18", "<span style=\"font-size:18px\">", "</span>"),
        HtmlEditorAction.Wrap("font-size-24", "<span style=\"font-size:24px\">", "</span>"),
        HtmlEditorAction.Wrap("font-size-36", "<span style=\"font-size:36px\">", "</span>"),
        HtmlEditorAction.Wrap("font-size-48", "<span style=\"font-size:48px\">", "</span>"),
        //	Font family.
        HtmlEditorAction.Wrap("font-family-SansSerif", "<span style=\"font-family:sans-serif\">", "</span>"),
        HtmlEditorAction.Wrap("font-family-Monospaced", "<span style=\"font-family:monospace\">", "</span>"),
        HtmlEditorAction.Wrap("font-family-Serif", "<span style=\"font-family:serif\">", "</span>"),
        //	Font style.
        HtmlEditorAction.Wrap("font-bold", "<b>", "</b>"),
        HtmlEditorAction.Wrap("font-italic", "<i>", "</i>"),
        HtmlEditorAction.Wrap("font-underline", "<u>", "</u>"),
        //	Alignment.
        HtmlEditorAction.Wrap("left-justify", "<p align=\"left\">", "</p>"),
        HtmlEditorAction.Wrap("center-justify", "<p align=\"center\">", "</p>"),
        HtmlEditorAction.Wrap("right-justify", "<p align=\"right\">", "</p>"),
        //	Insert actions (the markup the Swing actions insert).
        new("InsertTable", "<table border=\"1\" cellpadding=\"1\" cellspacing=\"1\"><tr><td></td></tr></table>"),
        new("InsertTableRow", "<tr><td></td></tr>"),
        new("InsertTableDataCell", "<td></td>"),
        new("InsertUnorderedList", "<ul><li></li></ul>"),
        new("InsertUnorderedListItem", "<li></li>"),
        new("InsertOrderedList", "<ol><li></li></ol>"),
        new("InsertOrderedListItem", "<li></li>"),
        new("InsertPre", "<pre></pre>"),
        new("InsertHR", "<hr>"),
    ];

    /// <summary>
    /// Binds a toolbar button to an action of the lookup (Java's <c>Action targetAction = actions.get("font-bold")</c> chain).
    /// </summary>
    /// <param name="button">the toolbar button.</param>
    /// <param name="actions">the action lookup.</param>
    /// <param name="actionName">the action name.</param>
    private void BindToolBarAction(CButton button, Dictionary<string, HtmlEditorAction> actions, string actionName)
    {
        if (!actions.TryGetValue(actionName, out var action))
        {
            return;
        }

        button.Click += (_, _) => action.Apply(this);
    }

    /// <summary>
    /// Builds a menu from its descriptors, disabling the entries whose action is unknown (Java <c>buildMenu</c>).
    /// </summary>
    /// <param name="name">the menu name.</param>
    /// <param name="menuActions">the menu structure.</param>
    /// <param name="actions">the action lookup.</param>
    /// <returns>the menu, or <see langword="null"/> when nothing was added.</returns>
    private ToolStripMenuItem? BuildMenu(string name, HTMLEditor_MenuAction[] menuActions,
        Dictionary<string, HtmlEditorAction> actions)
    {
        var menu = new ToolStripMenuItem(name);
        foreach (var item in menuActions)
        {
            if (item.IsSubMenu())		//	Recurse to handle a sub menu
            {
                var subMenus = item.GetSubMenus();
                if (subMenus is null)
                {
                    continue;
                }

                var subMenu = BuildMenu(item.GetName(), subMenus, actions);
                if (subMenu is not null)
                {
                    menu.DropDownItems.Add(subMenu);
                }
            }
            else if (item.IsAction())	//	direct action
            {
                var directAction = item.GetAction();
                if (directAction is not null)
                {
                    AddActionItem(menu, item.GetName(), directAction);
                }
            }
            else						//	find it
            {
                var actionName = item.GetActionName();
                if (actionName is not null && actions.TryGetValue(actionName, out var targetAction))
                {
                    AddActionItem(menu, item.GetName(), targetAction);
                }
                else
                {
                    //	Action not known - disable the menu item (Java does the same).
                    var menuItem = new CMenuItem(item.GetName()) { Enabled = false };
                    _ = menu.DropDownItems.Add(menuItem);
                }
            }
        }	//	for all actions

        //	Return null if nothing was added to the menu.
        return menu.DropDownItems.Count == 0 ? null : menu;
    }

    /// <summary>Adds a menu entry that applies an action (Java's <c>JMenuItem menuItem = menu.add(item.getName())</c> plus
    /// the action listener).</summary>
    /// <param name="menu">the menu.</param>
    /// <param name="text">the entry text.</param>
    /// <param name="action">the action.</param>
    private void AddActionItem(ToolStripMenuItem menu, string text, HtmlEditorAction action)
    {
        var menuItem = new CMenuItem(text);
        menuItem.Click += (_, _) => action.Apply(this);
        _ = menu.DropDownItems.Add(menuItem);
    }

    /// <summary>
    /// Handles the toolbar and the confirm panel (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command (OK or Cancel from the confirm panel).</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (ReferenceEquals(source, bImport))
        {
            Cmd_Import();
        }
        else if (ReferenceEquals(source, bExport))
        {
            Cmd_Export();
        }
        else if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            m_text = editorPane.GetText();
            Dispose();
        }
        else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            Dispose();
        }
    }

    /// <summary>Imports the text from a file (Java <c>cmd_import</c>).</summary>
    private void Cmd_Import()
    {
        using var dialog = new OpenFileDialog
        {
            Title = Msg.GetMsg(Env.GetCtx(), "Import"),
            CheckFileExists = true,
            CheckPathExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var sb = new StringBuilder();
        try
        {
            //	Java: InputStreamReader(new FileInputStream(file)) — the port reads UTF-8 (see the type remarks).
            using var reader = new StreamReader(dialog.FileName, Encoding.UTF8);
            var cbuf = new char[1024];
            int count;
            while ((count = reader.Read(cbuf, 0, cbuf.Length)) > 0)
            {
                _ = sb.Append(cbuf, 0, count);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "HTMLEditor.import" + e.Message);
            return;
        }

        SetHtmlText(sb.ToString());
    }

    /// <summary>Exports the text to a file (Java <c>cmd_export</c>).</summary>
    private void Cmd_Export()
    {
        using var dialog = new SaveFileDialog
        {
            Title = Msg.GetMsg(Env.GetCtx(), "Export"),
            OverwritePrompt = true,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            //	Java: EditorKit kit = editorPane.getEditorKit(); editorPane.write(writer) — the port has no editor kit, so the
            //	HTML source the pane shows is written unchanged (see the type remarks).
            using var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(false));
            writer.Write(editorPane.GetText());
            writer.Flush();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "HTMLEditor.export" + e.Message);
        }
    }

    /// <summary>Gets the HTML text (Java <c>getHtmlText</c>).</summary>
    /// <returns>the text.</returns>
    public string? GetHtmlText() => m_text;

    /// <summary>Sets the HTML text (Java <c>setHtmlText</c>).</summary>
    /// <param name="htmlText">the text.</param>
    public void SetHtmlText(string? htmlText)
    {
        m_text = htmlText;
        editorPane.SetText(htmlText);
    }

    /// <summary>
    /// Replaces the selection with the open and close tags (the port's source-edit counterpart of a Swing document action).
    /// </summary>
    /// <param name="open">the opening markup.</param>
    /// <param name="close">the closing markup.</param>
    internal void WrapSelection(string open, string close)
    {
        var box = editorPane.GetTextPane();
        var start = box.SelectionStart;
        var selected = box.SelectedText;
        box.SelectedText = open + selected + close;
        box.SelectionStart = start + open.Length;
        box.SelectionLength = selected.Length;
        box.Focus();
    }

    /// <summary>
    /// Inserts markup at the caret (the port's source-edit counterpart of a Swing insert action).
    /// </summary>
    /// <param name="markup">the markup.</param>
    internal void InsertMarkup(string markup)
    {
        var box = editorPane.GetTextPane();
        var start = box.SelectionStart;
        box.SelectedText = markup;
        box.SelectionStart = start + markup.Length;
        box.SelectionLength = 0;
        box.Focus();
    }

    /// <summary>
    /// Shows the editor centred on its owner and returns the edited HTML text — the port's replacement for Java's
    /// "construct the dialog (it shows itself) and call <c>getHtmlText</c>" sequence.
    /// </summary>
    /// <param name="jc">a control of the window that owns the editor (its form is used as the owner).</param>
    /// <param name="title">the dialog title; <see langword="null"/> or empty translates <c>Editor</c>.</param>
    /// <param name="htmlText">the initial HTML text.</param>
    /// <param name="editable">whether the text can be edited.</param>
    /// <returns>the edited HTML text.</returns>
    public static string? StartEditor(Control? jc, string? title, string? htmlText, bool editable)
    {
        //	Find frame — Java: Env.getFrame(jc).
        var frame = jc?.FindForm() ?? Form.ActiveForm;
        using var editor = new HTMLEditor(frame, title, htmlText, editable);
        ShowCenterWindow(frame, editor);
        return editor.GetHtmlText();
    }

    /// <summary>
    /// Shows a dialog centred on its owner (the port's substitute for <c>AEnv.showCenterWindow(Window, Window)</c>, which the
    /// ported <see cref="AEnv"/> does not declare).
    /// </summary>
    /// <param name="owner">the owner, or <see langword="null"/>.</param>
    /// <param name="window">the dialog.</param>
    private static void ShowCenterWindow(Form? owner, Form window)
    {
        //	Java's modal dialog blocks until it is closed whether or not it has an owner, so the port must show it modally in
        //	both cases (a Show() here would return before the user had a chance to edit).
        if (window is CDialog { ModalMode: true })
        {
            if (owner is null)
            {
                window.StartPosition = FormStartPosition.CenterScreen;
                _ = window.ShowDialog();
            }
            else
            {
                window.StartPosition = FormStartPosition.CenterParent;
                _ = window.ShowDialog(owner);
            }

            return;
        }

        window.StartPosition = owner is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        window.Show();
        window.Activate();
    }

    /// <summary>Handles the Import toolbar button (Java <c>bImport.addActionListener(this)</c>).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnImportClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, bImport);
    }

    /// <summary>Handles the Export toolbar button (Java <c>bExport.addActionListener(this)</c>).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnExportClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null, bExport);
    }

    /// <summary>
    /// The Java <c>main</c> smoke test (a developer harness, not an entry point): it starts the environment and shows the
    /// editor repeatedly, feeding each dialog the text of the previous one.
    /// </summary>
    public static void RunTest()
    {
        _ = Compiere.Adempiere.StartupEnvironment(true);
        string? text = "<html><p>this is a line<br>with <b>bold</> info</html>";
        var i = 0;
        while (true)
        {
            text = StartEditor(null, "heading " + ++i, text, true);
        }
    }
}

/// <summary>
/// HTML editor menu action descriptor: a name plus either a sub-menu, an action name to look up, or a direct action. Port of
/// the package-private class <c>HTMLEditor_MenuAction</c> from <c>HTMLEditor.java</c>.
/// </summary>
/// <remarks>
/// <para>Java's third constructor takes a <c>javax.swing.Action</c>; the port takes the port-only <see cref="HtmlEditorAction"/>
/// that stands in for it (the port has no Swing action interface).</para>
/// </remarks>
public sealed class HTMLEditor_MenuAction
{
    /// <summary>Creates a sub-menu descriptor (Java <c>HTMLEditor_MenuAction(String, HTMLEditor_MenuAction[])</c>).</summary>
    /// <param name="name">the sub-menu name.</param>
    /// <param name="subMenus">the sub-menu entries.</param>
    public HTMLEditor_MenuAction(string name, HTMLEditor_MenuAction[] subMenus)
    {
        m_name = name;
        m_subMenus = subMenus;
    }

    /// <summary>Creates an action-lookup descriptor (Java <c>HTMLEditor_MenuAction(String, String)</c>).</summary>
    /// <param name="name">the entry name.</param>
    /// <param name="actionName">the action name to look up.</param>
    public HTMLEditor_MenuAction(string name, string actionName)
    {
        m_name = name;
        m_actionName = actionName;
    }

    /// <summary>Creates a direct-action descriptor (Java <c>HTMLEditor_MenuAction(String, Action)</c>).</summary>
    /// <param name="name">the entry name.</param>
    /// <param name="action">the action.</param>
    public HTMLEditor_MenuAction(string name, HtmlEditorAction action)
    {
        m_name = name;
        m_action = action;
    }

    /// <summary>The name (Java <c>m_name</c>).</summary>
    private readonly string m_name;

    /// <summary>The action name to look up (Java <c>m_actionName</c>).</summary>
    private readonly string? m_actionName;

    /// <summary>The direct action (Java <c>m_action</c>).</summary>
    private readonly HtmlEditorAction? m_action;

    /// <summary>The sub-menu entries (Java <c>m_subMenus</c>).</summary>
    private readonly HTMLEditor_MenuAction[]? m_subMenus;

    /// <summary>Whether this descriptor is a sub-menu (Java <c>isSubMenu</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsSubMenu() => m_subMenus is not null;

    /// <summary>Whether this descriptor carries a direct action (Java <c>isAction</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsAction() => m_action is not null;

    /// <summary>The descriptor name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => m_name;

    /// <summary>The sub-menu entries (Java <c>getSubMenus</c>).</summary>
    /// <returns>the entries, or <see langword="null"/> when this is not a sub-menu.</returns>
    public HTMLEditor_MenuAction[]? GetSubMenus() => m_subMenus;

    /// <summary>The action name to look up (Java <c>getActionName</c>).</summary>
    /// <returns>the action name, or <see langword="null"/>.</returns>
    public string? GetActionName() => m_actionName;

    /// <summary>The direct action (Java <c>getAction</c>).</summary>
    /// <returns>the action, or <see langword="null"/>.</returns>
    public HtmlEditorAction? GetAction() => m_action;
}

/// <summary>
/// The port's counterpart of <c>javax.swing.Action</c> for the HTML editor: a named action that edits the HTML source pane.
/// </summary>
/// <remarks>
/// <para>Java's editor uses two Swing action families: the <c>HTMLEditorKit</c> document actions (which change character and
/// paragraph attributes of the styled HTML document) and the <c>HTMLEditorKit.InsertHTMLTextAction</c>s (which insert markup).
/// The ported <see cref="CTextPane"/> has no HTML document, so both become source edits of the same two shapes:</para>
/// <list type="bullet">
/// <item>the insert form (Java's <c>InsertHTMLTextAction</c>): the markup is inserted at the caret;</item>
/// <item>the wrap form (the port's representation of a document attribute action): the selection is wrapped in the tags that
/// express the attribute.</item>
/// </list>
/// <para>This type is port-only: <c>javax.swing.Action</c> has no WinForms counterpart, and Java's action objects were
/// supplied by the Swing editor kit rather than written in <c>HTMLEditor.java</c>.</para>
/// </remarks>
public sealed class HtmlEditorAction
{
    /// <summary>Creates an insert action (the port's counterpart of <c>HTMLEditorKit.InsertHTMLTextAction</c>).</summary>
    /// <param name="name">the action name (Java <c>Action.NAME</c>), which is also the lookup key.</param>
    /// <param name="markup">the markup to insert.</param>
    public HtmlEditorAction(string name, string markup)
    {
        ActionName = name;
        m_markup = markup;
    }

    /// <summary>Creates a wrap action (the port's counterpart of a document attribute action).</summary>
    /// <param name="name">the action name (Java <c>Action.NAME</c>), which is also the lookup key.</param>
    /// <param name="open">the opening markup.</param>
    /// <param name="close">the closing markup.</param>
    private HtmlEditorAction(string name, string open, string close)
    {
        ActionName = name;
        m_open = open;
        m_close = close;
    }

    /// <summary>Creates a wrap action (the port's counterpart of a document attribute action).</summary>
    /// <param name="name">the action name.</param>
    /// <param name="open">the opening markup.</param>
    /// <param name="close">the closing markup.</param>
    /// <returns>the action.</returns>
    public static HtmlEditorAction Wrap(string name, string open, string close) => new(name, open, close);

    /// <summary>The action name, Java <c>Action.NAME</c> (the menu's lookup key).</summary>
    public string ActionName { get; }

    /// <summary>The markup inserted at the caret (insert form only).</summary>
    private readonly string? m_markup;

    /// <summary>The opening markup (wrap form only).</summary>
    private readonly string? m_open;

    /// <summary>The closing markup (wrap form only).</summary>
    private readonly string? m_close;

    /// <summary>
    /// Applies the action to the editor: wraps the selection (wrap form) or inserts the markup at the caret (insert form).
    /// </summary>
    /// <param name="editor">the editor.</param>
    public void Apply(HTMLEditor editor)
    {
        if (m_open is not null && m_close is not null)
        {
            editor.WrapSelection(m_open, m_close);
            return;
        }

        if (m_markup is not null)
        {
            editor.InsertMarkup(m_markup);
        }
    }

    /// <inheritdoc />
    public override string ToString() => "HtmlEditorAction[" + ActionName + "]";
}
