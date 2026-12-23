using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Menu component that handles the functionality expected of a standard "Windows" menu for MDI or MDI-like applications:
/// close all / close others / show all plus one checkable entry per open window and the window-overview ("expose") screen.
/// Port of <c>org.compiere.apps.WindowMenu</c>.
/// </summary>
/// <remarks>
/// <para>The port's shell shows the dictionary windows it opens as <b>documents of the tab strip</b>, but both Java window
/// hosts still install this menu: <see cref="AMenu"/> over its own <see cref="WindowManager"/> and the
/// <see cref="Compiere.Apps.Forms.FormFrame"/> over the client's <see cref="AEnv.GetWindowManager"/>, exactly as Java does. This
/// class is the faithful port of the Java component itself, on top of the also ported <see cref="WindowManager"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JMenu</c>/<c>JMenuItem</c>/<c>JCheckBoxMenuItem</c> → <see cref="CMenuItem"/> and
/// <see cref="CCheckBoxMenuItem"/> (both <see cref="ToolStripMenuItem"/>s); <c>add</c> →
/// <see cref="ToolStripItemCollection.Add(ToolStripItem)"/>, <c>removeAll</c> → <see cref="ToolStripItemCollection.Clear"/>,
/// <c>addSeparator</c> → <see cref="ToolStripSeparator"/>; <c>setState</c> → <see cref="ToolStripMenuItem.Checked"/>.</item>
/// <item><c>MenuListener.menuSelected/menuDeselected</c> → <see cref="ToolStripMenuItem.DropDownOpening"/>/
/// <see cref="ToolStripMenuItem.DropDownClosed"/>, which is the WinForms pair for "the menu was opened" / "the menu was
/// closed" (the Java component rebuilt its children on selection and dropped them on deselection).</item>
/// <item><c>ActionListener</c> → the items' <see cref="ToolStripItem.Click"/> handlers; <c>KeyStroke(VK_W, CTRL_MASK)</c> →
/// <see cref="ToolStripMenuItem.ShortcutKeys"/>.</item>
/// <item><c>setEnvText</c>: Java strips the <c>&amp;</c> mnemonic marker from the text and calls <c>setMnemonic</c>. The port
/// keeps the marker in the text (WinForms underlines it, which is what <c>setMnemonic</c> achieved) and still records it with
/// <see cref="CMenuItem.SetMnemonic"/>/<see cref="CCheckBoxMenuItem.SetMnemonic"/> for parity — the same choice
/// <see cref="AEnv.GetMenu"/> documents.</item>
/// <item><c>Env.getWindow(0)</c> (the main frame, not ported in <see cref="Env"/>) → <see cref="AEnv.GetAMenu"/>.</item>
/// <item><c>frame instanceof AMenu</c> → <c>m_frame is AMenu</c> (a <see langword="null"/> frame, which the form host passes, is
/// not an <see cref="AMenu"/>); <c>WindowManager.getWindows()</c> returns the ported <see cref="CFrame"/> array;
/// <c>AEnv.showWindow(frame)</c> → <see cref="AEnv.ShowWindow(Form)"/>.</item>
/// <item><b>SwingX gap (precise, not faked)</b>: Java's overview uses <c>JXTitledPanel</c> (with its title
/// <c>Painter</c>), <c>JXImageView</c>, <c>JXPanel</c> and <c>JXButton</c>, and <c>Box.createGlue()</c>. No SwingX type is
/// invented here. The same screen is built from standard WinForms controls, reproducing each documented behaviour:
/// <list type="bullet">
/// <item><c>BufferedImage</c> + <c>window.paintAll(bi.createGraphics())</c> → <see cref="Bitmap"/> filled with
/// <see cref="Control.DrawToBitmap"/> (WinForms' way to render a live control tree into an image); Java's
/// <c>Image.SCALE_SMOOTH</c> → high-quality bicubic scaling of the same bitmap.</item>
/// <item><c>JXTitledPanel</c> (title + content container + hand cursor) → a <see cref="CPanel"/> with a
/// <see cref="CLabel"/> title bar and a <see cref="PictureBox"/> content, both with <see cref="Cursors.Hand"/>.</item>
/// <item><c>JXTitledPanel.setTitlePainter</c> (the focus highlight of the box) → the box border switched to a highlight
/// colour on <see cref="Control.Enter"/> and back on <see cref="Control.Leave"/> (a title painter draws the highlighted title;
/// a border is the WinForms visual equivalent), Java's <c>requestFocus</c> on mouse-enter → <see cref="Control.Focus"/>.</item>
/// <item><c>CardLayout</c> + <c>card.first/next/previous</c> → one page panel per 9 boxes with the page's
/// <see cref="Control.Visible"/> switched (CardLayout shows exactly one component); <c>JXButton "&lt;"/"&gt;"</c> →
/// <see cref="CButton"/> with the same captions.</item>
/// <item><c>Box.createGlue()</c> (the empty cells that fill the last page) → empty <see cref="CPanel"/> cells.</item>
/// <item><c>JDialog.setUndecorated(true)/setModal(true)/setSize(screenSize)</c> → <see cref="FormBorderStyle.None"/> +
/// <see cref="Form.ShowDialog(Form)"/> + the screen bounds; the root-pane <c>WHEN_IN_FOCUSED_WINDOW</c> ESC binding → a
/// form-level <see cref="Control.KeyDown"/> handler; the wait cursor → <see cref="Control.Cursor"/>.</item>
/// <item><c>SwingUtilities.invokeLater(new Loader(dialog))</c> → the dialog's <see cref="Form.Shown"/> event deferred with
/// <see cref="Control.BeginInvoke(Delegate)"/> (the menu has to close before the modal overview is built); the
/// <c>WindowFocusListener</c> (focus the first box when the dialog gets focus) → <see cref="Form.Activated"/>.</item>
/// </list></item>
/// </list>
/// <para>The Java constructor's <c>frame</c> is nullable and the form host uses that form
/// (<c>new WindowMenu(aMenu.getWindowManager(), null)</c> in <c>FormFrame.createMenu</c>): <c>null instanceof AMenu</c> is false,
/// so such a menu offers "Close Other Windows" and lists the main frame as well. The port keeps that contract; its two port-only
/// uses of the field are null-safe — <see cref="Expose"/> takes the screen and the modal owner from the frame when there is one
/// (Java's overview never read <c>frame</c>, it built from <c>Env.getWindow(0)</c>), and the close-others action closes every
/// window for a <see langword="null"/> frame, the visible effect of Java's <c>closeOthers((CFrame)null)</c> (it disposed every
/// window and then failed on <c>add(null)</c>).</para>
/// <para>All Java members are ported: the serial version, <c>windowManager</c>, <c>frame</c>, <c>closeAll</c>,
/// <c>closeOthers</c>, <c>expose</c>, <c>firstBox</c>, both <c>setEnvText</c> overloads, the constructor,
/// <c>createSelectionPanel</c>, <c>expose</c>, <c>createImageBox</c>, <c>buildChildMenus</c> and the nested classes
/// <c>ChildMenuItem</c>, <c>Loader</c> and <c>PreviewMouseAdapter</c>.</para>
/// </remarks>
public class WindowMenu : CMenuItem
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    /// <remarks>The ported <see cref="CMenuItem"/> declares no serial version of its own, so the constant does not hide an
    /// inherited member and carries no <c>new</c> modifier.</remarks>
    public const long SerialVersionUid = 381665816099431316L;

    /// <summary>The window manager whose windows are listed (Java <c>windowManager</c>).</summary>
    private readonly WindowManager m_windowManager;

    /// <summary>The frame the menu belongs to (Java <c>frame</c>); <see langword="null"/> for the form host's menu (see the type
    /// remarks).</summary>
    private readonly CFrame? m_frame;

    /// <summary>Close-all item (Java <c>closeAll</c>).</summary>
    private readonly CMenuItem m_closeAll = new("Close All Windows");

    /// <summary>Close-others item (Java <c>closeOthers</c>).</summary>
    private readonly CMenuItem m_closeOthers = new("Close Other Windows");

    /// <summary>Show-all item (Java <c>expose</c>).</summary>
    private readonly CMenuItem m_expose = new("Show All");

    /// <summary>The first image box of the overview — the one that receives focus (Java <c>firstBox</c>, a
    /// <c>JXTitledPanel</c>; the port keeps the box panel).</summary>
    private CPanel? m_firstBox;

    /// <summary>
    /// Creates the window menu (Java <c>WindowMenu(WindowManager, JFrame)</c>).
    /// </summary>
    /// <param name="windowManager">the window manager to track.</param>
    /// <param name="frame">the frame owning the menu, or <see langword="null"/> (the form host's menu, see the type remarks).</param>
    public WindowMenu(WindowManager windowManager, CFrame? frame)
    {
        m_windowManager = windowManager;
        m_frame = frame;
        SetEnvText(this, "Window");
        m_closeAll.Click += (_, _) => m_windowManager.Close();
        SetEnvText(m_closeAll, "CloseAllWindows");
        m_closeOthers.Click += (_, _) => CloseOthers();
        m_expose.Click += (_, _) => Expose();
        SetEnvText(m_expose, "ShowAllWindow");
        m_expose.ShortcutKeys = Keys.Control | Keys.W;
        SetEnvText(m_closeOthers, "CloseOtherWindows");
        DropDownOpening += (_, _) => BuildChildMenus();
        DropDownClosed += (_, _) => DropDownItems.Clear();
    }

    /// <summary>
    /// Closes all managed windows except the menu's frame (Java's close-others action,
    /// <c>windowManager.closeOthers((CFrame)frame)</c>).
    /// </summary>
    /// <remarks>With the <see langword="null"/> frame of the form host, Java's call disposed every window and then failed on
    /// <c>add(null)</c>; the port closes all of them, the visible effect of that call (see the type remarks).</remarks>
    private void CloseOthers()
    {
        if (m_frame is null)
        {
            m_windowManager.Close();
        }
        else
        {
            m_windowManager.CloseOthers(m_frame);
        }
    }

    /// <summary>
    /// Sets the text of a menu from a message and records its mnemonic (Java <c>setEnvText(JMenu, String)</c>).
    /// </summary>
    /// <param name="menu">the menu.</param>
    /// <param name="msg">the message key.</param>
    private void SetEnvText(CMenuItem menu, string msg)
    {
        var text = Msg.GetMsg(Env.GetCtx(), msg);
        var pos = text.IndexOf('&', StringComparison.Ordinal);
        if (pos != -1 && text.Length > pos + 1)	//	We have a mnemonic
        {
            var ch = char.ToUpperInvariant(text[pos + 1]);
            if (ch != ' ')
            {
                menu.SetMnemonic(ch);
            }
        }

        //	WinForms renders the '&' marker itself (see the class remarks), so the text keeps it.
        menu.Text = text;
    }

    /// <summary>
    /// Sets the text of a checkable menu item from a message and records its mnemonic (Java <c>setEnvText(JMenuItem,
    /// String)</c>).
    /// </summary>
    /// <param name="menu">the menu item.</param>
    /// <param name="msg">the message key.</param>
    private void SetEnvText(CCheckBoxMenuItem menu, string msg)
    {
        var text = Msg.GetMsg(Env.GetCtx(), msg);
        var pos = text.IndexOf('&', StringComparison.Ordinal);
        if (pos != -1 && text.Length > pos + 1)	//	We have a mnemonic
        {
            var ch = char.ToUpperInvariant(text[pos + 1]);
            if (ch != ' ')
            {
                menu.SetMnemonic(ch);
            }
        }

        menu.Text = text;
    }

    /// <summary>
    /// Creates one overview page: a 3×3 grid with 5 px gaps (Java <c>createSelectionPanel</c>, a <c>JXPanel</c> with
    /// <c>GridLayout(3,3)</c>).
    /// </summary>
    /// <returns>the page panel.</returns>
    private CPanel CreateSelectionPanel()
    {
        //	Java (WindowMenu.createSelectionPanel): a JXPanel with GridLayout(3,3) and hgap/vgap 5. The ported GridLayout provides the
        //	3x3 cells; the 5-point gaps are applied as padding around each cell (see AddToPage).
        var page = new CPanel { Dock = DockStyle.Fill };
        page.SetLayout(new Compiere.Swing.Layout.GridLayout(3, 3));
        return page;
    }

    /// <summary>Adds one box (or glue cell) to the next free cell of a page's 3×3 grid.</summary>
    /// <param name="page">the page.</param>
    /// <param name="box">the box.</param>
    private static void AddToPage(CPanel page, Control box)
    {
        if (page.GetLayout() is not Compiere.Swing.Layout.GridLayout grid || page.Controls.Count >= 9)
        {
            return;
        }

        //	Java's GridLayout(3,3) has hgap/vgap 5: each cell hosts its box with a 5-point inset.
        var cell = new CPanel { Padding = new Padding(5) };
        box.Dock = DockStyle.Fill;
        cell.Controls.Add(box);
        grid.Add(page, cell);
    }

    /// <summary>
    /// Shows the window overview: a full-screen, undecorated, modal page grid with a thumbnail per open window
    /// (Java <c>expose</c>).
    /// </summary>
    public void Expose()
    {
        var title = Text;
        //	Java's expose did not read frame; the port uses it to pick the screen and the modal owner (see the type remarks).
        var screen = m_frame is { } frame
            ? Screen.FromControl(frame).Bounds
            : (Screen.PrimaryScreen ?? Screen.AllScreens[0]).Bounds;
        var dialog = new Form
        {
            Name = "WindowOverview",
            Text = title,
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = FormStartPosition.Manual,
            Bounds = screen,
            KeyPreview = true,
            ShowInTaskbar = false,
            TopMost = true,
        };
        //	Java: registerKeyboardAction(VK_ESCAPE, WHEN_IN_FOCUSED_WINDOW) — hide the dialog.
        dialog.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                dialog.Visible = false;
            }
        };
        var loader = new Loader(this, dialog);
        //	Java: SwingUtilities.invokeLater(new Loader(dialog)) — the menu has to close before the modal dialog is filled.
        dialog.Shown += (_, _) => dialog.BeginInvoke(new Action(loader.Run));
        dialog.Cursor = Cursors.WaitCursor;
        if (m_frame is { } modalOwner)
        {
            dialog.ShowDialog(modalOwner);
        }
        else
        {
            dialog.ShowDialog();
        }

        dialog.Dispose();
    }

    /// <summary>
    /// Creates the thumbnail box of one window: title, captured image, hand cursor, click to activate and the focus highlight
    /// (Java <c>createImageBox</c>).
    /// </summary>
    /// <param name="p">the page the box will be added to (unused in Java too; kept for signature parity).</param>
    /// <param name="dialog">the overview dialog.</param>
    /// <param name="width">the box width.</param>
    /// <param name="height">the box height.</param>
    /// <param name="window">the window to capture.</param>
    /// <returns>the box.</returns>
    private CPanel CreateImageBox(CPanel p, Form dialog, int width, int height, CFrame window)
    {
        _ = p;
        //	Java: BufferedImage + window.paintAll(bi.createGraphics()); the port renders the live window into a bitmap.
        var image = CaptureWindow(window, width, height);
        //
        var box = new CPanel
        {
            TabStop = true,
            Size = new Size(width, height),
            Cursor = Cursors.Hand,
            Margin = Padding.Empty,
        };
        var title = new CLabel
        {
            Text = window.Text,
            Dock = DockStyle.Top,
            Height = 20,
            TextAlign = ContentAlignment.MiddleCenter,
        };
        var imageView = new PictureBox
        {
            Image = image,
            SizeMode = PictureBoxSizeMode.StretchImage,
            Dock = DockStyle.Fill,
            Cursor = Cursors.Hand,
        };
        box.Controls.Add(imageView);
        box.Controls.Add(title);

        //	Java: mouseEntered → requestFocus (the title painter then draws the focused title).
        box.MouseEnter += (_, _) => box.Focus();
        imageView.MouseEnter += (_, _) => box.Focus();
        //	Java: focusGained/focusLost swap the title painter; the port swaps the box border.
        box.Enter += (_, _) => box.SetBorder(BorderFactory.CreateLineBorder(global::Adempiere.Plaf.AdempierePLAF.GetPrimary1()));
        box.Leave += (_, _) => box.SetBorder(null);

        var adapter = new PreviewMouseAdapter(dialog, window);
        box.MouseClick += (_, e) => adapter.MouseClicked(box, e);
        imageView.MouseClick += (_, e) => adapter.MouseClicked(imageView, e);
        return box;
    }

    /// <summary>
    /// Captures a window into a scaled bitmap (Java's <c>BufferedImage</c> + <c>getScaledInstance(…, SCALE_SMOOTH)</c>).
    /// </summary>
    /// <param name="window">the window to capture.</param>
    /// <param name="width">the target width.</param>
    /// <param name="height">the target height.</param>
    /// <returns>the scaled bitmap.</returns>
    private static Bitmap CaptureWindow(CFrame window, int width, int height)
    {
        using var full = new Bitmap(Math.Max(1, window.Width), Math.Max(1, window.Height));
        window.DrawToBitmap(full, new Rectangle(0, 0, full.Width, full.Height));
        var scaled = new Bitmap(Math.Max(1, width), Math.Max(1, height));
        using var graphics = Graphics.FromImage(scaled);
        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(full, 0, 0, scaled.Width, scaled.Height);
        return scaled;
    }

    /// <summary>
    /// (Re)builds the child menus from the current desktop state (Java <c>buildChildMenus</c>).
    /// </summary>
    private void BuildChildMenus()
    {
        DropDownItems.Clear();
        var windows = m_windowManager.GetWindows();

        DropDownItems.Add(m_expose);

        if (m_frame is not AMenu)
        {
            DropDownItems.Add(m_closeOthers);
        }

        DropDownItems.Add(m_closeAll);

        if (windows.Length > 0)
        {
            m_expose.Enabled = true;
            m_closeAll.Enabled = true;
            m_closeOthers.Enabled = windows.Length > 1;
            _ = DropDownItems.Add(new ToolStripSeparator());
        }
        else
        {
            m_closeAll.Enabled = false;
            m_closeOthers.Enabled = false;
            m_expose.Enabled = false;
        }

        if (m_frame is not AMenu)
        {
            //	Java: JFrame frame = Env.getWindow(0) — the main frame of the application, which the port reaches through AEnv.
            var mainFrame = AEnv.GetAMenu();
            if (mainFrame is not null)
            {
                var mainMenu = new ChildMenuItem(mainFrame);
                mainMenu.Checked = false;
                mainMenu.Click += (_, _) => AEnv.ShowWindow(mainMenu.GetWindow());
                DropDownItems.Add(mainMenu);
                _ = DropDownItems.Add(new ToolStripSeparator());
            }
        }

        foreach (var window in windows)
        {
            var menu = new ChildMenuItem(window);
            menu.Checked = window.Equals(m_frame);
            menu.Click += (_, _) => AEnv.ShowWindow(menu.GetWindow());
            DropDownItems.Add(menu);
        }
    }

    /// <summary>
    /// Checkable menu item that tracks one child window (port of the Java nested class <c>ChildMenuItem</c>, a
    /// <c>JCheckBoxMenuItem</c>).
    /// </summary>
    public sealed class ChildMenuItem : CCheckBoxMenuItem
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public new const long SerialVersionUid = 2258141282389818588L;

        /// <summary>The tracked window (Java <c>window</c>).</summary>
        private readonly CFrame m_window;

        /// <summary>Creates the item for a window (Java <c>ChildMenuItem(CFrame)</c>).</summary>
        /// <param name="window">the window.</param>
        public ChildMenuItem(CFrame window)
            : base(window.Text)
        {
            m_window = window;
        }

        /// <summary>The tracked window (Java <c>getWindow</c>).</summary>
        /// <returns>the window.</returns>
        public CFrame GetWindow() => m_window;
    }

    /// <summary>
    /// Builds the overview content on the UI thread (port of the Java nested class <c>Loader</c>, which Java runs with
    /// <c>SwingUtilities.invokeLater</c>).
    /// </summary>
    /// <remarks>
    /// Java's <c>Loader</c> is an inner class and reads the enclosing <c>windowManager</c>/<c>createImageBox</c>/
    /// <c>createSelectionPanel</c>; the port passes the enclosing <see cref="WindowMenu"/> explicitly (C# nested classes have
    /// no implicit outer instance) — the only structural difference.
    /// </remarks>
    private sealed class Loader
    {
        /// <summary>The owning menu (Java's implicit enclosing instance).</summary>
        private readonly WindowMenu m_owner;

        /// <summary>The overview dialog (Java <c>dialog</c>).</summary>
        private readonly Form m_dialog;

        /// <summary>Creates the loader (Java <c>Loader(JDialog)</c>).</summary>
        /// <param name="owner">the owning window menu.</param>
        /// <param name="dialog">the overview dialog.</param>
        public Loader(WindowMenu owner, Form dialog)
        {
            m_owner = owner;
            m_dialog = dialog;
        }

        /// <summary>Builds the pages of the overview (Java <c>run</c>).</summary>
        public void Run()
        {
            var windows = m_owner.m_windowManager.GetWindows();

            //	Java: CardLayout card; JXPanel cardContainer — one visible page at a time.
            var cardContainer = new Panel { Dock = DockStyle.Fill };
            m_dialog.Controls.Add(cardContainer);
            var pages = new List<CPanel>();

            var page = m_owner.CreateSelectionPanel();
            cardContainer.Controls.Add(page);
            pages.Add(page);

            var screen = Screen.FromControl(m_dialog).Bounds;
            var width = (screen.Width - 30) / 3;
            var height = (screen.Height - 30) / 3;
            var count = 0;

            //	The main frame comes first when it is the client's menu frame.
            var mainFrame = AEnv.GetAMenu();
            if (mainFrame is not null)
            {
                var box = m_owner.CreateImageBox(page, m_dialog, width, height, mainFrame);
                AddToPage(page, box);
                count++;
                m_owner.m_firstBox = box;
            }

            var pageNumber = 1;
            for (var index = 0; index < windows.Length; index++)
            {
                count++;
                var box = m_owner.CreateImageBox(page, m_dialog, width, height, windows[index]);
                AddToPage(page, box);
                if (index == 0 && m_owner.m_firstBox is null)
                {
                    m_owner.m_firstBox = box;
                }

                if (count == 9)
                {
                    count = 0;
                    pageNumber++;
                    page = m_owner.CreateSelectionPanel();
                    cardContainer.Controls.Add(page);
                    pages.Add(page);
                }
            }

            //	Java: Box.createGlue() fills the remaining cells of the last page.
            for (var index = count; index < 9; index++)
            {
                AddToPage(page, new CPanel { Margin = Padding.Empty });
            }

            //	Java: windowGainedFocus → firstBox.requestFocus().
            m_dialog.Activated += (_, _) => _ = m_owner.m_firstBox?.Focus();

            //	Java: card.first(cardContainer).
            ShowPage(pages, 0);
            if (pageNumber > 1)
            {
                //	Java JXButton "<" / ">" paging controls, added NORTH of the dialog content.
                var previous = new CButton("<");
                var next = new CButton(">");
                var control = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.LeftToRight,
                    Dock = DockStyle.Top,
                    AutoSize = true,
                };
                var pageIndex = 0;
                previous.Click += (_, _) => ShowPage(pages, Math.Max(0, --pageIndex));
                next.Click += (_, _) => ShowPage(pages, Math.Min(pages.Count - 1, ++pageIndex));
                control.Controls.Add(previous);
                control.Controls.Add(next);
                m_dialog.Controls.Add(control);
                control.BringToFront();
            }

            //	Java: dialog.setCursor(DEFAULT_CURSOR).
            m_dialog.Cursor = Cursors.Default;
            _ = m_owner.m_firstBox?.Focus();
        }

        /// <summary>Shows one page and hides the others (Java <c>CardLayout.first/next/previous</c>).</summary>
        /// <param name="pages">the pages.</param>
        /// <param name="index">the page to show.</param>
        private static void ShowPage(IReadOnlyList<CPanel> pages, int index)
        {
            for (var pageIndex = 0; pageIndex < pages.Count; pageIndex++)
            {
                pages[pageIndex].Visible = pageIndex == index;
                if (pageIndex == index)
                {
                    pages[pageIndex].BringToFront();
                }
            }
        }
    }

    /// <summary>
    /// Mouse adapter of a thumbnail: closes the overview and shows the clicked window (port of the Java nested class
    /// <c>PreviewMouseAdapter</c>).
    /// </summary>
    private sealed class PreviewMouseAdapter
    {
        /// <summary>The overview dialog (Java <c>dialog</c>).</summary>
        private readonly Form m_dialog;

        /// <summary>The window behind the thumbnail (Java <c>window</c>).</summary>
        private readonly Form m_window;

        /// <summary>Creates the adapter (Java <c>PreviewMouseAdapter(JDialog, Window)</c>).</summary>
        /// <param name="dialog">the overview dialog.</param>
        /// <param name="window">the window to activate.</param>
        public PreviewMouseAdapter(Form dialog, Form window)
        {
            m_dialog = dialog;
            m_window = window;
        }

        /// <summary>Closes the overview and activates the window (Java <c>mouseClicked</c>).</summary>
        /// <param name="sender">the box or its image view.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            _ = sender;
            _ = e;
            m_dialog.Dispose();
            //	Java defers the activation with SwingUtilities.invokeLater so the dialog is gone first.
            if (m_window is { IsDisposed: false })
            {
                AEnv.ShowWindow(m_window);
            }
        }
    }
}
