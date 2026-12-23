using System.Drawing.Drawing2D;
using Compiere.Plaf;
using Compiere.Swing;

namespace Compiere.Plaf;

/// <summary>
/// Tabbed-pane UI: the Compiere tab geometry and tab painting — coloured tab backgrounds, the triangle/rectangle tab
/// borders and the content border that follows the selected tab's colour. Port of
/// <c>org.compiere.plaf.CompiereTabbedPaneUI</c> (the Java file is named <c>AdempiereTabbedPaneUI.java</c> inside it).
/// </summary>
/// <remarks>
/// <para>Java extends <c>MetalTabbedPaneUI</c> and overrides the tab painting (<c>update</c>, <c>paint</c>,
/// <c>paintTabBackground</c>, <c>paintContentBorder*</c>, the top/left/right tab borders, the tab-size calculations, the label
/// layout and the text painting) plus the layout manager that shifts a tab by its tab level. WinForms tab controls paint
/// themselves and the look-and-feel installs no delegates (see <see cref="CompiereLookAndFeel"/>), so the port keeps the class
/// as the tabbed pane's <b>rendering and behaviour helper</b>: the same geometry, the same colours, the same order of
/// painting. A caller runs it from the pane's <see cref="Control.Paint"/> handler — <c>ui.Update(e.Graphics, pane)</c> for
/// the Java <c>update</c>, or <c>ui.Paint(e.Graphics, pane)</c> when the pane's background is painted elsewhere.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalTabbedPaneUI</c>/<c>BasicTabbedPaneUI</c>/<c>ComponentUI</c> → no counterpart (no fake base type); the class
/// derives from nothing. Everything the Java class inherited from those two base classes and actually calls is reproduced
/// locally and marked below: the base <c>paint</c>/<c>paintTabArea</c>/<c>paintTab</c> chain, the bottom tab border, the
/// content-border top edge, the default tab-width/height/label/text paths, the run bookkeeping (<c>rects</c>,
/// <c>tabRuns</c>, <c>runCount</c>, <c>maxTabWidth</c>, <c>maxTabHeight</c>, <c>calcRect</c>, <c>textIconGap</c>), the
/// <c>TabbedPaneLayout.calculateTabRects</c> run-wrapping algorithm and the colour fields (the <c>TabbedPane.*</c> UI
/// defaults, with the theme as the fallback).</item>
/// <item><c>JTabbedPane</c> → <see cref="TabControl"/> (the ported <see cref="CTabbedPane"/> is one); <c>getTabPlacement</c> →
/// <see cref="GetTabPlacement"/> (the ported pane's value, otherwise <see cref="TabControl.Alignment"/>);
/// <c>getTabCount</c> → <see cref="TabControl.TabPages"/>; <c>getTitleAt</c> → the page's
/// <see cref="TabPage.Text"/>; <c>getComponentAt</c> → the page itself (the ported pane puts the tab's component on the
/// page); <c>getSelectedIndex</c> → <see cref="TabControl.SelectedIndex"/>; <c>getIconAt</c>/<c>getDisabledIconAt</c> → the
/// page's image in the pane's <see cref="TabControl.ImageList"/>.</item>
/// <item><c>JComponent</c>/<c>JPanel</c> → <see cref="Control"/>/<see cref="Panel"/>; <c>Insets</c> → <see cref="Padding"/> with
/// Java's (top, left, bottom, right) order mapped to WinForms' (left, top, right, bottom); <c>Dimension</c> →
/// <see cref="Size"/>; <c>Rectangle</c>/<c>Polygon</c>/<c>Shape</c> → <see cref="Rectangle"/> and <see cref="GraphicsPath"/>;
/// <c>GradientPaint</c> → <see cref="LinearGradientBrush"/>; <c>Graphics</c>/<c>Graphics2D</c> →
/// <see cref="Graphics"/>.</item>
/// <item><c>FontMetrics</c> → the private <see cref="GetAscent"/> helper plus <see cref="Font.Height"/>: Java's line height is
/// <c>Font.Height</c> and its ascent is the family's cell ascent scaled to that line height (the GDI+ equivalent of the
/// <c>FontMetrics</c> pair). <c>SwingUtilities.computeStringWidth</c>/<c>BasicGraphicsUtils.drawStringUnderlineCharAt</c> →
/// <see cref="TextRenderer"/> (measure, draw, and underline the mnemonic character).</item>
/// <item><c>putClientProperty</c>/<c>getClientProperty</c> → <see cref="ClientProperties"/>, with
/// <see cref="CompiereLookAndFeel.BACKGROUND"/> and <see cref="CompiereLookAndFeel.TABLEVEL"/> as the same keys Java used;
/// <c>CompierePanelUI.updateIt</c> is the ported static helper; <c>CompiereColor.paintRect</c> →
/// <see cref="CompiereColor.PaintRect"/>.</item>
/// <item><c>installDefaults</c>: Java sets the <c>TabbedPane.*</c> colours and <c>tabPane.setOpaque(false)</c>. The colours are
/// resolved here from <see cref="UIManager"/> with the theme as fallback; the opaque flag is expressed by
/// <see cref="TabPaneOpaque"/> (the port's field for Swing's opaque flag, whose installed value is Java's
/// <c>tabPane.setOpaque(false)</c>).</item>
/// <item><c>getTabInsets</c>/<c>getTabAreaInsets</c>: the <c>TabbedPane.*Insets</c> UI entries have no counterpart in the
/// ported <see cref="UIDefaults"/> (it has no <c>getInsets</c>), so the Basic defaults are kept as constants —
/// <c>Insets(0,4,1,4)</c> and <c>Insets(3,2,0,2)</c>. <c>rotateInsets</c> is reproduced.</item>
/// <item><c>getTextViewForTab</c> → <see langword="null"/>: Swing's HTML view support has no WinForms counterpart, so the
/// HTML branches of the Java methods take their plain-text path (which is what they did for every tab whose text is not
/// HTML).</item>
/// <item><c>createLayoutManager</c> returns the layout manager in Java; the port returns the nested
/// <see cref="TabbedPaneLayout"/>, which computes the same rectangles, and documents the Swing mapping. The Java
/// <c>installDefaults</c>'s <c>setOpaque(false)</c> and the painted highlight below the tab are the only statements that
/// have no WinForms target.</item>
/// <item><c>serialVersionUID</c>: the Java class has none, so there is nothing to keep.</item>
/// </list>
/// <para><b>Port note (paint order).</b> Java's <c>paint</c> has two branches: when the tab pane is <i>opaque</i> it fills the
/// tab-area background and calls <c>paintHighlightBelowTab()</c> <b>without</b> painting the tabs (the Java body does not call
/// <c>super.paint</c> in that branch — its own inherited painting then does not run); when it is not opaque it delegates to
/// <c>super.paint</c>. The port reproduces both branches exactly: the opaque branch is {@link PaintOpaqueBackground} and the
/// else branch is <see cref="PaintBase"/> (the Metal/Basic painting chain, reproduced locally).</para>
/// </remarks>
public class CompiereTabbedPaneUI
{
    /// <summary>The default tab insets, Java <c>Insets(0,4,1,4)</c> as (left, top, right, bottom).</summary>
    private static readonly Padding TabInsetsDefault = new(4, 0, 4, 1);

    /// <summary>The default tab-area insets, Java <c>Insets(3,2,0,2)</c> as (left, top, right, bottom).</summary>
    private static readonly Padding TabAreaInsetsDefault = new(2, 3, 2, 0);

    /// <summary>The gap between a tab's icon and its text (Java <c>TabbedPane.textIconGap</c> default).</summary>
    private const int TextIconGap = 4;

    /// <summary>Whether the tab areas are painted opaque (Java <c>TabbedPane.tabsOpaque</c> default).</summary>
    private const bool TabsOpaqueDefault = true;

    /// <summary>Whether the tab runs overlap the content border (Java <c>TabbedPane.tabsOverlapBorder</c> default).</summary>
    private const bool TabsOverlapBorderDefault = false;

    /** The tab pane being painted (Java <c>tabPane</c>). */
    private TabControl? m_tabPane;

    /** The tab rectangles, indexed by tab (Java <c>rects</c>). */
    private Rectangle[] m_rects = [];

    /** The first tab index of every run (Java <c>tabRuns</c>). */
    private int[] m_tabRuns = new int[10];

    /** The number of tab runs (Java <c>runCount</c>). */
    private int m_runCount;

    /** The run of the selected tab, or -1 (Java <c>selectedRun</c>). */
    private int m_selectedRun = -1;

    /** The widest tab of the current layout (Java <c>maxTabWidth</c>). */
    private int m_maxTabWidth;

    /** The highest tab of the current layout (Java <c>maxTabHeight</c>). */
    private int m_maxTabHeight;

    /** Scratch rectangle for <see cref="GetTabBounds(int, Rectangle)"/> (Java <c>calcRect</c>). */
    private Rectangle m_calcRect = Rectangle.Empty;

    /** Tab highlight colour (Java <c>highlight</c>, UI key <c>TabbedPane.light</c>). */
    private Color m_highlight;

    /** Tab shadow colour (Java <c>shadow</c>, UI key <c>TabbedPane.shadow</c>). */
    private Color m_shadow;

    /** Tab dark-shadow colour (Java <c>darkShadow</c>, UI key <c>TabbedPane.darkShadow</c>). */
    private Color m_darkShadow;

    /** Selected-tab highlight colour (Java <c>selectHighlight</c>, UI key <c>TabbedPane.selectHighlight</c>). */
    private Color m_selectHighlight;

    /** Selected-tab background colour (Java <c>selectColor</c>, UI key <c>TabbedPane.selected</c>). */
    private Color m_selectColor;

    /** Tab-area background (Java <c>tabAreaBackground</c>, UI key <c>TabbedPane.tabAreaBackground</c>). */
    private Color m_tabAreaBackground;

    /** Unselected-tab background (Java <c>unselectedBackground</c>, UI key <c>TabbedPane.unselectedBackground</c>). */
    private Color m_unselectedBackground;

    /** Focus indicator colour (Java <c>focus</c>, UI key <c>TabbedPane.focus</c>). */
    private Color m_focus;

    /** Whether the tab areas are painted opaque (Java <c>tabsOpaque</c>). */
    private bool m_tabsOpaque = TabsOpaqueDefault;

    /** Whether the tab runs overlap the content border (Java <c>tabsOverlapBorder</c>). */
    private bool m_tabsOverlapBorder = TabsOverlapBorderDefault;

    /**
     * Whether the tab pane is opaque (Swing's <c>tabPane.isOpaque()</c>). A WinForms control cannot be transparent, so the
     * Swing flag is carried here; its initial value is the one Java's <c>installDefaults</c> installs
     * (<c>tabPane.setOpaque(false)</c>), which is what makes <see cref="Paint"/> take the full painting branch.
     */
    private bool m_tabPaneOpaque;

    /** Whether the defaults have been resolved. */
    private bool m_defaultsInstalled;

    /// <summary>Creates the tabbed-pane UI (Java <c>createUI(JComponent)</c>): a new instance, as in Java.</summary>
    /// <param name="c">the component (unused, as in Java).</param>
    /// <returns>a new UI.</returns>
    public static CompiereTabbedPaneUI CreateUI(Control c) => new();

    /// <summary>
    /// Installs the UI on a tabbed pane (Java <c>installUI(JComponent)</c>): stores the pane, resolves the defaults and
    /// computes the tab rectangles. Java's <c>installUI</c> would also set the component's opaque flag and its UI, which a
    /// WinForms control owns itself.
    /// </summary>
    /// <param name="c">the tabbed pane.</param>
    public void InstallUI(Control c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (c is not TabControl tabPane)
        {
            throw new ArgumentException("A tabbed pane must be a TabControl.", nameof(c));
        }

        m_tabPane = tabPane;
        m_defaultsInstalled = false;
        InstallDefaults(tabPane);
        EnsureCurrentLayout();
    }

    /// <summary>
    /// Resolves the tab colours (Java <c>installDefaults</c>, whose live statements are the <c>TabbedPane.*</c> lookups; its
    /// <c>tabPane.setOpaque(false)</c> has no WinForms counterpart and is documented in the class remarks).
    /// </summary>
    /// <param name="tabPane">the tab pane.</param>
    protected virtual void InstallDefaults(TabControl tabPane)
    {
        ArgumentNullException.ThrowIfNull(tabPane);

        //	Java's super.installDefaults() installs the TabbedPane.background/foreground/font and then the colours below.
        var theme = CompiereLookAndFeel.GetCurrentTheme();
        if (tabPane.BackColor == Color.Transparent)
        {
            tabPane.BackColor = theme.GetControl();
        }

        m_highlight = UIManager.GetColor("TabbedPane.light") ?? theme.GetControlHighlight();
        m_shadow = UIManager.GetColor("TabbedPane.shadow") ?? theme.GetControlShadow();
        m_darkShadow = UIManager.GetColor("TabbedPane.darkShadow") ?? theme.GetControlDarkShadow();
        m_selectHighlight = UIManager.GetColor("TabbedPane.selectHighlight") ?? theme.GetPrimaryControl();
        m_selectColor = UIManager.GetColor("TabbedPane.selected") ?? theme.GetWhite();
        m_tabAreaBackground = UIManager.GetColor("TabbedPane.tabAreaBackground") ?? theme.GetControl();
        m_unselectedBackground = UIManager.GetColor("TabbedPane.unselectedBackground") ?? theme.GetControl();
        m_focus = UIManager.GetColor("TabbedPane.focus") ?? theme.GetBlack();
        m_tabsOpaque = UIManager.GetLookAndFeelDefaults().Get("TabbedPane.tabsOpaque") is bool opaque
            ? opaque
            : TabsOpaqueDefault;
        m_tabsOverlapBorder = UIManager.GetLookAndFeelDefaults().Get("TabbedPane.tabsOverlapBorder") is bool overlap
            ? overlap
            : TabsOverlapBorderDefault;

        //	Java: tabPane.setOpaque(false) — a WinForms control is always opaque, so Swing's flag is carried in the field and
        //	keeps the value Java installed, which makes Paint take the full painting branch (see the class remarks).
        m_tabPaneOpaque = false;
        m_defaultsInstalled = true;
    }

    /// <summary>
    /// Whether the tab pane is opaque (Swing's <c>tabPane.isOpaque()</c>, carried as a field because a WinForms control
    /// cannot be transparent). Java's <c>installDefaults</c> leaves it <see langword="false"/>, so <see cref="Paint"/> runs the
    /// full Metal/Basic painting chain; a caller that paints the pane's background itself may set it.
    /// </summary>
    public bool TabPaneOpaque
    {
        get => m_tabPaneOpaque;
        set => m_tabPaneOpaque = value;
    }

    /// <summary>
    /// Paints the tab pane the way Java's <c>update(Graphics, JComponent)</c> does: when the component is opaque its
    /// background is filled by <see cref="CompierePanelUI.UpdateIt"/>, then <see cref="Paint"/> runs.
    /// </summary>
    /// <param name="g">the graphics context, translated to the control origin (a paint event provides this).</param>
    /// <param name="c">the tab pane being painted.</param>
    public void Update(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        if (m_tabPaneOpaque)
        {
            CompierePanelUI.UpdateIt(g, c);
        }

        Paint(g, c);
    }

    /// <summary>
    /// Paints the tab pane (Java <c>paint(Graphics, JComponent)</c>): in the opaque branch the tab-area background is filled
    /// (per tab placement) and the highlight below the tab is painted; otherwise the inherited Metal/Basic painting runs —
    /// see the class remarks for the two branches.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="c">the tab pane being painted.</param>
    public void Paint(Graphics g, Control c)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        _ = EnsureTabPane(c);
        EnsureCurrentLayout();
        var tabPlacement = GetTabPlacement();
        var insets = GetInsets(c);
        var size = c.Size;

        if (m_tabPaneOpaque)
        {
            using var brush = new SolidBrush(c.BackColor);
            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                    g.FillRectangle(brush, insets.Left, insets.Top,
                        CalculateTabAreaWidth(tabPlacement, m_runCount, m_maxTabWidth),
                        size.Height - insets.Bottom - insets.Top);
                    break;
                case SwingConstants.BOTTOM:
                    var totalTabHeight = CalculateTabAreaHeight(tabPlacement, m_runCount, m_maxTabHeight);
                    g.FillRectangle(brush, insets.Left, size.Height - insets.Bottom - totalTabHeight,
                        size.Width - insets.Left - insets.Right,
                        totalTabHeight);
                    break;
                case SwingConstants.RIGHT:
                    var totalTabWidth = CalculateTabAreaWidth(tabPlacement, m_runCount, m_maxTabWidth);
                    g.FillRectangle(brush, size.Width - insets.Right - totalTabWidth,
                        insets.Top, totalTabWidth,
                        size.Height - insets.Top - insets.Bottom);
                    break;
                default:
                    g.FillRectangle(brush, insets.Left, insets.Top,
                        size.Width - insets.Right - insets.Left,
                        CalculateTabAreaHeight(tabPlacement, m_runCount, m_maxTabHeight));
                    PaintHighlightBelowTab();
                    break;
            }
        }
        else
        {
            //	Java: super.paint(g, c) — the Metal/Basic painting chain, reproduced by PaintBase.
            PaintBase(g, c, tabPlacement);
        }
    }

    /// <summary>
    /// Paints the inherited Metal/Basic painting chain (Java's <c>super.paint(g, c)</c> call in <c>paint</c>): the tab-area
    /// background, the tabs and the content border. Reproduced locally because the base UI classes are not ported.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="c">the tab pane being painted.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    protected virtual void PaintBase(Graphics g, Control c, int tabPlacement)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(c);

        //	MetalTabbedPaneUI.paint: the tab-area background when the pane is opaque.
        if (m_tabPaneOpaque)
        {
            using var brush = new SolidBrush(m_tabAreaBackground);
            var insets = GetInsets(c);
            var size = c.Size;
            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                    g.FillRectangle(brush, insets.Left, insets.Top,
                        CalculateTabAreaWidth(tabPlacement, m_runCount, m_maxTabWidth),
                        size.Height - insets.Bottom - insets.Top);
                    break;
                case SwingConstants.BOTTOM:
                    var totalTabHeight = CalculateTabAreaHeight(tabPlacement, m_runCount, m_maxTabHeight);
                    g.FillRectangle(brush, insets.Left, size.Height - insets.Bottom - totalTabHeight,
                        size.Width - insets.Left - insets.Right, totalTabHeight);
                    break;
                case SwingConstants.RIGHT:
                    var totalTabWidth = CalculateTabAreaWidth(tabPlacement, m_runCount, m_maxTabWidth);
                    g.FillRectangle(brush, size.Width - insets.Right - totalTabWidth,
                        insets.Top, totalTabWidth, size.Height - insets.Top - insets.Bottom);
                    break;
                default:
                    g.FillRectangle(brush, insets.Left, insets.Top,
                        size.Width - insets.Right - insets.Left,
                        CalculateTabAreaHeight(tabPlacement, m_runCount, m_maxTabHeight));
                    PaintHighlightBelowTab();
                    break;
            }
        }

        //	BasicTabbedPaneUI.paint: content border first when the tabs overlap it, the tab area, then the content border.
        EnsureCurrentLayout();
        var selectedIndex = GetSelectedIndex();
        if (m_tabsOverlapBorder)
        {
            PaintContentBorder(g, tabPlacement, selectedIndex);
        }

        PaintTabArea(g, tabPlacement, selectedIndex);
        if (!m_tabsOverlapBorder)
        {
            PaintContentBorder(g, tabPlacement, selectedIndex);
        }
    }

    /// <summary>
    /// Paints the highlight below the tab (Java <c>paintHighlightBelowTab</c>, empty in <c>MetalTabbedPaneUI</c>): a no-op, as
    /// in Java.
    /// </summary>
    protected virtual void PaintHighlightBelowTab()
    {
    }

    /// <summary>
    /// Paints the tabs of the tab area (Java <c>paintTabArea</c>): the runs are painted back to front, then the selected tab.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="selectedIndex">the selected tab index, or -1.</param>
    protected virtual void PaintTabArea(Graphics g, int tabPlacement, int selectedIndex)
    {
        ArgumentNullException.ThrowIfNull(g);

        EnsureCurrentLayout();
        var tabCount = GetTabCount();
        var iconRect = new Rectangle();
        var textRect = new Rectangle();
        var clipRect = Rectangle.Round(g.VisibleClipBounds);

        //	Paint the tab runs from back to front.
        for (var i = m_runCount - 1; i >= 0; i--)
        {
            var start = m_tabRuns[i];
            var next = m_tabRuns[i == m_runCount - 1 ? 0 : i + 1];
            var end = next != 0 ? next - 1 : tabCount - 1;
            for (var j = start; j <= end; j++)
            {
                if (j != selectedIndex && j < m_rects.Length && m_rects[j].IntersectsWith(clipRect))
                {
                    PaintTab(g, tabPlacement, m_rects, j, iconRect, textRect);
                }
            }
        }

        //	Paint the selected tab last: it may overlap the other tabs.
        if (selectedIndex >= 0 && selectedIndex < m_rects.Length
            && m_rects[selectedIndex].IntersectsWith(clipRect))
        {
            PaintTab(g, tabPlacement, m_rects, selectedIndex, iconRect, textRect);
        }
    }

    /// <summary>
    /// Paints one tab (Java <c>paintTab</c>): background, border, label layout, text, icon and focus indicator.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="rects">the tab rectangles.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="iconRect">the scratch icon rectangle.</param>
    /// <param name="textRect">the scratch text rectangle.</param>
    protected virtual void PaintTab(Graphics g, int tabPlacement, Rectangle[] rects, int tabIndex, Rectangle iconRect,
        Rectangle textRect)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(rects);

        var tabRect = rects[tabIndex];
        var selectedIndex = GetSelectedIndex();
        var isSelected = selectedIndex == tabIndex;

        if (m_tabsOpaque || m_tabPaneOpaque)
        {
            PaintTabBackground(g, tabPlacement, tabIndex, tabRect.X, tabRect.Y, tabRect.Width, tabRect.Height,
                isSelected);
        }

        PaintTabBorder(g, tabPlacement, tabIndex, tabRect.X, tabRect.Y, tabRect.Width, tabRect.Height, isSelected);

        var title = GetTitleAt(tabIndex);
        var font = TabFont;
        var icon = GetIconForTab(tabIndex);

        LayoutLabel(tabPlacement, font, tabIndex, title, icon, tabRect, ref iconRect, ref textRect, isSelected);
        PaintText(g, tabPlacement, font, tabIndex, title, textRect, isSelected);
        PaintIcon(g, tabPlacement, tabIndex, icon, iconRect, isSelected);
        PaintFocusIndicator(g, tabPlacement, rects, tabIndex, iconRect, textRect, isSelected);
    }

    /// <summary>
    /// Paints one tab into the given control-relative bounds: the port-only entry for WinForms' owner-draw
    /// <see cref="TabControl.DrawItem"/> (Java always painted the whole tab area from its own rectangle array).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="bounds">the tab rectangle returned by <see cref="TabControl.GetTabRect(int)"/>.</param>
    public void PaintTabItem(Graphics g, int tabIndex, Rectangle bounds)
    {
        ArgumentNullException.ThrowIfNull(g);
        if (m_tabPane is null || tabIndex < 0 || tabIndex >= GetTabCount())
        {
            return;
        }

        //	The neighbouring rectangles stay empty: paintTab only reads the painted index (paintFocusIndicator skips a
        //	missing previous/next tab), so the Java geometry is preserved without recomputing the run layout.
        var rects = new Rectangle[GetTabCount()];
        for (var index = 0; index < rects.Length; index++)
        {
            rects[index] = index == tabIndex ? bounds : Rectangle.Empty;
        }

        PaintTab(g, GetTabPlacement(), rects, tabIndex, Rectangle.Empty, Rectangle.Empty);
    }

    /// <summary>
    /// Paints the actual tab background (Java <c>paintTabBackground</c>): the tab component's <see cref="CompiereColor"/>
    /// background when it has one (painted as two rectangles of the tab's triangle/rectangle shape), otherwise the same
    /// shapes in the plain fill colour; then the lighter upper and darker lower gradient halves, unless the tab is selected
    /// and the placement is one of the sides.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintTabBackground(Graphics g, int tabPlacement, int tabIndex, int x, int y, int w, int h,
        bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);

        var g2D = g;

        //	Get the background colour of the tab.
        var comp = GetComponentAt(tabIndex);
        var tabBackground = comp?.BackColor ?? TabBackground;

        CompiereColor? bg = CompiereColor.GetDefaultBackground();
        if (comp is Panel panel)
        {
            try
            {
                bg = ClientProperties.Get<CompiereColor>(panel, CompiereLookAndFeel.BACKGROUND);
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("CompiereTabbedPaneUI - ClientProperty: " + exception.Message);
            }
        }

        if (bg is null)	//	No background.
        {
            using var brush = new SolidBrush(tabBackground);
            if (CompiereUtils.IsLeftToRight(m_tabPane!))
            {
                switch (tabPlacement)
                {
                    case SwingConstants.LEFT:
                        g2D.FillRectangle(brush, x + 5, y + 1, w - 5, h - 1);
                        g2D.FillRectangle(brush, x + 2, y + 4, 3, h - 4);
                        break;
                    case SwingConstants.BOTTOM:
                        g2D.FillRectangle(brush, x + 2, y, w - 2, h - 4);
                        g2D.FillRectangle(brush, x + 5, y + (h - 1) - 3, w - 5, 3);
                        break;
                    case SwingConstants.RIGHT:
                        g2D.FillRectangle(brush, x + 1, y + 1, w - 5, h - 1);
                        g2D.FillRectangle(brush, x + (w - 1) - 3, y + 5, 3, h - 5);
                        break;
                    default:
                        g2D.FillRectangle(brush, x + 4, y + 2, (w - 1) - 3, (h - 1) - 1);
                        g2D.FillRectangle(brush, x + 2, y + 5, 2, h - 5);
                        break;
                }
            }
            else
            {
                switch (tabPlacement)
                {
                    case SwingConstants.LEFT:
                        g2D.FillRectangle(brush, x + 5, y + 1, w - 5, h - 1);
                        g2D.FillRectangle(brush, x + 2, y + 4, 3, h - 4);
                        break;
                    case SwingConstants.BOTTOM:
                        g2D.FillRectangle(brush, x, y, w - 5, h - 1);
                        g2D.FillRectangle(brush, x + (w - 1) - 4, y, 4, h - 5);
                        g2D.FillRectangle(brush, x + (w - 1) - 4, y + (h - 1) - 4, 2, 2);
                        break;
                    case SwingConstants.RIGHT:
                        g2D.FillRectangle(brush, x + 1, y + 1, w - 5, h - 1);
                        g2D.FillRectangle(brush, x + (w - 1) - 3, y + 5, 3, h - 5);
                        break;
                    default:
                        g2D.FillRectangle(brush, x, y + 2, (w - 1) - 3, (h - 1) - 1);
                        g2D.FillRectangle(brush, x + (w - 1) - 3, y + 4, 3, h - 4);
                        break;
                }
            }
        }
        else	//	We have a background.
        {
            if (CompiereUtils.IsLeftToRight(m_tabPane!))
            {
                switch (tabPlacement)
                {
                    case SwingConstants.LEFT:
                        bg.PaintRect(g2D, m_tabPane!, x + 5, y + 1, w - 5, h - 1);
                        bg.PaintRect(g2D, m_tabPane!, x + 2, y + 4, 3, h - 4);
                        break;
                    case SwingConstants.BOTTOM:
                        bg.PaintRect(g2D, m_tabPane!, x + 2, y, w - 2, h - 4);
                        bg.PaintRect(g2D, m_tabPane!, x + 5, y + (h - 1) - 3, w - 5, 3);
                        break;
                    case SwingConstants.RIGHT:
                        bg.PaintRect(g2D, m_tabPane!, x, y + 2, w - 4, h - 2);	//	changed
                        bg.PaintRect(g2D, m_tabPane!, x + (w - 1) - 3, y + 5, 3, h - 5);
                        break;
                    default:
                        bg.PaintRect(g2D, m_tabPane!, x + 4, y + 2, (w - 1) - 3, (h - 1) - 1);
                        bg.PaintRect(g2D, m_tabPane!, x + 2, y + 5, 2, h - 5);
                        break;
                }
            }
            else
            {
                switch (tabPlacement)
                {
                    case SwingConstants.LEFT:
                        bg.PaintRect(g2D, m_tabPane!, x + 5, y + 1, w - 5, h - 1);
                        bg.PaintRect(g2D, m_tabPane!, x + 2, y + 4, 3, h - 4);
                        break;
                    case SwingConstants.BOTTOM:
                        bg.PaintRect(g2D, m_tabPane!, x, y, w - 5, h - 1);
                        bg.PaintRect(g2D, m_tabPane!, x + (w - 1) - 4, y, 4, h - 5);
                        bg.PaintRect(g2D, m_tabPane!, x + (w - 1) - 4, y + (h - 1) - 4, 2, 2);
                        break;
                    case SwingConstants.RIGHT:
                        bg.PaintRect(g2D, m_tabPane!, x + 1, y + 1, w - 5, h - 1);
                        bg.PaintRect(g2D, m_tabPane!, x + (w - 1) - 3, y + 5, 3, h - 5);
                        break;
                    default:
                        bg.PaintRect(g2D, m_tabPane!, x, y + 2, (w - 1) - 3, (h - 1) - 1);
                        bg.PaintRect(g2D, m_tabPane!, x + (w - 1) - 3, y + 4, 3, h - 4);
                        break;
                }
            }
        }

        //	Upper part — not when selected and R/L/B.
        if (!(isSelected && (tabPlacement == SwingConstants.RIGHT || tabPlacement == SwingConstants.LEFT
                             || tabPlacement == SwingConstants.BOTTOM)))
        {
            PointF[] top =
            [
                new(x + 6, y), new(x + w, y), new(x + w, y + h / 2f), new(x, y + h / 2f), new(x, y + 6),
            ];
            if (tabPlacement is not (SwingConstants.TOP or SwingConstants.LEFT))
            {
                if (tabPlacement == SwingConstants.RIGHT)
                {
                    top =
                    [
                        new(x, y), new(x + w - 6, y), new(x + w, y + 6), new(x + w, y + h / 2f),
                        new(x, y + h / 2f),
                    ];
                }
                else
                {
                    top = [new(x, y), new(x + w, y), new(x + w, y + h / 2f), new(x, y + h / 2f)];
                }
            }

            using (var path = Polygon(top))
            {
                //	Lighter.
                using var paint = new LinearGradientBrush(new Point(x, y), new Point(x, y + Math.Max(1, h / 2)),
                    CompiereUtils.COL_1TOP, CompiereUtils.COL_1END);
                g2D.FillPath(paint, path);
            }
        }

        //	Lower part — not when selected and T/R/L.
        if (!(isSelected && (tabPlacement == SwingConstants.TOP || tabPlacement == SwingConstants.RIGHT
                             || tabPlacement == SwingConstants.LEFT)))
        {
            PointF[] end =
            [
                new(x, y + h / 2f), new(x + w, y + h / 2f), new(x + w, y + h), new(x, y + h),
            ];
            if (tabPlacement == SwingConstants.BOTTOM)
            {
                end =
                [
                    new(x, y + h / 2f), new(x + w, y + h / 2f), new(x + w, y + h), new(x + 6, y + h),
                    new(x, y + h - 6),
                ];
            }

            using (var path = Polygon(end))
            {
                //	Darker.
                using var paint = new LinearGradientBrush(new Point(x, y + Math.Max(0, h / 2)),
                    new Point(x, y + Math.Max(1, h)), CompiereUtils.COL_2TOP, CompiereUtils.COL_2END);
                g2D.FillPath(paint, path);
            }
        }
    }

    /// <summary>
    /// Paints the content border (Java <c>paintContentBorder</c>): the region behind the content area is filled with the
    /// selected tab's <see cref="CompiereColor"/> (created and stored on the tab component when absent), or the component's
    /// flat background for a component that is not a <see cref="CompiereColor"/> host; then the four edges are drawn.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="selectedIndex">the selected tab index, or -1.</param>
    protected virtual void PaintContentBorder(Graphics g, int tabPlacement, int selectedIndex)
    {
        ArgumentNullException.ThrowIfNull(g);

        var tabPane = m_tabPane!;
        var width = tabPane.Width;
        var height = tabPane.Height;
        var insets = GetInsets(tabPane);

        var x = insets.Left;
        var y = insets.Top;
        var w = width - insets.Right - insets.Left;
        var h = height - insets.Top - insets.Bottom;

        switch (tabPlacement)
        {
            case SwingConstants.LEFT:
                x += CalculateTabAreaWidth(tabPlacement, m_runCount, m_maxTabWidth);
                w -= x - insets.Left;
                break;
            case SwingConstants.RIGHT:
                w -= CalculateTabAreaWidth(tabPlacement, m_runCount, m_maxTabWidth);
                break;
            case SwingConstants.BOTTOM:
                h -= CalculateTabAreaHeight(tabPlacement, m_runCount, m_maxTabHeight);
                break;
            default:
                y += CalculateTabAreaHeight(tabPlacement, m_runCount, m_maxTabHeight);
                h -= y - insets.Top;
                break;
        }

        //	Fill the region behind the content area — basically a border.
        var comp = selectedIndex != -1 ? GetComponentAt(selectedIndex) : null;
        if (comp is not null)
        {
            CompiereColor? bg = null;
            try
            {
                bg = ClientProperties.Get<CompiereColor>(comp, CompiereLookAndFeel.BACKGROUND);
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("CompiereTabbedPaneUI - ClientProperty: " + exception.Message);
            }

            if (bg is null)
            {
                bg = new CompiereColor(comp.BackColor);
                ClientProperties.Put(comp, CompiereLookAndFeel.BACKGROUND, bg);
            }

            bg.PaintRect(g, comp, x, y, w, h);
        }
        //	Java's else branch paints a non-JComponent flat; every WinForms control is the component equivalent, so the
        //	CompiereColor path above covers it.

        PaintContentBorderTopEdge(g, tabPlacement, selectedIndex, x, y, w, h);
        PaintContentBorderLeftEdge(g, tabPlacement, selectedIndex, x, y, w, h);
        PaintContentBorderBottomEdge(g, tabPlacement, selectedIndex, x, y, w, h);
        PaintContentBorderRightEdge(g, tabPlacement, selectedIndex, x, y, w, h);
    }

    /// <summary>
    /// Paints the top content-border edge (the inherited Metal implementation, reproduced locally because the base class is not
    /// ported; the Java class overrides only the left, bottom and right edges).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="selectedIndex">the selected tab index.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    protected virtual void PaintContentBorderTopEdge(Graphics g, int tabPlacement, int selectedIndex, int x, int y,
        int w, int h)
    {
        ArgumentNullException.ThrowIfNull(g);

        var leftToRight = CompiereUtils.IsLeftToRight(m_tabPane!);
        var right = x + w - 1;
        Rectangle? selRect = selectedIndex < 0 ? null : GetTabBounds(selectedIndex, m_calcRect);
        using var pen = new Pen(m_selectHighlight);

        //	Draw an unbroken line if the tabs are not on TOP, the selected tab is not in the run adjacent to the content, or
        //	the selected tab is not visible.
        if (tabPlacement != SwingConstants.TOP || selectedIndex < 0 || selRect is null
            || selRect.Value.Y + selRect.Value.Height + 1 < y
            || selRect.Value.X < x || selRect.Value.X > x + w)
        {
            g.DrawLine(pen, x, y, x + w - 2, y);
            return;
        }

        //	Break the line to show the visual connection to the selected tab.
        var lastInRun = IsLastInRun(selectedIndex);
        var rect = selRect.Value;
        if (leftToRight || lastInRun)
        {
            g.DrawLine(pen, x, y, rect.X + 1, y);
        }
        else
        {
            g.DrawLine(pen, x, y, rect.X, y);
        }

        if (rect.X + rect.Width < right - 1)
        {
            if (leftToRight && !lastInRun)
            {
                g.DrawLine(pen, rect.X + rect.Width, y, right - 1, y);
            }
            else
            {
                g.DrawLine(pen, rect.X + rect.Width - 1, y, right - 1, y);
            }
        }
        else
        {
            using var shadowPen = new Pen(m_shadow);
            g.DrawLine(shadowPen, x + w - 2, y, x + w - 2, y);
        }
    }

    /// <summary>
    /// Paints the left content-border edge (Java <c>paintContentBorderLeftEdge</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="selectedIndex">the selected tab index.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width (unused, as in Java's body).</param>
    /// <param name="h">the height.</param>
    protected virtual void PaintContentBorderLeftEdge(Graphics g, int tabPlacement, int selectedIndex, int x, int y,
        int w, int h)
    {
        ArgumentNullException.ThrowIfNull(g);

        _ = w;
        Rectangle? selRect = selectedIndex < 0 ? null : GetTabBounds(selectedIndex, m_calcRect);
        using var pen = new Pen(m_selectHighlight);

        //	Draw an unbroken line if the tabs are not on LEFT, the selected tab is not in the run adjacent to the content, or
        //	the selected tab is not visible.
        if (tabPlacement != SwingConstants.LEFT || selectedIndex < 0 || selRect is null
            || selRect.Value.X + selRect.Value.Width + 1 < x
            || selRect.Value.Y < y || selRect.Value.Y > y + h)
        {
            g.DrawLine(pen, x, y, x, y + h - 2);
            return;
        }

        //	Break the line to show the visual connection to the selected tab.
        var rect = selRect.Value;
        g.DrawLine(pen, x, y, x, rect.Y + 1);
        if (rect.Y + rect.Height < y + h - 2)
        {
            g.DrawLine(pen, x, rect.Y + rect.Height + 1, x, y + h - 2);	//	bug
        }
    }

    /// <summary>
    /// Paints the bottom content-border edge (Java <c>paintContentBorderBottomEdge</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="selectedIndex">the selected tab index.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    protected virtual void PaintContentBorderBottomEdge(Graphics g, int tabPlacement, int selectedIndex, int x, int y,
        int w, int h)
    {
        ArgumentNullException.ThrowIfNull(g);

        var leftToRight = CompiereUtils.IsLeftToRight(m_tabPane!);
        var bottom = y + h - 1;
        var right = x + w - 1;
        Rectangle? selRect = selectedIndex < 0 ? null : GetTabBounds(selectedIndex, m_calcRect);

        //	Draw an unbroken line if the tabs are not on BOTTOM, the selected tab is not in the run adjacent to the content,
        //	or the selected tab is not visible.
        if (tabPlacement != SwingConstants.BOTTOM || selectedIndex < 0 || selRect is null
            || selRect.Value.X < x || selRect.Value.X > x + w)
        {
            using var darkPen = new Pen(m_darkShadow);
            g.DrawLine(darkPen, x, y + h - 1, x + w - 1, y + h - 1);
            return;
        }

        //	Break the line to show the visual connection to the selected tab.
        var lastInRun = IsLastInRun(selectedIndex);
        var rect = selRect.Value;
        using (var darkPen = new Pen(m_darkShadow))
        {
            if (leftToRight || lastInRun)
            {
                g.DrawLine(darkPen, x, bottom, rect.X, bottom);
            }
            else
            {
                g.DrawLine(darkPen, x, bottom, rect.X - 1, bottom);
            }

            if (rect.X + rect.Width < x + w - 2)
            {
                if (leftToRight && !lastInRun)
                {
                    g.DrawLine(darkPen, rect.X + rect.Width, bottom, right, bottom);
                }
                else
                {
                    g.DrawLine(darkPen, rect.X + rect.Width - 1, bottom, right, bottom);
                }
            }
        }
    }

    /// <summary>
    /// Paints the right content-border edge (Java <c>paintContentBorderRightEdge</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="selectedIndex">the selected tab index.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    protected virtual void PaintContentBorderRightEdge(Graphics g, int tabPlacement, int selectedIndex, int x, int y,
        int w, int h)
    {
        ArgumentNullException.ThrowIfNull(g);

        Rectangle? selRect = selectedIndex < 0 ? null : GetTabBounds(selectedIndex, m_calcRect);
        using var pen = new Pen(m_darkShadow);

        //	Draw an unbroken line if the tabs are not on RIGHT, the selected tab is not in the run adjacent to the content,
        //	or the selected tab is not visible.
        if (tabPlacement != SwingConstants.RIGHT || selectedIndex < 0 || selRect is null
            || selRect.Value.Y < y || selRect.Value.Y > y + h)
        {
            g.DrawLine(pen, x + w - 1, y, x + w - 1, y + h - 1);
            return;
        }

        //	Break the line to show the visual connection to the selected tab.
        var rect = selRect.Value;
        g.DrawLine(pen, x + w - 1, y, x + w - 1, rect.Y);
        if (rect.Y + rect.Height < y + h - 2)
        {
            g.DrawLine(pen, x + w - 1, rect.Y + rect.Height, x + w - 1, y + h - 2);
        }
    }

    /// <summary>
    /// Paints a tab border (the inherited Metal dispatch: the left/bottom/right/top border by tab placement).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintTabBorder(Graphics g, int tabPlacement, int tabIndex, int x, int y, int w, int h,
        bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);

        var bottom = y + (h - 1);
        var right = x + (w - 1);
        switch (tabPlacement)
        {
            case SwingConstants.LEFT:
                PaintLeftTabBorder(tabIndex, g, x, y, w, h, bottom, right, isSelected);
                break;
            case SwingConstants.BOTTOM:
                PaintBottomTabBorder(tabIndex, g, x, y, w, h, bottom, right, isSelected);
                break;
            case SwingConstants.RIGHT:
                PaintRightTabBorder(tabIndex, g, x, y, w, h, bottom, right, isSelected);
                break;
            default:
                PaintTopTabBorder(tabIndex, g, x, y, w, h, bottom, right, isSelected);
                break;
        }
    }

    /// <summary>
    /// Paints the top tab border (Java <c>paintTopTabBorder</c>): the gap (never filled, because
    /// <see cref="ShouldFillGap"/> returns <see langword="false"/>), the dark border with the slant, the top, the right and the
    /// left lines, the extra bottom line of an unselected tab, and the highlight with the gap highlight of the first tab in a
    /// run.
    /// </summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="g">the graphics context.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    /// <param name="btm">the bottom position (unused, as in Java's body).</param>
    /// <param name="rght">the right position (unused, as in Java's body).</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintTopTabBorder(int tabIndex, Graphics g, int x, int y, int w, int h, int btm, int rght,
        bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);

        _ = btm;
        _ = rght;
        var currentRun = GetRunForTab(GetTabCount(), tabIndex);
        var lastIndex = LastTabInRun(GetTabCount(), currentRun);
        var firstIndex = m_tabRuns[currentRun];
        var leftToRight = CompiereUtils.IsLeftToRight(m_tabPane!);
        var bottom = h - 1;
        var right = w - 1;

        //	Paint the gap.
        if (ShouldFillGap(currentRun, tabIndex, x, y))
        {
            g.TranslateTransform(x, y);
            if (leftToRight)
            {
                using var gapBrush = new SolidBrush(GetColorForGap(currentRun, x, y + 1));
                g.FillRectangle(gapBrush, 1, 0, 5, 3);
                g.FillRectangle(gapBrush, 1, 3, 2, 2);
            }
            else
            {
                using var gapBrush = new SolidBrush(GetColorForGap(currentRun, x + w - 1, y + 1));
                g.FillRectangle(gapBrush, right - 5, 0, 5, 3);
                g.FillRectangle(gapBrush, right - 2, 3, 2, 2);
            }

            g.TranslateTransform(-x, -y);
        }

        g.TranslateTransform(x, y);

        //	Paint the border.
        using (var darkPen = new Pen(m_darkShadow))
        {
            if (leftToRight)
            {
                //	Paint the slant.
                g.DrawLine(darkPen, 1, 5, 6, 0);
                //	Paint the top.
                g.DrawLine(darkPen, 6, 0, right, 0);
                //	Paint the right.
                if (tabIndex == lastIndex)	//	Last tab in run.
                {
                    g.DrawLine(darkPen, right, 1, right, bottom);
                }

                //	Paint the left.
                if (tabIndex != m_tabRuns[m_runCount - 1])	//	Not the first tab in the last run.
                {
                    g.DrawLine(darkPen, 0, 0, 0, bottom);
                }
                else	//	The first tab in the last run.
                {
                    g.DrawLine(darkPen, 0, 6, 0, bottom);
                }
            }
            else
            {
                //	Paint the slant.
                g.DrawLine(darkPen, right - 1, 5, right - 6, 0);
                //	Paint the top.
                g.DrawLine(darkPen, right - 6, 0, 0, 0);
                //	Paint the right.
                if (tabIndex != m_tabRuns[m_runCount - 1])	//	Not the first tab in the last run.
                {
                    g.DrawLine(darkPen, right, 0, right, bottom);
                }
                else	//	The first tab in the last run.
                {
                    g.DrawLine(darkPen, right, 6, right, bottom);
                }

                //	Paint the left.
                if (tabIndex == lastIndex)	//	Last tab in run.
                {
                    g.DrawLine(darkPen, 0, 1, 0, bottom);
                }
            }

            //	Paint the bottom of an unselected tab.
            if (!isSelected)
            {
                g.DrawLine(darkPen, 0, bottom, right, bottom);	//	added
            }
        }

        //	Paint the highlight.
        using (var highlightPen = new Pen(isSelected ? m_selectHighlight : m_highlight))
        {
            if (leftToRight)
            {
                //	Paint the slant.
                g.DrawLine(highlightPen, 1, 6, 6, 1);
                //	Paint the top.
                if (tabIndex == lastIndex)
                {
                    g.DrawLine(highlightPen, 6, 1, right - 1, 1);
                }
                else
                {
                    g.DrawLine(highlightPen, 6, 1, right, 1);	//	bug !!
                }

                //	Paint the left.
                g.DrawLine(highlightPen, 1, 6, 1, bottom);

                //	Paint the highlight in the gap on the tab behind this one, on the left end (where they all line up).
                if (tabIndex == firstIndex && tabIndex != m_tabRuns[m_runCount - 1])
                {
                    //	First tab in run but not first tab in last run.
                    if (GetSelectedIndex() == m_tabRuns[currentRun + 1])
                    {
                        //	Tab in front of the selected tab.
                        using var selectedPen = new Pen(m_selectHighlight);
                        g.DrawLine(selectedPen, 1, 0, 1, 4);
                    }
                    else
                    {
                        //	Tab in front of a normal tab.
                        g.DrawLine(highlightPen, 1, 0, 1, 4);
                    }
                }
            }
            else
            {
                //	Paint the slant.
                g.DrawLine(highlightPen, right - 1, 6, right - 6, 1);
                //	Paint the top.
                g.DrawLine(highlightPen, right - 6, 1, 1, 1);

                //	Paint the left.
                if (tabIndex == lastIndex)	//	Last tab in run.
                {
                    g.DrawLine(highlightPen, 1, 1, 1, bottom);
                }
                else
                {
                    g.DrawLine(highlightPen, 0, 1, 0, bottom);
                }
            }
        }

        g.TranslateTransform(-x, -y);
    }

    /// <summary>
    /// Paints the left tab border (Java <c>paintLeftTabBorder</c>): the highlight first, then the dark border; it does not fill
    /// the triangle.
    /// </summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="g">the graphics context.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    /// <param name="btm">the bottom position (unused, as in Java's body).</param>
    /// <param name="rght">the right position (unused, as in Java's body).</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintLeftTabBorder(int tabIndex, Graphics g, int x, int y, int w, int h, int btm, int rght,
        bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);

        _ = btm;
        _ = rght;
        g.TranslateTransform(x, y);

        var bottom = h - 1;
        var right = w - 1;

        //	Paint the highlight.
        using (var highlightPen = new Pen(isSelected ? m_selectHighlight : m_highlight))
        {
            //	Paint the slant.
            g.DrawLine(highlightPen, 1, 6, 6, 1);
            //	Paint the top.
            g.DrawLine(highlightPen, 6, 1, right, 1);
            //	Paint the left.
            g.DrawLine(highlightPen, 1, 6, 1, bottom);
            //	Paint the right.
            if (!isSelected)
            {
                g.DrawLine(highlightPen, right - 1, 0, right - 1, bottom);
            }
        }

        //	Paint the border.
        using (var darkPen = new Pen(m_darkShadow))
        {
            //	Paint the slant.
            g.DrawLine(darkPen, 1, 5, 6, 0);
            //	Paint the top.
            g.DrawLine(darkPen, 6, 0, right, 0);
            //	Paint the left.
            g.DrawLine(darkPen, 0, 6, 0, bottom);
            //	Paint the bottom.
            g.DrawLine(darkPen, 0, bottom, right, bottom);
            //	Paint the right.
            if (!isSelected)
            {
                g.DrawLine(darkPen, right, 0, right, bottom);
            }
        }

        g.TranslateTransform(-x, -y);
    }

    /// <summary>
    /// Paints the right tab border (Java <c>paintRightTabBorder</c>): the highlight first, then the dark border; it does not
    /// fill the triangle.
    /// </summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="g">the graphics context.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    /// <param name="btm">the bottom position (unused, as in Java's body).</param>
    /// <param name="rght">the right position (unused, as in Java's body).</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintRightTabBorder(int tabIndex, Graphics g, int x, int y, int w, int h, int btm, int rght,
        bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);

        _ = btm;
        _ = rght;
        g.TranslateTransform(x, y);

        var bottom = h - 1;
        var right = w - 1;

        //	Paint the highlight.
        using (var highlightPen = new Pen(isSelected ? m_selectHighlight : m_highlight))
        {
            //	Paint the slant.
            g.DrawLine(highlightPen, right - 6, 1, right - 1, 6);
            //	Paint the top.
            g.DrawLine(highlightPen, 0, 1, right - 6, 1);
            //	Paint the right.
            g.DrawLine(highlightPen, right - 1, 6, right - 1, bottom - 1);
            //	Paint the left.
            if (!isSelected)
            {
                g.DrawLine(highlightPen, 0, 1, 0, bottom - 1);
            }
        }

        //	Paint the border.
        using (var darkPen = new Pen(m_darkShadow))
        {
            //	Paint the slant.
            g.DrawLine(darkPen, right - 6, 0, right, 6);
            //	Paint the top.
            g.DrawLine(darkPen, 0, 0, right - 6, 0);
            //	Paint the right.
            g.DrawLine(darkPen, right, 6, right, bottom);
            //	Paint the bottom.
            g.DrawLine(darkPen, 0, bottom, right, bottom);
        }

        g.TranslateTransform(-x, -y);
    }

    /// <summary>
    /// Paints the bottom tab border (the inherited Metal implementation, reproduced locally because the base class is not
    /// ported).
    /// </summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="g">the graphics context.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    /// <param name="btm">the bottom position (unused, as in Java's body).</param>
    /// <param name="rght">the right position (unused, as in Java's body).</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintBottomTabBorder(int tabIndex, Graphics g, int x, int y, int w, int h, int btm, int rght,
        bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);

        _ = btm;
        _ = rght;
        var tabCount = GetTabCount();
        var currentRun = GetRunForTab(tabCount, tabIndex);
        var lastIndex = LastTabInRun(tabCount, currentRun);
        var firstIndex = m_tabRuns[currentRun];
        var leftToRight = CompiereUtils.IsLeftToRight(m_tabPane!);

        var bottom = h - 1;
        var right = w - 1;

        //	Paint the gap.
        if (ShouldFillGap(currentRun, tabIndex, x, y))
        {
            g.TranslateTransform(x, y);
            if (leftToRight)
            {
                using var gapBrush = new SolidBrush(GetColorForGap(currentRun, x, y));
                g.FillRectangle(gapBrush, 1, bottom - 4, 3, 5);
                g.FillRectangle(gapBrush, 4, bottom - 1, 2, 2);
            }
            else
            {
                using var gapBrush = new SolidBrush(GetColorForGap(currentRun, x + w - 1, y));
                g.FillRectangle(gapBrush, right - 3, bottom - 3, 3, 4);
                g.FillRectangle(gapBrush, right - 5, bottom - 1, 2, 2);
                using var gapPen = new Pen(gapBrush);
                g.DrawLine(gapPen, right - 1, bottom - 4, right - 1, bottom - 4);
            }

            g.TranslateTransform(-x, -y);
        }

        g.TranslateTransform(x, y);

        //	Paint the border.
        using (var darkPen = new Pen(m_darkShadow))
        {
            if (leftToRight)
            {
                //	Paint the slant.
                g.DrawLine(darkPen, 1, bottom - 5, 6, bottom);
                //	Paint the bottom.
                g.DrawLine(darkPen, 6, bottom, right, bottom);
                //	Paint the right.
                if (tabIndex == lastIndex)
                {
                    g.DrawLine(darkPen, right, 0, right, bottom);
                }

                //	Paint the left.
                if (tabIndex != m_tabRuns[m_runCount - 1])
                {
                    g.DrawLine(darkPen, 0, 0, 0, bottom);
                }
                else
                {
                    g.DrawLine(darkPen, 0, 0, 0, bottom - 6);
                }
            }
            else
            {
                //	Paint the slant.
                g.DrawLine(darkPen, right - 1, bottom - 5, right - 6, bottom);
                //	Paint the bottom.
                g.DrawLine(darkPen, right - 6, bottom, 0, bottom);
                //	Paint the left.
                if (tabIndex == lastIndex)
                {
                    //	Last tab in run.
                    g.DrawLine(darkPen, 0, 0, 0, bottom);
                }

                //	Paint the right.
                if (tabIndex != m_tabRuns[m_runCount - 1])
                {
                    //	Not the first tab in the last run.
                    g.DrawLine(darkPen, right, 0, right, bottom);
                }
                else
                {
                    //	The first tab in the last run.
                    g.DrawLine(darkPen, right, 0, right, bottom - 6);
                }
            }
        }

        //	Paint the highlight.
        using (var highlightPen = new Pen(isSelected ? m_selectHighlight : m_highlight))
        {
            if (leftToRight)
            {
                //	Paint the slant.
                g.DrawLine(highlightPen, 1, bottom - 6, 6, bottom - 1);
                //	Paint the left.
                g.DrawLine(highlightPen, 1, 0, 1, bottom - 6);

                //	Paint the highlight in the gap on the tab behind this one, on the left end (where they all line up).
                if (tabIndex == firstIndex && tabIndex != m_tabRuns[m_runCount - 1])
                {
                    //	First tab in run but not first tab in last run.
                    if (GetSelectedIndex() == m_tabRuns[currentRun + 1])
                    {
                        //	Tab in front of the selected tab.
                        using var selectedPen = new Pen(m_selectHighlight);
                        g.DrawLine(selectedPen, 1, bottom - 4, 1, bottom);
                    }
                    else
                    {
                        g.DrawLine(highlightPen, 1, bottom - 4, 1, bottom);
                    }
                }
            }
            else
            {
                //	Paint the left.
                if (tabIndex == lastIndex)
                {
                    //	Last tab in run.
                    g.DrawLine(highlightPen, 1, 0, 1, bottom - 1);
                }
                else
                {
                    g.DrawLine(highlightPen, 0, 0, 0, bottom - 1);
                }
            }
        }

        g.TranslateTransform(-x, -y);
    }

    /// <summary>
    /// Paints a tab's text (Java <c>paintText</c>): for side placements the title is split at its first space and painted on
    /// two lines with the mnemonic underlined; otherwise the inherited single-line painting is reproduced.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="font">the tab font.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="title">the title.</param>
    /// <param name="textRect">the text rectangle.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintText(Graphics g, int tabPlacement, Font font, int tabIndex, string title,
        Rectangle textRect, bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(font);

        var calculate = tabPlacement is not (SwingConstants.TOP or SwingConstants.BOTTOM);
        //	HTML.
        if (GetTextViewForTab(tabIndex) is not null)
        {
            calculate = false;
        }

        if (!calculate)
        {
            PaintTextBase(g, tabPlacement, font, tabIndex, title, textRect, isSelected);
            return;
        }

        var firstLine = title;
        string? secondLine = null;
        var pos = title.IndexOf(' ', StringComparison.Ordinal);
        if (pos != -1)
        {
            firstLine = title[..pos];
            secondLine = title[(pos + 1)..];
        }

        var mnemonicIndex = GetDisplayedMnemonicIndexAt(tabIndex);
        var ascent = GetAscent(font);
        if (IsEnabled() && IsEnabledAt(tabIndex))
        {
            using var brush = new SolidBrush(GetForegroundAt(tabIndex, isSelected));
            //	First line.
            DrawStringUnderlineCharAt(g, firstLine, mnemonicIndex, textRect.X, textRect.Y + ascent, font, brush);
            //	Second line.
            if (secondLine is not null)
            {
                DrawStringUnderlineCharAt(g, secondLine, mnemonicIndex - firstLine.Length, textRect.X,
                    textRect.Y + ascent + GetHeight(font), font, brush);
            }
        }
        else
        {
            //	Tab disabled.
            var background = GetBackgroundAt(tabIndex);
            using (var bright = new SolidBrush(Brighter(background)))
            {
                DrawStringUnderlineCharAt(g, firstLine, mnemonicIndex, textRect.X, textRect.Y + ascent, font, bright);
                if (secondLine is not null)
                {
                    DrawStringUnderlineCharAt(g, secondLine, mnemonicIndex - firstLine.Length, textRect.X,
                        textRect.Y + ascent + GetHeight(font), font, bright);
                }
            }

            using var dark = new SolidBrush(Darker(background));
            DrawStringUnderlineCharAt(g, firstLine, mnemonicIndex, textRect.X - 1, textRect.Y + ascent - 1, font,
                dark);
            if (secondLine is not null)
            {
                DrawStringUnderlineCharAt(g, secondLine, mnemonicIndex - firstLine.Length, textRect.X - 1,
                    textRect.Y + ascent + GetHeight(font) - 1, font, dark);
            }
        }
    }

    /// <summary>
    /// Paints a tab's text the way the inherited Basic method does (the path taken for the top and bottom placements and for
    /// HTML titles): the tab's foreground colour, dimmed when the tab is not selected, with the mnemonic underlined.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="font">the tab font.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="title">the title.</param>
    /// <param name="textRect">the text rectangle.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintTextBase(Graphics g, int tabPlacement, Font font, int tabIndex, string title,
        Rectangle textRect, bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(font);

        _ = tabPlacement;
        var mnemonicIndex = GetDisplayedMnemonicIndexAt(tabIndex);
        var ascent = GetAscent(font);

        if (IsEnabled() && IsEnabledAt(tabIndex))
        {
            var foreground = GetForegroundAt(tabIndex, isSelected);
            var selectedForeground = UIManager.GetColor("TabbedPane.selectedForeground");
            if (isSelected && selectedForeground is not null)
            {
                foreground = selectedForeground.Value;
            }

            using var brush = new SolidBrush(foreground);
            DrawStringUnderlineCharAt(g, title, mnemonicIndex, textRect.X, textRect.Y + ascent, font, brush);
        }
        else
        {
            //	Tab disabled.
            var background = GetBackgroundAt(tabIndex);
            using (var bright = new SolidBrush(Brighter(background)))
            {
                DrawStringUnderlineCharAt(g, title, mnemonicIndex, textRect.X, textRect.Y + ascent, font, bright);
            }

            using var dark = new SolidBrush(Darker(background));
            DrawStringUnderlineCharAt(g, title, mnemonicIndex, textRect.X - 1, textRect.Y + ascent - 1, font, dark);
        }
    }

    /// <summary>
    /// Paints a tab's icon (Java <c>paintIcon</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement (unused, as in Java).</param>
    /// <param name="tabIndex">the tab index (unused, as in Java).</param>
    /// <param name="icon">the icon, or <see langword="null"/>.</param>
    /// <param name="iconRect">the icon rectangle.</param>
    /// <param name="isSelected">whether the tab is selected (unused, as in Java).</param>
    protected virtual void PaintIcon(Graphics g, int tabPlacement, int tabIndex, Image? icon, Rectangle iconRect,
        bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);
        _ = tabPlacement;
        _ = tabIndex;
        _ = isSelected;

        if (icon is not null)
        {
            g.DrawImage(icon, iconRect.X, iconRect.Y, icon.Width, icon.Height);
        }
    }

    /// <summary>
    /// Paints the focus indicator of the selected tab (the inherited Basic implementation, reproduced locally): a dashed
    /// rectangle inside the tab.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="rects">the tab rectangles.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="iconRect">the icon rectangle (unused, as in Java).</param>
    /// <param name="textRect">the text rectangle (unused, as in Java).</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintFocusIndicator(Graphics g, int tabPlacement, Rectangle[] rects, int tabIndex,
        Rectangle iconRect, Rectangle textRect, bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(rects);
        _ = iconRect;
        _ = textRect;

        if (!HasFocus() || !isSelected)
        {
            return;
        }

        var tabRect = rects[tabIndex];
        int x;
        int y;
        int w;
        int h;
        switch (tabPlacement)
        {
            case SwingConstants.LEFT:
                x = tabRect.X + 3;
                y = tabRect.Y + 3;
                w = tabRect.Width - 5;
                h = tabRect.Height - 6;
                break;
            case SwingConstants.RIGHT:
                x = tabRect.X + 2;
                y = tabRect.Y + 3;
                w = tabRect.Width - 5;
                h = tabRect.Height - 6;
                break;
            case SwingConstants.BOTTOM:
                x = tabRect.X + 3;
                y = tabRect.Y + 2;
                w = tabRect.Width - 6;
                h = tabRect.Height - 5;
                break;
            default:
                x = tabRect.X + 3;
                y = tabRect.Y + 3;
                w = tabRect.Width - 6;
                h = tabRect.Height - 5;
                break;
        }

        using var pen = new Pen(m_focus) { DashStyle = DashStyle.Dot };
        g.DrawRectangle(pen, x, y, Math.Max(0, w), Math.Max(0, h));
    }

    /// <summary>
    /// Lays out a tab's icon and text (Java <c>layoutLabel</c>): for side placements the label is laid out at the top-left of
    /// the tab with the text trailing, then nudged; otherwise the inherited centred single-line layout is reproduced.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="font">the tab font.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="title">the title.</param>
    /// <param name="icon">the icon, or <see langword="null"/>.</param>
    /// <param name="tabRect">the tab rectangle.</param>
    /// <param name="iconRect">the icon rectangle to fill.</param>
    /// <param name="textRect">the text rectangle to fill.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void LayoutLabel(int tabPlacement, Font font, int tabIndex, string title, Image? icon,
        Rectangle tabRect, ref Rectangle iconRect, ref Rectangle textRect, bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(title);

        var calculate = tabPlacement is not (SwingConstants.TOP or SwingConstants.BOTTOM);
        //	HTML.
        if (GetTextViewForTab(tabIndex) is not null)
        {
            calculate = false;
        }

        if (!calculate)
        {
            LayoutLabelBase(tabPlacement, font, tabIndex, title, icon, tabRect, ref iconRect, ref textRect, isSelected);
            return;
        }

        textRect.X = textRect.Y = iconRect.X = iconRect.Y = 0;
        LayoutCompoundLabel(font, title, icon, SwingConstants.TOP, SwingConstants.LEFT, SwingConstants.CENTER,
            SwingConstants.TRAILING, tabRect, ref iconRect, ref textRect, TextIconGap);
        //	Java: tabPane.putClientProperty("html", null) — no HTML views in the port.
        var xNudge = GetTabLabelShiftX(tabPlacement, tabIndex, isSelected);
        var yNudge = GetTabLabelShiftY(tabPlacement, tabIndex, isSelected);
        //	Positioned top left - add the gap.
        var tabInsetsLocal = GetTabInsets(tabPlacement, tabIndex);
        xNudge += tabInsetsLocal.Left;
        yNudge += tabInsetsLocal.Top + 1;
        iconRect.X += xNudge;
        iconRect.Y += yNudge;
        textRect.X += xNudge;
        textRect.Y += yNudge;
    }

    /// <summary>
    /// Lays out a tab's icon and text the way the inherited Basic method does (the path taken for the top and bottom
    /// placements and for HTML titles): centred, with the text trailing the icon.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="font">the tab font.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="title">the title.</param>
    /// <param name="icon">the icon, or <see langword="null"/>.</param>
    /// <param name="tabRect">the tab rectangle.</param>
    /// <param name="iconRect">the icon rectangle to fill.</param>
    /// <param name="textRect">the text rectangle to fill.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void LayoutLabelBase(int tabPlacement, Font font, int tabIndex, string title, Image? icon,
        Rectangle tabRect, ref Rectangle iconRect, ref Rectangle textRect, bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(title);

        textRect.X = textRect.Y = iconRect.X = iconRect.Y = 0;
        LayoutCompoundLabel(font, title, icon, SwingConstants.CENTER, SwingConstants.CENTER, SwingConstants.CENTER,
            SwingConstants.TRAILING, tabRect, ref iconRect, ref textRect, TextIconGap);
        var xNudge = GetTabLabelShiftX(tabPlacement, tabIndex, isSelected);
        var yNudge = GetTabLabelShiftY(tabPlacement, tabIndex, isSelected);
        iconRect.X += xNudge;
        iconRect.Y += yNudge;
        textRect.X += xNudge;
        textRect.Y += yNudge;
    }

    /// <summary>
    /// Calculates a tab's width (Java <c>calculateTabWidth</c>): for a side placement whose title has a space, the width is the
    /// wider of the two lines of the title plus the icon and the insets; otherwise the inherited calculation applies.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the width in pixels.</returns>
    protected virtual int CalculateTabWidth(int tabPlacement, int tabIndex)
    {
        var calculate = tabPlacement is not (SwingConstants.TOP or SwingConstants.BOTTOM);
        //	HTML.
        if (GetTextViewForTab(tabIndex) is not null)
        {
            calculate = false;
        }

        //	No spaces in the title.
        var title = GetTitleAt(tabIndex);
        var pos = title.IndexOf(' ', StringComparison.Ordinal);
        if (calculate && pos == -1)
        {
            calculate = false;
        }

        if (!calculate)
        {
            return CalculateTabWidthBase(tabPlacement, tabIndex);
        }

        var icon = GetIconForTab(tabIndex);
        var tabInsetsLocal = GetTabInsets(tabPlacement, tabIndex);
        var width = tabInsetsLocal.Left + tabInsetsLocal.Right + 3;
        if (icon is not null)
        {
            width += icon.Width + TextIconGap;
        }

        var firstLine = title[..pos];
        var secondLine = title[(pos + 1)..];
        width += Math.Max(MeasureString(firstLine, TabFont), MeasureString(secondLine, TabFont));
        return width;
    }

    /// <summary>
    /// Calculates a tab's width the way the inherited Basic method does (Java's <c>super.calculateTabWidth</c>): the insets,
    /// the icon and the text width.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the width in pixels.</returns>
    protected virtual int CalculateTabWidthBase(int tabPlacement, int tabIndex)
    {
        var tabInsetsLocal = GetTabInsets(tabPlacement, tabIndex);
        var width = tabInsetsLocal.Left + tabInsetsLocal.Right + 3;
        var icon = GetIconForTab(tabIndex);
        if (icon is not null)
        {
            width += icon.Width + TextIconGap;
        }

        width += MeasureString(GetTitleAt(tabIndex), TabFont);
        return width;
    }

    /// <summary>
    /// Calculates a tab's height (Java <c>calculateTabHeight</c>): for a side placement whose title has a space, two text lines
    /// plus the icon and the insets; otherwise the inherited calculation applies.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="fontHeight">the font height.</param>
    /// <returns>the height in pixels.</returns>
    protected virtual int CalculateTabHeight(int tabPlacement, int tabIndex, int fontHeight)
    {
        var calculate = tabPlacement is not (SwingConstants.TOP or SwingConstants.BOTTOM);
        //	HTML.
        if (GetTextViewForTab(tabIndex) is not null)
        {
            calculate = false;
        }

        //	No spaces in the title.
        var title = GetTitleAt(tabIndex);
        var pos = title.IndexOf(' ', StringComparison.Ordinal);
        if (calculate && pos == -1)
        {
            calculate = false;
        }

        if (!calculate)
        {
            return CalculateTabHeightBase(tabPlacement, tabIndex, fontHeight);
        }

        var height = fontHeight * 2;
        var icon = GetIconForTab(tabIndex);
        var tabInsetsLocal = GetTabInsets(tabPlacement, tabIndex);
        if (icon is not null)
        {
            height = Math.Max(height, icon.Height);
        }

        height += tabInsetsLocal.Top + tabInsetsLocal.Bottom + 2;
        return height;
    }

    /// <summary>
    /// Calculates a tab's height the way the inherited Basic method does (Java's <c>super.calculateTabHeight</c>): the font
    /// height, the icon and the insets.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="fontHeight">the font height.</param>
    /// <returns>the height in pixels.</returns>
    protected virtual int CalculateTabHeightBase(int tabPlacement, int tabIndex, int fontHeight)
    {
        var height = fontHeight;
        var icon = GetIconForTab(tabIndex);
        if (icon is not null)
        {
            height = Math.Max(height, icon.Height);
        }

        var tabInsetsLocal = GetTabInsets(tabPlacement, tabIndex);
        height += tabInsetsLocal.Top + tabInsetsLocal.Bottom + 2;
        return height;
    }

    /// <summary>
    /// Calculates the maximum tab height (the Metal override, reproduced locally): the Basic maximum, reduced by the vertical
    /// tab insets when some tab's icon is taller than the font.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the height in pixels.</returns>
    protected virtual int CalculateMaxTabHeight(int tabPlacement)
    {
        var height = GetFontHeight();
        var tallerIcons = false;
        for (var i = 0; i < GetTabCount(); i++)
        {
            var icon = GetIconForTab(i);
            if (icon is not null && icon.Height > height)
            {
                tallerIcons = true;
                break;
            }
        }

        var maximum = 0;
        for (var i = 0; i < GetTabCount(); i++)
        {
            maximum = Math.Max(CalculateTabHeight(tabPlacement, i, height), maximum);
        }

        return tallerIcons
            ? maximum - (TabInsetsDefault.Top + TabInsetsDefault.Bottom)
            : maximum;
    }

    /// <summary>
    /// Calculates the maximum tab width (the inherited Basic implementation).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the width in pixels.</returns>
    protected virtual int CalculateMaxTabWidth(int tabPlacement)
    {
        var maximum = 0;
        for (var i = 0; i < GetTabCount(); i++)
        {
            maximum = Math.Max(CalculateTabWidth(tabPlacement, i), maximum);
        }

        return maximum;
    }

    /// <summary>
    /// Whether the gap of a run is filled (Java <c>shouldFillGap</c>): always <see langword="false"/>, as this class
    /// overrides it.
    /// </summary>
    /// <param name="currentRun">the current run (unused).</param>
    /// <param name="tabIndex">the tab index (unused).</param>
    /// <param name="x">the x position (unused).</param>
    /// <param name="y">the y position (unused).</param>
    /// <returns><see langword="false"/>.</returns>
    protected virtual bool ShouldFillGap(int currentRun, int tabIndex, int x, int y)
    {
        _ = currentRun;
        _ = tabIndex;
        _ = x;
        _ = y;
        return false;
    }

    /// <summary>
    /// The colour for a gap between runs (the inherited Metal implementation): the background of the tab that lies over the
    /// gap — the selected colour for the selected tab, the unselected background otherwise; the pane background when no tab
    /// covers the point.
    /// </summary>
    /// <param name="currentRun">the current run.</param>
    /// <param name="x">the x position.</param>
    /// <param name="y">the y position.</param>
    /// <returns>the colour.</returns>
    protected virtual Color GetColorForGap(int currentRun, int x, int y)
    {
        const int shadowWidth = 4;
        var selectedIndex = GetSelectedIndex();
        var startIndex = m_tabRuns[currentRun + 1];
        var endIndex = LastTabInRun(GetTabCount(), currentRun + 1);
        for (var i = startIndex; i <= endIndex; i++)
        {
            var tabBounds = GetTabBounds(m_tabPane!, i);
            var tabLeft = tabBounds.X;
            var tabRight = tabBounds.X + tabBounds.Width - 1;
            if (CompiereUtils.IsLeftToRight(m_tabPane!))
            {
                if (tabLeft <= x && tabRight - shadowWidth > x)
                {
                    return selectedIndex == i ? m_selectColor : GetUnselectedBackgroundAt(i);
                }
            }
            else if (tabLeft + shadowWidth < x && tabRight >= x)
            {
                return selectedIndex == i ? m_selectColor : GetUnselectedBackgroundAt(i);
            }
        }

        return m_tabPane!.BackColor;
    }

    /// <summary>
    /// The unselected background of a tab (the Metal <c>getUnselectedBackgroundAt</c>): the unselected tab background when
    /// the tab's own background is the pane's, the tab's own background otherwise.
    /// </summary>
    /// <param name="index">the tab index.</param>
    /// <returns>the colour.</returns>
    private Color GetUnselectedBackgroundAt(int index)
        => index >= 0 && index < GetTabCount()
            ? GetBackgroundAt(index)
            : m_unselectedBackground;

    /// <summary>
    /// The overlay of tab runs (the Metal <c>getTabRunOverlay</c>): half the tab height for a vertical placement, 0 otherwise.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the overlay in pixels.</returns>
    protected virtual int GetTabRunOverlay(int tabPlacement)
        => tabPlacement is SwingConstants.LEFT or SwingConstants.RIGHT ? CalculateMaxTabHeight(tabPlacement) / 2 : 0;

    /// <summary>Whether a tab run is padded (the Metal <c>shouldPadTabRun</c>): all but the last run.</summary>
    /// <param name="tabPlacement">the tab placement (unused).</param>
    /// <param name="run">the run index.</param>
    /// <returns>the flag.</returns>
    protected virtual bool ShouldPadTabRun(int tabPlacement, int run)
    {
        _ = tabPlacement;
        return m_runCount > 1 && run < m_runCount - 1;
    }

    /// <summary>Whether the runs are rotated (the Metal <c>shouldRotateTabRuns</c>): never.</summary>
    /// <param name="tabPlacement">the tab placement (unused).</param>
    /// <param name="selectedRun">the selected run (unused).</param>
    /// <returns><see langword="false"/>.</returns>
    protected virtual bool ShouldRotateTabRuns(int tabPlacement, int selectedRun)
    {
        _ = tabPlacement;
        _ = selectedRun;
        return false;
    }

    /// <summary>The run indent (the inherited Basic implementation: none).</summary>
    /// <param name="tabPlacement">the tab placement (unused).</param>
    /// <param name="run">the run index (unused).</param>
    /// <returns>0.</returns>
    protected virtual int GetTabRunIndent(int tabPlacement, int run)
    {
        _ = tabPlacement;
        _ = run;
        return 0;
    }

    /// <summary>
    /// The bounds of a tab (Java <c>getTabBounds(int, Rectangle)</c>): the tab rectangle, copied into the destination.
    /// </summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="dest">the rectangle to fill.</param>
    /// <returns>the filled rectangle.</returns>
    public Rectangle GetTabBounds(int tabIndex, Rectangle dest)
    {
        EnsureCurrentLayout();
        if (tabIndex >= 0 && tabIndex < m_rects.Length)
        {
            dest = m_rects[tabIndex];
        }

        return dest;
    }

    /// <summary>
    /// The bounds of a tab on a given pane (the Metal <c>getTabBounds(JTabbedPane, int)</c> helper).
    /// </summary>
    /// <param name="pane">the pane.</param>
    /// <param name="index">the tab index.</param>
    /// <returns>the rectangle.</returns>
    public Rectangle GetTabBounds(TabControl pane, int index)
    {
        ArgumentNullException.ThrowIfNull(pane);
        return GetTabBounds(index, m_calcRect);
    }

    /// <summary>
    /// The bounds of a tab (convenience overload without a destination).
    /// </summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the rectangle.</returns>
    public Rectangle GetTabBounds(int tabIndex) => GetTabBounds(tabIndex, m_calcRect);

    /// <summary>The run of a tab (the inherited Basic <c>getRunForTab</c>).</summary>
    /// <param name="tabCount">the tab count.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the run index.</returns>
    public int GetRunForTab(int tabCount, int tabIndex)
    {
        for (var i = 0; i < m_runCount; i++)
        {
            var first = m_tabRuns[i];
            var last = LastTabInRun(tabCount, i);
            if (tabIndex >= first && tabIndex <= last)
            {
                return i;
            }
        }

        return 0;
    }

    /// <summary>The last tab of a run (the inherited Basic <c>lastTabInRun</c>).</summary>
    /// <param name="tabCount">the tab count.</param>
    /// <param name="run">the run index.</param>
    /// <returns>the tab index.</returns>
    public int LastTabInRun(int tabCount, int run)
    {
        if (m_runCount == 1)
        {
            return tabCount - 1;
        }

        var nextRun = run == m_runCount - 1 ? 0 : run + 1;
        if (m_tabRuns[nextRun] == 0)
        {
            return tabCount - 1;
        }

        return m_tabRuns[nextRun] - 1;
    }

    /// <summary>Whether a tab is the last of its run (the private Metal <c>isLastInRun</c>).</summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the flag.</returns>
    private bool IsLastInRun(int tabIndex)
    {
        var run = GetRunForTab(GetTabCount(), tabIndex);
        var lastIndex = LastTabInRun(GetTabCount(), run);
        return tabIndex == lastIndex;
    }

    /// <summary>Creates the layout manager (Java <c>createLayoutManager</c>): the run-wrapping layout, or the flat one for the
    /// scrolling policy.</summary>
    /// <returns>the layout helper.</returns>
    /// <remarks>
    /// Java returns a <c>LayoutManager</c> and the Metal base returns the basic scrolling layout for
    /// <c>SCROLL_TAB_LAYOUT</c>; a WinForms tab control lays its tabs out itself, so the port returns the helper that computes
    /// the rectangles for the caller (see <see cref="TabbedPaneLayout"/>).
    /// </remarks>
    public virtual TabbedPaneLayout CreateLayoutManager() => new(this);

    /// <summary>The tab area height (the inherited Basic <c>calculateTabAreaHeight</c>).</summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="horizRunCount">the run count.</param>
    /// <param name="maxTabHeightValue">the maximum tab height.</param>
    /// <returns>the height in pixels.</returns>
    public int CalculateTabAreaHeight(int tabPlacement, int horizRunCount, int maxTabHeightValue)
    {
        var tabAreaInsets = GetTabAreaInsets(tabPlacement);
        var runOverlay = GetTabRunOverlay(tabPlacement);
        return horizRunCount > 0
            ? horizRunCount * (maxTabHeightValue - runOverlay) + runOverlay + tabAreaInsets.Top + tabAreaInsets.Bottom
            : 0;
    }

    /// <summary>The tab area width (the inherited Basic <c>calculateTabAreaWidth</c>).</summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="vertRunCount">the run count.</param>
    /// <param name="maxTabWidthValue">the maximum tab width.</param>
    /// <returns>the width in pixels.</returns>
    public int CalculateTabAreaWidth(int tabPlacement, int vertRunCount, int maxTabWidthValue)
    {
        var tabAreaInsets = GetTabAreaInsets(tabPlacement);
        var runOverlay = GetTabRunOverlay(tabPlacement);
        return vertRunCount > 0
            ? vertRunCount * (maxTabWidthValue - runOverlay) + runOverlay + tabAreaInsets.Left + tabAreaInsets.Right
            : 0;
    }

    /// <summary>The tab pane the UI is installed on (Java <c>tabPane</c>).</summary>
    /// <returns>the pane, or <see langword="null"/>.</returns>
    public TabControl? GetTabPane() => m_tabPane;

    /// <summary>The tab placement (Java <c>tabPane.getTabPlacement()</c>).</summary>
    /// <returns>one of the <see cref="SwingConstants"/> side values.</returns>
    public int GetTabPlacement()
    {
        if (m_tabPane is CTabbedPane pane)
        {
            return pane.GetTabPlacement();
        }

        if (m_tabPane is null)
        {
            return SwingConstants.TOP;
        }

        return m_tabPane.Alignment switch
        {
            TabAlignment.Bottom => SwingConstants.BOTTOM,
            TabAlignment.Left => SwingConstants.LEFT,
            TabAlignment.Right => SwingConstants.RIGHT,
            _ => SwingConstants.TOP,
        };
    }

    /// <summary>The tab count (Java <c>tabPane.getTabCount()</c>).</summary>
    /// <returns>the count.</returns>
    public int GetTabCount() => m_tabPane?.TabPages.Count ?? 0;

    /// <summary>The title of a tab (Java <c>tabPane.getTitleAt</c>).</summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the title.</returns>
    public string GetTitleAt(int tabIndex)
        => tabIndex >= 0 && tabIndex < GetTabCount() ? m_tabPane!.TabPages[tabIndex].Text : string.Empty;

    /// <summary>
    /// The component of a tab (Java <c>tabPane.getComponentAt</c>): the control the ported pane added to the tab page — the
    /// page itself when it holds no component, which is the page's own content in Java terms.
    /// </summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the control, or <see langword="null"/>.</returns>
    public Control? GetComponentAt(int tabIndex)
    {
        if (tabIndex < 0 || tabIndex >= GetTabCount())
        {
            return null;
        }

        var page = m_tabPane!.TabPages[tabIndex];
        return page.Controls.Count > 0 ? page.Controls[0] : page;
    }

    /// <summary>The selected tab index (Java <c>tabPane.getSelectedIndex()</c>).</summary>
    /// <returns>the index, or -1.</returns>
    public int GetSelectedIndex() => m_tabPane?.SelectedIndex ?? -1;

    /// <summary>Whether a tab is enabled (Java <c>tabPane.isEnabledAt</c>): the pane's enabled state in the port.</summary>
    /// <param name="tabIndex">the tab index (checked for range).</param>
    /// <returns>the flag.</returns>
    public bool IsEnabledAt(int tabIndex) => IsEnabled() && tabIndex >= 0 && tabIndex < GetTabCount();

    /// <summary>Whether the tab pane is enabled (Java <c>tabPane.isEnabled()</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsEnabled() => m_tabPane?.Enabled ?? false;

    /// <summary>Whether the pane has the focus (Java <c>tabPane.hasFocus()</c>): the port asks the focused control.</summary>
    /// <returns>the flag.</returns>
    public bool HasFocus() => m_tabPane?.ContainsFocus ?? false;

    /// <summary>The background of a tab (Java <c>tabPane.getBackgroundAt</c>).</summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the colour.</returns>
    public Color GetBackgroundAt(int tabIndex)
    {
        var page = GetComponentAt(tabIndex);
        var colour = page?.BackColor ?? TabBackground;
        return colour == Color.Transparent ? TabBackground : colour;
    }

    /// <summary>The foreground of a tab (Java <c>tabPane.getForegroundAt</c>), dimmed when the tab is not selected.</summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    /// <returns>the colour.</returns>
    public Color GetForegroundAt(int tabIndex, bool isSelected)
    {
        var page = GetComponentAt(tabIndex);
        var colour = page?.ForeColor ?? SystemColors.ControlText;
        if (isSelected)
        {
            return colour;
        }

        //	Java: if (c.equals(Color.black)) c = Color.darkGray; else c = c.brighter();
        return colour.ToArgb() == Color.Black.ToArgb() ? Color.DarkGray : Brighter(colour);
    }

    /// <summary>The displayed mnemonic index of a tab (Java <c>tabPane.getDisplayedMnemonicIndexAt</c>).</summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the character index, or -1.</returns>
    public int GetDisplayedMnemonicIndexAt(int tabIndex)
    {
        if (m_tabPane is not CTabbedPane pane)
        {
            return -1;
        }

        var mnemonic = pane.GetMnemonicAt(tabIndex);
        if (mnemonic == 0)
        {
            return -1;
        }

        var title = GetTitleAt(tabIndex);
        var index = title.IndexOf((char)mnemonic, StringComparison.OrdinalIgnoreCase);
        return index;
    }

    /// <summary>The icon of a tab (Java <c>getIconForTab</c>): the page's image in the pane's image list.</summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the image, or <see langword="null"/>.</returns>
    public Image? GetIconForTab(int tabIndex)
    {
        if (m_tabPane?.ImageList is not ImageList images || tabIndex < 0 || tabIndex >= GetTabCount())
        {
            return null;
        }

        var imageIndex = m_tabPane.TabPages[tabIndex].ImageIndex;
        return imageIndex >= 0 && imageIndex < images.Images.Count
            ? images.Images[imageIndex]
            : null;
    }

    /// <summary>
    /// The HTML text view of a tab (Java <c>getTextViewForTab</c>): always <see langword="null"/>, because WinForms has no
    /// HTML view support (the plain-text path is what Java took for every non-HTML tab).
    /// </summary>
    /// <param name="tabIndex">the tab index (unused).</param>
    /// <returns><see langword="null"/>.</returns>
    public object? GetTextViewForTab(int tabIndex)
    {
        _ = tabIndex;
        return null;
    }

    /// <summary>The tab insets (Java <c>getTabInsets</c>): the Basic default, see the class remarks.</summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the insets.</returns>
    public Padding GetTabInsets(int tabPlacement, int tabIndex)
    {
        _ = tabPlacement;
        _ = tabIndex;
        return TabInsetsDefault;
    }

    /// <summary>The tab-area insets for a placement (Java <c>getTabAreaInsets</c>, which rotates the base insets).</summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the insets.</returns>
    public Padding GetTabAreaInsets(int tabPlacement) => RotateInsets(TabAreaInsetsDefault, tabPlacement);

    /// <summary>The font used to lay out and paint the tabs (Java <c>tabPane.getFont()</c>).</summary>
    public Font TabFont => m_tabPane?.Font ?? Control.DefaultFont;

    /// <summary>The tab background used when a page has none (the theme's control colour).</summary>
    private Color TabBackground => m_unselectedBackground;

    /// <summary>
    /// Rotates the insets for a tab placement (the inherited Basic <c>rotateInsets</c>).
    /// </summary>
    /// <param name="insets">the base insets.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the rotated insets.</returns>
    private static Padding RotateInsets(Padding insets, int tabPlacement) => tabPlacement switch
    {
        SwingConstants.LEFT => new Padding(insets.Top, insets.Left, insets.Bottom, insets.Right),
        SwingConstants.BOTTOM => new Padding(insets.Left, insets.Bottom, insets.Right, insets.Top),
        SwingConstants.RIGHT => new Padding(insets.Bottom, insets.Left, insets.Top, insets.Right),
        _ => insets,
    };

    /// <summary>
    /// The insets of the component (Java <c>c.getInsets()</c>): the port uses the control's padding, which is where a WinForms
    /// control keeps its border insets.
    /// </summary>
    /// <param name="c">the control.</param>
    /// <returns>the insets.</returns>
    private static Padding GetInsets(Control c) => c.Padding;

    /// <summary>Returns the tab pane, installing the UI on the control when it was not installed explicitly.</summary>
    /// <param name="c">the control being painted.</param>
    /// <returns>the tab pane.</returns>
    private TabControl EnsureTabPane(Control c)
    {
        if (m_tabPane is not null)
        {
            return m_tabPane;
        }

        InstallUI(c);
        return m_tabPane!;
    }

    /// <summary>Resolves the defaults when painting starts without an explicit installation.</summary>
    private void EnsureDefaults()
    {
        if (m_defaultsInstalled || m_tabPane is null)
        {
            return;
        }

        InstallDefaults(m_tabPane);
    }

    /// <summary>Recomputes the tab layout when the tab count changed (the port's stand-in for Java's layout cache).</summary>
    private void EnsureCurrentLayout()
    {
        EnsureDefaults();
        var tabCount = GetTabCount();
        if (m_tabPane is null || tabCount == 0)
        {
            m_rects = [];
            m_runCount = 0;
            return;
        }

        //	Java caches the layout and recomputes it when the pane is resized, the tab count changes or a tab property
        //	changes; the port recomputes it on every entry, which is cheap and always consistent (a WinForms tab control owns
        //	its own layout and raises no equivalent invalidation).
        CreateLayoutManager().CalculateTabRects(GetTabPlacement(), tabCount);
    }

    /// <summary>The font height (the Java <c>FontMetrics.getHeight()</c>).</summary>
    private int GetFontHeight() => GetHeight(TabFont);

    /// <summary>The line height of a font (Java <c>FontMetrics.getHeight()</c>): <see cref="Font.Height"/>.</summary>
    /// <param name="font">the font.</param>
    /// <returns>the height in pixels.</returns>
    private static int GetHeight(Font font) => font.Height;

    /// <summary>
    /// The ascent of a font (Java <c>FontMetrics.getAscent()</c>): the family's cell ascent scaled to the font's line height —
    /// the GDI+ equivalent of the metrics pair.
    /// </summary>
    /// <param name="font">the font.</param>
    /// <returns>the ascent in pixels.</returns>
    private static int GetAscent(Font font)
    {
        var family = font.FontFamily;
        var style = font.Style;
        var lineSpacing = family.GetLineSpacing(style);
        return lineSpacing > 0
            ? (int)Math.Round((double)family.GetCellAscent(style) / lineSpacing * font.Height)
            : font.Height;
    }

    /// <summary>Measures a text (Java <c>SwingUtilities.computeStringWidth</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="font">the font.</param>
    /// <returns>the width in pixels.</returns>
    private static int MeasureString(string? text, Font font)
        => string.IsNullOrEmpty(text)
            ? 0
            : TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding).Width;

    /// <summary>Brightens a colour (Java <c>Color.brighter</c>), for the dimmed unselected/disabled tab text.</summary>
    /// <param name="colour">the colour.</param>
    /// <returns>the brighter colour.</returns>
    private static Color Brighter(Color colour) => ControlPaint.Light(colour, 0.3f);

    /// <summary>Darkens a colour (Java <c>Color.darker</c>), for the disabled tab text shadow.</summary>
    /// <param name="colour">the colour.</param>
    /// <returns>the darker colour.</returns>
    private static Color Darker(Color colour) => ControlPaint.Dark(colour, 0.3f);

    /// <summary>
    /// Draws a text with the mnemonic character underlined (Java <c>BasicGraphicsUtils.drawStringUnderlineCharAt</c>); the y
    /// coordinate is the text baseline, as in Java.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="text">the text.</param>
    /// <param name="mnemonicIndex">the mnemonic character index, or -1.</param>
    /// <param name="x">the x position.</param>
    /// <param name="baselineY">the baseline y position.</param>
    /// <param name="font">the font.</param>
    /// <param name="brush">the brush.</param>
    private static void DrawStringUnderlineCharAt(Graphics g, string text, int mnemonicIndex, int x, int baselineY,
        Font font, Brush brush)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(brush);

        var top = baselineY - GetAscent(font);
        g.DrawString(text, font, brush, x, top);
        if (mnemonicIndex < 0 || mnemonicIndex >= text.Length)
        {
            return;
        }

        var prefix = text[..mnemonicIndex];
        var character = text[mnemonicIndex].ToString();
        var prefixWidth = MeasureString(prefix, font);
        var characterWidth = MeasureString(character, font);
        var underlineY = baselineY + 1;
        using var pen = new Pen(brush is SolidBrush solid ? solid.Color : SystemColors.ControlText);
        g.DrawLine(pen, x + prefixWidth, underlineY, x + prefixWidth + characterWidth, underlineY);
    }

    /// <summary>
    /// Lays out a compound label (Java <c>SwingUtilities.layoutCompoundLabel</c>): the port reproduces the two combinations the
    /// class uses — vertical TOP/LEFT with the text trailing the icon, and vertical CENTER/CENTER with the text centred.
    /// </summary>
    /// <param name="font">the font.</param>
    /// <param name="text">the text.</param>
    /// <param name="icon">the icon, or <see langword="null"/>.</param>
    /// <param name="verticalAlignment">the vertical alignment of the icon/text group.</param>
    /// <param name="horizontalAlignment">the horizontal alignment of the icon/text group.</param>
    /// <param name="textVerticalAlignment">the vertical alignment of the text within the group.</param>
    /// <param name="textHorizontalAlignment">the horizontal alignment of the text (trailing, as Java passes).</param>
    /// <param name="viewRect">the available rectangle.</param>
    /// <param name="iconRect">the icon rectangle to fill.</param>
    /// <param name="textRect">the text rectangle to fill.</param>
    /// <param name="textIconGap">the gap between the icon and the text.</param>
    /// <summary>Java <c>getTabLabelShiftX</c> (BasicTabbedPaneUI): horizontal nudge of a tab's label.</summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    /// <returns>the nudge in pixels.</returns>
    protected int GetTabLabelShiftX(int tabPlacement, int tabIndex, bool isSelected)
    {
        _ = tabIndex;
        return tabPlacement switch
        {
            SwingConstants.LEFT => isSelected ? -1 : 1,
            SwingConstants.RIGHT => isSelected ? 1 : -1,
            _ => 0,
        };
    }

    /// <summary>Java <c>getTabLabelShiftY</c> (BasicTabbedPaneUI): vertical nudge of a tab's label.</summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab index.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    /// <returns>the nudge in pixels.</returns>
    protected int GetTabLabelShiftY(int tabPlacement, int tabIndex, bool isSelected)
    {
        return tabPlacement switch
        {
            SwingConstants.BOTTOM => isSelected ? 1 : -1,
            SwingConstants.LEFT or SwingConstants.RIGHT
                => (tabIndex >= 0 && tabIndex < m_rects.Length ? m_rects[tabIndex].Height : 0) % 2,
            _ => isSelected ? -1 : 1,
        };
    }
    private static void LayoutCompoundLabel(Font font, string text, Image? icon, int verticalAlignment,
        int horizontalAlignment, int textVerticalAlignment, int textHorizontalAlignment, Rectangle viewRect,
        ref Rectangle iconRect, ref Rectangle textRect, int textIconGap)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(text);

        iconRect.X = iconRect.Y = 0;
        iconRect.Width = iconRect.Height = 0;

        var textWidth = MeasureString(text, font);
        var textHeight = GetHeight(font);

        //	Without an icon the text is placed by the horizontal alignment alone (Swing's layout uses the text position for
        //	the icon-relative case only).
        if (icon is null)
        {
            textRect.Width = textWidth;
            textRect.Height = textHeight;
            textRect.X = horizontalAlignment switch
            {
                SwingConstants.CENTER => viewRect.X + (viewRect.Width - textWidth) / 2,
                SwingConstants.RIGHT or SwingConstants.TRAILING => viewRect.X + viewRect.Width - textWidth,
                _ => viewRect.X,
            };
            textRect.Y = verticalAlignment == SwingConstants.CENTER
                ? viewRect.Y + (viewRect.Height - textHeight) / 2
                : viewRect.Y;
            return;
        }

        var iconWidth = icon.Width;
        var iconHeight = icon.Height;
        var totalWidth = iconWidth + textIconGap + textWidth;
        var totalHeight = Math.Max(iconHeight, textHeight);

        var groupX = horizontalAlignment switch
        {
            SwingConstants.CENTER => viewRect.X + (viewRect.Width - totalWidth) / 2,
            SwingConstants.RIGHT or SwingConstants.TRAILING => viewRect.X + viewRect.Width - totalWidth,
            _ => viewRect.X,
        };
        var groupY = verticalAlignment == SwingConstants.CENTER
            ? viewRect.Y + (viewRect.Height - totalHeight) / 2
            : viewRect.Y;

        iconRect.X = groupX;
        iconRect.Y = groupY + (totalHeight - iconHeight) / 2;
        iconRect.Width = iconWidth;
        iconRect.Height = iconHeight;

        var textY = textVerticalAlignment == SwingConstants.CENTER
            ? groupY + (totalHeight - textHeight) / 2
            : groupY;
        textRect.Y = textY;
        textRect.Width = textWidth;
        textRect.Height = textHeight;
        textRect.X = groupX + iconWidth + textIconGap;
    }

    /// <summary>Builds a polygon path from points (Java <c>Polygon</c>); the caller disposes it.</summary>
    /// <param name="points">the points.</param>
    /// <returns>the path.</returns>
    private static GraphicsPath Polygon(PointF[] points)
    {
        var path = new GraphicsPath();
        if (points.Length >= 2)
        {
            path.AddPolygon(points);
        }

        return path;
    }

    /// <summary>
    /// Layout manager that computes the tab rectangles (Java's nested class <c>TabbedPaneLayout</c>, which extends the Metal
    /// layout): the run-wrapping algorithm of the base class, then the Compiere tab-level shift for the side placements.
    /// </summary>
    public class TabbedPaneLayout
    {
        private readonly CompiereTabbedPaneUI m_ui;

        /// <summary>Creates the layout for a UI (Java's inner-class construction).</summary>
        /// <param name="ui">the owning UI.</param>
        public TabbedPaneLayout(CompiereTabbedPaneUI ui)
        {
            ArgumentNullException.ThrowIfNull(ui);
            m_ui = ui;
        }

        /// <summary>
        /// Calculates the tab rectangles (Java's <c>calculateTabRects</c>, whose base half is
        /// <c>MetalTabbedPaneUI.TabbedPaneLayout.calculateTabRects</c> and whose second half is this class's tab-level
        /// adjustment).
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="tabCount">the tab count.</param>
        public void CalculateTabRects(int tabPlacement, int tabCount)
        {
            m_ui.EnsureAssureRects(tabCount);
            CalculateBaseTabRects(tabPlacement, tabCount);
            if (tabPlacement is SwingConstants.TOP or SwingConstants.BOTTOM)
            {
                return;
            }

            var tabHeight = m_ui.CalculateMaxTabHeight(tabPlacement);
            for (var i = 0; i < m_ui.m_rects.Length; i++)
            {
                var level = 0;
                var comp = m_ui.GetComponentAt(i);
                if (comp is not null)
                {
                    try
                    {
                        level = ClientProperties.Get(comp, CompiereLookAndFeel.TABLEVEL) is int value ? value : 0;
                    }
                    catch (Exception exception)
                    {
                        Console.Error.WriteLine("CompiereTabbedPaneUI - ClientProperty: " + exception.Message);
                    }
                }

                if (level != 0)
                {
                    if (tabPlacement == SwingConstants.LEFT)
                    {
                        m_ui.m_rects[i].X += level * 5;
                    }

                    m_ui.m_rects[i].Width -= level * 5;
                }

                //	Height.
                m_ui.m_rects[i].Height = tabHeight;
                if (i > 0)
                {
                    m_ui.m_rects[i].Y = m_ui.m_rects[i - 1].Y + tabHeight;
                }
            }
        }

        /// <summary>
        /// The run-wrapping layout of the base class (Metal's <c>TabbedPaneLayout.calculateTabRects</c>, reproduced locally):
        /// partition the tabs into runs, normalise and pad them, then assign the y/x positions and pad the selected tab.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="tabCount">the tab count.</param>
        protected virtual void CalculateBaseTabRects(int tabPlacement, int tabCount)
        {
            var fontHeight = m_ui.GetFontHeight();
            var size = m_ui.m_tabPane?.Size ?? Size.Empty;
            var panePadding = m_ui.m_tabPane?.Padding ?? Point.Empty;
            //	Java's getInsets() → TabControl.Padding, which in WinForms is a Point (X/Y only).
            var insets = new Padding(panePadding.X, panePadding.Y, panePadding.X, panePadding.Y);
            var tabAreaInsets = m_ui.GetTabAreaInsets(tabPlacement);
            var selectedIndex = m_ui.GetSelectedIndex();
            int x;
            int y;
            int returnAt;
            var verticalTabRuns = tabPlacement is SwingConstants.LEFT or SwingConstants.RIGHT;
            var leftToRight = CompiereUtils.IsLeftToRight(m_ui.m_tabPane!);

            //	Calculate the bounds within which a tab run must fit.
            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                    m_ui.m_maxTabWidth = m_ui.CalculateMaxTabWidth(tabPlacement);
                    x = insets.Left + tabAreaInsets.Left;
                    y = insets.Top + tabAreaInsets.Top;
                    returnAt = size.Height - (insets.Bottom + tabAreaInsets.Bottom);
                    break;
                case SwingConstants.RIGHT:
                    m_ui.m_maxTabWidth = m_ui.CalculateMaxTabWidth(tabPlacement);
                    x = size.Width - insets.Right - tabAreaInsets.Right - m_ui.m_maxTabWidth;
                    y = insets.Top + tabAreaInsets.Top;
                    returnAt = size.Height - (insets.Bottom + tabAreaInsets.Bottom);
                    break;
                case SwingConstants.BOTTOM:
                    m_ui.m_maxTabHeight = m_ui.CalculateMaxTabHeight(tabPlacement);
                    x = insets.Left + tabAreaInsets.Left;
                    y = size.Height - insets.Bottom - tabAreaInsets.Bottom - m_ui.m_maxTabHeight;
                    returnAt = size.Width - (insets.Right + tabAreaInsets.Right);
                    break;
                default:
                    m_ui.m_maxTabHeight = m_ui.CalculateMaxTabHeight(tabPlacement);
                    x = insets.Left + tabAreaInsets.Left;
                    y = insets.Top + tabAreaInsets.Top;
                    returnAt = size.Width - (insets.Right + tabAreaInsets.Right);
                    break;
            }

            var tabRunOverlay = m_ui.GetTabRunOverlay(tabPlacement);
            m_ui.m_runCount = 0;
            m_ui.m_selectedRun = -1;

            if (tabCount == 0)
            {
                return;
            }

            //	Run through the tabs and partition them into runs.
            for (var i = 0; i < tabCount; i++)
            {
                var rect = m_ui.m_rects[i];
                if (!verticalTabRuns)
                {
                    //	Tabs on TOP or BOTTOM.
                    if (i > 0)
                    {
                        rect.X = m_ui.m_rects[i - 1].X + m_ui.m_rects[i - 1].Width;
                    }
                    else
                    {
                        m_ui.m_tabRuns[0] = 0;
                        m_ui.m_runCount = 1;
                        m_ui.m_maxTabWidth = 0;
                        rect.X = x;
                    }

                    rect.Width = m_ui.CalculateTabWidth(tabPlacement, i);
                    m_ui.m_maxTabWidth = Math.Max(m_ui.m_maxTabWidth, rect.Width);

                    //	Never move a tab down a run if it is in the first column.
                    if (rect.X != x && rect.X + rect.Width > returnAt)
                    {
                        if (m_ui.m_runCount > m_ui.m_tabRuns.Length - 1)
                        {
                            ExpandTabRunsArray();
                        }

                        m_ui.m_tabRuns[m_ui.m_runCount] = i;
                        m_ui.m_runCount++;
                        rect.X = x;
                    }

                    //	Initialise the y position in case there is just one run.
                    rect.Y = y;
                    rect.Height = m_ui.m_maxTabHeight;
                }
                else
                {
                    //	Tabs on LEFT or RIGHT.
                    if (i > 0)
                    {
                        rect.Y = m_ui.m_rects[i - 1].Y + m_ui.m_rects[i - 1].Height;
                    }
                    else
                    {
                        m_ui.m_tabRuns[0] = 0;
                        m_ui.m_runCount = 1;
                        m_ui.m_maxTabHeight = 0;
                        rect.Y = y;
                    }

                    rect.Height = m_ui.CalculateTabHeight(tabPlacement, i, fontHeight);
                    m_ui.m_maxTabHeight = Math.Max(m_ui.m_maxTabHeight, rect.Height);

                    //	Never move a tab over a run if it is in the first run.
                    if (rect.Y != y && rect.Y + rect.Height > returnAt)
                    {
                        if (m_ui.m_runCount > m_ui.m_tabRuns.Length - 1)
                        {
                            ExpandTabRunsArray();
                        }

                        m_ui.m_tabRuns[m_ui.m_runCount] = i;
                        m_ui.m_runCount++;
                        rect.Y = y;
                    }

                    //	Initialise the x position in case there is just one column.
                    rect.X = x;
                    rect.Width = m_ui.m_maxTabWidth;
                }

                m_ui.m_rects[i] = rect;
                if (i == selectedIndex)
                {
                    m_ui.m_selectedRun = m_ui.m_runCount - 1;
                }
            }

            if (m_ui.m_runCount > 1)
            {
                //	Re-distribute the tabs in case the last run has leftover space.
                NormalizeTabRuns(tabPlacement, tabCount, verticalTabRuns ? y : x, returnAt);
                m_ui.m_selectedRun = m_ui.GetRunForTab(tabCount, selectedIndex);

                //	Rotate the run array so that the selected run is first.
                if (m_ui.ShouldRotateTabRuns(tabPlacement, m_ui.m_selectedRun))
                {
                    RotateTabRuns(tabPlacement, m_ui.m_selectedRun);
                }
            }

            //	Step through the runs from back to front to calculate the tab positions and pad the runs.
            for (var i = m_ui.m_runCount - 1; i >= 0; i--)
            {
                var start = m_ui.m_tabRuns[i];
                var next = m_ui.m_tabRuns[i == m_ui.m_runCount - 1 ? 0 : i + 1];
                var end = next != 0 ? next - 1 : tabCount - 1;
                if (!verticalTabRuns)
                {
                    for (var j = start; j <= end; j++)
                    {
                        var rect = m_ui.m_rects[j];
                        rect.Y = y;
                        rect.X += m_ui.GetTabRunIndent(tabPlacement, i);
                        m_ui.m_rects[j] = rect;
                    }

                    if (m_ui.ShouldPadTabRun(tabPlacement, i))
                    {
                        PadTabRun(tabPlacement, start, end, returnAt);
                    }

                    y += tabPlacement == SwingConstants.BOTTOM
                        ? -(m_ui.m_maxTabHeight - tabRunOverlay)
                        : m_ui.m_maxTabHeight - tabRunOverlay;
                }
                else
                {
                    for (var j = start; j <= end; j++)
                    {
                        var rect = m_ui.m_rects[j];
                        rect.X = x;
                        rect.Y += m_ui.GetTabRunIndent(tabPlacement, i);
                        m_ui.m_rects[j] = rect;
                    }

                    if (m_ui.ShouldPadTabRun(tabPlacement, i))
                    {
                        PadTabRun(tabPlacement, start, end, returnAt);
                    }

                    x += tabPlacement == SwingConstants.RIGHT
                        ? -(m_ui.m_maxTabWidth - tabRunOverlay)
                        : m_ui.m_maxTabWidth - tabRunOverlay;
                }
            }

            //	Pad the selected tab so that it appears raised in front.
            PadSelectedTab(tabPlacement, selectedIndex);

            //	If right to left and the tab placement is on the top or the bottom, flip the x positions and adjust by their widths.
            if (!leftToRight && !verticalTabRuns)
            {
                var rightMargin = size.Width - (insets.Right + tabAreaInsets.Right);
                for (var i = 0; i < tabCount; i++)
                {
                    m_ui.m_rects[i].X = rightMargin - m_ui.m_rects[i].X - m_ui.m_rects[i].Width;
                }
            }
        }

        /// <summary>
        /// Rotates the run-index array so that the selected run is first (the inherited <c>rotateTabRuns</c>), which the Metal
        /// layout disables.
        /// </summary>
        /// <param name="tabPlacement">the tab placement (unused).</param>
        /// <param name="selectedRun">the selected run.</param>
        protected virtual void RotateTabRuns(int tabPlacement, int selectedRun)
        {
            _ = tabPlacement;
            for (var i = 0; i < selectedRun; i++)
            {
                var save = m_ui.m_tabRuns[0];
                for (var j = 1; j < m_ui.m_runCount; j++)
                {
                    m_ui.m_tabRuns[j - 1] = m_ui.m_tabRuns[j];
                }

                m_ui.m_tabRuns[m_ui.m_runCount - 1] = save;
            }
        }

        /// <summary>
        /// Re-distributes the tabs so the last run is not left with excess space (the inherited <c>normalizeTabRuns</c>), which
        /// the Metal layout disables for the vertical placements.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="tabCount">the tab count.</param>
        /// <param name="start">the run start.</param>
        /// <param name="max">the run maximum.</param>
        protected virtual void NormalizeTabRuns(int tabPlacement, int tabCount, int start, int max)
        {
            if (tabPlacement is not (SwingConstants.TOP or SwingConstants.BOTTOM))
            {
                return;
            }

            var verticalTabRuns = tabPlacement is SwingConstants.LEFT or SwingConstants.RIGHT;
            var run = m_ui.m_runCount - 1;
            var keepAdjusting = true;
            var weight = 1.25;

            //	At this point the runs are packed; try to distribute the extra space of the last run over the previous ones.
            while (keepAdjusting)
            {
                var last = m_ui.LastTabInRun(tabCount, run);
                var prevLast = m_ui.LastTabInRun(tabCount, run - 1);
                int end;
                int prevLastLen;
                if (!verticalTabRuns)
                {
                    end = m_ui.m_rects[last].X + m_ui.m_rects[last].Width;
                    prevLastLen = (int)(m_ui.m_maxTabWidth * weight);
                }
                else
                {
                    end = m_ui.m_rects[last].Y + m_ui.m_rects[last].Height;
                    prevLastLen = (int)(m_ui.m_maxTabHeight * weight * 2);
                }

                //	Check whether the run has enough extra space to fit the last tab of the previous run.
                if (max - end > prevLastLen)
                {
                    //	Insert the tab of the previous run and shift the rest.
                    m_ui.m_tabRuns[run] = prevLast;
                    if (!verticalTabRuns)
                    {
                        m_ui.m_rects[prevLast].X = start;
                    }
                    else
                    {
                        m_ui.m_rects[prevLast].Y = start;
                    }

                    for (var i = prevLast + 1; i <= last; i++)
                    {
                        if (!verticalTabRuns)
                        {
                            m_ui.m_rects[i].X = m_ui.m_rects[i - 1].X + m_ui.m_rects[i - 1].Width;
                        }
                        else
                        {
                            m_ui.m_rects[i].Y = m_ui.m_rects[i - 1].Y + m_ui.m_rects[i - 1].Height;
                        }
                    }
                }
                else if (run == m_ui.m_runCount - 1)
                {
                    //	No more room left in the last run, so we are done.
                    keepAdjusting = false;
                }

                if (run - 1 > 0)
                {
                    run -= 1;
                }
                else
                {
                    run = m_ui.m_runCount - 1;
                    weight += .25;
                }
            }
        }

        /// <summary>
        /// Pads a tab run so it fills the available width/height (the inherited <c>padTabRun</c>).
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="start">the first tab of the run.</param>
        /// <param name="end">the last tab of the run.</param>
        /// <param name="max">the run maximum.</param>
        protected virtual void PadTabRun(int tabPlacement, int start, int end, int max)
        {
            var lastRect = m_ui.m_rects[end];
            if (tabPlacement is SwingConstants.TOP or SwingConstants.BOTTOM)
            {
                var runWidth = lastRect.X + lastRect.Width - m_ui.m_rects[start].X;
                var deltaWidth = max - (lastRect.X + lastRect.Width);
                var factor = (float)deltaWidth / runWidth;
                for (var j = start; j <= end; j++)
                {
                    var pastRect = m_ui.m_rects[j];
                    if (j > start)
                    {
                        pastRect.X = m_ui.m_rects[j - 1].X + m_ui.m_rects[j - 1].Width;
                    }

                    pastRect.Width += (int)Math.Round(pastRect.Width * factor);
                    m_ui.m_rects[j] = pastRect;
                }

                lastRect.Width = max - lastRect.X;
                m_ui.m_rects[end] = lastRect;
            }
            else
            {
                var runHeight = lastRect.Y + lastRect.Height - m_ui.m_rects[start].Y;
                var deltaHeight = max - (lastRect.Y + lastRect.Height);
                var factor = (float)deltaHeight / runHeight;
                for (var j = start; j <= end; j++)
                {
                    var pastRect = m_ui.m_rects[j];
                    if (j > start)
                    {
                        pastRect.Y = m_ui.m_rects[j - 1].Y + m_ui.m_rects[j - 1].Height;
                    }

                    pastRect.Height += (int)Math.Round(pastRect.Height * factor);
                    m_ui.m_rects[j] = pastRect;
                }

                lastRect.Height = max - lastRect.Y;
                m_ui.m_rects[end] = lastRect;
            }
        }

        /// <summary>
        /// Pads the selected tab (the Metal layout disables it; the inherited implementation is kept).
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="selectedIndex">the selected tab index.</param>
        protected virtual void PadSelectedTab(int tabPlacement, int selectedIndex)
        {
            _ = tabPlacement;
            _ = selectedIndex;
            //	Java: MetalTabbedPaneUI.TabbedPaneLayout.padSelectedTab() is empty ("don't pad selected tab").
        }

        /// <summary>Grows the tab-run array (the inherited <c>expandTabRunsArray</c>).</summary>
        private void ExpandTabRunsArray()
        {
            var newArray = new int[m_ui.m_tabRuns.Length + 10];
            Array.Copy(m_ui.m_tabRuns, newArray, m_ui.m_runCount);
            m_ui.m_tabRuns = newArray;
        }
    }

    /// <summary>
    /// Makes sure the tab rectangles exist for the tab count (the inherited <c>assureRectsCreated</c>).
    /// </summary>
    /// <param name="tabCount">the tab count.</param>
    internal void EnsureAssureRects(int tabCount)
    {
        if (m_rects.Length < tabCount)
        {
            var newRects = new Rectangle[tabCount];
            Array.Copy(m_rects, newRects, m_rects.Length);
            m_rects = newRects;
        }
        else if (m_rects.Length > tabCount)
        {
            m_rects = m_rects[..tabCount];
        }
    }
}
