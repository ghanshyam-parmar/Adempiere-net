namespace Compiere.Swing;

/// <summary>
/// Stacks components vertically in boxes, each box created with a title and a component. Port of
/// <c>org.compiere.swing.StackedBox</c>.
/// </summary>
/// <remarks>
/// <para>The Java class is a <c>JPanel</c> with a JGoodies <c>VerticalLayout</c> and implements Swing's
/// <c>Scrollable</c>; it is meant to be put into a <c>JScrollPane</c>. Each <see cref="AddBox"/> call creates a
/// <c>JXHyperlink</c> title above a <c>JXCollapsiblePane</c> that holds the component, and clicking the title toggles the
/// pane. The port is a one-column <see cref="TableLayoutPanel"/> with auto-sized rows — the WinForms equivalent of the
/// vertical stack: every box contributes a title row (a <see cref="LinkLabel"/>) and a content row.</para>
/// <para><b>Documented gap - SwingX.</b> <c>org.jdesktop.swingx.JXCollapsiblePane</c>, <c>JXHyperlink</c> and
/// <c>VerticalLayout</c> are not shipped with the port and are not faked. Everything that does not need SwingX is ported:
/// the <see cref="AddBox"/> layout, the title/separator colours, the same-package <c>SeparatorBorder</c> and the
/// <c>Scrollable</c> contract members.</para>
/// <para><b>SwingX behaviour that is substituted:</b></para>
/// <list type="bullet">
/// <item><c>JXCollapsiblePane</c> → a plain <see cref="Panel"/> that holds the box content. Expanded means
/// <see cref="Control.Visible"/>; the title click flips it, and a collapsed pane takes no space in the table, like the
/// collapsed SwingX pane. Its <c>getContentPane()</c> disappears: the ported pane <i>is</i> its content pane, so
/// <c>collapsible.add(component)</c> becomes <c>collapsible.Controls.Add(component)</c>.</item>
/// <item>The SwingX <c>ActionMap</c>/<c>TOGGLE_ACTION</c> action, the animation, and the JTree expand/collapse icons
/// (<c>UIManager.getIcon("Tree.expandedIcon"/"Tree.collapsedIcon")</c>) are not reproduced: the title's click handler
/// toggles the content directly and no glyph is drawn, because the JTree UI icons do not exist in WinForms. The title
/// text is the toggle affordance.</item>
/// <item><c>JXHyperlink</c> → <see cref="LinkLabel"/>: <c>setUnclickedColor</c>/<c>setClickedColor</c> map to
/// <see cref="LinkLabel.LinkColor"/>/<see cref="LinkLabel.ActiveLinkColor"/> (the visited colour is set to the same value
/// so a click does not change the appearance), <c>setOpaque(true)</c>/<c>setBackground</c> to
/// <see cref="Control.BackColor"/>, <c>setFont(deriveFont(BOLD))</c> to a bold copy of the link font, and
/// <c>setFocusPainted(false)</c> to <see cref="Control.TabStop"/> = false.</item>
/// </list>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> + <c>VerticalLayout</c> → <see cref="TableLayoutPanel"/> (one column, auto-sized rows); a Swing
/// <c>Border</c> → the ported <see cref="Border"/>; <c>CompoundBorder</c> → <see cref="CompoundBorder"/>; <c>Insets</c> →
/// <see cref="Padding"/>. Java's <c>setBorder</c> on the title and the collapsible pane becomes the port's border support
/// (<c>BorderSupport</c>).</item>
/// <item>Swing's <c>Scrollable</c> interface is not carried over as a type: its five methods are ported with the Java
/// names and the same answers. The ported viewport is <see cref="CScrollPane"/> (which scrolls through
/// <see cref="ScrollableControl.AutoScroll"/>), so <c>getScrollableTracksViewportHeight</c>'s
/// <c>getParent() instanceof JViewport</c> test becomes a <see cref="CScrollPane"/> test. A <c>Rectangle</c> is
/// <see cref="Rectangle"/>, and the orientation/direction arguments are unused, as they are in Java.</item>
/// <item>The collapsed state of a box is kept in <see cref="ClientProperties"/> under a private key, because Java's
/// <c>SeparatorBorder</c> tests <c>c instanceof JXCollapsiblePane</c> and the port's pane is a plain panel.</item>
/// <item><c>setOpaque(true)</c>/<c>setBackground(Color.WHITE)</c> → <see cref="Control.BackColor"/> = white for the stack
/// and the content panes, as in Java.</item>
/// </list>
/// </remarks>
public class StackedBox : TableLayoutPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -8233461475245242991L;

    /// <summary>Client-property key of the collapsed state of a box's content pane (see the class remarks).</summary>
    private const string CollapsedKey = "StackedBox.collapsed";

    /// <summary>Title background colour (Java <c>titleBackgroundColor</c>).</summary>
    private Color m_titleBackgroundColor;

    /// <summary>Title foreground colour (Java <c>titleForegroundColor</c>).</summary>
    private Color m_titleForegroundColor;

    /// <summary>Separator colour (Java <c>separatorColor</c>).</summary>
    private Color m_separatorColor;

    /// <summary>The separator border shared by every box (Java <c>separatorBorder</c>).</summary>
    private readonly Border m_separatorBorder;

    /// <summary>Creates an empty stacked box (Java <c>StackedBox()</c>).</summary>
    public StackedBox()
    {
        //	Java: setLayout(new VerticalLayout()); setOpaque(true); setBackground(Color.WHITE).
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        RowCount = 0;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();

        m_separatorBorder = new SeparatorBorder(this);
        SetTitleForegroundColor(Color.Black);
        SetTitleBackgroundColor(Color.FromArgb(248, 248, 248));
        SetSeparatorColor(Color.FromArgb(214, 223, 247));
    }

    /// <summary>The separator colour (Java <c>getSeparatorColor</c>).</summary>
    /// <returns>the colour.</returns>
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

    /// <summary>
    /// Adds a new component to this <see cref="StackedBox"/> under a collapsible title (Java
    /// <c>addBox(String, Component)</c>).
    /// </summary>
    /// <param name="title">the title shown in the toggle link.</param>
    /// <param name="component">the component shown when expanded.</param>
    public void AddBox(string? title, Control component)
    {
        ArgumentNullException.ThrowIfNull(component);

        //	Java: final JXCollapsiblePane collapsible = new JXCollapsiblePane();
        //	      collapsible.getContentPane().setBackground(Color.WHITE); collapsible.add(component);
        var collapsible = new Panel
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground(),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
        };
        collapsible.Controls.Add(component);
        //	Java: collapsible.setBorder(new CompoundBorder(separatorBorder, collapsible.getBorder())). The ported pane
        //	is a plain Panel with no border of its own, so the inner border is null.
        ApplyBorder(collapsible, new CompoundBorder(m_separatorBorder, null));

        //	Java: JXHyperlink link = new JXHyperlink(toggleAction); link.setText(title); link.setFont(bold); ...
        var link = new LinkLabel
        {
            Text = title ?? string.Empty,
            AutoSize = true,
            TabStop = false,
            LinkBehavior = LinkBehavior.NeverUnderline,
            BackColor = GetTitleBackgroundColor(),
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
        };
        link.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        link.LinkColor = GetTitleForegroundColor();
        link.ActiveLinkColor = GetTitleForegroundColor();
        link.VisitedLinkColor = GetTitleForegroundColor();
        link.LinkClicked += (_, _) => SetCollapsed(collapsible, !IsCollapsed(collapsible));
        //	Java: link.setBorder(new CompoundBorder(separatorBorder, BorderFactory.createEmptyBorder(2, 4, 2, 4))).
        ApplyBorder(link, new CompoundBorder(m_separatorBorder, BorderFactory.CreateEmptyBorder(2, 4, 2, 4)));

        //	Java: add(link); add(collapsible) — VerticalLayout appends the two components in order.
        var row = RowStyles.Count;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        RowCount = RowStyles.Count;
        Controls.Add(link, 0, row);
        Controls.Add(collapsible, 0, row + 1);
        SetCollapsed(collapsible, false);
    }

    /// <summary>The preferred size of the scrollable viewport (Java
    /// <c>Scrollable.getPreferredScrollableViewportSize</c>).</summary>
    /// <returns>the preferred size.</returns>
    public Size GetPreferredScrollableViewportSize() => PreferredSize;

    /// <summary>The block increment (Java <c>Scrollable.getScrollableBlockIncrement</c>); 10, as in Java.</summary>
    /// <param name="visibleRect">the visible rectangle (unused, as in Java).</param>
    /// <param name="orientation">the orientation (unused, as in Java).</param>
    /// <param name="direction">the direction (unused, as in Java).</param>
    /// <returns>the increment.</returns>
    public int GetScrollableBlockIncrement(Rectangle visibleRect, int orientation, int direction) => 10;

    /// <summary>
    /// Whether the viewport height is tracked (Java <c>Scrollable.getScrollableTracksViewportHeight</c>): only while the
    /// parent — the ported viewport, <see cref="CScrollPane"/> — is taller than the preferred size.
    /// </summary>
    /// <returns>the flag.</returns>
    public bool GetScrollableTracksViewportHeight()
    {
        if (Parent is CScrollPane viewport)
        {
            return viewport.Height > PreferredSize.Height;
        }

        return false;
    }

    /// <summary>Whether the viewport width is tracked (Java <c>Scrollable.getScrollableTracksViewportWidth</c>).</summary>
    /// <returns><see langword="true"/>, as in Java.</returns>
    public bool GetScrollableTracksViewportWidth() => true;

    /// <summary>The unit increment (Java <c>Scrollable.getScrollableUnitIncrement</c>); 10, as in Java.</summary>
    /// <param name="visibleRect">the visible rectangle (unused, as in Java).</param>
    /// <param name="orientation">the orientation (unused, as in Java).</param>
    /// <param name="direction">the direction (unused, as in Java).</param>
    /// <returns>the increment.</returns>
    public int GetScrollableUnitIncrement(Rectangle visibleRect, int orientation, int direction) => 10;

    /// <summary>Whether a box's content pane is collapsed (the port's replacement for
    /// <c>JXCollapsiblePane.isCollapsed()</c>).</summary>
    /// <param name="collapsible">the content pane.</param>
    /// <returns>the flag.</returns>
    private static bool IsCollapsed(Control collapsible) => ClientProperties.Get(collapsible, CollapsedKey) is true;

    /// <summary>Collapses or expands a box's content pane.</summary>
    /// <param name="collapsible">the content pane.</param>
    /// <param name="collapsed">whether the content is collapsed.</param>
    private void SetCollapsed(Control collapsible, bool collapsed)
    {
        ClientProperties.Put(collapsible, CollapsedKey, collapsed);
        collapsible.Visible = !collapsed;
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
        private readonly StackedBox m_owner;

        /// <summary>Creates the border for a stacked box.</summary>
        /// <param name="owner">the box that supplies the separator colour.</param>
        public SeparatorBorder(StackedBox owner) => m_owner = owner;

        /// <summary>Whether the control is the first component of its parent (Java <c>isFirst</c>).</summary>
        /// <param name="c">the control.</param>
        /// <returns>the flag.</returns>
        private static bool IsFirst(Control c)
        {
            var parent = c.Parent;
            return parent is null || parent.Controls.Count == 0 || ReferenceEquals(parent.Controls[0], c);
        }

        /// <summary>The border insets (Java <c>getBorderInsets</c>): zero while the box is collapsed.</summary>
        /// <param name="c">the control.</param>
        /// <returns>the insets as padding.</returns>
        public override Padding GetBorderInsets(Control? c)
        {
            //	If the collapsible is collapsed, its border must not be painted and must take no space.
            if (c is not null && IsCollapsed(c))
            {
                return Padding.Empty;
            }

            var first = c is not null && IsFirst(c);
            return new Padding(0, first ? 4 : 1, 0, 1);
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
        public override void PaintBorder(Control c, Graphics g, int x, int y, int width, int height)
        {
            using var pen = new Pen(m_owner.GetSeparatorColor());
            if (IsFirst(c))
            {
                g.DrawLine(pen, x, y + 2, x + width, y + 2);
            }

            g.DrawLine(pen, x, y + height - 1, x + width, y + height - 1);
        }
    }
}
