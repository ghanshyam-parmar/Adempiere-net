namespace Compiere.Swing;

/// <summary>
/// Collapsible panel with a title and contents. Port of <c>org.compiere.swing.CollapsiblePanel</c>.
/// </summary>
/// <remarks>
/// <para>The Java class is a <c>JPanel</c> with a JGoodies <c>VerticalLayout</c> that stacks a <c>JXHyperlink</c> title
/// above a <c>JXCollapsiblePane</c>; clicking the title toggles the pane. The port keeps that structure with WinForms
/// controls: the class is a one-column <see cref="TableLayoutPanel"/> with two auto-sized rows (the WinForms equivalent of
/// the vertical stack), row 0 holds a <see cref="LinkLabel"/> title and row 1 the content panel.</para>
/// <para><b>Documented gap - SwingX.</b> <c>org.jdesktop.swingx.JXCollapsiblePane</c>, <c>JXHyperlink</c> and
/// <c>VerticalLayout</c> are not shipped with the port and are not faked. Everything that does not need SwingX is ported:
/// the <see cref="Add"/> API that puts a component into the collapsible content, the title/separator colours, the
/// same-package <c>SeparatorBorder</c>, <see cref="SetTitle"/> and <see cref="SetCollapsed"/>.</para>
/// <para><b>SwingX behaviour that is substituted:</b></para>
/// <list type="bullet">
/// <item><c>JXCollapsiblePane</c> â†’ a plain <see cref="Panel"/> that is the collapsible content. Expanded means
/// <see cref="Control.Visible"/>; <see cref="SetCollapsed"/> flips it, and a collapsed pane therefore takes no space in
/// the table, like the collapsed SwingX pane. Its <c>getContentPane()</c> disappears: the ported pane <i>is</i> its
/// content pane, so Java's <c>getCollapsiblePane().getContentPane().getComponents()</c> becomes
/// <c>GetCollapsiblePane().Controls</c> â€” the same substitution the port already makes for
/// <see cref="CScrollPane"/>'s viewport.</item>
/// <item>The SwingX <c>ActionMap</c>/<c>TOGGLE_ACTION</c> action, the animation, and the JTree expand/collapse icons
/// (<c>UIManager.getIcon("Tree.expandedIcon"/"Tree.collapsedIcon")</c>) are not reproduced: the title's click handler
/// toggles the content directly, and no glyph is drawn because the JTree UI icons are absent from WinForms. The title text
/// itself is the toggle affordance.</item>
/// <item><c>JXHyperlink</c> â†’ <see cref="LinkLabel"/>: <c>setUnclickedColor</c>/<c>setClickedColor</c> map to
/// <see cref="LinkLabel.LinkColor"/>/<see cref="LinkLabel.ActiveLinkColor"/> (the visited colour is set to the same value
/// so a click does not change the appearance), <c>setOpaque(true)</c>/<c>setBackground</c> to
/// <see cref="Control.BackColor"/>, and <c>setFocusPainted(false)</c> to <see cref="Control.TabStop"/> = false.</item>
/// </list>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> + <c>VerticalLayout</c> â†’ <see cref="TableLayoutPanel"/> (one column, auto-sized rows); a Swing
/// <c>Border</c> â†’ the ported <see cref="Border"/>; <c>CompoundBorder</c> â†’ <see cref="CompoundBorder"/>; <c>Insets</c> â†’
/// <see cref="Padding"/>. Java's <c>Border</c> on the title/content components becomes the port's border support
/// (<c>BorderSupport</c>), which is where the ported controls paint their borders and apply the insets as padding.</item>
/// <item><c>setOpaque(true)</c>/<c>setBackground(Color.WHITE)</c> â†’ <see cref="Control.BackColor"/> = white;
/// <c>collapsible.getContentPane().setBackground(AdempierePLAF.getFormBackground())</c> â†’ the content panel's
/// <see cref="Control.BackColor"/>.</item>
/// <item>As in Java the colour setters only store the value; the title reads them when it is created. Changing them after
/// construction does not repaint the title (Java has the same behaviour).</item>
/// <item><c>add(Component)</c> is ported as <see cref="Add"/> (a Java <c>Container.add</c> override has no C# counterpart
/// to override); it returns the added component, as Java does, and <see langword="null"/> when the content pane is not
/// ready yet.</item>
/// </list>
/// </remarks>
public class CollapsiblePanel : TableLayoutPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -7372966868790589720L;

    /// <summary>Title background colour (Java <c>titleBackgroundColor</c>).</summary>
    private Color m_titleBackgroundColor;

    /// <summary>Title foreground colour (Java <c>titleForegroundColor</c>).</summary>
    private Color m_titleForegroundColor;

    /// <summary>Separator colour (Java <c>separatorColor</c>).</summary>
    private Color m_separatorColor;

    /// <summary>The separator border shared by the title and the content (Java <c>separatorBorder</c>).</summary>
    private readonly Border m_separatorBorder;

    /// <summary>The title hyperlink (Java <c>link</c>).</summary>
    private readonly LinkLabel m_link;

    /// <summary>The collapsible content pane (Java <c>collapsible</c>).</summary>
    private readonly Panel m_collapsible;

    /// <summary>Whether the content is collapsed (Java's <c>JXCollapsiblePane.isCollapsed()</c>).</summary>
    private bool m_collapsed;

    /// <summary>Logger of the panel (the class had none; used by the click/collapse diagnostics).</summary>
    private static readonly Compiere.Util.CLogger log = Compiere.Util.CLogger.GetCLogger(typeof(CollapsiblePanel));


    /// <summary>The header click handler (port-only: see the constructor).</summary>
    private EventHandler? m_linkRowClick;

    /// <summary>Whether the user has toggled this pane (port-only: see the expanded-by-default rule in SetCollapsed).</summary>
    private bool m_userToggled;
    /// <summary>The minimum size a host asked for while the pane was expanded (restored when it expands again).</summary>
    private Size m_expandedMinimumSize;

    /// <summary>
    /// Creates a collapsible panel with the given title (Java <c>CollapsiblePanel(String)</c>).
    /// </summary>
    /// <param name="title">the title shown in the toggle link.</param>
    public CollapsiblePanel(string? title)
    {
        //	Java: setLayout(new VerticalLayout()); setOpaque(true); setBackground(Color.WHITE).
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        RowCount = 2;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();

        m_separatorBorder = new SeparatorBorder(this);
        SetTitleForegroundColor(Color.Black);
        SetTitleBackgroundColor(Color.FromArgb(248, 248, 248));
        SetSeparatorColor(Color.FromArgb(214, 223, 247));

        //	Java: collapsible = new JXCollapsiblePane(); its content pane gets the form background.
        m_collapsible = new Panel
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground(),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
        };
        //	Java: collapsible.setBorder(new CompoundBorder(separatorBorder, collapsible.getBorder())). The ported pane is
        //	a plain Panel with no border of its own, so the inner border is null.
        ApplyBorder(m_collapsible, new CompoundBorder(m_separatorBorder, null));

        //	Java: link = new JXHyperlink(toggleAction); link.setText(title); link.setOpaque(true); ...
        m_link = new LinkLabel
        {
            Text = title ?? string.Empty,
            AutoSize = true,
            TabStop = false,
            LinkBehavior = LinkBehavior.NeverUnderline,
            BackColor = GetTitleBackgroundColor(),
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
        };
        m_link.LinkColor = GetTitleForegroundColor();
        m_link.ActiveLinkColor = GetTitleForegroundColor();
        m_link.VisitedLinkColor = GetTitleForegroundColor();
        //	Java uses a JXHyperlink bound to the toggle action, so the whole title is clickable. A WinForms LinkLabel has an EMPTY
        //	LinkArea by default (no clickable region at all, LinkClicked never fired -- the collapse looked dead). Give it the whole
        //	title as link area and toggle on Click, which covers the label surface like the Java hyperlink did.
        m_link.LinkArea = new LinkArea(0, m_link.Text.Length);
        m_link.Click += (_, _) =>
        {
            m_userToggled = true;
            SetCollapsed(!m_collapsed);
        };

        Controls.Add(m_link, 0, 0);

        //	The title row of the panel is clickable as well: clicking the header background (not just the link text) toggles the
        //	pane. WinForms does not bubble a child's Click to the parent, so this cannot fire together with the link's handler.
        m_linkRowClick = (_, _) =>
        {
            m_userToggled = true;
            SetCollapsed(!m_collapsed);
        };
        Click += m_linkRowClick;
        Controls.Add(m_collapsible, 0, 1);
    }

    /// <summary>The separator colour (Java <c>getSeparatorColor</c>).</summary>
    /// <returns>the colour.</returns>
    /// <summary>
    /// Preferred size of the pane: the title row plus the height its content needs (port-only). A WinForms ``Dock.Fill`` content
    /// panel reports no preferred height, so without this an expanded group collapsed to its title and the fields stayed
    /// invisible. Computed from the content children's bounds -- no layout mutation, so it cannot recurse.
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        if (m_collapsed || m_collapsible.Controls.Count == 0)
        {
            return size;
        }

        var content = m_collapsible.Controls[0];
        var bottom = 0;
        foreach (Control child in content.Controls)
        {
            bottom = Math.Max(bottom, child.Bottom);
        }

        var needed = bottom + m_link.Height + 2;
        return new Size(Math.Max(size.Width, proposedSize.Width > 0 ? proposedSize.Width : size.Width), Math.Max(size.Height, needed));
    }


    public Color GetSeparatorColor() => m_separatorColor;

    /// <summary>Sets the separator colour (Java <c>setSeparatorColor</c>).</summary>
    /// <param name="separatorColor">the colour.</param>
    public void SetSeparatorColor(Color separatorColor) => m_separatorColor = separatorColor;

    /// <summary>The title foreground colour (Java <c>getTitleForegroundColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color GetTitleForegroundColor() => m_titleForegroundColor;

    /// <summary>Sets the title foreground colour (Java <c>setTitleForegroundColor</c>).</summary>
    /// <param name="titleForegroundColor">the colour.</param>
    public void SetTitleForegroundColor(Color titleForegroundColor) => m_titleForegroundColor = titleForegroundColor;

    /// <summary>The title background colour (Java <c>getTitleBackgroundColor</c>).</summary>
    /// <returns>the colour.</returns>
    public Color GetTitleBackgroundColor() => m_titleBackgroundColor;

    /// <summary>Sets the title background colour (Java <c>setTitleBackgroundColor</c>).</summary>
    /// <param name="titleBackgroundColor">the colour.</param>
    public void SetTitleBackgroundColor(Color titleBackgroundColor) => m_titleBackgroundColor = titleBackgroundColor;

    /// <summary>Sets the title of the section (Java <c>setTitle</c>).</summary>
    /// <param name="title">the title.</param>
    public void SetTitle(string? title)
    {
        if (m_link is not null)
        {
            m_link.Text = title ?? string.Empty;
                m_link.LinkArea = new LinkArea(0, m_link.Text.Length);
        }
    }

    /// <summary>
    /// The collapsible content pane (Java <c>getCollapsiblePane</c>). The Java method returns the SwingX
    /// <c>JXCollapsiblePane</c>; the port returns the content <see cref="Panel"/>, which is its own content pane (see the
    /// class remarks).
    /// </summary>
    /// <returns>the content panel.</returns>
    public Panel GetCollapsiblePane() => m_collapsible;

    /// <summary>
    /// Adds a component to the collapsible content (Java's <c>add(Component)</c> override). Java returns the added
    /// component, and <see langword="null"/> if the pane does not exist yet; the port keeps that contract.
    /// </summary>
    /// <param name="comp">the component.</param>
    /// <returns>the added component, or <see langword="null"/>.</returns>
    public Control? Add(Control comp)
    {
        ArgumentNullException.ThrowIfNull(comp);
        if (m_collapsible is null)
        {
            return null;
        }

        m_collapsible.Controls.Add(comp);
        return comp;
    }

    /// <summary>
    /// Collapses or expands the content (Java <c>setCollapsed(boolean)</c>).
    /// </summary>
    /// <param name="collapsed">whether the content is collapsed.</param>
    public void SetCollapsed(bool collapsed)
    {
        //	A host may give the pane a minimum height so its content (the contact/location tabs) stays visible; that minimum must
        //	Expanded by default (user request): a pane starts expanded and only a USER toggle may collapse it -- the host's
        //	initial SetCollapsed(true) (FieldGroup.IsCollapsedByDefault, the Info task pane) is ignored until then.
        if (!m_userToggled && collapsed)
        {
            log.Config("CollapsiblePanel.SetCollapsed(true) ignored: panes start expanded");
            return;
        }

        //	not keep a COLLAPSED pane tall -- it made the collapse/expand button look dead. The value is saved on collapse and
        //	restored on expand.
        if (collapsed && !m_collapsed)
        {
            m_expandedMinimumSize = MinimumSize;
            MinimumSize = Size.Empty;
        }
        else if (!collapsed && m_collapsed && !m_expandedMinimumSize.IsEmpty)
        {
            MinimumSize = m_expandedMinimumSize;
        }

        m_collapsible.Visible = !collapsed;
        m_collapsed = collapsed;
        PerformLayout();
    }

    /// <summary>Applies a Swing border to a WinForms control: the insets become the padding and the border is painted
    /// through the port's border support.</summary>
    /// <param name="control">the control.</param>
    /// <param name="border">the border, or <see langword="null"/> to remove it.</param>
    private static void ApplyBorder(Control control, Border? border)
    {
        BorderSupport.Attach(control, () => border);
        BorderSupport.Apply(control, border);
    }

    /// <summary>
    /// The border between the stack components. It separates each component with a fine line border (Java's
    /// <c>SeparatorBorder</c> inner class).
    /// </summary>
    private sealed class SeparatorBorder : AbstractBorder
    {
        private readonly CollapsiblePanel m_owner;

        /// <summary>Creates the border for a panel.</summary>
        /// <param name="owner">the panel that supplies the separator colour and the collapsed state.</param>
        public SeparatorBorder(CollapsiblePanel owner) => m_owner = owner;

        /// <summary>Whether the control is the first component of its parent (Java <c>isFirst</c>).</summary>
        /// <param name="c">the control.</param>
        /// <returns>the flag.</returns>
        private static bool IsFirst(Control c)
        {
            var parent = c.Parent;
            return parent is null || parent.Controls.Count == 0 || ReferenceEquals(parent.Controls[0], c);
        }

        /// <summary>The border insets (Java <c>getBorderInsets</c>): zero while the content is collapsed.</summary>
        /// <param name="c">the control.</param>
        /// <returns>the insets as padding.</returns>
        public override Padding GetBorderInsets(Control? c)
        {
            //	If the collapsible is collapsed, its border must not be painted and must take no space.
            if (c is not null && ReferenceEquals(c, m_owner.m_collapsible) && m_owner.m_collapsed)
            {
                return Padding.Empty;
            }

            return new Padding(0, 4, 0, 1);
        }

        /// <summary>Whether the border fills its area (Java <c>isBorderOpaque</c>).</summary>
        /// <returns><see langword="true"/>.</returns>
        public override bool IsBorderOpaque() => true;

        /// <summary>Paints the separator line(s) (Java <c>paintBorder</c>).</summary>
        /// <param name="c">the control.</param>
        /// <param name="g">the graphics.</param>
        /// <param name="x">the x position.</param>
        /// <param name="y">the y position.</param>
        /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
        /// <param name="height">the height.</param>
        public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
        {
            //	If the collapsible is collapsed, its border must not be painted.
            if (ReferenceEquals(c, m_owner.m_collapsible) && m_owner.m_collapsed)
            {
                return;
            }

            using var pen = new Pen(m_owner.GetSeparatorColor());
            if (IsFirst(c))
            {
                g.DrawLine(pen, x, y + 2, x + width, y + 2);
            }

            g.DrawLine(pen, x, y + height - 1, x + width, y + height - 1);
        }
    }
}