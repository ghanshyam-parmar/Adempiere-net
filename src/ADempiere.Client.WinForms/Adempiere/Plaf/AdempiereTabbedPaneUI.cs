using System.Drawing.Drawing2D;

using Compiere.Plaf;
using Compiere.Swing;

namespace Adempiere.Plaf;

/// <summary>
/// Tab rendering helper of the Adempiere look-and-feel: the tab geometry, the tab/content border colours and the complete
/// tab painting of the Adempiere tabbed pane. Port of <c>org.adempiere.plaf.AdempiereTabbedPaneUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the JGoodies/Metal <c>MetalTabbedPaneUI</c> (itself a <c>BasicTabbedPaneUI</c>) and is installed as the
/// <c>TabbedPaneUI</c> delegate of every <c>JTabbedPane</c>. WinForms controls paint themselves and the port installs no
/// <c>ComponentUI</c> delegates (see <see cref="CompiereLookAndFeel"/>), so this class is the port's <b>tab rendering
/// helper</b> for a <see cref="CTabbedPane"/>: the owner creates it with <see cref="CreateUI"/>, installs it with
/// <see cref="InstallUI"/> and calls <see cref="Paint"/> from the control's <see cref="Control.Paint"/> handler (the control
/// must paint itself, for example a <see cref="CTabbedPane"/> subclass with <c>ControlStyles.UserPaint</c>, or a form-level
/// owner-draw hook). Every layout calculation, the tab rectangles, the run/scroll support and all eight renderers are kept;
/// only the Swing plumbing that has no counterpart is documented instead of faked.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>MetalTabbedPaneUI</c>/<c>BasicTabbedPaneUI</c>/<c>ComponentUI</c> -> no counterpart and <b>no fake base
/// type</b>; the class derives from nothing. The state those classes contributed is declared here and documented field by
/// field: the current pane, the <c>rects</c>/<c>tabRuns</c> layout state, the insets/overlay/gap defaults, the
/// <c>highlight</c>/<c>shadow</c>/<c>selectColor</c>/<c>focus</c> colours and the <c>calcRect</c> scratch rectangle. The
/// inherited layout arithmetic (<c>calculateTabHeight</c>, <c>calculateTabAreaHeight</c>, <c>getRunForTab</c>,
/// <c>padTabRun</c>, ...) is reproduced as part of this class because the Java class calls it through <c>super</c>; those
/// members are implemented from the JDK <c>BasicTabbedPaneUI</c> algorithm, <c>rotateTabRuns</c> being unreachable because
/// <see cref="ShouldRotateTabRuns"/> answers <see langword="false"/>. The defaults the renderers were written against and
/// the ported look-and-feels do not publish (tab insets 1/6/1/6, selected-tab pad insets 1/1/1/1, tab-area insets 3/2/0/2,
/// content-border insets 2/2/3/3, icon gap 4, run overlay 2) are documented in <see cref="InstallDefaults"/>.</item>
/// <item><c>createUI</c> -> <see cref="CreateUI"/>; <c>installUI</c>/<c>uninstallUI</c> -> <see cref="InstallUI"/>/
/// <see cref="UninstallUI"/> (called by the owner, not by a Swing UI factory); <c>paint(Graphics, JComponent)</c> ->
/// <see cref="Paint(Graphics)"/> (the pane is the installed control); <c>update</c> and the Metal background fill are not
/// part of this class in Java either.</item>
/// <item><c>JTabbedPane</c> -> <see cref="CTabbedPane"/>; a tab index is a <see cref="TabControl.TabPages"/> index.
/// <c>getTitleAt</c> -> <see cref="TabPage.Text"/> (the port's <see cref="CTabbedPane"/> already strips the <c>&amp;</c>
/// mnemonic, so <c>getDisplayedMnemonicIndexAt</c> has no index and the title is drawn as plain text);
/// <c>getComponentAt</c> -> the first child of the <see cref="TabPage"/>; <c>getIconAt</c>/<c>getDisabledIconAt</c> -> the
/// page's <see cref="TabPage.ImageIndex"/> in the pane's <see cref="TabControl.ImageList"/>; <c>isEnabledAt</c> has no
/// per-tab counterpart in WinForms, so all tabs follow <see cref="Control.Enabled"/> (documented gap).</item>
/// <item><c>Icon</c> -> <see cref="Image"/>; <c>FontMetrics</c> -> the nested <see cref="FontMetrics"/> (a
/// <see cref="Font"/> height plus <c>TextRenderer.MeasureText</c>); <c>Graphics</c>/<c>Graphics2D</c> -> <see cref="Graphics"/>
/// through the small drawing helpers of this class (colour state, <c>fillRect</c>, <c>drawLine</c>, <c>drawRect</c>,
/// <c>translate</c>, clip); a <c>Polygon</c> is a <see cref="Point"/> array and a saved <c>Shape</c> clip is a
/// <see cref="GraphicsState"/>.</item>
/// <item><c>Rectangle</c>/<c>Dimension</c>/<c>Insets</c> -> <see cref="Rectangle"/>/<see cref="Size"/>/<see cref="Padding"/>.
/// Java's <c>Insets(top, left, bottom, right)</c> order is kept through the private <see cref="Inset"/> factory because
/// <see cref="Padding"/> takes <c>(left, top, right, bottom)</c>.</item>
/// <item><c>UIManager.getColor/getFont/getInt</c> -> the ported <see cref="Compiere.Swing.UIManager"/>. Neither the ported
/// <see cref="CompiereLookAndFeel"/> nor <see cref="AdempiereLookAndFeel"/> publishes the JDK Metal <c>TabbedPane.*</c>
/// resource entries this class reads (<c>TabbedPane.shadow</c>, <c>.darkShadow</c>, <c>.selected</c>, <c>.focus</c>,
/// <c>.highlight</c>, <c>.tabInsets</c>, ...), so missing entries fall back to the active
/// <see cref="CompiereTheme"/> role and, for the insets/overlay/gap, to the JDK defaults the renderers were written
/// against. <c>TabbedPane.selectHighlight</c> <i>is</i> published by <see cref="AdempiereTheme"/> and is used as is.</item>
/// <item><c>CompiereColor</c> background: the content area is filled from the pane's <c>CompiereColor</c> client property
/// with <see cref="CompiereColor.PaintRect"/> when Java would have filled it with <c>tabPane.getBackground()</c>; a WinForms
/// <see cref="Control.BackColor"/> only carries the flat colour, so this keeps the gradient/line/texture the Java delegate
/// painted.</item>
/// <item><c>ChangeListener</c> -> <see cref="TabControl.SelectedIndexChanged"/> wired in <see cref="InstallListeners"/>
/// (the ported <see cref="TabSelectionHandler"/> keeps the Java <c>stateChanged</c> body);
/// <c>PropertyChangeListener</c> -> <see cref="NotifyPropertyChange"/> because WinForms controls raise no property-change
/// events (the owner calls it when it changes the placement or the JGoodies client properties);
/// <c>MouseListener</c>/<c>FocusListener</c>/<c>ContainerListener</c>/<c>installKeyboardActions</c> -> no counterpart: a
/// WinForms tabbed pane selects with its own mouse handling and <see cref="CTabbedPane"/> already dispatches the mnemonic
/// keys. The Java 1.4 mouse-listener relocation (<c>LookUtils.IS_JAVA_1_4</c>) never ran on a supported JDK and is kept as
/// a documented comment.</item>
/// <item><c>Options.EMBEDDED_TABS_KEY</c>/<c>NO_CONTENT_BORDER_KEY</c>/<c>Options.isTabIconsEnabled</c> -> the constants
/// <see cref="EMBEDDED_TABS_KEY"/>/<see cref="NO_CONTENT_BORDER_KEY"/> and <see cref="IsTabIconsEnabled"/>, because the port
/// has no JGoodies <c>Options</c> class. <see cref="global::Adempiere.Plaf.AdempiereLookAndFeel.HIDE_IF_ONE_TAB"/> and
/// <see cref="AdempiereLookAndFeel.TABLEVEL"/> are the ported client-property keys.</item>
/// <item><c>TabbedPaneLayout implements LayoutManager</c> -> a nested class that computes and exposes the tab-area, content
/// and scroll-button rectangles (<see cref="TabAreaBounds"/>, <see cref="ContentBounds"/>); applying child bounds is left to
/// WinForms (a <see cref="TabPage"/>'s content is <see cref="DockStyle.Fill"/>). <c>JViewport</c>/<c>JPanel</c>/
/// <c>JButton</c> in the scroll layout -> the nested <see cref="ScrollableTabViewport"/>/<see cref="ScrollableTabPanel"/>/
/// <see cref="ArrowButton"/> state classes, which keep every view-size/view-position calculation and the arrow painting
/// without Swing scrolling machinery.</item>
/// <item><c>SwingUtilities.layoutCompoundLabel</c> -> the nested <see cref="LabelLayout"/> (the port has no
/// <c>SwingUtilities</c>); <c>javax.swing.text.View</c> (HTML tab titles) has no counterpart, so
/// <see cref="GetTextViewForTab"/> always answers <see langword="null"/> and titles are drawn by the port.</item>
/// <item><c>JComponent.hasFocus</c> -> <see cref="Control.Focused"/>; <c>JComponent.isOpaque</c> ->
/// <see cref="Control.BackColor"/> being non-transparent; <c>requestFocus</c> -> <see cref="Control.Focus"/>;
/// <c>getComponentOrientation().isLeftToRight()</c> -> <see cref="Control.RightToLeft"/>.</item>
/// <item><c>serialVersionUID</c> -> the <c>SerialVersionUid</c> constants of the nested classes (no Java serialization in
/// .NET). Java's commented-out code (the alternate <c>normalizeTabRuns</c> call, the unused rendering knobs) is kept as
/// comments because it never executed.</item>
/// </list>
/// </remarks>
public class AdempiereTabbedPaneUI
{
    /******	Constants *******************************************************/

    /// <summary>
    /// Client-property key that switches the tabs to the embedded (minimal decoration) style, as in JGoodies
    /// <c>Options.EMBEDDED_TABS_KEY</c> (Java <c>Options.EMBEDDED_TABS_KEY</c>).
    /// </summary>
    public const string EMBEDDED_TABS_KEY = "JGoodies.embeddedTabs";

    /// <summary>
    /// Client-property key that suppresses the content border, as in JGoodies <c>Options.NO_CONTENT_BORDER_KEY</c> (Java
    /// <c>Options.NO_CONTENT_BORDER_KEY</c>).
    /// </summary>
    public const string NO_CONTENT_BORDER_KEY = "JGoodies.noContentBorder";

    /// <summary>Length of one torn-edge segment of a cropped tab (Java <c>CROP_SEGMENT</c>).</summary>
    private const int CROP_SEGMENT = 12;

    /// <summary>
    /// JGoodies <c>LookUtils.IS_JAVA_1_4</c>: the Java 1.4 mouse-listener workaround; the constant is <see langword="false"/>
    /// here for the same reason it was on every supported JDK, so the guard is kept but never taken.
    /// </summary>
    private const bool IS_JAVA_1_4 = false;

    /******	State (Java fields) **********************************************/

    /// <summary>
    /// Whether tab icons are painted at all (Java <c>isTabIconsEnabled</c>, initialised from
    /// <c>Options.isTabIconsEnabled</c>). The JGoodies <c>Options</c> holder has no counterpart, so the flag lives here.
    /// </summary>
    private static bool s_isTabIconsEnabled = true;

    /// <summary>
    /// Whether the content border is suppressed (Java <c>noContentBorder</c>); <see langword="null"/> means "not set", as in
    /// Java's <c>Boolean</c>.
    /// </summary>
    private bool? m_noContentBorder;

    /// <summary>
    /// Whether the embedded tab style is active (Java <c>embeddedTabs</c>); <see langword="null"/> means "not set".
    /// </summary>
    private bool? m_embeddedTabs;

    /// <summary>The renderer that paints and measures the tabs (Java <c>renderer</c>).</summary>
    private AbstractRenderer? m_renderer;

    /// <summary>The scrollable-tab support, used only with <see cref="CTabbedPane.SCROLL_TAB_LAYOUT"/> (Java <c>tabScroller</c>).</summary>
    private ScrollableTabSupport? m_tabScroller;

    /// <summary>Whether a single tab is hidden (Java <c>hideIfOneTab</c>; <see langword="null"/> means "not set").</summary>
    private bool? m_hideIfOneTab;

    /// <summary>The installed pane (Java <c>tabPane</c>, contributed by <c>BasicTabbedPaneUI</c>).</summary>
    private CTabbedPane? m_tabPane;

    /// <summary>The installed layout (Java <c>tabPane.getLayout()</c>; the pane's Swing layout manager).</summary>
    private TabbedPaneLayout? m_layout;

    /// <summary>The tab rectangles in pane coordinates (Java <c>rects</c>, contributed by <c>BasicTabbedPaneUI</c>).</summary>
    private Rectangle[] m_rects = [];

    /// <summary>First tab index of every run (Java <c>tabRuns</c>).</summary>
    private int[] m_tabRuns = new int[10];

    /// <summary>Number of tab runs (Java <c>runCount</c>).</summary>
    private int m_runCount;

    /// <summary>Run that holds the selected tab, or -1 (Java <c>selectedRun</c>).</summary>
    private int m_selectedRun = -1;

    /// <summary>Width of the widest tab (Java <c>maxTabWidth</c>).</summary>
    private int m_maxTabWidth;

    /// <summary>Height of the tallest tab (Java <c>maxTabHeight</c>).</summary>
    private int m_maxTabHeight;

    /// <summary>Tab insets from the UI table (Java <c>tabInsets</c>).</summary>
    private Padding m_tabInsets;

    /// <summary>Extra padding of the selected tab (Java <c>selectedTabPadInsets</c>).</summary>
    private Padding m_selectedTabPadInsets;

    /// <summary>Tab-area insets from the UI table (Java <c>tabAreaInsets</c>).</summary>
    private Padding m_tabAreaInsets;

    /// <summary>Content-border insets from the UI table (Java <c>contentBorderInsets</c>).</summary>
    private Padding m_contentBorderInsets;

    /// <summary>Scratch insets for the rotated pad insets (Java <c>currentPadInsets</c>).</summary>
    private Padding m_currentPadInsets;

    /// <summary>Scratch insets for the rotated tab-area insets (Java <c>currentTabAreaInsets</c>).</summary>
    private Padding m_currentTabAreaInsets;

    /// <summary>Gap between a tab's icon and its text (Java <c>textIconGap</c>).</summary>
    private int m_textIconGap;

    /// <summary>Overlap of two tab runs from the UI table (Java <c>tabRunOverlay</c>).</summary>
    private int m_tabRunOverlay;

    /// <summary>Scratch rectangle for general layout work (Java <c>calcRect</c>).</summary>
    private Rectangle m_calcRect;

    /// <summary>Light colour of an unselected tab (Java <c>highlight</c>).</summary>
    private Color m_highlight;

    /// <summary>Highlight colour of a tab border (Java <c>lightHighlight</c>).</summary>
    private Color m_lightHighlight;

    /// <summary>Shadow colour of a tab border (Java <c>shadow</c>).</summary>
    private Color m_shadow;

    /// <summary>Dark shadow colour of a tab border (Java <c>darkShadow</c>).</summary>
    private Color m_darkShadow;

    /// <summary>Focus colour of the focus rectangle (Java <c>focus</c>).</summary>
    private Color m_focus;

    /// <summary>Selected-tab colour, or <see langword="null"/> when the UI table has no entry (Java <c>selectColor</c>).</summary>
    private Color? m_selectColor;

    /// <summary>Selected-tab highlight colour (Java <c>selectHighlight</c>, contributed by <c>MetalTabbedPaneUI</c>).</summary>
    private Color m_selectHighlight;

    /// <summary>Background colour of the tab area (Java <c>tabAreaBackground</c>, contributed by <c>MetalTabbedPaneUI</c>).</summary>
    private Color m_tabAreaBackground;

    /// <summary>The component currently shown for the selected tab (Java <c>visibleComponent</c>).</summary>
    private Control? m_visibleComponent;

    /// <summary>The change handler that reacts to a tab selection (Java <c>tabChangeListener</c>).</summary>
    private TabSelectionHandler? m_changeListener;

    /// <summary>The property-change handler the owner calls (Java <c>propertyChangeListener</c>).</summary>
    private MyPropertyChangeHandler? m_propertyChangeHandler;

    /// <summary>Scroll-forward action of the scroll layout (Java <c>ScrollTabsForwardAction</c> instance).</summary>
    private ScrollTabsForwardAction? m_scrollForwardAction;

    /// <summary>Scroll-backward action of the scroll layout (Java <c>ScrollTabsBackwardAction</c> instance).</summary>
    private ScrollTabsBackwardAction? m_scrollBackwardAction;

    /// <summary>Bounds of the tab area computed by the last layout (Java computed them while laying the pane out).</summary>
    private Rectangle m_tabAreaBounds;

    /// <summary>Bounds of the content area computed by the last layout.</summary>
    private Rectangle m_contentBounds;

    /// <summary>Bounds of the scroll-forward button computed by the last scroll layout.</summary>
    private Rectangle m_scrollForwardBounds;

    /// <summary>Bounds of the scroll-backward button computed by the last scroll layout.</summary>
    private Rectangle m_scrollBackwardBounds;

    /// <summary>X offsets of one torn-edge segment (Java <c>xCropLen</c>).</summary>
    private readonly int[] m_xCropLen = [1, 1, 0, 0, 1, 1, 2, 2];

    /// <summary>Y offsets of one torn-edge segment (Java <c>yCropLen</c>).</summary>
    private readonly int[] m_yCropLen = [0, 3, 3, 6, 6, 9, 9, 12];

    /******	Construction ****************************************************/

    /// <summary>
    /// Creates the tabbed-pane helper (Java's implicit default constructor of <c>AdempiereTabbedPaneUI</c>).
    /// </summary>
    public AdempiereTabbedPaneUI()
    {
    }

    /// <summary>
    /// Creates the helper for a pane (Java <c>createUI(JComponent)</c>). Java's UI factory returns a new instance per
    /// component; the port keeps that contract so tab state is never shared between panes.
    /// </summary>
    /// <param name="tabPane">the pane that will be painted (unused, as in Java).</param>
    /// <returns>the new helper.</returns>
    public static AdempiereTabbedPaneUI CreateUI(CTabbedPane tabPane) => new();

    /// <summary>
    /// Whether tab icons are painted (Java <c>isTabIconsEnabled</c>, i.e. <c>Options.isTabIconsEnabled</c>). The JGoodies
    /// <c>Options</c> holder has no counterpart, so the flag is exposed here for the client.
    /// </summary>
    public static bool IsTabIconsEnabled
    {
        get => s_isTabIconsEnabled;
        set => s_isTabIconsEnabled = value;
    }

    /// <summary>The installed pane; throws when the helper is used before <see cref="InstallUI"/> (Java's <c>tabPane</c>).</summary>
    protected CTabbedPane TabPane => m_tabPane
        ?? throw new InvalidOperationException("AdempiereTabbedPaneUI is not installed for a tabbed pane.");

    /// <summary>The installed pane, or <see langword="null"/> (Java <c>tabPane</c>).</summary>
    protected CTabbedPane? InstalledTabPane => m_tabPane;

    /// <summary>The tab placement of the installed pane (Java <c>tabPane.getTabPlacement()</c>).</summary>
    protected int TabPlacement => TabPane.GetTabPlacement();

    /// <summary>The tab rectangles in pane coordinates (Java <c>rects</c>).</summary>
    public Rectangle[] TabRects => m_rects;

    /// <summary>Number of tab runs of the last layout (Java <c>runCount</c>).</summary>
    public int RunCount => m_runCount;

    /// <summary>Run that holds the selected tab, or -1 (Java <c>selectedRun</c>).</summary>
    public int SelectedRun => m_selectedRun;

    /// <summary>Width of the widest tab of the last layout (Java <c>maxTabWidth</c>).</summary>
    public int MaxTabWidth => m_maxTabWidth;

    /// <summary>Height of the tallest tab of the last layout (Java <c>maxTabHeight</c>).</summary>
    public int MaxTabHeight => m_maxTabHeight;

    /// <summary>Tab-area bounds of the last layout (the geometry Java applied to the tab area).</summary>
    public Rectangle TabAreaBounds => m_tabAreaBounds;

    /// <summary>Content-area bounds of the last layout (the geometry Java applied to the tab content).</summary>
    public Rectangle ContentBounds => m_contentBounds;

    /// <summary>Bounds of the scroll-forward button of the last scroll layout.</summary>
    public Rectangle ScrollForwardBounds => m_scrollForwardBounds;

    /// <summary>Bounds of the scroll-backward button of the last scroll layout.</summary>
    public Rectangle ScrollBackwardBounds => m_scrollBackwardBounds;

    /// <summary>The scrollable-tab support, or <see langword="null"/> (Java <c>tabScroller</c>).</summary>
    public ScrollableTabSupport? TabScroller => m_tabScroller;

    /// <summary>The current renderer, or <see langword="null"/> (Java <c>renderer</c>).</summary>
    private AbstractRenderer? Renderer => m_renderer;

    /******	Installation ****************************************************/

    /// <summary>
    /// Installs the helper on a pane (Java <c>installUI(JComponent)</c>): records the pane, creates the layout manager,
    /// installs the components/defaults/listeners/keyboard actions, reads the three client properties and creates the
    /// renderer. Java's super call is inlined because there is no base class.
    /// </summary>
    /// <param name="c">the pane to paint.</param>
    public virtual void InstallUI(CTabbedPane c)
    {
        ArgumentNullException.ThrowIfNull(c);

        m_tabPane = c;
        m_layout = CreateLayoutManager();
        InstallComponents();
        InstallDefaults();
        InstallListeners();
        InstallKeyboardActions();

        m_embeddedTabs = AsBool(ClientProperties.Get(c, EMBEDDED_TABS_KEY));
        m_noContentBorder = AsBool(ClientProperties.Get(c, NO_CONTENT_BORDER_KEY));
        m_hideIfOneTab = AsBool(ClientProperties.Get(c, global::Adempiere.Plaf.AdempiereLookAndFeel.HIDE_IF_ONE_TAB));
        m_renderer = CreateRenderer(c);
    }

    /// <summary>
    /// Uninstalls the helper from its pane (Java <c>uninstallUI(JComponent)</c>): drops the renderer, the listeners, the
    /// defaults and the scroll components, and forgets the pane.
    /// </summary>
    /// <param name="c">the pane (unused, as in Java).</param>
    public virtual void UninstallUI(CTabbedPane c)
    {
        ArgumentNullException.ThrowIfNull(c);

        m_renderer = null;
        UninstallKeyboardActions();
        UninstallListeners();
        UninstallDefaults();
        UninstallComponents();
        m_layout = null;
        m_tabPane = null;
    }

    /// <summary>
    /// Creates and installs the scrollable-tab support when the scroll layout is active (Java <c>installComponents()</c>).
    /// Java adds the viewport to the pane; the port keeps the support object, which owns the viewport geometry.
    /// </summary>
    protected virtual void InstallComponents()
    {
        if (ScrollableTabLayoutEnabled() && m_tabScroller is null)
        {
            m_tabScroller = new ScrollableTabSupport(this, TabPane.GetTabPlacement());
        }
    }

    /// <summary>
    /// Removes the scrollable-tab support (Java <c>uninstallComponents()</c>). The port has no child controls to remove, so
    /// this drops the support object and with it the viewport/button state.
    /// </summary>
    protected virtual void UninstallComponents()
    {
        if (ScrollableTabLayoutEnabled())
        {
            m_tabScroller = null;
        }
    }

    /// <summary>
    /// Installs the defaults of the tabbed pane (Java <c>installDefaults()</c>, the union of
    /// <c>BasicTabbedPaneUI.installDefaults</c> and <c>MetalTabbedPaneUI.installDefaults</c>): the tab colours, the gap, the
    /// insets and the run overlay. Missing <c>TabbedPane.*</c> entries fall back to the active theme, because the ported
    /// look-and-feels publish only <c>TabbedPane.font</c> and <c>TabbedPane.selectHighlight</c>.
    /// </summary>
    protected virtual void InstallDefaults()
    {
        var theme = CompiereLookAndFeel.GetCurrentTheme();

        //	Java: LookAndFeel.installColorsAndFont(tabPane, "TabbedPane.background", "TabbedPane.foreground",
        //	"TabbedPane.font") - WinForms paints no delegate background; the pane's own BackColor/ForeColor/Font are used.
        m_tabAreaBackground = GetColor("TabbedPane.tabAreaBackground", theme.GetControl());
        m_selectColor = UIManager.GetColor("TabbedPane.selected");
        m_selectHighlight = GetColor("TabbedPane.selectHighlight", theme.GetPrimaryControlHighlight());
        m_highlight = GetColor("TabbedPane.light", theme.GetControlHighlight());
        m_lightHighlight = GetColor("TabbedPane.highlight", theme.GetControlHighlight());
        m_shadow = GetColor("TabbedPane.shadow", theme.GetControlShadow());
        m_darkShadow = GetColor("TabbedPane.darkShadow", theme.GetControlDarkShadow());
        m_focus = GetColor("TabbedPane.focus", theme.GetFocusColor());

        m_textIconGap = GetInt("TabbedPane.textIconGap", 4);
        m_tabInsets = GetPadding("TabbedPane.tabInsets", Inset(1, 6, 1, 6));
        m_selectedTabPadInsets = GetPadding("TabbedPane.selectedTabPadInsets", Inset(1, 1, 1, 1));
        m_tabAreaInsets = GetPadding("TabbedPane.tabAreaInsets", Inset(3, 2, 0, 2));
        m_contentBorderInsets = GetPadding("TabbedPane.contentBorderInsets", Inset(2, 2, 3, 3));

        //	Java's UI table supplies 2 for the Plastic theme these renderers were written against; Metal supplies 0. The
        //	renderers subtract 2 for the top/bottom runs, so 2 keeps the runs touching instead of overlapping.
        m_tabRunOverlay = GetInt("TabbedPane.tabRunOverlay", 2);

        m_calcRect = new Rectangle(0, 0, 0, 0);
    }

    /// <summary>
    /// Drops the defaults (Java <c>uninstallDefaults()</c>). Java nulls the colour and inset fields; the port resets them to
    /// the same theme fallbacks <see cref="InstallDefaults"/> uses, so a stray paint after uninstall never reads stale
    /// colours from a former look-and-feel.
    /// </summary>
    protected virtual void UninstallDefaults()
    {
        var theme = CompiereLookAndFeel.GetCurrentTheme();
        m_shadow = theme.GetControlShadow();
        m_darkShadow = theme.GetControlDarkShadow();
        m_highlight = theme.GetControlHighlight();
        m_lightHighlight = theme.GetControlHighlight();
        m_focus = theme.GetFocusColor();
        m_selectColor = null;
        m_tabAreaBackground = theme.GetControl();
        m_tabInsets = Inset(1, 6, 1, 6);
        m_selectedTabPadInsets = Inset(1, 1, 1, 1);
        m_tabAreaInsets = Inset(3, 2, 0, 2);
        m_contentBorderInsets = Inset(2, 2, 3, 3);
        m_tabRunOverlay = 2;
        m_textIconGap = 4;
    }

    /// <summary>
    /// Installs the listeners (Java <c>installListeners()</c>): the change listener becomes the pane's
    /// <see cref="TabControl.SelectedIndexChanged"/> handler; the property-change handler is created but has no event to
    /// attach to (see <see cref="NotifyPropertyChange"/>). Java's JDK-1.4 mouse-listener relocation is kept as a documented
    /// comment because <c>LookUtils.IS_JAVA_1_4</c> is <see langword="false"/> and the port has no Swing
    /// <c>MouseListener</c>.
    /// </summary>
    protected virtual void InstallListeners()
    {
        m_changeListener = CreateChangeListener();
        m_propertyChangeHandler = CreatePropertyChangeListener();

        //	Java: tabPane.addChangeListener(tabChangeListener) - WinForms raises an event instead.
        TabPane.SelectedIndexChanged += OnSelectedIndexChanged;

        //	Java: if ((mouseListener != null) && LookUtils.IS_JAVA_1_4) { if (scrollableTabLayoutEnabled())
        //	{ tabPane.removeMouseListener(mouseListener); tabScroller.tabPanel.addMouseListener(mouseListener); } }
        //	The constant is false on every supported JDK, so the relocation never ran; the port installs no mouse listener.
        _ = IS_JAVA_1_4;
    }

    /// <summary>
    /// Removes the listeners again (Java <c>uninstallListeners()</c>): the selection handler is detached and the ported
    /// handler objects are dropped.
    /// </summary>
    protected virtual void UninstallListeners()
    {
        if (m_tabPane is not null)
        {
            m_tabPane.SelectedIndexChanged -= OnSelectedIndexChanged;
        }

        //	Java: the JDK-1.4 mouse-listener removal, guarded by LookUtils.IS_JAVA_1_4 - never taken, see InstallListeners.
        _ = IS_JAVA_1_4;

        m_changeListener = null;
        m_propertyChangeHandler = null;
        m_visibleComponent = null;
    }

    /// <summary>
    /// Installs the keyboard actions (Java <c>installKeyboardActions()</c>): with the scroll layout the superclass's
    /// <c>scrollTabsForwardAction</c>/<c>scrollTabsBackwardAction</c> entries are replaced by the nested actions and set on the
    /// scroll buttons. A WinForms control has no <c>ActionMap</c> and no input map, so the port creates the same action
    /// objects and hands them to the scroll support; the owner can invoke them from its key handling (like
    /// <see cref="CTabbedPane.ProcessCmdKey"/> does for the tab mnemonics).
    /// </summary>
    protected virtual void InstallKeyboardActions()
    {
        if (ScrollableTabLayoutEnabled())
        {
            m_scrollForwardAction = new ScrollTabsForwardAction(this);
            m_scrollBackwardAction = new ScrollTabsBackwardAction(this);
            m_tabScroller?.SetScrollActions(m_scrollForwardAction, m_scrollBackwardAction);
        }
    }

    /// <summary>
    /// Removes the keyboard actions (Java <c>uninstallKeyboardActions()</c>): the ported actions are dropped and the scroll
    /// support forgets them.
    /// </summary>
    protected virtual void UninstallKeyboardActions()
    {
        m_tabScroller?.SetScrollActions(null, null);
        m_scrollForwardAction = null;
        m_scrollBackwardAction = null;
    }

    /// <summary>
    /// Reports a Swing-style property change to the ported handler (Java's
    /// <c>PropertyChangeListener.propertyChange</c>, which Swing called for <c>tabPlacement</c>, the JGoodies client
    /// properties and <see cref="global::Adempiere.Plaf.AdempiereLookAndFeel.HIDE_IF_ONE_TAB"/>).
    /// </summary>
    /// <param name="propertyName">the property name (Java <c>e.getPropertyName()</c>).</param>
    /// <param name="newValue">the new value (Java <c>e.getNewValue()</c>).</param>
    public virtual void NotifyPropertyChange(string? propertyName, object? newValue)
        => m_propertyChangeHandler?.PropertyChange(propertyName, newValue);

    /// <summary>
    /// Reports a tab-selection change to the ported handler (Java's <c>ChangeListener.stateChanged</c>; the port already
    /// subscribes it to <see cref="TabControl.SelectedIndexChanged"/>).
    /// </summary>
    public virtual void NotifyStateChanged() => m_changeListener?.StateChanged();

    /// <summary>
    /// Handles the control's selection event and forwards it to the ported change handler.
    /// </summary>
    /// <param name="sender">the pane.</param>
    /// <param name="e">the event arguments (unused).</param>
    private void OnSelectedIndexChanged(object? sender, EventArgs e)
    {
        m_changeListener?.StateChanged();

        var selected = TabPane.SelectedIndex;
        m_visibleComponent = selected >= 0 ? GetComponentAt(selected) : null;
    }

    /// <summary>
    /// Answers whether the content border is suppressed (Java <c>hasNoContentBorder()</c>).
    /// </summary>
    /// <returns><see langword="true"/> when no content border is painted.</returns>
    private bool HasNoContentBorder() => m_noContentBorder == true;

    /// <summary>
    /// Answers whether the embedded tab style is active (Java <c>hasEmbeddedTabs()</c>).
    /// </summary>
    /// <returns><see langword="true"/> for minimal decoration.</returns>
    private bool HasEmbeddedTabs() => m_embeddedTabs == true;

    /// <summary>
    /// Answers whether a sole tab is hidden (Java <c>isHideIfOneTab()</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the single tab collapses to zero size.</returns>
    private bool IsHideIfOneTab() => m_hideIfOneTab == true;

    /// <summary>
    /// Creates the renderer for the pane's placement and style (Java <c>createRenderer(JTabbedPane)</c>).
    /// </summary>
    /// <param name="tabbedPane">the pane.</param>
    /// <returns>the renderer.</returns>
    private AbstractRenderer CreateRenderer(CTabbedPane tabbedPane)
        => HasEmbeddedTabs()
            ? AbstractRenderer.CreateEmbeddedRenderer(tabbedPane)
            : AbstractRenderer.CreateRenderer(tabbedPane);

    /// <summary>
    /// Creates the property-change handler (Java <c>createPropertyChangeListener()</c>, which returns the extended
    /// <see cref="MyPropertyChangeHandler"/> instead of the Basic handler).
    /// </summary>
    /// <returns>the handler.</returns>
    protected virtual MyPropertyChangeHandler CreatePropertyChangeListener() => new(this);

    /// <summary>
    /// Creates the change handler (Java <c>createChangeListener()</c>).
    /// </summary>
    /// <returns>the handler.</returns>
    protected virtual TabSelectionHandler CreateChangeListener() => new(this);

    /// <summary>
    /// Re-lays the pane out and repaints it (Java <c>doLayout()</c>): <c>revalidate</c> -> <see cref="Control.PerformLayout"/>
    /// and <c>repaint</c> -> <see cref="Control.Invalidate()"/>.
    /// </summary>
    private void DoLayout()
    {
        TabPane.PerformLayout();
        TabPane.Invalidate();
    }

    /// <summary>
    /// Recreates the renderer and the scroll buttons after a tab-placement change and re-lays the pane out (Java
    /// <c>tabPlacementChanged()</c>).
    /// </summary>
    private void TabPlacementChanged()
    {
        m_renderer = CreateRenderer(TabPane);
        if (ScrollableTabLayoutEnabled())
        {
            m_tabScroller?.CreateButtons();
        }

        DoLayout();
    }

    /// <summary>
    /// Updates the embedded-tabs property, the renderer and the layout (Java <c>embeddedTabsPropertyChanged(Boolean)</c>).
    /// </summary>
    /// <param name="newValue">the new value.</param>
    private void EmbeddedTabsPropertyChanged(bool? newValue)
    {
        m_embeddedTabs = newValue;
        m_renderer = CreateRenderer(TabPane);
        DoLayout();
    }

    /// <summary>
    /// Updates the no-content-border property and repaints (Java <c>noContentBorderPropertyChanged(Boolean)</c>).
    /// </summary>
    /// <param name="newValue">the new value.</param>
    private void NoContentBorderPropertyChanged(bool? newValue)
    {
        m_noContentBorder = newValue;
        TabPane.Invalidate();
    }

    /******	Painting ********************************************************/

    /// <summary>
    /// Paints the tabbed pane (Java <c>paint(Graphics, JComponent)</c>): lays the tabs out, paints the tab area (unless the
    /// scroll layout paints it itself) and then the content border. This is the method an owner-draw handler calls.
    /// </summary>
    /// <param name="g">the graphics context of the pane, in pane client coordinates.</param>
    public virtual void Paint(Graphics g)
    {
        ArgumentNullException.ThrowIfNull(g);

        var pane = TabPane;
        var selectedIndex = pane.SelectedIndex;
        var tabPlacement = pane.GetTabPlacement();

        EnsureCurrentLayout();

        //	Paint the tab area. If scrollable tabs are enabled, the tab area is painted by the scrollable tab panel.
        if (!ScrollableTabLayoutEnabled())
        {
            PaintTabArea(g, tabPlacement, selectedIndex);
        }

        //	Paint the content border.
        PaintContentBorder(g, tabPlacement, selectedIndex);
    }

    /// <summary>
    /// Paints one tab (Java <c>paintTab(Graphics, int, Rectangle[], int, Rectangle, Rectangle)</c>): the cropped-tab clip for
    /// the scroll layout, the background, the border, the label and the focus indicator.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="rects">the tab rectangles.</param>
    /// <param name="tabIndex">the tab to paint.</param>
    /// <param name="iconRect">receives the icon rectangle.</param>
    /// <param name="textRect">receives the text rectangle.</param>
    protected virtual void PaintTab(Graphics g, int tabPlacement, Rectangle[] rects, int tabIndex,
        ref Rectangle iconRect, ref Rectangle textRect)
    {
        var tabRect = rects[tabIndex];
        var pane = TabPane;
        var selectedIndex = pane.SelectedIndex;
        var isSelected = selectedIndex == tabIndex;
        Point[]? cropShape = null;
        GraphicsState? save = null;
        var cropx = 0;
        var cropy = 0;

        if (ScrollableTabLayoutEnabled() && m_tabScroller is not null)
        {
            //	Render visual for a cropped tab edge.
            var viewRect = m_tabScroller.Viewport.GetViewRect();
            int cropline;
            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                case SwingConstants.RIGHT:
                    cropline = viewRect.Y + viewRect.Height;
                    if (tabRect.Y < cropline && tabRect.Y + tabRect.Height > cropline)
                    {
                        cropShape = CreateCroppedTabClip(tabPlacement, tabRect, cropline);
                        cropx = tabRect.X;
                        cropy = cropline - 1;
                    }

                    break;
                case SwingConstants.TOP:
                case SwingConstants.BOTTOM:
                default:
                    cropline = viewRect.X + viewRect.Width;
                    if (tabRect.X < cropline && tabRect.X + tabRect.Width > cropline)
                    {
                        cropShape = CreateCroppedTabClip(tabPlacement, tabRect, cropline);
                        cropx = cropline - 1;
                        cropy = tabRect.Y;
                    }

                    break;
            }

            if (cropShape is not null)
            {
                //	Java: save = g.getClip(); g2.clip(cropShape) - a Swing Shape clip is a GraphicsState here.
                save = g.Save();
                SetClip(g, cropShape);
            }
        }

        PaintTabBackground(g, tabPlacement, tabIndex, tabRect.X, tabRect.Y, tabRect.Width, tabRect.Height,
            isSelected);
        PaintTabBorder(g, tabPlacement, tabIndex, tabRect.X, tabRect.Y, tabRect.Width, tabRect.Height, isSelected);

        var title = GetTitleAt(tabIndex);
        var font = pane.Font;
        var metrics = GetFontMetrics();
        var icon = GetIconForTab(tabIndex);

        LayoutLabel(tabPlacement, metrics, tabIndex, title, icon, tabRect, ref iconRect, ref textRect, isSelected);
        //	Java (AdempiereTabbedPaneUI.java:689-755): the label is centred by layoutCompoundLabel and then nudged by
        //	getTabLabelShiftX/Y (renderer: x +1, y 0 selected / -1 unselected); paintText draws at textRect.x / baseline.
        //	No full-tab expansion: that was a deviation from the Java layout.
        PaintText(g, tabPlacement, font, metrics, tabIndex, title, textRect, isSelected);
        PaintIcon(g, tabPlacement, tabIndex, icon, iconRect, isSelected);
        PaintFocusIndicator(g, tabPlacement, rects, tabIndex, iconRect, textRect, isSelected);

        if (cropShape is not null)
        {
            PaintCroppedTabEdge(g, tabPlacement, tabIndex, isSelected, cropx, cropy);
            if (save is not null)
            {
                g.Restore(save);
            }
        }
    }

    /// <summary>
    /// Creates the torn-edge clip of a tab that is cropped by the scroll viewport (Java <c>createCroppedTabClip</c>). The
    /// pattern of the torn edge is defined by <see cref="m_xCropLen"/>/<see cref="m_yCropLen"/> and repeated every
    /// <see cref="CROP_SEGMENT"/> pixels.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabRect">the tab rectangle.</param>
    /// <param name="cropline">the viewport edge that crops the tab.</param>
    /// <returns>the polygon as a point array (Java returned a <c>Polygon</c>).</returns>
    private Point[] CreateCroppedTabClip(int tabPlacement, Rectangle tabRect, int cropline)
    {
        int rlen;
        int start;
        int end;
        int ostart;

        switch (tabPlacement)
        {
            case SwingConstants.LEFT:
            case SwingConstants.RIGHT:
                rlen = tabRect.Width;
                start = tabRect.X;
                end = tabRect.X + tabRect.Width;
                ostart = tabRect.Y;
                break;
            case SwingConstants.TOP:
            case SwingConstants.BOTTOM:
            default:
                rlen = tabRect.Height;
                start = tabRect.Y;
                end = tabRect.Y + tabRect.Height;
                ostart = tabRect.X;
                break;
        }

        var rcnt = rlen / CROP_SEGMENT;
        if (rlen % CROP_SEGMENT > 0)
        {
            rcnt++;
        }

        var npts = 2 + (rcnt * 8);
        var xp = new int[npts];
        var yp = new int[npts];
        var pcnt = 0;

        xp[pcnt] = ostart;
        yp[pcnt++] = end;
        xp[pcnt] = ostart;
        yp[pcnt++] = start;
        for (var i = 0; i < rcnt; i++)
        {
            for (var j = 0; j < m_xCropLen.Length; j++)
            {
                xp[pcnt] = cropline - m_xCropLen[j];
                yp[pcnt] = start + (i * CROP_SEGMENT) + m_yCropLen[j];
                if (yp[pcnt] >= end)
                {
                    yp[pcnt] = end;
                    pcnt++;
                    break;
                }

                pcnt++;
            }
        }

        var points = new Point[pcnt];
        if (tabPlacement is SwingConstants.TOP or SwingConstants.BOTTOM)
        {
            for (var i = 0; i < pcnt; i++)
            {
                points[i] = new Point(xp[i], yp[i]);
            }

            return points;
        }

        //	LEFT or RIGHT: the polygon is transposed.
        for (var i = 0; i < pcnt; i++)
        {
            points[i] = new Point(yp[i], xp[i]);
        }

        return points;
    }

    /// <summary>
    /// Paints the torn edge that shows a tab is cropped in the viewport (Java <c>paintCroppedTabEdge</c>), used only by the
    /// scroll tab layout.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="isSelected">whether the tab is selected (unused, as in Java).</param>
    /// <param name="x">the crop x origin.</param>
    /// <param name="y">the crop y origin.</param>
    private void PaintCroppedTabEdge(Graphics g, int tabPlacement, int tabIndex, bool isSelected, int x, int y)
    {
        _ = isSelected;

        switch (tabPlacement)
        {
            case SwingConstants.LEFT:
            case SwingConstants.RIGHT:
            {
                var xx = x;
                while (xx <= x + m_rects[tabIndex].Width)
                {
                    for (var i = 0; i < m_xCropLen.Length; i += 2)
                    {
                        DrawLine(g, m_shadow, xx + m_yCropLen[i], y - m_xCropLen[i],
                            xx + m_yCropLen[i + 1] - 1, y - m_xCropLen[i + 1]);
                    }

                    xx += CROP_SEGMENT;
                }

                break;
            }
            case SwingConstants.TOP:
            case SwingConstants.BOTTOM:
            default:
            {
                var yy = y;
                while (yy <= y + m_rects[tabIndex].Height)
                {
                    for (var i = 0; i < m_xCropLen.Length; i += 2)
                    {
                        DrawLine(g, m_shadow, x - m_xCropLen[i], yy + m_yCropLen[i],
                            x - m_xCropLen[i + 1], yy + m_yCropLen[i + 1] - 1);
                    }

                    yy += CROP_SEGMENT;
                }

                break;
            }
        }
    }

    /// <summary>
    /// Makes sure the tab rectangles describe the pane's current size (Java <c>ensureCurrentLayout()</c>). Java validated the
    /// pane and fell back to <c>layout.calculateLayoutInfo()</c> when it had no peer; the port has no Swing validity state -
    /// a WinForms control lays out on demand - so the tab rectangles are always recalculated from the current client size.
    /// </summary>
    protected virtual void EnsureCurrentLayout()
    {
        if (m_tabPane is null)
        {
            return;
        }

        m_layout ??= CreateLayoutManager();
        m_layout.CalculateLayoutInfo();
    }

    /// <summary>
    /// Returns the tab index that intersects the given point, or -1 (Java <c>tabForCoordinate</c>).
    /// </summary>
    /// <param name="pane">the pane (unused, as in Java).</param>
    /// <param name="x">the x coordinate in pane space.</param>
    /// <param name="y">the y coordinate in pane space.</param>
    /// <returns>the tab index, or -1.</returns>
    public virtual int TabForCoordinate(CTabbedPane pane, int x, int y)
    {
        _ = pane;

        EnsureCurrentLayout();
        var point = new Point(x, y);

        if (ScrollableTabLayoutEnabled() && m_tabScroller is not null)
        {
            point = TranslatePointToTabPanel(x, y, point);
            var viewRect = m_tabScroller.Viewport.GetViewRect();
            if (!viewRect.Contains(point))
            {
                return -1;
            }
        }

        var tabCount = TabPane.TabPages.Count;
        for (var i = 0; i < tabCount; i++)
        {
            if (m_rects[i].Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Returns the tab index that intersects the given point, or -1 (convenience overload of Java's
    /// <c>tabForCoordinate</c>).
    /// </summary>
    /// <param name="x">the x coordinate in pane space.</param>
    /// <param name="y">the y coordinate in pane space.</param>
    /// <returns>the tab index, or -1.</returns>
    public int TabForCoordinate(int x, int y) => TabForCoordinate(TabPane, x, y);

    /// <summary>
    /// Copies the bounds of a tab into <paramref name="dest"/> (Java <c>getTabBounds(int, Rectangle)</c>), translating the
    /// scroll viewport position when the scroll layout is active.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="dest">the rectangle to fill.</param>
    /// <returns>the filled rectangle.</returns>
    protected virtual Rectangle GetTabBounds(int tabIndex, Rectangle dest)
    {
        dest.Width = m_rects[tabIndex].Width;
        dest.Height = m_rects[tabIndex].Height;

        if (ScrollableTabLayoutEnabled() && m_tabScroller is not null)
        {
            //	SCROLL_TAB_LAYOUT: translate the coordinates by the viewport location and view position.
            var vpp = m_tabScroller.Viewport.GetLocation();
            var viewp = m_tabScroller.Viewport.GetViewPosition();
            dest.X = m_rects[tabIndex].X + vpp.X - viewp.X;
            dest.Y = m_rects[tabIndex].Y + vpp.Y - viewp.Y;
        }
        else
        {
            //	WRAP_TAB_LAYOUT.
            dest.X = m_rects[tabIndex].X;
            dest.Y = m_rects[tabIndex].Y;
        }

        return dest;
    }

    /// <summary>
    /// Returns the bounds of a tab in pane coordinates (Java <c>getTabBounds(JTabbedPane, int)</c>, which answers a new
    /// <c>Rectangle</c>).
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the tab bounds.</returns>
    public Rectangle GetTabBounds(int tabIndex) => GetTabBounds(tabIndex, Rectangle.Empty);

    /// <summary>
    /// Returns the index of the tab closest to the given location; the tab may not contain the point (Java
    /// <c>getClosestTab</c>).
    /// </summary>
    /// <param name="x">the x coordinate.</param>
    /// <param name="y">the y coordinate.</param>
    /// <returns>the closest tab index.</returns>
    private int GetClosestTab(int x, int y)
    {
        var min = 0;
        var tabCount = Math.Min(m_rects.Length, TabPane.TabPages.Count);
        var max = tabCount;
        var tabPlacement = TabPane.GetTabPlacement();
        var useX = tabPlacement is SwingConstants.TOP or SwingConstants.BOTTOM;
        var want = useX ? x : y;

        while (min != max)
        {
            var current = (max + min) / 2;
            int minLoc;
            int maxLoc;

            if (useX)
            {
                minLoc = m_rects[current].X;
                maxLoc = minLoc + m_rects[current].Width;
            }
            else
            {
                minLoc = m_rects[current].Y;
                maxLoc = minLoc + m_rects[current].Height;
            }

            if (want < minLoc)
            {
                max = current;
                if (min == max)
                {
                    return Math.Max(0, current - 1);
                }
            }
            else if (want >= maxLoc)
            {
                min = current;
                if (max - min <= 1)
                {
                    return Math.Max(current + 1, tabCount - 1);
                }
            }
            else
            {
                return current;
            }
        }

        return min;
    }

    /// <summary>
    /// Translates a point from pane space to the space of the scrollable tab panel (Java
    /// <c>translatePointToTabPanel</c>), used by the scroll layout only.
    /// </summary>
    /// <param name="srcx">the source x.</param>
    /// <param name="srcy">the source y.</param>
    /// <param name="dest">the destination point (Java mutated it and returned it).</param>
    /// <returns>the translated point.</returns>
    private Point TranslatePointToTabPanel(int srcx, int srcy, Point dest)
    {
        if (m_tabScroller is null)
        {
            dest.X = srcx;
            dest.Y = srcy;
            return dest;
        }

        var vpp = m_tabScroller.Viewport.GetLocation();
        var viewp = m_tabScroller.Viewport.GetViewPosition();
        dest.X = srcx - vpp.X + viewp.X;
        dest.Y = srcy - vpp.Y + viewp.Y;
        return dest;
    }

    /// <summary>
    /// Paints all tab runs from back to front, then the selected tab (Java
    /// <c>paintTabArea(Graphics, int, int)</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="selectedIndex">the selected tab.</param>
    protected virtual void PaintTabArea(Graphics g, int tabPlacement, int selectedIndex)
    {
        var tabCount = TabPane.TabPages.Count;
        var iconRect = Rectangle.Empty;
        var textRect = Rectangle.Empty;
        var clipRect = Rectangle.Round(g.VisibleClipBounds);

        //	Paint tabRuns of tabs from back to front.
        for (var i = m_runCount - 1; i >= 0; i--)
        {
            var start = m_tabRuns[i];
            var next = m_tabRuns[i == m_runCount - 1 ? 0 : i + 1];
            var end = next != 0 ? next - 1 : tabCount - 1;
            for (var j = end; j >= start; j--)
            {
                if (j != selectedIndex && m_rects[j].IntersectsWith(clipRect))
                {
                    PaintTab(g, tabPlacement, m_rects, j, ref iconRect, ref textRect);
                }
            }
        }

        //	Paint the selected tab if it is in the front run, since it may overlap other tabs.
        if (selectedIndex >= 0 && m_rects[selectedIndex].IntersectsWith(clipRect))
        {
            PaintTab(g, tabPlacement, m_rects, selectedIndex, ref iconRect, ref textRect);
        }
    }

    /// <summary>
    /// Lays the icon and the text of a tab out (Java <c>layoutLabel</c>). Unlike the Basic implementation this copy centres
    /// vertical runs that carry both an icon and a text, shifts the label by the renderer's nudges and pads a selected tab
    /// before measuring.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="metrics">the font metrics.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="title">the title.</param>
    /// <param name="icon">the icon, or <see langword="null"/>.</param>
    /// <param name="tabRect">the tab rectangle.</param>
    /// <param name="iconRect">receives the icon rectangle.</param>
    /// <param name="textRect">receives the text rectangle.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void LayoutLabel(int tabPlacement, FontMetrics metrics, int tabIndex, string? title,
        Image? icon, Rectangle tabRect, ref Rectangle iconRect, ref Rectangle textRect, bool isSelected)
    {
        iconRect = Rectangle.Empty;
        textRect = Rectangle.Empty;

        //	Fix of issue #4: Java put the HTML view into the "html" client property while measuring. The port has no
        //	javax.swing.text.View (GetTextViewForTab always answers null).
        var view = GetTextViewForTab(tabIndex);
        if (view is not null)
        {
            ClientProperties.Put(TabPane, "html", view);
        }

        var calcRectangle = tabRect;
        if (isSelected)
        {
            var calcInsets = GetSelectedTabPadInsets(tabPlacement);
            calcRectangle.X += calcInsets.Left;
            calcRectangle.Y += calcInsets.Top;
            calcRectangle.Width -= calcInsets.Left + calcInsets.Right;
            calcRectangle.Height -= calcInsets.Bottom + calcInsets.Top;
        }

        var xNudge = GetTabLabelShiftX(tabPlacement, tabIndex, isSelected);
        var yNudge = GetTabLabelShiftY(tabPlacement, tabIndex, isSelected);

        if (tabPlacement is SwingConstants.RIGHT or SwingConstants.LEFT
            && icon is not null && !string.IsNullOrEmpty(title))
        {
            LabelLayout.LayoutCompoundLabel(metrics, title, icon, SwingConstants.CENTER, SwingConstants.LEFT,
                SwingConstants.CENTER, SwingConstants.TRAILING, calcRectangle, ref iconRect, ref textRect,
                m_textIconGap);
            xNudge += 4;
        }
        else
        {
            LabelLayout.LayoutCompoundLabel(metrics, title, icon, SwingConstants.CENTER, SwingConstants.CENTER,
                SwingConstants.CENTER, SwingConstants.TRAILING, calcRectangle, ref iconRect, ref textRect,
                m_textIconGap);
            iconRect.Y += calcRectangle.Height % 2;
        }

        //	Fix of issue #4: Java removed the "html" client property again.
        ClientProperties.Remove(TabPane, "html");

        iconRect.X += xNudge;
        iconRect.Y += yNudge;
        textRect.X += xNudge;
        textRect.Y += yNudge;
    }

    /// <summary>
    /// Answers the icon of a tab (Java <c>getIconForTab(int)</c>): <see langword="null"/> when icons are globally disabled
    /// and the tab has a title, otherwise the page's image from the pane's image list.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the icon, or <see langword="null"/>.</returns>
    protected virtual Image? GetIconForTab(int tabIndex)
    {
        var title = GetTitleAt(tabIndex);
        var hasTitle = !string.IsNullOrEmpty(title);
        return !s_isTabIconsEnabled && hasTitle ? null : GetIconAt(tabIndex);
    }

    /// <summary>
    /// Creates the layout manager of the pane (Java <c>createLayoutManager()</c>): the scroll layout for
    /// <see cref="CTabbedPane.SCROLL_TAB_LAYOUT"/>, the wrap layout otherwise.
    /// </summary>
    /// <returns>the layout.</returns>
    protected virtual TabbedPaneLayout CreateLayoutManager()
        => TabPane.GetTabLayoutPolicy() == CTabbedPane.SCROLL_TAB_LAYOUT
            ? new TabbedPaneScrollLayout(this)
            : new TabbedPaneLayout(this);

    /// <summary>
    /// Whether the scrollable tab layout is active (Java <c>scrollableTabLayoutEnabled()</c>, which tested
    /// <c>tabPane.getLayout() instanceof TabbedPaneScrollLayout</c>).
    /// </summary>
    /// <returns><see langword="true"/> for the scroll layout.</returns>
    private bool ScrollableTabLayoutEnabled() => m_layout is TabbedPaneScrollLayout;

    /// <summary>
    /// Whether a tab belongs to the first run (Java <c>isTabInFirstRun</c>).
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns><see langword="true"/> when the tab is in run 0.</returns>
    protected virtual bool IsTabInFirstRun(int tabIndex)
        => GetRunForTab(TabPane.TabPages.Count, tabIndex) == 0;

    /// <summary>
    /// Paints the border around the content area (Java <c>paintContentBorder</c>): fills the content region and lets the
    /// renderer draw the four edges, broken around the selected tab where needed.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="selectedIndex">the selected tab.</param>
    protected virtual void PaintContentBorder(Graphics g, int tabPlacement, int selectedIndex)
    {
        var pane = TabPane;
        var client = pane.ClientRectangle;
        var insets = GetInsets(pane);

        var width = client.Width;
        var height = client.Height;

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
            case SwingConstants.TOP:
            default:
                y += CalculateTabAreaHeight(tabPlacement, m_runCount, m_maxTabHeight);
                h -= y - insets.Top;
                break;
        }

        //	Fill the region behind the content area. Java used `selectColor == null ? tabPane.getBackground() : selectColor`;
        //	the port fills with the CompiereColor background when one is set, because WinForms' BackColor is only its flat
        //	colour.
        if (m_selectColor is null)
        {
            FillWithBackground(g, pane, x, y, w, h);
        }
        else
        {
            FillRect(g, m_selectColor.Value, x, y, w, h);
        }

        var selRect = selectedIndex < 0 ? Rectangle.Empty : GetTabBounds(selectedIndex, m_calcRect);
        var drawBroken = selectedIndex >= 0 && IsTabInFirstRun(selectedIndex);
        var isContentBorderPainted = !HasNoContentBorder();

        //	It sounds odd to call paintContentBorder with isContentBorderPainted false, but in this case the part of the
        //	border touching the tab area is still painted, so let the renderer decide.
        if (m_renderer is not null)
        {
            m_renderer.PaintContentBorderTopEdge(g, x, y, w, h, drawBroken, selRect, isContentBorderPainted);
            m_renderer.PaintContentBorderLeftEdge(g, x, y, w, h, drawBroken, selRect, isContentBorderPainted);
            m_renderer.PaintContentBorderBottomEdge(g, x, y, w, h, drawBroken, selRect, isContentBorderPainted);
            m_renderer.PaintContentBorderRightEdge(g, x, y, w, h, drawBroken, selRect, isContentBorderPainted);
        }
    }

    /******	Delegation to the renderer *************************************/

    /// <summary>
    /// Returns the insets (that is, the width) of the content border (Java <c>getContentBorderInsets</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the insets.</returns>
    protected virtual Padding GetContentBorderInsets(int tabPlacement)
        => m_renderer?.GetContentBorderInsets(m_contentBorderInsets) ?? m_contentBorderInsets;

    /// <summary>
    /// Returns the amount by which the tab area is inset (Java <c>getTabAreaInsets</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the insets.</returns>
    protected virtual Padding GetTabAreaInsets(int tabPlacement)
    {
        //	Java: super.getTabAreaInsets(tabPlacement) rotates the top-placement insets for the target placement into the
        //	Basic scratch field and hands them to the renderer.
        m_currentTabAreaInsets = RotateInsets(m_tabAreaInsets, tabPlacement);
        return m_renderer?.GetTabAreaInsets(m_currentTabAreaInsets) ?? m_currentTabAreaInsets;
    }

    /// <summary>
    /// Returns the amount by which the label is shifted horizontally (Java <c>getTabLabelShiftX</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    /// <returns>the shift.</returns>
    protected virtual int GetTabLabelShiftX(int tabPlacement, int tabIndex, bool isSelected)
        => m_renderer?.GetTabLabelShiftX(tabIndex, isSelected) ?? 0;

    /// <summary>
    /// Returns the amount by which the label is shifted vertically (Java <c>getTabLabelShiftY</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    /// <returns>the shift.</returns>
    protected virtual int GetTabLabelShiftY(int tabPlacement, int tabIndex, bool isSelected)
        => m_renderer?.GetTabLabelShiftY(tabIndex, isSelected) ?? 0;

    /// <summary>
    /// Returns the amount by which two runs overlap (Java <c>getTabRunOverlay</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the overlay.</returns>
    protected virtual int GetTabRunOverlay(int tabPlacement)
        => m_renderer?.GetTabRunOverlay(m_tabRunOverlay) ?? m_tabRunOverlay;

    /// <summary>
    /// Whether the given run is padded to use as much space as the wider runs (Java <c>shouldPadTabRun</c>, whose
    /// superclass answers <c>runCount &gt; 1 &amp;&amp; run &lt; runCount - 1</c> as in Metal).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="run">the run.</param>
    /// <returns><see langword="true"/> when the run is padded.</returns>
    protected virtual bool ShouldPadTabRun(int tabPlacement, int run)
    {
        var aPriori = m_runCount > 1 && run < m_runCount - 1;
        return m_renderer?.ShouldPadTabRun(run, aPriori) ?? aPriori;
    }

    /// <summary>
    /// Returns the amount by which a run is indented, to make the diagonal lines of the tabs align (Java
    /// <c>getTabRunIndent</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="run">the run.</param>
    /// <returns>the indent.</returns>
    protected virtual int GetTabRunIndent(int tabPlacement, int run)
        => m_renderer?.GetTabRunIndent(run) ?? 0;

    /// <summary>
    /// Returns the insets of a tab (Java <c>getTabInsets</c>), including the Adempiere hierarchical-tab indent: a tab whose
    /// content component carries the <see cref="AdempiereLookAndFeel.TABLEVEL"/> client property is indented ten pixels per
    /// level when the tabs are on the left.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the insets.</returns>
    protected virtual Padding GetTabInsets(int tabPlacement, int tabIndex)
    {
        var insets = m_renderer?.GetTabInsets(tabIndex, m_tabInsets) ?? m_tabInsets;

        //	Adempiere hierarchical tab.
        var level = GetTabLevel(tabIndex);
        if (level != 0 && tabPlacement == SwingConstants.LEFT)
        {
            insets.Left += level * 10;
        }

        return insets;
    }

    /// <summary>
    /// Returns the additional insets of the selected tab, which raises it over the others (Java
    /// <c>getSelectedTabPadInsets</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the insets.</returns>
    protected virtual Padding GetSelectedTabPadInsets(int tabPlacement)
    {
        //	Java: super.getSelectedTabPadInsets(tabPlacement) rotated the pad insets into the Basic scratch field.
        m_currentPadInsets = RotateInsets(m_selectedTabPadInsets, tabPlacement);
        return m_renderer?.GetSelectedTabPadInsets() ?? m_currentPadInsets;
    }

    /// <summary>
    /// Draws the rectangle around the tab label that indicates keyboard focus (Java <c>paintFocusIndicator</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="rectangles">the tab rectangles.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="iconRect">the icon rectangle.</param>
    /// <param name="textRect">the text rectangle.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintFocusIndicator(Graphics g, int tabPlacement, Rectangle[] rectangles, int tabIndex,
        Rectangle iconRect, Rectangle textRect, bool isSelected)
        => m_renderer?.PaintFocusIndicator(g, rectangles, tabIndex, iconRect, textRect, isSelected);

    /// <summary>
    /// Fills the background of a tab so that overlapping tabs are handled correctly (Java <c>paintTabBackground</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="x">the x origin.</param>
    /// <param name="y">the y origin.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintTabBackground(Graphics g, int tabPlacement, int tabIndex, int x, int y, int w, int h,
        bool isSelected)
        => m_renderer?.PaintTabBackground(g, tabIndex, x, y, w, h, isSelected);

    /// <summary>
    /// Paints the border of one tab; the bounds are the tab's, and the renderer may paint outside them (Java
    /// <c>paintTabBorder</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="x">the x origin.</param>
    /// <param name="y">the y origin.</param>
    /// <param name="w">the width.</param>
    /// <param name="h">the height.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintTabBorder(Graphics g, int tabPlacement, int tabIndex, int x, int y, int w, int h,
        bool isSelected)
        => m_renderer?.PaintTabBorder(g, tabIndex, x, y, w, h, isSelected);

    /// <summary>
    /// Whether the tab runs should be rotated so the selected run touches the content (Java <c>shouldRotateTabRuns</c>);
    /// this implementation never rotates.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns><see langword="false"/>.</returns>
    protected virtual bool ShouldRotateTabRuns(int tabPlacement)
    {
        _ = tabPlacement;
        return false;
    }

    /// <summary>
    /// Moves the focus to the component of the visible tab (Java <c>requestFocusForVisibleComponent</c>): the component
    /// itself when it can take the focus, otherwise its first focusable descendant (Java fell back to
    /// <c>JComponent.requestDefaultFocus</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the focus moved.</returns>
    private bool RequestFocusForVisibleComponent()
    {
        var visibleComponent = GetVisibleComponent();
        if (visibleComponent is null)
        {
            return false;
        }

        if (visibleComponent.CanFocus && visibleComponent.Focus())
        {
            return true;
        }

        return FocusFirstDescendant(visibleComponent);
    }

    /// <summary>
    /// Focuses the first focusable child of a container (the port's stand-in for
    /// <c>JComponent.requestDefaultFocus</c>).
    /// </summary>
    /// <param name="container">the container.</param>
    /// <returns><see langword="true"/> when a child took the focus.</returns>
    private static bool FocusFirstDescendant(Control container)
    {
        foreach (Control child in container.Controls)
        {
            if (child.CanFocus && child.Focus())
            {
                return true;
            }

            if (FocusFirstDescendant(child))
            {
                return true;
            }
        }

        return false;
    }

    /******	Nested listeners (Java inner classes) ***************************/

    /// <summary>
    /// Reacts to a tab-selection change (Java inner class <c>TabSelectionHandler</c>, a <c>ChangeListener</c>): re-lays the
    /// pane out, repaints it and, for the scroll layout, scrolls the selected tab into view.
    /// </summary>
    protected sealed class TabSelectionHandler
    {
        /// <summary>The helper that installed the handler.</summary>
        private readonly AdempiereTabbedPaneUI m_owner;

        /// <summary>Scratch rectangle for the scroll-into-view call (Java field <c>rect</c>).</summary>
        private Rectangle m_rect = Rectangle.Empty;

        /// <summary>Creates the handler for a helper (Java's implicit inner-class constructor).</summary>
        /// <param name="owner">the helper.</param>
        public TabSelectionHandler(AdempiereTabbedPaneUI owner) => m_owner = owner;

        /// <summary>
        /// Handles the selection change (Java <c>stateChanged(ChangeEvent)</c>). The event source is the installed pane.
        /// </summary>
        public void StateChanged()
        {
            var pane = m_owner.TabPane;
            pane.PerformLayout();
            pane.Invalidate();

            if (pane.GetTabLayoutPolicy() == CTabbedPane.SCROLL_TAB_LAYOUT && m_owner.m_tabScroller is not null)
            {
                var index = pane.SelectedIndex;
                if (index < m_owner.m_rects.Length && index != -1)
                {
                    m_rect = m_owner.m_rects[index];
                    var viewPosition = m_owner.m_tabScroller.Viewport.GetViewPosition();
                    if (m_rect.X < viewPosition.X)
                    {
                        m_rect.X -= m_owner.GetTabsOverlay();
                    }
                    else
                    {
                        m_rect.X += m_owner.GetTabsOverlay();
                    }

                    m_owner.m_tabScroller.TabPanel.ScrollRectToVisible(m_rect);
                }
            }
        }
    }

    /// <summary>
    /// Catches and handles property-change events (Java inner class <c>MyPropertyChangeHandler</c>, which extends
    /// <c>BasicTabbedPaneUI.PropertyChangeHandler</c>): the tab placement, the JGoodies embedded-tabs/no-content-border
    /// properties and <see cref="global::Adempiere.Plaf.AdempiereLookAndFeel.HIDE_IF_ONE_TAB"/>. The owner calls <see cref="PropertyChange"/>
    /// because a WinForms control raises no property-change events.
    /// </summary>
    protected sealed class MyPropertyChangeHandler
    {
        /// <summary>The helper that installed the handler.</summary>
        private readonly AdempiereTabbedPaneUI m_owner;

        /// <summary>Creates the handler for a helper (Java's implicit inner-class constructor).</summary>
        /// <param name="owner">the helper.</param>
        public MyPropertyChangeHandler(AdempiereTabbedPaneUI owner) => m_owner = owner;

        /// <summary>
        /// Handles one property change (Java <c>propertyChange(PropertyChangeEvent)</c>).
        /// </summary>
        /// <param name="propertyName">the property name (Java <c>e.getPropertyName()</c>).</param>
        /// <param name="newValue">the new value (Java <c>e.getNewValue()</c>).</param>
        public void PropertyChange(string? propertyName, object? newValue)
        {
            if (propertyName is null)
            {
                return;
            }

            //	Java: super.propertyChange(e) - the Basic handler maintained the HTML views for the "html", "mnemonicAt",
            //	"displayedMnemonicIndexAt" and "indexForTitle" properties. The port draws the titles itself and has no
            //	javax.swing.text.View, so there is nothing to keep.

            if (propertyName == "tabPlacement")
            {
                m_owner.TabPlacementChanged();
                return;
            }

            if (propertyName == EMBEDDED_TABS_KEY)
            {
                m_owner.EmbeddedTabsPropertyChanged(AsBool(newValue));
                return;
            }

            if (propertyName == NO_CONTENT_BORDER_KEY)
            {
                m_owner.NoContentBorderPropertyChanged(AsBool(newValue));
                return;
            }

            if (propertyName == global::Adempiere.Plaf.AdempiereLookAndFeel.HIDE_IF_ONE_TAB)
            {
                m_owner.m_hideIfOneTab = AsBool(newValue);
            }
        }
    }

    /******	Layout (Java inner classes TabbedPaneLayout / TabbedPaneScrollLayout) */

    /// <summary>
    /// Does all the layout work and stores the result in the tab rectangles (Java inner class <c>TabbedPaneLayout</c>, a
    /// <c>BasicTabbedPaneUI.TabbedPaneLayout</c> that also implements <c>LayoutManager</c>). The port keeps the complete
    /// computation and exposes the resulting tab-area, content and scroll-button rectangles; applying them to child
    /// controls is WinForms' own layout job, because a <see cref="TabPage"/> content is <see cref="DockStyle.Fill"/>.
    /// </summary>
    protected class TabbedPaneLayout
    {
        /// <summary>The helper that installed the layout.</summary>
        protected readonly AdempiereTabbedPaneUI m_owner;

        /// <summary>Creates the layout for a helper (Java's implicit inner-class constructor).</summary>
        /// <param name="owner">the helper.</param>
        public TabbedPaneLayout(AdempiereTabbedPaneUI owner) => m_owner = owner;

        /// <summary>
        /// Recalculates the tab rectangles (Java <c>calculateLayoutInfo()</c>).
        /// </summary>
        public virtual void CalculateLayoutInfo()
        {
            var tabCount = m_owner.TabPane.TabPages.Count;
            m_owner.AssureRectsCreated(tabCount);
            CalculateTabRects(m_owner.TabPane.GetTabPlacement(), tabCount);
        }

        /// <summary>
        /// Partitions the tabs into runs and computes every tab rectangle (Java <c>calculateTabRects</c>). This copy keeps
        /// the Adempiere changes: it tracks the position inside the current run instead of relying on physical positions,
        /// and it indents hierarchical tabs by their <see cref="AdempiereLookAndFeel.TABLEVEL"/>.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="tabCount">the number of tabs.</param>
        protected virtual void CalculateTabRects(int tabPlacement, int tabCount)
        {
            var pane = m_owner.TabPane;
            var metrics = m_owner.GetFontMetrics();
            var size = pane.ClientSize;
            var insets = GetInsets(pane);
            var theTabAreaInsets = m_owner.GetTabAreaInsets(tabPlacement);
            var fontHeight = metrics.Height;
            var selectedIndex = pane.SelectedIndex;
            int theTabRunOverlay;
            int i;
            int j;
            int x;
            int y;
            int returnAt;
            var verticalTabRuns = tabPlacement is SwingConstants.LEFT or SwingConstants.RIGHT;
            var leftToRight = m_owner.IsLeftToRight();

            //	Calculate the bounds within which a tab run must fit.
            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                    m_owner.m_maxTabWidth = m_owner.CalculateMaxTabWidth(tabPlacement);
                    x = insets.Left + theTabAreaInsets.Left;
                    y = insets.Top + theTabAreaInsets.Top;
                    returnAt = size.Height - (insets.Bottom + theTabAreaInsets.Bottom);
                    break;
                case SwingConstants.RIGHT:
                    m_owner.m_maxTabWidth = m_owner.CalculateMaxTabWidth(tabPlacement);
                    x = size.Width - insets.Right - theTabAreaInsets.Right - m_owner.m_maxTabWidth;
                    y = insets.Top + theTabAreaInsets.Top;
                    returnAt = size.Height - (insets.Bottom + theTabAreaInsets.Bottom);
                    break;
                case SwingConstants.BOTTOM:
                    m_owner.m_maxTabHeight = m_owner.CalculateMaxTabHeight(tabPlacement);
                    x = insets.Left + theTabAreaInsets.Left;
                    y = size.Height - insets.Bottom - theTabAreaInsets.Bottom - m_owner.m_maxTabHeight;
                    returnAt = size.Width - (insets.Right + theTabAreaInsets.Right);
                    break;
                case SwingConstants.TOP:
                default:
                    m_owner.m_maxTabHeight = m_owner.CalculateMaxTabHeight(tabPlacement);
                    x = insets.Left + theTabAreaInsets.Left;
                    y = insets.Top + theTabAreaInsets.Top;
                    returnAt = size.Width - (insets.Right + theTabAreaInsets.Right);
                    break;
            }

            theTabRunOverlay = m_owner.GetTabRunOverlay(tabPlacement);

            m_owner.m_runCount = 0;
            m_owner.m_selectedRun = -1;

            //	Keeps track of where we are in the current run; this avoids relying on fragile positioning information to
            //	find out whether the active tab is the first in its run.
            var tabInRun = -1;

            //	Make a copy of returnAt for the current run and modify that, so returnAt may still be used later on.
            var runReturnAt = returnAt;

            if (tabCount == 0)
            {
                return;
            }

            if (tabCount == 1 && m_owner.IsHideIfOneTab())
            {
                m_owner.m_rects[0].Height = 0;
                m_owner.m_rects[0].Width = 0;
                m_owner.m_rects[0].X = 0;
                m_owner.m_rects[0].Y = 0;
                return;
            }

            //	Run through the tabs and partition them into runs.
            for (i = 0; i < tabCount; i++)
            {
                tabInRun++;

                if (!verticalTabRuns)
                {
                    //	Tabs on TOP or BOTTOM.
                    if (i > 0)
                    {
                        m_owner.m_rects[i].X = m_owner.m_rects[i - 1].X + m_owner.m_rects[i - 1].Width;
                    }
                    else
                    {
                        m_owner.m_tabRuns[0] = 0;
                        m_owner.m_runCount = 1;
                        m_owner.m_maxTabWidth = 0;
                        m_owner.m_rects[i].X = x;
                    }

                    m_owner.m_rects[i].Width = m_owner.CalculateTabWidth(tabPlacement, i, metrics);
                    m_owner.m_maxTabWidth = Math.Max(m_owner.m_maxTabWidth, m_owner.m_rects[i].Width);

                    //	Never move a tab down a run if it is the first in the run: even if there is not enough room, moving
                    //	it to a fresh line will not help.
                    if (tabInRun != 0 && m_owner.m_rects[i].X + m_owner.m_rects[i].Width > runReturnAt)
                    {
                        if (m_owner.m_runCount > m_owner.m_tabRuns.Length - 1)
                        {
                            m_owner.ExpandTabRunsArray();
                        }

                        //	Just created a new run, adjust some counters.
                        tabInRun = 0;
                        m_owner.m_tabRuns[m_owner.m_runCount] = i;
                        m_owner.m_runCount++;
                        m_owner.m_rects[i].X = x;
                        runReturnAt -= 2 * m_owner.GetTabRunIndent(tabPlacement, m_owner.m_runCount);
                    }

                    //	Initialise the y position in case there is just one run.
                    m_owner.m_rects[i].Y = y;
                    m_owner.m_rects[i].Height = m_owner.m_maxTabHeight;
                }
                else
                {
                    //	Tabs on LEFT or RIGHT.
                    if (i > 0)
                    {
                        m_owner.m_rects[i].Y = m_owner.m_rects[i - 1].Y + m_owner.m_rects[i - 1].Height;
                    }
                    else
                    {
                        m_owner.m_tabRuns[0] = 0;
                        m_owner.m_runCount = 1;
                        m_owner.m_maxTabHeight = 0;
                        m_owner.m_rects[i].Y = y;
                    }

                    m_owner.m_rects[i].Height = m_owner.CalculateTabHeight(tabPlacement, i, fontHeight);
                    m_owner.m_maxTabHeight = Math.Max(m_owner.m_maxTabHeight, m_owner.m_rects[i].Height);

                    //	Never move a tab over a run if it is the first in the run.
                    if (tabInRun != 0 && m_owner.m_rects[i].Y + m_owner.m_rects[i].Height > runReturnAt)
                    {
                        if (m_owner.m_runCount > m_owner.m_tabRuns.Length - 1)
                        {
                            m_owner.ExpandTabRunsArray();
                        }

                        m_owner.m_tabRuns[m_owner.m_runCount] = i;
                        m_owner.m_runCount++;
                        m_owner.m_rects[i].Y = y;
                        tabInRun = 0;
                        runReturnAt -= 2 * m_owner.GetTabRunIndent(tabPlacement, m_owner.m_runCount);
                    }

                    //	Initialise the x position in case there is just one column.
                    m_owner.m_rects[i].X = x;
                    m_owner.m_rects[i].Width = m_owner.m_maxTabWidth;
                }

                //	Adempiere hierarchical tab.
                var level = m_owner.GetTabLevel(i);
                if (level != 0)
                {
                    if (tabPlacement == SwingConstants.LEFT)
                    {
                        m_owner.m_rects[i].X += level * 10;
                    }

                    m_owner.m_rects[i].Width -= level * 10;
                }

                if (i == selectedIndex)
                {
                    m_owner.m_selectedRun = m_owner.m_runCount - 1;
                }
            }

            if (m_owner.m_runCount > 1)
            {
                //	Re-distribute the tabs in case the last run has leftover space. Java's call is commented out because the
                //	last line is flush left already:
                //	normalizeTabRuns(tabPlacement, tabCount, verticalTabRuns ? y : x, returnAt);
                //	selectedRun does not need recalculating when it did not change.
                //	Rotate the run array so that the selected run is first.
                if (m_owner.ShouldRotateTabRuns(tabPlacement))
                {
                    RotateTabRuns(tabPlacement, m_owner.m_selectedRun);
                }
            }

            //	Step through the runs from back to front to calculate the tab positions and to pad the runs appropriately.
            for (i = m_owner.m_runCount - 1; i >= 0; i--)
            {
                var start = m_owner.m_tabRuns[i];
                var next = m_owner.m_tabRuns[i == m_owner.m_runCount - 1 ? 0 : i + 1];
                var end = next != 0 ? next - 1 : tabCount - 1;
                var indent = m_owner.GetTabRunIndent(tabPlacement, i);

                if (!verticalTabRuns)
                {
                    for (j = start; j <= end; j++)
                    {
                        m_owner.m_rects[j].Y = y;
                        m_owner.m_rects[j].X += indent;

                        //	Java tried to make the tab-run indent symmetric here; the code is commented out:
                        //	rect.width -= 2 * indent + 20;
                    }

                    if (m_owner.ShouldPadTabRun(tabPlacement, i))
                    {
                        PadTabRun(tabPlacement, start, end, returnAt - 2 * indent);
                    }

                    if (tabPlacement == SwingConstants.BOTTOM)
                    {
                        y -= m_owner.m_maxTabHeight - theTabRunOverlay;
                    }
                    else
                    {
                        y += m_owner.m_maxTabHeight - theTabRunOverlay;
                    }
                }
                else
                {
                    for (j = start; j <= end; j++)
                    {
                        m_owner.m_rects[j].X = x;
                        m_owner.m_rects[j].Y += indent;
                    }

                    if (m_owner.ShouldPadTabRun(tabPlacement, i))
                    {
                        PadTabRun(tabPlacement, start, end, returnAt - 2 * indent);
                    }

                    if (tabPlacement == SwingConstants.RIGHT)
                    {
                        x -= m_owner.m_maxTabWidth - theTabRunOverlay;
                    }
                    else
                    {
                        x += m_owner.m_maxTabWidth - theTabRunOverlay;
                    }
                }
            }

            //	Pad the selected tab so that it appears raised in front.
            PadSelectedTab(tabPlacement, selectedIndex);

            //	If right to left and the tab placement is top or bottom, flip the x positions and adjust by the widths.
            if (!leftToRight && !verticalTabRuns)
            {
                var rightMargin = size.Width - (insets.Right + theTabAreaInsets.Right);
                for (i = 0; i < tabCount; i++)
                {
                    m_owner.m_rects[i].X = rightMargin - m_owner.m_rects[i].X - m_owner.m_rects[i].Width
                                           + m_owner.GetTabsOverlay();
                }
            }
        }

        /// <summary>
        /// Pads the selected tab with the selected-tab pad insets so it appears raised (Java <c>padSelectedTab</c>,
        /// overridden to keep the JDK 5.0 behaviour on JDK 6.0).
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="selectedIndex">the selected tab, or -1.</param>
        protected virtual void PadSelectedTab(int tabPlacement, int selectedIndex)
        {
            if (selectedIndex < 0)
            {
                return;
            }

            var padInsets = m_owner.GetSelectedTabPadInsets(tabPlacement);
            m_owner.m_rects[selectedIndex].X -= padInsets.Left;
            m_owner.m_rects[selectedIndex].Width += padInsets.Left + padInsets.Right;
            m_owner.m_rects[selectedIndex].Y -= padInsets.Top;
            m_owner.m_rects[selectedIndex].Height += padInsets.Top + padInsets.Bottom;
        }

        /// <summary>
        /// Pads a run to the given maximum width (Java <c>padTabRun</c>, a <c>BasicTabbedPaneUI</c> helper this class calls
        /// through <c>super</c>): the leftover space of the run is distributed over its tabs and the last tab takes the
        /// remainder.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="start">the first tab of the run.</param>
        /// <param name="end">the last tab of the run.</param>
        /// <param name="max">the maximum extent of the run.</param>
        protected virtual void PadTabRun(int tabPlacement, int start, int end, int max)
        {
            if (tabPlacement is not (SwingConstants.TOP or SwingConstants.BOTTOM))
            {
                return;
            }

            var runWidth = 0;
            for (var i = start; i <= end; i++)
            {
                runWidth += m_owner.m_rects[i].Width;
            }

            if (runWidth >= max || end <= start)
            {
                return;
            }

            var extraSpace = (max - runWidth) / (end - start + 1);
            for (var i = start; i < end; i++)
            {
                m_owner.m_rects[i].Width += extraSpace;
            }

            //	The last tab takes the remainder so the run really reaches the maximum.
            m_owner.m_rects[end].Width += (max - runWidth) - (extraSpace * (end - start));
        }

        /// <summary>
        /// Rotates the run array so that the selected run is first (Java <c>rotateTabRuns</c>, a <c>BasicTabbedPaneUI</c>
        /// helper). This class never rotates (<see cref="ShouldRotateTabRuns"/> answers <see langword="false"/>), so the
        /// method exists for the documented behaviour only.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="selectedRun">the selected run.</param>
        protected virtual void RotateTabRuns(int tabPlacement, int selectedRun)
        {
            _ = tabPlacement;

            if (m_owner.m_runCount <= 1 || selectedRun <= 0)
            {
                return;
            }

            var rotated = new int[m_owner.m_runCount];
            for (var i = 0; i < m_owner.m_runCount; i++)
            {
                rotated[i] = m_owner.m_tabRuns[(selectedRun + i) % m_owner.m_runCount];
            }

            Array.Copy(rotated, m_owner.m_tabRuns, m_owner.m_runCount);
        }

        /// <summary>
        /// Returns the preferred size of the pane, content plus tab area (Java <c>preferredLayoutSize</c>).
        /// </summary>
        /// <returns>the size.</returns>
        public virtual Size PreferredLayoutSize() => CalculateSize(false);

        /// <summary>
        /// Returns the minimum size of the pane, content plus tab area (Java <c>minimumLayoutSize</c>).
        /// </summary>
        /// <returns>the size.</returns>
        public virtual Size MinimumLayoutSize() => CalculateSize(true);

        /// <summary>
        /// Computes the preferred or minimum size of the pane (Java <c>calculateSize</c>): the largest tab content plus the
        /// tab area, the content border and the pane insets.
        /// </summary>
        /// <param name="minimum">whether the minimum size is wanted.</param>
        /// <returns>the size.</returns>
        protected virtual Size CalculateSize(bool minimum)
        {
            var pane = m_owner.TabPane;
            var tabPlacement = pane.GetTabPlacement();
            var insets = GetInsets(pane);
            var contentInsets = m_owner.GetContentBorderInsets(tabPlacement);
            var tabAreaInsets = m_owner.GetTabAreaInsets(tabPlacement);

            var height = 0;
            var width = 0;
            var cWidth = 0;
            var cHeight = 0;

            //	Determine the size required to display the largest child in each dimension.
            for (var i = 0; i < pane.TabPages.Count; i++)
            {
                var component = m_owner.GetComponentAt(i);
                if (component is null)
                {
                    continue;
                }

                var size = minimum
                    ? (component.MinimumSize.IsEmpty ? component.GetPreferredSize(Size.Empty) : component.MinimumSize)
                    : component.GetPreferredSize(Size.Empty);                cHeight = Math.Max(size.Height, cHeight);
                cWidth = Math.Max(size.Width, cWidth);
            }

            width += cWidth;
            height += cHeight;

            //	Add the space the tabs need, based on the size needed for the largest child plus the content border.
            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                case SwingConstants.RIGHT:
                    height = Math.Max(height, m_owner.CalculateMaxTabHeight(tabPlacement));
                    width += PreferredTabAreaWidth(tabPlacement,
                        height - tabAreaInsets.Top - tabAreaInsets.Bottom);
                    break;
                case SwingConstants.TOP:
                case SwingConstants.BOTTOM:
                default:
                    width = Math.Max(width, m_owner.CalculateMaxTabWidth(tabPlacement));
                    height += PreferredTabAreaHeight(tabPlacement,
                        width - tabAreaInsets.Left - tabAreaInsets.Right);
                    break;
            }

            return new Size(
                width + insets.Left + insets.Right + contentInsets.Left + contentInsets.Right,
                height + insets.Bottom + insets.Top + contentInsets.Top + contentInsets.Bottom);
        }

        /// <summary>
        /// Returns the height of the tab area needed for horizontal tabs (Java <c>preferredTabAreaHeight</c>): the number of
        /// rows the tabs wrap into times the row height.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="width">the available width.</param>
        /// <returns>the height.</returns>
        protected virtual int PreferredTabAreaHeight(int tabPlacement, int width)
        {
            var metrics = m_owner.GetFontMetrics();
            var tabCount = m_owner.TabPane.TabPages.Count;
            var total = 0;
            if (tabCount > 0)
            {
                var rows = 1;
                var x = 0;
                var maxTabHeight = m_owner.CalculateMaxTabHeight(tabPlacement);

                for (var i = 0; i < tabCount; i++)
                {
                    var tabWidth = m_owner.CalculateTabWidth(tabPlacement, i, metrics);

                    if (x != 0 && x + tabWidth > width)
                    {
                        rows++;
                        x = 0;
                    }

                    x += tabWidth;
                }

                total = m_owner.CalculateTabAreaHeight(tabPlacement, rows, maxTabHeight);
            }

            return total;
        }

        /// <summary>
        /// Returns the width of the tab area needed for vertical tabs (Java <c>preferredTabAreaWidth</c>): the number of
        /// columns the tabs wrap into times the column width.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="height">the available height.</param>
        /// <returns>the width.</returns>
        protected virtual int PreferredTabAreaWidth(int tabPlacement, int height)
        {
            var metrics = m_owner.GetFontMetrics();
            var tabCount = m_owner.TabPane.TabPages.Count;
            var total = 0;
            if (tabCount > 0)
            {
                var columns = 1;
                var y = 0;
                var fontHeight = metrics.Height;

                m_owner.m_maxTabWidth = m_owner.CalculateMaxTabWidth(tabPlacement);

                for (var i = 0; i < tabCount; i++)
                {
                    var tabHeight = m_owner.CalculateTabHeight(tabPlacement, i, fontHeight);

                    if (y != 0 && y + tabHeight > height)
                    {
                        columns++;
                        y = 0;
                    }

                    y += tabHeight;
                }

                total = m_owner.CalculateTabAreaWidth(tabPlacement, columns, m_owner.m_maxTabWidth);
            }

            return total;
        }

        /// <summary>
        /// Lays the pane out (Java <c>layoutContainer</c>): recalculates the tab rectangles, shows the selected component and
        /// computes the content rectangle. WinForms performs the actual child layout, so the port records the tab-area and
        /// content rectangles for the owner-draw handler instead of calling <c>setBounds</c> on every child.
        /// </summary>
        public virtual void LayoutContainer()
        {
            var pane = m_owner.TabPane;
            var tabPlacement = pane.GetTabPlacement();
            var insets = GetInsets(pane);
            var selectedIndex = pane.SelectedIndex;
            var visibleComponent = m_owner.GetVisibleComponent();

            CalculateLayoutInfo();

            Control? selectedComponent = null;
            if (selectedIndex < 0)
            {
                if (visibleComponent is not null)
                {
                    //	The last tab was removed, so remove the component.
                    m_owner.SetVisibleComponent(null);
                }
            }
            else
            {
                selectedComponent = m_owner.GetComponentAt(selectedIndex);
            }

            var contentInsets = m_owner.GetContentBorderInsets(tabPlacement);
            var shouldChangeFocus = false;

            //	In order to allow programs to use a single component as the display for multiple tabs, the visible component
            //	is not changed when the currently selected tab has a null component.
            if (selectedComponent is not null)
            {
                if (!ReferenceEquals(selectedComponent, visibleComponent) && visibleComponent is not null
                    && visibleComponent.ContainsFocus)
                {
                    shouldChangeFocus = true;
                }

                m_owner.SetVisibleComponent(selectedComponent);
            }

            var bounds = pane.ClientRectangle;
            var totalTabWidth = 0;
            var totalTabHeight = 0;
            int cx;
            int cy;
            int cw;
            int ch;

            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                    totalTabWidth = m_owner.CalculateTabAreaWidth(tabPlacement, m_owner.m_runCount,
                        m_owner.m_maxTabWidth);
                    cx = insets.Left + totalTabWidth + contentInsets.Left;
                    cy = insets.Top + contentInsets.Top;
                    break;
                case SwingConstants.RIGHT:
                    totalTabWidth = m_owner.CalculateTabAreaWidth(tabPlacement, m_owner.m_runCount,
                        m_owner.m_maxTabWidth);
                    cx = insets.Left + contentInsets.Left;
                    cy = insets.Top + contentInsets.Top;
                    break;
                case SwingConstants.BOTTOM:
                    totalTabHeight = m_owner.CalculateTabAreaHeight(tabPlacement, m_owner.m_runCount,
                        m_owner.m_maxTabHeight);
                    cx = insets.Left + contentInsets.Left;
                    cy = insets.Top + contentInsets.Top;
                    break;
                case SwingConstants.TOP:
                default:
                    totalTabHeight = m_owner.CalculateTabAreaHeight(tabPlacement, m_owner.m_runCount,
                        m_owner.m_maxTabHeight);
                    cx = insets.Left + contentInsets.Left;
                    cy = insets.Top + totalTabHeight + contentInsets.Top;
                    break;
            }

            cw = bounds.Width - totalTabWidth - insets.Left - insets.Right - contentInsets.Left
                 - contentInsets.Right;
            ch = bounds.Height - totalTabHeight - insets.Top - insets.Bottom - contentInsets.Top
                 - contentInsets.Bottom;

            m_owner.m_contentBounds = new Rectangle(cx, cy, cw, ch);
            m_owner.m_tabAreaBounds = tabPlacement switch
            {
                SwingConstants.LEFT => new Rectangle(insets.Left, insets.Top, totalTabWidth,
                    bounds.Height - insets.Top - insets.Bottom),
                SwingConstants.RIGHT => new Rectangle(bounds.Width - insets.Right - totalTabWidth, insets.Top,
                    totalTabWidth, bounds.Height - insets.Top - insets.Bottom),
                SwingConstants.BOTTOM => new Rectangle(insets.Left, bounds.Height - insets.Bottom - totalTabHeight,
                    bounds.Width - insets.Left - insets.Right, totalTabHeight),
                _ => new Rectangle(insets.Left, insets.Top, bounds.Width - insets.Left - insets.Right,
                    totalTabHeight),
            };

            if (shouldChangeFocus && !m_owner.RequestFocusForVisibleComponent())
            {
                pane.Focus();
            }
        }
    }

    /// <summary>
    /// The scroll-tab layout (Java inner class <c>TabbedPaneScrollLayout</c>): keeps all tabs in one run and lets the
    /// viewport scroll them, placing the two scroll buttons.
    /// </summary>
    protected sealed class TabbedPaneScrollLayout : TabbedPaneLayout
    {
        /// <summary>Creates the scroll layout for a helper.</summary>
        /// <param name="owner">the helper.</param>
        public TabbedPaneScrollLayout(AdempiereTabbedPaneUI owner)
            : base(owner)
        {
        }

        /// <summary>
        /// Returns the height of the tab area (Java <c>preferredTabAreaHeight</c>): a single row, because the scroll layout
        /// never wraps.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="width">the available width.</param>
        /// <returns>the height.</returns>
        protected override int PreferredTabAreaHeight(int tabPlacement, int width)
        {
            _ = width;
            return m_owner.CalculateMaxTabHeight(tabPlacement);
        }

        /// <summary>
        /// Returns the width of the tab area (Java <c>preferredTabAreaWidth</c>): a single column, because the scroll layout
        /// never wraps.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="height">the available height.</param>
        /// <returns>the width.</returns>
        protected override int PreferredTabAreaWidth(int tabPlacement, int height)
        {
            _ = height;
            return m_owner.CalculateMaxTabWidth(tabPlacement);
        }

        /// <summary>
        /// Lays the scrollable pane out (Java <c>layoutContainer</c>): the tab area, the viewport, the two scroll buttons and
        /// the content area. Java iterated the pane's children and called <c>setBounds</c> on the viewport and the buttons;
        /// the port computes exactly the same rectangles and records them on the scroll support, because a WinForms
        /// <see cref="TabControl"/> owns its children.
        /// </summary>
        public override void LayoutContainer()
        {
            var pane = m_owner.TabPane;
            var tabPlacement = pane.GetTabPlacement();
            var tabCount = pane.TabPages.Count;
            var insets = GetInsets(pane);
            var selectedIndex = pane.SelectedIndex;
            var visibleComponent = m_owner.GetVisibleComponent();

            CalculateLayoutInfo();

            if (selectedIndex < 0)
            {
                if (visibleComponent is not null)
                {
                    //	The last tab was removed, so remove the component.
                    m_owner.SetVisibleComponent(null);
                }

                return;
            }

            var selectedComponent = m_owner.GetComponentAt(selectedIndex);
            var shouldChangeFocus = false;

            if (selectedComponent is not null)
            {
                if (!ReferenceEquals(selectedComponent, visibleComponent) && visibleComponent is not null
                    && visibleComponent.ContainsFocus)
                {
                    shouldChangeFocus = true;
                }

                m_owner.SetVisibleComponent(selectedComponent);
            }

            int tx;
            int ty;
            int tw;
            int th; // tab area bounds
            int cx;
            int cy;
            int cw;
            int ch; // content area bounds
            var contentInsets = m_owner.GetContentBorderInsets(tabPlacement);
            var bounds = pane.ClientRectangle;

            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                    //	Calculate the tab area bounds.
                    tw = m_owner.CalculateTabAreaWidth(tabPlacement, m_owner.m_runCount, m_owner.m_maxTabWidth);
                    th = bounds.Height - insets.Top - insets.Bottom;
                    tx = insets.Left;
                    ty = insets.Top;

                    //	Calculate the content area bounds.
                    cx = tx + tw + contentInsets.Left;
                    cy = ty + contentInsets.Top;
                    cw = bounds.Width - insets.Left - insets.Right - tw - contentInsets.Left
                         - contentInsets.Right;
                    ch = bounds.Height - insets.Top - insets.Bottom - contentInsets.Top - contentInsets.Bottom;
                    break;
                case SwingConstants.RIGHT:
                    tw = m_owner.CalculateTabAreaWidth(tabPlacement, m_owner.m_runCount, m_owner.m_maxTabWidth);
                    th = bounds.Height - insets.Top - insets.Bottom;
                    tx = bounds.Width - insets.Right - tw;
                    ty = insets.Top;

                    cx = insets.Left + contentInsets.Left;
                    cy = insets.Top + contentInsets.Top;
                    cw = bounds.Width - insets.Left - insets.Right - tw - contentInsets.Left
                         - contentInsets.Right;
                    ch = bounds.Height - insets.Top - insets.Bottom - contentInsets.Top - contentInsets.Bottom;
                    break;
                case SwingConstants.BOTTOM:
                    tw = bounds.Width - insets.Left - insets.Right;
                    th = m_owner.CalculateTabAreaHeight(tabPlacement, m_owner.m_runCount, m_owner.m_maxTabHeight);
                    tx = insets.Left;
                    ty = bounds.Height - insets.Bottom - th;

                    cx = insets.Left + contentInsets.Left;
                    cy = insets.Top + contentInsets.Top;
                    cw = bounds.Width - insets.Left - insets.Right - contentInsets.Left - contentInsets.Right;
                    ch = bounds.Height - insets.Top - insets.Bottom - th - contentInsets.Top
                         - contentInsets.Bottom;
                    break;
                case SwingConstants.TOP:
                default:
                    tw = bounds.Width - insets.Left - insets.Right;
                    th = m_owner.CalculateTabAreaHeight(tabPlacement, m_owner.m_runCount, m_owner.m_maxTabHeight);
                    tx = insets.Left;
                    ty = insets.Top;

                    cx = tx + contentInsets.Left;
                    cy = ty + th + contentInsets.Top;
                    cw = bounds.Width - insets.Left - insets.Right - contentInsets.Left - contentInsets.Right;
                    ch = bounds.Height - insets.Top - insets.Bottom - th - contentInsets.Top
                         - contentInsets.Bottom;
                    break;
            }

            m_owner.m_contentBounds = new Rectangle(cx, cy, cw, ch);
            m_owner.m_tabAreaBounds = new Rectangle(tx, ty, tw, th);

            var scroller = m_owner.m_tabScroller;
            if (scroller is null || tabCount == 0)
            {
                return;
            }

            //	The viewport takes the whole tab area, minus space for the scroll buttons.
            var viewport = scroller.Viewport;
            var viewRect = viewport.GetViewRect();
            var vw = tw;
            var vh = th;
            var buttonSize = scroller.ScrollForwardButton.GetPreferredSize();

            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                case SwingConstants.RIGHT:
                {
                    var totalTabHeight = m_owner.m_rects[tabCount - 1].Y + m_owner.m_rects[tabCount - 1].Height;
                    if (totalTabHeight > th)
                    {
                        //	Allow space for the scroll buttons.
                        vh = th > 2 * buttonSize.Height ? th - 2 * buttonSize.Height : 0;
                        if (totalTabHeight - viewRect.Y <= vh)
                        {
                            //	Scrolled to the end, so ensure the viewport size is such that the scroll offset aligns
                            //	with a tab.
                            vh = totalTabHeight - viewRect.Y;
                        }
                    }

                    break;
                }
                case SwingConstants.BOTTOM:
                case SwingConstants.TOP:
                default:
                {
                    var totalTabWidth = m_owner.m_rects[tabCount - 1].X + m_owner.m_rects[tabCount - 1].Width
                                        + m_owner.GetTabsOverlay();
                    if (totalTabWidth > tw)
                    {
                        //	Allow space for the scroll buttons.
                        vw = tw > 2 * buttonSize.Width ? tw - 2 * buttonSize.Width : 0;
                        if (totalTabWidth - viewRect.X <= vw)
                        {
                            //	Scrolled to the end, so ensure the viewport size is such that the scroll offset aligns
                            //	with a tab.
                            vw = totalTabWidth - viewRect.X;
                        }
                    }

                    break;
                }
            }

            viewport.SetBounds(tx, ty, vw, vh);

            //	Place the two scroll buttons.
            var forwardBounds = Rectangle.Empty;
            var backwardBounds = Rectangle.Empty;
            var forwardVisible = false;
            var backwardVisible = false;

            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                case SwingConstants.RIGHT:
                {
                    var totalTabHeight = m_owner.m_rects[tabCount - 1].Y + m_owner.m_rects[tabCount - 1].Height;
                    if (totalTabHeight > th)
                    {
                        forwardBounds = new Rectangle(
                            tabPlacement == SwingConstants.LEFT ? tx + tw - buttonSize.Width : tx,
                            bounds.Height - insets.Bottom - buttonSize.Height,
                            buttonSize.Width,
                            buttonSize.Height);
                        backwardBounds = new Rectangle(
                            tabPlacement == SwingConstants.LEFT ? tx + tw - buttonSize.Width : tx,
                            bounds.Height - insets.Bottom - 2 * buttonSize.Height,
                            buttonSize.Width,
                            buttonSize.Height);
                        forwardVisible = true;
                        backwardVisible = true;
                    }

                    break;
                }
                case SwingConstants.BOTTOM:
                case SwingConstants.TOP:
                default:
                {
                    var totalTabWidth = m_owner.m_rects[tabCount - 1].X + m_owner.m_rects[tabCount - 1].Width;
                    if (totalTabWidth > tw)
                    {
                        forwardBounds = new Rectangle(
                            bounds.Width - insets.Left - buttonSize.Width,
                            tabPlacement == SwingConstants.TOP ? ty + th - buttonSize.Height : ty,
                            buttonSize.Width,
                            buttonSize.Height);
                        backwardBounds = new Rectangle(
                            bounds.Width - insets.Left - 2 * buttonSize.Width,
                            tabPlacement == SwingConstants.TOP ? ty + th - buttonSize.Height : ty,
                            buttonSize.Width,
                            buttonSize.Height);
                        forwardVisible = true;
                        backwardVisible = true;
                    }

                    break;
                }
            }

            scroller.ScrollForwardButton.Bounds = forwardBounds;
            scroller.ScrollForwardButton.Visible = forwardVisible;
            scroller.ScrollBackwardButton.Bounds = backwardBounds;
            scroller.ScrollBackwardButton.Visible = backwardVisible;
            m_owner.m_scrollForwardBounds = forwardBounds;
            m_owner.m_scrollBackwardBounds = backwardBounds;

            if (shouldChangeFocus && !m_owner.RequestFocusForVisibleComponent())
            {
                pane.Focus();
            }
        }

        /// <summary>
        /// Lays all tabs out in a single run and updates the scroll panel's preferred size (Java
        /// <c>calculateTabRects</c>). This copy keeps the Adempiere hierarchical-tab indent.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="tabCount">the number of tabs.</param>
        protected override void CalculateTabRects(int tabPlacement, int tabCount)
        {
            var pane = m_owner.TabPane;
            var metrics = m_owner.GetFontMetrics();
            var size = pane.ClientSize;
            var insets = GetInsets(pane);
            var tabAreaInsets = m_owner.GetTabAreaInsets(tabPlacement);
            var fontHeight = metrics.Height;
            var selectedIndex = pane.SelectedIndex;
            var verticalTabRuns = tabPlacement is SwingConstants.LEFT or SwingConstants.RIGHT;
            var leftToRight = m_owner.IsLeftToRight();
            var x = tabAreaInsets.Left;
            var y = tabAreaInsets.Top;
            var totalWidth = 0;
            var totalHeight = 0;

            //	Calculate the bounds within which a tab run must fit.
            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                case SwingConstants.RIGHT:
                    m_owner.m_maxTabWidth = m_owner.CalculateMaxTabWidth(tabPlacement);
                    break;
                case SwingConstants.BOTTOM:
                case SwingConstants.TOP:
                default:
                    m_owner.m_maxTabHeight = m_owner.CalculateMaxTabHeight(tabPlacement);
                    break;
            }

            m_owner.m_runCount = 0;
            m_owner.m_selectedRun = -1;

            if (tabCount == 0)
            {
                return;
            }

            if (tabCount == 1 && m_owner.IsHideIfOneTab())
            {
                m_owner.m_rects[0].Height = 0;
                m_owner.m_rects[0].Width = 0;
                m_owner.m_rects[0].X = 0;
                m_owner.m_rects[0].Y = 0;
                return;
            }

            m_owner.m_selectedRun = 0;
            m_owner.m_runCount = 1;

            //	Run through the tabs and lay them out in a single run.
            for (var i = 0; i < tabCount; i++)
            {
                if (!verticalTabRuns)
                {
                    //	Tabs on TOP or BOTTOM.
                    if (i > 0)
                    {
                        m_owner.m_rects[i].X = m_owner.m_rects[i - 1].X + m_owner.m_rects[i - 1].Width;
                    }
                    else
                    {
                        m_owner.m_tabRuns[0] = 0;
                        m_owner.m_maxTabWidth = 0;
                        totalHeight += m_owner.m_maxTabHeight;
                        m_owner.m_rects[i].X = x;
                    }

                    m_owner.m_rects[i].Width = m_owner.CalculateTabWidth(tabPlacement, i, metrics);
                    totalWidth = m_owner.m_rects[i].X + m_owner.m_rects[i].Width + m_owner.GetTabsOverlay();
                    m_owner.m_maxTabWidth = Math.Max(m_owner.m_maxTabWidth, m_owner.m_rects[i].Width);

                    m_owner.m_rects[i].Y = y;
                    m_owner.m_rects[i].Height = m_owner.m_maxTabHeight;
                }
                else
                {
                    //	Tabs on LEFT or RIGHT.
                    if (i > 0)
                    {
                        m_owner.m_rects[i].Y = m_owner.m_rects[i - 1].Y + m_owner.m_rects[i - 1].Height;
                    }
                    else
                    {
                        m_owner.m_tabRuns[0] = 0;
                        m_owner.m_maxTabHeight = 0;
                        totalWidth = m_owner.m_maxTabWidth;
                        m_owner.m_rects[i].Y = y;
                    }

                    m_owner.m_rects[i].Height = m_owner.CalculateTabHeight(tabPlacement, i, fontHeight);
                    totalHeight = m_owner.m_rects[i].Y + m_owner.m_rects[i].Height;
                    m_owner.m_maxTabHeight = Math.Max(m_owner.m_maxTabHeight, m_owner.m_rects[i].Height);

                    m_owner.m_rects[i].X = x;
                    m_owner.m_rects[i].Width = m_owner.m_maxTabWidth;
                }

                //	Adempiere hierarchical tab.
                var level = m_owner.GetTabLevel(i);
                if (level != 0)
                {
                    if (tabPlacement == SwingConstants.LEFT)
                    {
                        m_owner.m_rects[i].X += level * 10;
                    }

                    m_owner.m_rects[i].Width -= level * 10;
                }
            }

            //	Pad the selected tab so that it appears raised in front.
            PadSelectedTab(tabPlacement, selectedIndex);

            //	If right to left and the tab placement is top or bottom, flip the x positions and adjust by the widths.
            if (!leftToRight && !verticalTabRuns)
            {
                var rightMargin = size.Width - (insets.Right + tabAreaInsets.Right);
                for (var i = 0; i < tabCount; i++)
                {
                    m_owner.m_rects[i].X = rightMargin - m_owner.m_rects[i].X - m_owner.m_rects[i].Width;
                }
            }

            m_owner.m_tabScroller?.TabPanel.SetPreferredSize(new Size(totalWidth, totalHeight));
        }
    }

    /******	Scroll actions (Java static nested classes) *********************/

    /// <summary>
    /// Scrolls the tabs forward (Java static nested class <c>ScrollTabsForwardAction</c>, an <c>AbstractAction</c>). Java
    /// resolved the UI from the event source; the port holds the helper, so the action performs on
    /// <see cref="AdempiereTabbedPaneUI.TabScroller"/>.
    /// </summary>
    public sealed class ScrollTabsForwardAction
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = -270810699887568982L;
        /// <summary>The helper that owns the action.</summary>
        private readonly AdempiereTabbedPaneUI m_owner;

        /// <summary>Creates the action (Java's implicit constructor).</summary>
        /// <param name="owner">the helper.</param>
        public ScrollTabsForwardAction(AdempiereTabbedPaneUI owner) => m_owner = owner;

        /// <summary>
        /// Performs the action (Java <c>actionPerformed(ActionEvent)</c>): scroll the tabs forward when the scroll layout is
        /// active. Java also accepted a component whose class name was the JGoodies plastic marker; that branch could never
        /// be true for a real class name and is not carried over as code.
        /// </summary>
        /// <param name="pane">the source pane, or <see langword="null"/> for the installed one.</param>
        public void ActionPerformed(CTabbedPane? pane)
        {
            pane ??= m_owner.InstalledTabPane;
            if (pane is null)
            {
                return;
            }

            if (m_owner.ScrollableTabLayoutEnabled())
            {
                m_owner.TabScroller?.ScrollForward(pane.GetTabPlacement());
            }
        }
    }

    /// <summary>
    /// Scrolls the tabs backward (Java static nested class <c>ScrollTabsBackwardAction</c>, an <c>AbstractAction</c>).
    /// </summary>
    public sealed class ScrollTabsBackwardAction
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = -3249390793846061809L;

        /// <summary>The helper that owns the action.</summary>
        private readonly AdempiereTabbedPaneUI m_owner;

        /// <summary>Creates the action (Java's implicit constructor).</summary>
        /// <param name="owner">the helper.</param>
        public ScrollTabsBackwardAction(AdempiereTabbedPaneUI owner) => m_owner = owner;

        /// <summary>
        /// Performs the action (Java <c>actionPerformed(ActionEvent)</c>): scroll the tabs backward when the scroll layout is
        /// active.
        /// </summary>
        /// <param name="pane">the source pane, or <see langword="null"/> for the installed one.</param>
        public void ActionPerformed(CTabbedPane? pane)
        {
            pane ??= m_owner.InstalledTabPane;
            if (pane is null)
            {
                return;
            }

            if (m_owner.ScrollableTabLayoutEnabled())
            {
                m_owner.TabScroller?.ScrollBackward(pane.GetTabPlacement());
            }
        }
    }

    /******	Scrollable tab support (Java inner classes) *********************/

    /// <summary>
    /// Supports the scrollable tab layout (Java inner class <c>ScrollableTabSupport</c>, an <c>ActionListener</c> and
    /// <c>ChangeListener</c>): it owns the viewport, the tab panel, the two scroll buttons and the leading tab index, and it
    /// keeps every scroll calculation of the Java class. Swing's scrolling machinery and child controls have no counterpart;
    /// the owner-draw handler reads the recorded viewport/button rectangles.
    /// </summary>
    public sealed class ScrollableTabSupport
    {
        /// <summary>The helper that owns the support.</summary>
        private readonly AdempiereTabbedPaneUI m_owner;

        /// <summary>The forward-scroll action (Java's action map entry <c>scrollTabsForwardAction</c>).</summary>
        private ScrollTabsForwardAction? m_forwardAction;

        /// <summary>The backward-scroll action (Java's action map entry <c>scrollTabsBackwardAction</c>).</summary>
        private ScrollTabsBackwardAction? m_backwardAction;

        /// <summary>The view position the last scroll calculation moved to (Java field <c>tabViewPosition</c>).</summary>
        private Point m_tabViewPosition = Point.Empty;

        /// <summary>The scrollable viewport (Java field <c>viewport</c>).</summary>
        public ScrollableTabViewport Viewport { get; }

        /// <summary>The panel that paints the tabs (Java field <c>tabPanel</c>).</summary>
        public ScrollableTabPanel TabPanel { get; }

        /// <summary>The forward-scroll button (Java field <c>scrollForwardButton</c>).</summary>
        public ArrowButton ScrollForwardButton { get; private set; }

        /// <summary>The backward-scroll button (Java field <c>scrollBackwardButton</c>).</summary>
        public ArrowButton ScrollBackwardButton { get; private set; }

        /// <summary>The index of the first fully visible tab (Java field <c>leadingTabIndex</c>).</summary>
        public int LeadingTabIndex { get; private set; }

        /// <summary>
        /// Creates the support for a pane (Java <c>ScrollableTabSupport(int tabPlacement)</c>): the viewport, the tab panel
        /// and the two scroll buttons.
        /// </summary>
        /// <param name="owner">the helper.</param>
        /// <param name="tabPlacement">the tab placement.</param>
        public ScrollableTabSupport(AdempiereTabbedPaneUI owner, int tabPlacement)
        {
            _ = tabPlacement;
            m_owner = owner;
            Viewport = new ScrollableTabViewport(owner);
            TabPanel = new ScrollableTabPanel(owner);
            Viewport.SetView(TabPanel);
            ScrollForwardButton = new ArrowButton(SwingConstants.EAST, 16);
            ScrollBackwardButton = new ArrowButton(SwingConstants.WEST, 16);
            CreateButtonsCore();
        }

        /// <summary>
        /// Creates the two scroll buttons for the current placement (Java <c>createButtons()</c>): east/west for horizontal
        /// tabs, south/north for vertical tabs, both with the <c>ScrollBar.width</c> UI default.
        /// </summary>
        public void CreateButtons() => CreateButtonsCore();

        /// <summary>
        /// Wires the scroll actions the support dispatches (Java set them on the buttons through the action map).
        /// </summary>
        /// <param name="forward">the forward action, or <see langword="null"/>.</param>
        /// <param name="backward">the backward action, or <see langword="null"/>.</param>
        public void SetScrollActions(ScrollTabsForwardAction? forward, ScrollTabsBackwardAction? backward)
        {
            m_forwardAction = forward;
            m_backwardAction = backward;
        }

        /// <summary>
        /// Scrolls forward by one tab (Java <c>scrollForward(int)</c>) when there is room left.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        public void ScrollForward(int tabPlacement)
        {
            var viewSize = Viewport.GetViewSize();
            var viewRect = Viewport.GetViewRect();

            if (tabPlacement is SwingConstants.TOP or SwingConstants.BOTTOM)
            {
                if (viewRect.Width >= viewSize.Width - viewRect.X)
                {
                    return; // no room left to scroll
                }
            }
            else
            {
                if (viewRect.Height >= viewSize.Height - viewRect.Y)
                {
                    return;
                }
            }

            SetLeadingTabIndex(tabPlacement, LeadingTabIndex + 1);
        }

        /// <summary>
        /// Scrolls backward by one tab (Java <c>scrollBackward(int)</c>) when the leading tab is not the first.
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        public void ScrollBackward(int tabPlacement)
        {
            if (LeadingTabIndex == 0)
            {
                return; // no room left to scroll
            }

            SetLeadingTabIndex(tabPlacement, LeadingTabIndex - 1);
        }

        /// <summary>
        /// Moves the leading tab index and positions the viewport on the tab boundary (Java <c>setLeadingTabIndex</c>).
        /// </summary>
        /// <param name="tabPlacement">the tab placement.</param>
        /// <param name="index">the new leading tab index.</param>
        public void SetLeadingTabIndex(int tabPlacement, int index)
        {
            LeadingTabIndex = index;
            var viewSize = Viewport.GetViewSize();
            var viewRect = Viewport.GetViewRect();

            switch (tabPlacement)
            {
                case SwingConstants.TOP:
                case SwingConstants.BOTTOM:
                    m_tabViewPosition.X = LeadingTabIndex == 0
                        ? 0
                        : m_owner.m_rects[LeadingTabIndex].X - m_owner.GetTabsOverlay();

                    if (viewSize.Width - m_tabViewPosition.X < viewRect.Width)
                    {
                        //	Scrolled to the end: adjust the viewport size so the view position stays aligned on a tab
                        //	boundary.
                        Viewport.SetExtentSize(new Size(viewSize.Width - m_tabViewPosition.X, viewRect.Height));
                    }

                    break;
                case SwingConstants.LEFT:
                case SwingConstants.RIGHT:
                    m_tabViewPosition.Y = LeadingTabIndex == 0
                        ? 0
                        : m_owner.m_rects[LeadingTabIndex].Y;

                    if (viewSize.Height - m_tabViewPosition.Y < viewRect.Height)
                    {
                        Viewport.SetExtentSize(new Size(viewRect.Width, viewSize.Height - m_tabViewPosition.Y));
                    }

                    break;
            }

            Viewport.SetViewPosition(m_tabViewPosition);
        }

        /// <summary>
        /// Reacts to a viewport change (Java <c>stateChanged(ChangeEvent)</c>): recomputes the leading tab, keeps it aligned,
        /// repaints the content-border strip and enables/disables the buttons.
        /// </summary>
        public void StateChanged()
        {
            var pane = m_owner.TabPane;
            var tabPlacement = pane.GetTabPlacement();
            var tabCount = pane.TabPages.Count;
            var viewport = Viewport;
            var vpRect = viewport.Bounds;
            var viewSize = viewport.GetViewSize();
            var viewRect = viewport.GetViewRect();

            LeadingTabIndex = m_owner.GetClosestTab(viewRect.X, viewRect.Y);

            //	If the tab is not right aligned, adjust it.
            if (LeadingTabIndex + 1 < tabCount)
            {
                switch (tabPlacement)
                {
                    case SwingConstants.TOP:
                    case SwingConstants.BOTTOM:
                        if (m_owner.m_rects[LeadingTabIndex].X < viewRect.X)
                        {
                            LeadingTabIndex++;
                        }

                        break;
                    case SwingConstants.LEFT:
                    case SwingConstants.RIGHT:
                        if (m_owner.m_rects[LeadingTabIndex].Y < viewRect.Y)
                        {
                            LeadingTabIndex++;
                        }

                        break;
                }
            }

            var contentInsets = m_owner.GetContentBorderInsets(tabPlacement);
            switch (tabPlacement)
            {
                case SwingConstants.LEFT:
                    pane.Invalidate(new Rectangle(vpRect.X + vpRect.Width, vpRect.Y, contentInsets.Left,
                        vpRect.Height));
                    ScrollBackwardButton.Enabled = viewRect.Y > 0 && LeadingTabIndex > 0;
                    ScrollForwardButton.Enabled = LeadingTabIndex < tabCount - 1
                                                  && viewSize.Height - viewRect.Y > viewRect.Height;
                    break;
                case SwingConstants.RIGHT:
                    pane.Invalidate(new Rectangle(vpRect.X - contentInsets.Right, vpRect.Y, contentInsets.Right,
                        vpRect.Height));
                    ScrollBackwardButton.Enabled = viewRect.Y > 0 && LeadingTabIndex > 0;
                    ScrollForwardButton.Enabled = LeadingTabIndex < tabCount - 1
                                                  && viewSize.Height - viewRect.Y > viewRect.Height;
                    break;
                case SwingConstants.BOTTOM:
                    pane.Invalidate(new Rectangle(vpRect.X, vpRect.Y - contentInsets.Bottom, vpRect.Width,
                        contentInsets.Bottom));
                    ScrollBackwardButton.Enabled = viewRect.X > 0 && LeadingTabIndex > 0;
                    ScrollForwardButton.Enabled = LeadingTabIndex < tabCount - 1
                                                  && viewSize.Width - viewRect.X > viewRect.Width;
                    break;
                case SwingConstants.TOP:
                default:
                    pane.Invalidate(new Rectangle(vpRect.X, vpRect.Y + vpRect.Height, vpRect.Width,
                        contentInsets.Top));
                    ScrollBackwardButton.Enabled = viewRect.X > 0 && LeadingTabIndex > 0;
                    ScrollForwardButton.Enabled = LeadingTabIndex < tabCount - 1
                                                  && viewSize.Width - viewRect.X > viewRect.Width;
                    break;
            }
        }

        /// <summary>
        /// Dispatches a scroll-button click (Java <c>actionPerformed(ActionEvent)</c>): the forward button runs the forward
        /// action, every other source the backward action.
        /// </summary>
        /// <param name="source">the button that was pressed (Java <c>e.getSource()</c>).</param>
        public void ActionPerformed(object? source)
        {
            if (ReferenceEquals(source, ScrollForwardButton))
            {
                m_forwardAction?.ActionPerformed(m_owner.InstalledTabPane);
            }
            else
            {
                m_backwardAction?.ActionPerformed(m_owner.InstalledTabPane);
            }
        }

        /// <summary>
        /// Re-creates the scroll buttons for the pane's current placement (Java <c>createButtons()</c>).
        /// </summary>
        private void CreateButtonsCore()
        {
            var pane = m_owner.TabPane;
            var tabPlacement = pane.GetTabPlacement();

            //	Java: UIManager.getInt("ScrollBar.width"); the port's L&F table has no such entry, so 16 is the fallback.
            var width = GetInt("ScrollBar.width", 16);
            if (tabPlacement is SwingConstants.TOP or SwingConstants.BOTTOM)
            {
                ScrollForwardButton = new ArrowButton(SwingConstants.EAST, width);
                ScrollBackwardButton = new ArrowButton(SwingConstants.WEST, width);
            }
            else
            {
                ScrollForwardButton = new ArrowButton(SwingConstants.SOUTH, width);
                ScrollBackwardButton = new ArrowButton(SwingConstants.NORTH, width);
            }

            //	Java added the buttons to the pane and attached itself as their ActionListener. The port keeps the click
            //	wiring through the button's action callback.
            ScrollForwardButton.Action = ActionPerformed;
            ScrollBackwardButton.Action = ActionPerformed;
        }
    }

    /// <summary>
    /// Viewport of the scrollable tab layout (Java inner class <c>ScrollableTabViewport</c>, a <c>JViewport</c> that
    /// implements <c>UIResource</c>): keeps the view size, the view position, the extent and the background colour the Java
    /// calculations read. WinForms has no viewport; the owner-draw handler adds the view position to the tab rectangles.
    /// </summary>
    public sealed class ScrollableTabViewport
    {
        /// <summary>The viewport's name (Java <c>setName("TabbedPane.scrollableViewport")</c>).</summary>
        public const string NAME = "TabbedPane.scrollableViewport";

        /// <summary>The panel shown in the viewport (Java <c>getView()</c>).</summary>
        private ScrollableTabPanel? m_view;

        /// <summary>The view position (Java <c>getViewPosition()</c>).</summary>
        private Point m_viewPosition = Point.Empty;

        /// <summary>The extent (Java <c>getExtentSize()</c>).</summary>
        private Size m_extentSize = Size.Empty;

        /// <summary>Creates the viewport (Java's <c>ScrollableTabViewport()</c> constructor).</summary>
        /// <param name="owner">the helper.</param>
        public ScrollableTabViewport(AdempiereTabbedPaneUI owner)
        {
            var pane = owner.TabPane;
            IsOpaque = pane.BackColor != Color.Transparent;

            //	Java: UIManager.getColor("TabbedPane.tabAreaBackground"), else tabPane.getBackground().
            Background = UIManager.GetColor("TabbedPane.tabAreaBackground") ?? pane.BackColor;
        }

        /// <summary>The name of the viewport (Java <c>getName</c>; the Java constructor set it through <c>setName</c>).</summary>
        public string Name => NAME;

        /// <summary>Whether the viewport paints its background (Java <c>isOpaque</c>).</summary>
        public bool IsOpaque { get; }

        /// <summary>The background colour (Java <c>getBackground</c>).</summary>
        public Color Background { get; }

        /// <summary>Returns the view position (Java <c>getViewPosition</c>).</summary>
        /// <returns>the position.</returns>
        public Point GetViewPosition() => m_viewPosition;

        /// <summary>Sets the view position (Java <c>setViewPosition</c>).</summary>
        /// <param name="position">the new position.</param>
        public void SetViewPosition(Point position) => m_viewPosition = position;

        /// <summary>Returns the view size, that is the tab panel's preferred size (Java <c>getViewSize</c>).</summary>
        /// <returns>the size.</returns>
        public Size GetViewSize() => m_view?.PreferredSize ?? Size.Empty;

        /// <summary>Returns the visible view rectangle (Java <c>getViewRect</c>).</summary>
        /// <returns>the rectangle.</returns>
        public Rectangle GetViewRect() => new(m_viewPosition, m_extentSize);

        /// <summary>Sets the extent of the viewport (Java <c>setExtentSize</c>).</summary>
        /// <param name="extent">the new extent.</param>
        public void SetExtentSize(Size extent) => m_extentSize = extent;

        /// <summary>Returns the viewport's location (Java <c>getLocation</c>).</summary>
        /// <returns>the location.</returns>
        public Point GetLocation() => Bounds.Location;

        /// <summary>Sets the viewport's bounds (Java <c>setBounds</c>; the layout applied them to the viewport child).</summary>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        public void SetBounds(int x, int y, int width, int height)
        {
            Bounds = new Rectangle(x, y, width, height);
            m_extentSize = new Size(width, height);
        }

        /// <summary>The viewport's bounds (Java <c>getBounds</c>).</summary>
        public Rectangle Bounds { get; private set; }

        /// <summary>Sets the view (Java <c>setView</c>).</summary>
        /// <param name="view">the tab panel.</param>
        public void SetView(ScrollableTabPanel view) => m_view = view;
    }

    /// <summary>
    /// Panel that paints the tabs of the scrollable layout (Java inner class <c>ScrollableTabPanel</c>, a <c>JPanel</c> that
    /// implements <c>UIResource</c>): paints its background and then the tab area, and records its preferred size.
    /// </summary>
    public sealed class ScrollableTabPanel
    {
        /// <summary>The helper that paints the tabs.</summary>
        private readonly AdempiereTabbedPaneUI m_owner;

        /// <summary>Creates the panel (Java <c>ScrollableTabPanel()</c>).</summary>
        /// <param name="owner">the helper.</param>
        public ScrollableTabPanel(AdempiereTabbedPaneUI owner)
        {
            m_owner = owner;
            var pane = owner.TabPane;
            IsOpaque = pane.BackColor != Color.Transparent;
            Background = UIManager.GetColor("TabbedPane.tabAreaBackground") ?? pane.BackColor;
        }

        /// <summary>Whether the panel paints its background (Java <c>isOpaque</c>).</summary>
        public bool IsOpaque { get; }

        /// <summary>The background colour (Java <c>getBackground</c>).</summary>
        public Color Background { get; }

        /// <summary>The preferred size of the panel (Java <c>getPreferredSize</c>; the scroll layout sets it).</summary>
        public Size PreferredSize { get; private set; }

        /// <summary>Sets the preferred size (Java <c>setPreferredSize</c>).</summary>
        /// <param name="size">the size.</param>
        public void SetPreferredSize(Size size) => PreferredSize = size;

        /// <summary>
        /// Paints the panel (Java <c>paintComponent</c>): the background, then the tab area.
        /// </summary>
        /// <param name="g">the graphics context.</param>
        public void PaintComponent(Graphics g)
        {
            ArgumentNullException.ThrowIfNull(g);

            if (IsOpaque)
            {
                FillRect(g, Background, 0, 0, PreferredSize.Width, PreferredSize.Height);
            }

            //	Java: super.paintComponent(g) - the opaque background - then the tab area.
            m_owner.PaintTabArea(g, m_owner.TabPane.GetTabPlacement(), m_owner.TabPane.SelectedIndex);
        }

        /// <summary>
        /// Scrolls the viewport so that the rectangle becomes visible (the port's stand-in for
        /// <c>JComponent.scrollRectToVisible</c>, which the change handler calls).
        /// </summary>
        /// <param name="rect">the rectangle to reveal.</param>
        public void ScrollRectToVisible(Rectangle rect)
        {
            var viewport = m_owner.TabScroller?.Viewport;
            if (viewport is null)
            {
                return;
            }

            var viewRect = viewport.GetViewRect();
            var viewSize = viewport.GetViewSize();
            var position = viewport.GetViewPosition();

            if (rect.X < viewRect.X)
            {
                position.X = rect.X;
            }
            else if (rect.Right > viewRect.Right)
            {
                position.X = Math.Max(0, Math.Min(rect.X, viewSize.Width - viewRect.Width));
            }

            if (rect.Y < viewRect.Y)
            {
                position.Y = rect.Y;
            }
            else if (rect.Bottom > viewRect.Bottom)
            {
                position.Y = Math.Max(0, Math.Min(rect.Y, viewSize.Height - viewRect.Height));
            }

            viewport.SetViewPosition(position);
        }
    }

    /// <summary>
    /// Scroll button of the scrollable tab layout (Java static nested class <c>ArrowButton</c>, a <c>JButton</c> that
    /// implements <c>UIResource</c>): paints the arrow glyph, the hover background and the border. The port keeps the complete
    /// painting and state; the click is delivered through <see cref="Action"/> instead of a Swing <c>ActionListener</c>.
    /// </summary>
    public sealed class ArrowButton
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = 2076478876425671827L;

        /// <summary>The width and height of the button (Java field <c>buttonWidth</c>).</summary>
        private readonly int m_buttonWidth;

        /// <summary>The direction the arrow points to (Java field <c>direction</c>).</summary>
        private readonly int m_direction;

        /// <summary>Whether the mouse is over the button (Java field <c>mouseIsOver</c>).</summary>
        private bool m_mouseIsOver;

        /// <summary>Creates the button (Java <c>ArrowButton(int direction, int buttonWidth)</c>).</summary>
        /// <param name="direction">one of the <see cref="SwingConstants"/> compass directions.</param>
        /// <param name="buttonWidth">the width and height.</param>
        public ArrowButton(int direction, int buttonWidth)
        {
            m_direction = direction;
            m_buttonWidth = buttonWidth;
            Enabled = true;
        }

        /// <summary>The direction of the arrow (Java <c>direction</c>).</summary>
        public int Direction => m_direction;

        /// <summary>Whether the mouse is over the button (Java <c>mouseIsOver</c>).</summary>
        public bool MouseIsOver => m_mouseIsOver;

        /// <summary>Whether the button is enabled (Java <c>isEnabled</c>; the scroll support toggles it).</summary>
        public bool Enabled { get; set; }

        /// <summary>Whether the button is visible (Java <c>isVisible</c>; the scroll layout toggles it).</summary>
        public bool Visible { get; set; }

        /// <summary>The button's bounds (Java <c>getBounds</c>; the scroll layout applied them).</summary>
        public Rectangle Bounds { get; set; }

        /// <summary>The action invoked by a click (the port's stand-in for the Swing <c>ActionListener</c>).</summary>
        public Action<object?>? Action { get; set; }

        /// <summary>
        /// Processes a mouse enter/exit event (Java <c>processMouseEvent(MouseEvent)</c>): toggles the hover state, then
        /// revalidates and repaints.
        /// </summary>
        /// <param name="entered"><see langword="true"/> for <c>MOUSE_ENTERED</c>, <see langword="false"/> for
        /// <c>MOUSE_EXITED</c>.</param>
        public void ProcessMouseEvent(bool entered)
        {
            m_mouseIsOver = entered;
            Revalidate();
            Repaint();
        }

        /// <summary>Requests a re-layout of the button (Java <c>revalidate()</c>).</summary>
        public void Revalidate()
        {
            //	Java: revalidate() - a WinForms control re-lays out on demand; the port records nothing.
        }

        /// <summary>Requests a repaint of the button (Java <c>repaint()</c>).</summary>
        public void Repaint()
        {
            //	Java: repaint() - the owner-draw handler paints the button from PaintComponent.
        }

        /// <summary>
        /// Paints the border (Java <c>paintBorder(Graphics)</c>): only while the mouse is over and the button is enabled.
        /// </summary>
        /// <param name="g">the graphics context.</param>
        public void PaintBorder(Graphics g)
        {
            if (m_mouseIsOver && Enabled)
            {
                DrawRect(g, GetColor("controlShadow", CompiereLookAndFeel.GetCurrentTheme().GetControlShadow()),
                    Bounds.X, Bounds.Y, Bounds.Width - 1, Bounds.Height - 1);
            }
        }

        /// <summary>
        /// Paints the button (Java <c>paintComponent(Graphics)</c>): the hover background, or the flat background while the
        /// mouse is away, then the arrow.
        /// </summary>
        /// <param name="g">the graphics context.</param>
        public void PaintComponent(Graphics g)
        {
            if (m_mouseIsOver)
            {
                FillRect(g, GetColor("Button.background", CompiereLookAndFeel.GetCurrentTheme().GetControl()),
                    Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height);
            }
            else
            {
                FillRect(g, GetColor("TabbedPane.tabAreaBackground",
                        CompiereLookAndFeel.GetCurrentTheme().GetControl()),
                    Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height);
            }

            PaintArrow(g);
        }

        /// <summary>
        /// Paints the arrow glyph (Java <c>paintArrow(Graphics)</c>), one pixel run per row of the five-by-nine/no
        /// nine-by-five mask.
        /// </summary>
        /// <param name="g">the graphics context.</param>
        public void PaintArrow(Graphics g)
        {
            var theme = CompiereLookAndFeel.GetCurrentTheme();
            var color = Enabled
                ? GetColor("controlInfo", theme.GetPrimaryControlShadow())
                : GetColor("textInactiveText", theme.GetControlDarkShadow());

            int arrowWidth;
            int arrowHeight;
            switch (m_direction)
            {
                case SwingConstants.NORTH:
                case SwingConstants.SOUTH:
                    arrowWidth = 9;
                    arrowHeight = 5;
                    break;
                case SwingConstants.WEST:
                case SwingConstants.EAST:
                default:
                    arrowWidth = 5;
                    arrowHeight = 9;
                    break;
            }

            var x = Bounds.X + (Bounds.Width - arrowWidth) / 2;
            var y = Bounds.Y + (Bounds.Height - arrowHeight) / 2;
            g.TranslateTransform(x, y);

            var paintShadow = !m_mouseIsOver || !Enabled;
            var shadow = Enabled
                ? GetColor("controlShadow", theme.GetControlShadow())
                : GetColor("ScrollBar.highlight", theme.GetControlHighlight());

            switch (m_direction)
            {
                case SwingConstants.NORTH:
                    FillRect(g, color, 0, 4, 9, 1);
                    FillRect(g, color, 1, 3, 7, 1);
                    FillRect(g, color, 2, 2, 5, 1);
                    FillRect(g, color, 3, 1, 3, 1);
                    FillRect(g, color, 4, 0, 1, 1);
                    if (paintShadow)
                    {
                        FillRect(g, shadow, 1, 5, 9, 1);
                    }

                    break;
                case SwingConstants.SOUTH:
                    FillRect(g, color, 0, 0, 9, 1);
                    FillRect(g, color, 1, 1, 7, 1);
                    FillRect(g, color, 2, 2, 5, 1);
                    FillRect(g, color, 3, 3, 3, 1);
                    FillRect(g, color, 4, 4, 1, 1);
                    if (paintShadow)
                    {
                        DrawLine(g, shadow, 5, 4, 8, 1);
                        DrawLine(g, shadow, 5, 5, 9, 1);
                    }

                    break;
                case SwingConstants.WEST:
                    FillRect(g, color, 0, 4, 1, 1);
                    FillRect(g, color, 1, 3, 1, 3);
                    FillRect(g, color, 2, 2, 1, 5);
                    FillRect(g, color, 3, 1, 1, 7);
                    FillRect(g, color, 4, 0, 1, 9);
                    if (paintShadow)
                    {
                        FillRect(g, shadow, 5, 1, 1, 9);
                    }

                    break;
                case SwingConstants.EAST:
                    FillRect(g, color, 0, 0, 1, 9);
                    FillRect(g, color, 1, 1, 1, 7);
                    FillRect(g, color, 2, 2, 1, 5);
                    FillRect(g, color, 3, 3, 1, 3);
                    FillRect(g, color, 4, 4, 1, 1);
                    if (paintShadow)
                    {
                        DrawLine(g, shadow, 1, 8, 4, 5);
                        DrawLine(g, shadow, 1, 9, 5, 5);
                    }

                    break;
            }

            g.TranslateTransform(-x, -y);
        }

        /// <summary>Returns the button size (Java <c>getPreferredSize</c>): a square of the button width.</summary>
        /// <returns>the size.</returns>
        public Size GetPreferredSize() => new(m_buttonWidth, m_buttonWidth);

        /// <summary>Returns the minimum size (Java <c>getMinimumSize</c>): the preferred size.</summary>
        /// <returns>the size.</returns>
        public Size GetMinimumSize() => GetPreferredSize();

        /// <summary>Returns the maximum size (Java <c>getMaximumSize</c>): unbounded, as in Java.</summary>
        /// <returns>the size.</returns>
        public Size GetMaximumSize() => new(int.MaxValue, int.MaxValue);

        /// <summary>Invokes the button's action (the port's stand-in for a Swing click).</summary>
        public void PerformClick() => Action?.Invoke(this);
    }

    /******	Inherited BasicTabbedPaneUI helpers (carried locally) ************/

    /// <summary>
    /// Makes sure <see cref="TabRects"/> holds one rectangle per tab (Java <c>assureRectsCreated</c>).
    /// </summary>
    /// <param name="tabCount">the number of tabs.</param>
    private void AssureRectsCreated(int tabCount)
    {
        var rectArrayLen = m_rects.Length;
        if (tabCount == rectArrayLen)
        {
            return;
        }

        var tempRectArray = new Rectangle[tabCount];
        Array.Copy(m_rects, tempRectArray, Math.Min(rectArrayLen, tabCount));
        m_rects = tempRectArray;
        for (var rectIndex = rectArrayLen; rectIndex < tabCount; rectIndex++)
        {
            m_rects[rectIndex] = Rectangle.Empty;
        }
    }

    /// <summary>
    /// Grows the run array by ten entries (Java <c>expandTabRunsArray</c>).
    /// </summary>
    private void ExpandTabRunsArray()
    {
        var rectLen = m_tabRuns.Length;
        var newArray = new int[rectLen + 10];
        Array.Copy(m_tabRuns, newArray, m_runCount);
        m_tabRuns = newArray;
    }

    /// <summary>
    /// Returns the run a tab belongs to (Java <c>getRunForTab</c>).
    /// </summary>
    /// <param name="tabCount">the number of tabs.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the run index.</returns>
    private int GetRunForTab(int tabCount, int tabIndex)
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

    /// <summary>
    /// Returns the last tab of a run (Java <c>lastTabInRun</c>).
    /// </summary>
    /// <param name="tabCount">the number of tabs.</param>
    /// <param name="run">the run.</param>
    /// <returns>the last tab index.</returns>
    private int LastTabInRun(int tabCount, int run)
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

    /// <summary>
    /// Returns the height of one tab (Java <c>calculateTabHeight</c>): the font height (or the icon height when that is
    /// larger) plus the tab insets and the two-pixel border allowance. Java's tab-component and HTML branches have no
    /// counterpart in the port.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="fontHeight">the font height.</param>
    /// <returns>the height.</returns>
    protected virtual int CalculateTabHeight(int tabPlacement, int tabIndex, int fontHeight)
    {
        var height = fontHeight;
        var icon = GetIconForTab(tabIndex);
        if (icon is not null)
        {
            height = Math.Max(height, icon.Height);
        }

        var tabInsets = GetTabInsets(tabPlacement, tabIndex);
        height += tabInsets.Top + tabInsets.Bottom + 2;
        return height;
    }

    /// <summary>
    /// Returns the height of the tallest tab (Java <c>calculateMaxTabHeight</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the height.</returns>
    protected virtual int CalculateMaxTabHeight(int tabPlacement)
    {
        var metrics = GetFontMetrics();
        var result = 0;
        var fontHeight = metrics.Height;
        for (var i = 0; i < TabPane.TabPages.Count; i++)
        {
            result = Math.Max(CalculateTabHeight(tabPlacement, i, fontHeight), result);
        }

        return result;
    }

    /// <summary>
    /// Returns the width of one tab (Java <c>calculateTabWidth</c>): the insets, the three-pixel allowance, the icon with
    /// its gap and the title width.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="metrics">the font metrics.</param>
    /// <returns>the width.</returns>
    protected virtual int CalculateTabWidth(int tabPlacement, int tabIndex, FontMetrics metrics)
    {
        var tabInsets = GetTabInsets(tabPlacement, tabIndex);
        //	Java: tabInsets.left + tabInsets.right + 3. Two extra pixels keep the last glyph inside the tab: WinForms draws with GDI
        //	(TextRenderer), whose advance can be one pixel wider than TextRenderer.MeasureText reports for the tab strip.
        var width = tabInsets.Left + tabInsets.Right + 3 + 2;
        var icon = GetIconForTab(tabIndex);
        if (icon is not null)
        {
            width += icon.Width + m_textIconGap;

        }

        width += metrics.GetStringWidth(GetTitleAt(tabIndex));
        return width;
    }


    /// <summary>
    /// Returns the width of the widest tab (Java <c>calculateMaxTabWidth</c>).
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <returns>the width.</returns>
    protected virtual int CalculateMaxTabWidth(int tabPlacement)
    {
        var metrics = GetFontMetrics();
        var result = 0;
        for (var i = 0; i < TabPane.TabPages.Count; i++)
        {
            result = Math.Max(CalculateTabWidth(tabPlacement, i, metrics), result);
        }

        return result;
    }

    /// <summary>
    /// Returns the height of the tab area (Java <c>calculateTabAreaHeight</c>): the run count times the run overlap plus the
    /// tab-area insets.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="horizRunCount">the number of horizontal runs.</param>
    /// <param name="maxTabHeight">the tallest tab.</param>
    /// <returns>the height.</returns>
    protected virtual int CalculateTabAreaHeight(int tabPlacement, int horizRunCount, int maxTabHeight)
    {
        var tabAreaInsets = GetTabAreaInsets(tabPlacement);
        var tabRunOverlay = GetTabRunOverlay(tabPlacement);
        return horizRunCount > 0
            ? horizRunCount * (maxTabHeight - tabRunOverlay) + tabRunOverlay + tabAreaInsets.Top
              + tabAreaInsets.Bottom
            : 0;
    }

    /// <summary>
    /// Returns the width of the tab area (Java <c>calculateTabAreaWidth</c>): the run count times the run overlap plus the
    /// tab-area insets.
    /// </summary>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="vertRunCount">the number of vertical runs.</param>
    /// <param name="maxTabWidth">the widest tab.</param>
    /// <returns>the width.</returns>
    protected virtual int CalculateTabAreaWidth(int tabPlacement, int vertRunCount, int maxTabWidth)
    {
        var tabAreaInsets = GetTabAreaInsets(tabPlacement);
        var tabRunOverlay = GetTabRunOverlay(tabPlacement);
        return vertRunCount > 0
            ? vertRunCount * (maxTabWidth - tabRunOverlay) + tabRunOverlay + tabAreaInsets.Left
              + tabAreaInsets.Right
            : 0;
    }

    /// <summary>
    /// Paints the title of a tab (Java <c>PaintText</c>, the <c>BasicTabbedPaneUI</c> implementation this class inherits):
    /// the foreground colour, or - when the tab is disabled - a raised and a lowered copy offset by one pixel. Java's HTML
    /// branch has no counterpart.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="font">the pane font.</param>
    /// <param name="metrics">the font metrics.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="title">the title.</param>
    /// <param name="textRect">the text rectangle.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintText(Graphics g, int tabPlacement, Font font, FontMetrics metrics, int tabIndex,
        string? title, Rectangle textRect, bool isSelected)
    {
        _ = tabPlacement;
        _ = metrics;

        if (string.IsNullOrEmpty(title))
        {
            return;
        }

        var pane = TabPane;
        var view = GetTextViewForTab(tabIndex);
        if (view is not null)
        {
            //	Java painted the javax.swing.text.View of an HTML title here; the port has no counterpart.
            return;
        }

        if (pane.Enabled && IsEnabledAt(tabIndex))
        {
            var foreground = GetForegroundAt(tabIndex);
            if (isSelected)
            {
                var selectedForeground = UIManager.GetColor("TabbedPane.selectedForeground");
                if (selectedForeground is not null)
                {
                    foreground = selectedForeground.Value;
                }
            }

            DrawText(g, title, font, textRect, foreground);
        }
        else
        {
            //	Tab disabled: Java drew a brighter copy and a darker copy offset by (-1, -1).
            var background = GetBackgroundAt(tabIndex);
            DrawText(g, title, font, textRect, ControlPaint.Light(background));
            var darkerRect = new Rectangle(textRect.X - 1, textRect.Y - 1, textRect.Width, textRect.Height);
            DrawText(g, title, font, darkerRect, ControlPaint.Dark(background));
        }
    }

    /// <summary>
    /// Paints the icon of a tab (Java <c>PaintIcon</c>): the image at the icon rectangle's origin.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="tabPlacement">the tab placement.</param>
    /// <param name="tabIndex">the tab.</param>
    /// <param name="icon">the icon, or <see langword="null"/>.</param>
    /// <param name="iconRect">the icon rectangle.</param>
    /// <param name="isSelected">whether the tab is selected.</param>
    protected virtual void PaintIcon(Graphics g, int tabPlacement, int tabIndex, Image? icon, Rectangle iconRect,
        bool isSelected)
    {
        _ = tabPlacement;
        _ = tabIndex;
        _ = isSelected;

        if (icon is not null)
        {
            g.DrawImage(icon, iconRect.X, iconRect.Y, icon.Width, icon.Height);
        }
    }

    /// <summary>
    /// Returns the visible component of the selected tab (Java <c>getVisibleComponent</c>).
    /// </summary>
    /// <returns>the component, or <see langword="null"/>.</returns>
    private Control? GetVisibleComponent() => m_visibleComponent;

    /// <summary>
    /// Sets the visible component of the selected tab (Java <c>setVisibleComponent</c>), hiding the previous one only when
    /// it is a direct child of the pane - in the port the tab content lives inside its <see cref="TabPage"/>, which manages
    /// its own visibility, so the Java guard keeps the hide from happening.
    /// </summary>
    /// <param name="component">the component, or <see langword="null"/>.</param>
    private void SetVisibleComponent(Control? component)
    {
        if (m_visibleComponent is not null && !ReferenceEquals(m_visibleComponent, component)
            && ReferenceEquals(m_visibleComponent.Parent, m_tabPane) && m_visibleComponent.Visible)
        {
            m_visibleComponent.Visible = false;
        }

        if (component is not null && !component.Visible)
        {
            component.Visible = true;
        }

        m_visibleComponent = component;
    }

    /// <summary>
    /// Returns the text view of a tab's HTML title (Java <c>getTextViewForTab</c>). The port has no
    /// <c>javax.swing.text.View</c>, so the answer is always <see langword="null"/> and titles are drawn by
    /// <see cref="PaintText"/>.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>always <see langword="null"/>.</returns>
    protected virtual object? GetTextViewForTab(int tabIndex)
    {
        _ = tabIndex;
        return null;
    }

    /// <summary>
    /// Returns the font metrics of the pane's font (Java <c>getFontMetrics</c>).
    /// </summary>
    /// <returns>the metrics.</returns>
    protected virtual FontMetrics GetFontMetrics() => new(TabPane.Font);

    /// <summary>
    /// Whether the pane lays its tabs out left to right (Java <c>getComponentOrientation().isLeftToRight()</c>).
    /// </summary>
    /// <returns><see langword="true"/> for left-to-right.</returns>
    private bool IsLeftToRight() => TabPane.RightToLeft is RightToLeft.No or RightToLeft.Inherit;

    /// <summary>
    /// Returns the overlap of two tabs as the current renderer draws it (Java <c>renderer.getTabsOverlay()</c>).
    /// </summary>
    /// <returns>the overlay in pixels.</returns>
    private int GetTabsOverlay() => m_renderer?.GetTabsOverlay() ?? 0;

    /// <summary>
    /// Returns the insets of the pane (Java <c>tabPane.getInsets()</c>), the border/frame insets of the Swing container. A
    /// WinForms <see cref="TabControl"/> re-declares <see cref="Control.Padding"/> as a <see cref="Point"/> (the padding
    /// around its tabs) and has no AWT insets, so the port paints in client coordinates and answers empty insets; the tab
    /// area and the content area are therefore measured from the client rectangle's origin.
    /// </summary>
    /// <param name="control">the pane (unused: a control without a Swing border has empty insets).</param>
    /// <returns>the insets.</returns>
    private static Padding GetInsets(Control control)
    {
        _ = control;
        return Padding.Empty;
    }

    /******	Resolved colours and actions (read access to the ported state) ***/

    /// <summary>The tab-border shadow colour the helper resolved from the UI table or the theme (Java <c>shadow</c>).</summary>
    public Color ShadowColor => m_shadow;

    /// <summary>The tab-border dark-shadow colour (Java <c>darkShadow</c>).</summary>
    public Color DarkShadowColor => m_darkShadow;

    /// <summary>The unselected-tab light colour (Java <c>highlight</c>).</summary>
    public Color HighlightColor => m_highlight;

    /// <summary>The tab-border highlight colour (Java <c>lightHighlight</c>).</summary>
    public Color LightHighlightColor => m_lightHighlight;

    /// <summary>The selected-tab highlight colour (Java <c>selectHighlight</c>).</summary>
    public Color SelectHighlightColor => m_selectHighlight;

    /// <summary>The focus colour (Java <c>focus</c>).</summary>
    public Color FocusColor => m_focus;

    /// <summary>The tab-area background colour (Java <c>tabAreaBackground</c>).</summary>
    public Color TabAreaBackgroundColor => m_tabAreaBackground;

    /// <summary>The scroll-forward action of the scroll layout, or <see langword="null"/>.</summary>
    public ScrollTabsForwardAction? ScrollForwardAction => m_scrollForwardAction;

    /// <summary>The scroll-backward action of the scroll layout, or <see langword="null"/>.</summary>
    public ScrollTabsBackwardAction? ScrollBackwardAction => m_scrollBackwardAction;

    /******	Tab content accessors *******************************************/

    /// <summary>
    /// Returns the title of a tab (Java <c>getTitleAt</c>): the text of the <see cref="TabPage"/>, which the ported
    /// <see cref="CTabbedPane"/> already stripped of its <c>&amp;</c> mnemonic.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the title, never <see langword="null"/>.</returns>
    private string GetTitleAt(int tabIndex)
    {
        var pages = TabPane.TabPages;
        return tabIndex >= 0 && tabIndex < pages.Count ? pages[tabIndex].Text : string.Empty;
    }

    /// <summary>
    /// Returns the content component of a tab (Java <c>getComponentAt</c>): the first child of the page, which is how the
    /// ported <see cref="CTabbedPane.InsertTab"/> attaches the tab's component; <see langword="null"/> when the page holds no
    /// component.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the component, or <see langword="null"/>.</returns>
    private Control? GetComponentAt(int tabIndex)
    {
        var pages = TabPane.TabPages;
        if (tabIndex < 0 || tabIndex >= pages.Count)
        {
            return null;
        }

        var page = pages[tabIndex];
        return page.Controls.Count > 0 ? page.Controls[0] : null;
    }

    /// <summary>
    /// Returns the image of a tab (Java <c>getIconAt</c>): the image list entry the page's
    /// <see cref="TabPage.ImageIndex"/> or <see cref="TabPage.ImageKey"/> names, or <see langword="null"/>.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the image, or <see langword="null"/>.</returns>
    private Image? GetIconAt(int tabIndex)
    {
        var pages = TabPane.TabPages;
        if (tabIndex < 0 || tabIndex >= pages.Count)
        {
            return null;
        }

        var imageList = TabPane.ImageList;
        var page = pages[tabIndex];
        if (imageList is null)
        {
            return null;
        }

        if (page.ImageIndex >= 0 && page.ImageIndex < imageList.Images.Count)
        {
            return imageList.Images[page.ImageIndex];
        }

        if (!string.IsNullOrEmpty(page.ImageKey) && imageList.Images.ContainsKey(page.ImageKey))
        {
            return imageList.Images[page.ImageKey];
        }

        return null;
    }

    /// <summary>
    /// Whether a tab is enabled (Java <c>isEnabledAt</c>). WinForms has no per-tab enabled state, so every tab follows
    /// <see cref="Control.Enabled"/> - a documented gap.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns><see langword="true"/> when the pane is enabled.</returns>
    private bool IsEnabledAt(int tabIndex)
    {
        _ = tabIndex;
        return TabPane.Enabled;
    }

    /// <summary>
    /// Returns the foreground colour of a tab (Java <c>getForegroundAt</c>): the page's foreground, which inherits the
    /// pane's when it was not set.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the colour.</returns>
    private Color GetForegroundAt(int tabIndex)
    {
        var pages = TabPane.TabPages;
        return tabIndex >= 0 && tabIndex < pages.Count ? pages[tabIndex].ForeColor : TabPane.ForeColor;
    }

    /// <summary>
    /// Returns the background colour of a tab (Java <c>getBackgroundAt</c>): the page's background.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the colour.</returns>
    private Color GetBackgroundAt(int tabIndex)
    {
        var pages = TabPane.TabPages;
        return tabIndex >= 0 && tabIndex < pages.Count ? pages[tabIndex].BackColor : TabPane.BackColor;
    }

    /// <summary>
    /// Returns the Adempiere hierarchy level of a tab (the Java code read the <c>Integer</c> of
    /// <see cref="AdempiereLookAndFeel.TABLEVEL"/> from the content component): the client property of the tab's component,
    /// or of the page when the component carries none. Errors are reported on the console exactly as in Java.
    /// </summary>
    /// <param name="tabIndex">the tab.</param>
    /// <returns>the level, or 0.</returns>
    private int GetTabLevel(int tabIndex)
    {
        try
        {
            var pages = TabPane.TabPages;
            if (tabIndex < 0 || tabIndex >= pages.Count)
            {
                return 0;
            }

            var component = GetComponentAt(tabIndex);
            var value = component is not null
                ? ClientProperties.Get(component, AdempiereLookAndFeel.TABLEVEL)
                : null;
            value ??= ClientProperties.Get(pages[tabIndex], AdempiereLookAndFeel.TABLEVEL);

            return value switch
            {
                int level => level,
                null => 0,
                _ => Convert.ToInt32(value),
            };
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("AdempiereTabbedPaneUI - ClientProperty: " + exception.Message);
            return 0;
        }
    }

    /******	Small helpers ***************************************************/

    /// <summary>
    /// Interprets a client-property value as a <see cref="bool"/>, answering <see langword="null"/> for "not set" (Java's
    /// <c>(Boolean)</c> cast).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <returns>the flag, or <see langword="null"/>.</returns>
    private static bool? AsBool(object? value) => value is bool flag ? flag : null;

    /// <summary>
    /// Builds a <see cref="Padding"/> from Java's <c>Insets(top, left, bottom, right)</c> argument order.
    /// </summary>
    /// <param name="top">the top inset.</param>
    /// <param name="left">the left inset.</param>
    /// <param name="bottom">the bottom inset.</param>
    /// <param name="right">the right inset.</param>
    /// <returns>the padding.</returns>
    private static Padding Inset(int top, int left, int bottom, int right) => new(left, top, right, bottom);

    /// <summary>
    /// Rotates insets for a tab placement (Java <c>rotateInsets</c>) - the <c>BasicTabbedPaneUI</c> helper
    /// <c>getTabAreaInsets</c> uses.
    /// </summary>
    /// <param name="insets">the insets for the top placement.</param>
    /// <param name="targetPlacement">the tab placement.</param>
    /// <returns>the rotated insets.</returns>
    private static Padding RotateInsets(Padding insets, int targetPlacement)
        => targetPlacement switch
        {
            SwingConstants.LEFT => Inset(insets.Left, insets.Top, insets.Right, insets.Bottom),
            SwingConstants.BOTTOM => Inset(insets.Bottom, insets.Left, insets.Top, insets.Right),
            SwingConstants.RIGHT => Inset(insets.Left, insets.Bottom, insets.Right, insets.Top),
            _ => insets,
        };

    /// <summary>
    /// Returns a UI-default colour, or the given fallback when the table has no such entry (Java
    /// <c>UIManager.getColor</c> and a theme role for the entries the ported look-and-feels do not publish).
    /// </summary>
    /// <param name="key">the UI key.</param>
    /// <param name="fallback">the fallback colour.</param>
    /// <returns>the colour.</returns>
    private static Color GetColor(string key, Color fallback) => UIManager.GetColor(key) ?? fallback;

    /// <summary>
    /// Returns a UI-default integer, or the given fallback when the table has no such entry (Java
    /// <c>UIManager.getInt</c>).
    /// </summary>
    /// <param name="key">the UI key.</param>
    /// <param name="fallback">the fallback value.</param>
    /// <returns>the value.</returns>
    private static int GetInt(string key, int fallback) => UIManager.Get(key) is int value ? value : fallback;

    /// <summary>
    /// Returns a UI-default <see cref="Padding"/>, or the given fallback when the table has no such entry (Java
    /// <c>UIManager.getInsets</c>).
    /// </summary>
    /// <param name="key">the UI key.</param>
    /// <param name="fallback">the fallback insets.</param>
    /// <returns>the insets.</returns>
    private static Padding GetPadding(string key, Padding fallback)
        => UIManager.Get(key) is Padding value ? value : fallback;

    /// <summary>
    /// Fills a rectangle with a colour (Java <c>Graphics.fillRect</c>); degenerate rectangles paint nothing, as in Java.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="color">the colour.</param>
    /// <param name="x">the x.</param>
    /// <param name="y">the y.</param>
    /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
    internal static void FillRect(Graphics g, Color color, int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, x, y, width, height);
    }

    /// <summary>
    /// Draws a one-pixel line (Java <c>Graphics.drawLine</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="color">the colour.</param>
    /// <param name="x1">the first x.</param>
    /// <param name="y1">the first y.</param>
    /// <param name="x2">the second x.</param>
    /// <param name="y2">the second y.</param>
    internal static void DrawLine(Graphics g, Color color, int x1, int y1, int x2, int y2)
    {
        using var pen = new Pen(color);
        g.DrawLine(pen, x1, y1, x2, y2);
    }

    /// <summary>
    /// Draws a one-pixel rectangle outline (Java <c>Graphics.drawRect</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="color">the colour.</param>
    /// <param name="x">the x.</param>
    /// <param name="y">the y.</param>
    /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
    internal static void DrawRect(Graphics g, Color color, int x, int y, int width, int height)
    {
        if (width < 0 || height < 0)
        {
            return;
        }

        using var pen = new Pen(color);
        g.DrawRectangle(pen, x, y, width, height);
    }

    /// <summary>
    /// Intersects the current clip with a polygon (Java <c>Graphics2D.clip(Shape)</c>).
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="points">the polygon vertices.</param>
    private static void SetClip(Graphics g, Point[] points)
    {
        if (points.Length < 3)
        {
            return;
        }

        using var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddPolygon(points);
        g.SetClip(path, System.Drawing.Drawing2D.CombineMode.Intersect);
    }

    /// <summary>
    /// Draws a string in a rectangle (Java's <c>SwingUtilities2.drawString</c> with the baseline arithmetic of
    /// <c>FontMetrics.getAscent</c>): the port draws the text with GDI+ inside the rectangle, vertically centred and left
    /// aligned, which is the Java origin for the tab titles.
    /// </summary>
    /// <param name="g">the graphics context.</param>
    /// <param name="text">the text.</param>
    /// <param name="font">the font.</param>
    /// <param name="rect">the rectangle.</param>
    /// <param name="color">the colour.</param>
    internal static void DrawText(Graphics g, string text, Font font, Rectangle rect, Color color)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        //	Draw with the same flags FontMetrics.GetStringWidth measures with (TextRenderer.MeasureText, NoPrefix, padding
        //	included): NoPadding/EndEllipsis shifted the painted title and clipped its last letter.
        TextRenderer.DrawText(g, text, font, rect, color,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }

    /// <summary>
    /// Fills a region with the pane's background (the port's <c>tabPane.getBackground()</c>): the pane's
    /// background when the pane carries one, otherwise the flat background colour.
    /// background when the pane carries one, otherwise the flat background colour.
    /// <param name="g">the graphics context.</param>
    /// <param name="pane">the pane.</param>
    /// <param name="x">the x.</param>
    /// <param name="y">the y.</param>
    /// <param name="width">the width.</param>
    /// <param name="height">the height.</param>
    private static void FillWithBackground(Graphics g, CTabbedPane pane, int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var background = pane.GetBackgroundColor();
        if (background is not null)
        {
            background.PaintRect(g, pane, x, y, width, height);
            return;
        }

        FillRect(g, pane.BackColor, x, y, width, height);
    }

    /******	Local support types *********************************************/

    /// <summary>
    /// Metrics of a font, the port's stand-in for <c>java.awt.FontMetrics</c>: the line height is
    /// <see cref="Font.Height"/> and a string width is measured with <see cref="TextRenderer"/> (no kerning-pair cache, which
    /// is the documented approximation of <c>FontMetrics.stringWidth</c>).
    /// </summary>
    public sealed class FontMetrics
    {
        /// <summary>Creates the metrics of a font.</summary>
        /// <param name="font">the font.</param>
        public FontMetrics(Font font)
        {
            ArgumentNullException.ThrowIfNull(font);
            Font = font;
            Height = font.Height;
        }

        /// <summary>The measured font.</summary>
        public Font Font { get; }

        /// <summary>The line height (Java <c>FontMetrics.getHeight()</c>).</summary>
        public int Height { get; }

        /// <summary>The ascent of the font (Java <c>FontMetrics.getAscent()</c>), approximated from the line height.</summary>
        public int Ascent => (int)Math.Round(Height * 0.8);

        /// <summary>Returns the width of a string (Java <c>FontMetrics.stringWidth</c>).</summary>
        /// <param name="text">the text, or <see langword="null"/>.</param>
        /// <returns>the width in pixels.</returns>
        public int GetStringWidth(string? text)
            => string.IsNullOrEmpty(text)
                ? 0
                : TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width;

        /// <summary>Returns the bounds of a string (Java <c>FontMetrics.getStringBounds</c>).</summary>
        /// <param name="text">the text, or <see langword="null"/>.</param>
        /// <returns>the size.</returns>
        public Size GetStringBounds(string? text)
            => string.IsNullOrEmpty(text)
                ? new Size(0, Height)
                : TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPrefix);
    }

    /// <summary>
    /// The port's stand-in for <c>SwingUtilities.layoutCompoundLabel</c>: it lays an icon and a text out in a tab
    /// rectangle. The tab layout uses the centred vertical alignment with the text trailing the icon (and the left-aligned
    /// variant for vertical tabs); those combinations are implemented, the text is clipped to the view rectangle, and the
    /// remaining Swing combinations are documented as not needed by this file.
    /// </summary>
    private static class LabelLayout
    {
        /// <summary>
        /// Lays a compound label out (Java <c>SwingUtilities.layoutCompoundLabel</c>).
        /// </summary>
        /// <param name="metrics">the font metrics.</param>
        /// <param name="text">the text, or <see langword="null"/>.</param>
        /// <param name="icon">the icon, or <see langword="null"/>.</param>
        /// <param name="verticalAlignment">the vertical alignment of the label block.</param>
        /// <param name="horizontalAlignment">the horizontal alignment of the label block.</param>
        /// <param name="verticalTextPosition">the vertical position of the text relative to the icon.</param>
        /// <param name="horizontalTextPosition">the horizontal position of the text relative to the icon.</param>
        /// <param name="viewRect">the rectangle to lay the label out in.</param>
        /// <param name="iconRect">receives the icon rectangle.</param>
        /// <param name="textRect">receives the text rectangle.</param>
        /// <param name="textIconGap">the gap between the icon and the text.</param>
        public static void LayoutCompoundLabel(FontMetrics metrics, string? text, Image? icon,
            int verticalAlignment, int horizontalAlignment, int verticalTextPosition, int horizontalTextPosition,
            Rectangle viewRect, ref Rectangle iconRect, ref Rectangle textRect, int textIconGap)
        {
            ArgumentNullException.ThrowIfNull(metrics);

            iconRect = Rectangle.Empty;
            textRect = Rectangle.Empty;

            if (viewRect.Width <= 0 || viewRect.Height <= 0)
            {
                return;
            }

            var hasText = !string.IsNullOrEmpty(text);
            var textSize = hasText ? metrics.GetStringBounds(text) : Size.Empty;
            var iconWidth = icon?.Width ?? 0;
            var iconHeight = icon?.Height ?? 0;

            if (icon is not null && hasText && horizontalTextPosition == SwingConstants.TRAILING)
            {
                var textWidth = Math.Min(textSize.Width, Math.Max(0, viewRect.Width - iconWidth - textIconGap));
                var totalWidth = iconWidth + textIconGap + textWidth;
                var totalHeight = Math.Max(iconHeight, textSize.Height);
                var x = horizontalAlignment switch
                {
                    SwingConstants.LEFT => viewRect.X,
                    SwingConstants.RIGHT => viewRect.X + viewRect.Width - totalWidth,
                    _ => viewRect.X + (viewRect.Width - totalWidth) / 2,
                };
                var y = verticalAlignment switch
                {
                    SwingConstants.TOP => viewRect.Y,
                    SwingConstants.BOTTOM => viewRect.Y + viewRect.Height - totalHeight,
                    _ => viewRect.Y + (viewRect.Height - totalHeight) / 2,
                };

                iconRect = new Rectangle(x, y + (totalHeight - iconHeight) / 2, iconWidth, iconHeight);
                var textY = verticalTextPosition switch
                {
                    SwingConstants.TOP => y,
                    SwingConstants.BOTTOM => y + totalHeight - textSize.Height,
                    _ => y + (totalHeight - textSize.Height) / 2,
                };
                textRect = new Rectangle(x + iconWidth + textIconGap, textY, textWidth, textSize.Height);
            }
            else if (icon is not null && !hasText)
            {
                var x = horizontalAlignment switch
                {
                    SwingConstants.LEFT => viewRect.X,
                    SwingConstants.RIGHT => viewRect.X + viewRect.Width - iconWidth,
                    _ => viewRect.X + (viewRect.Width - iconWidth) / 2,
                };
                var y = verticalAlignment switch
                {
                    SwingConstants.TOP => viewRect.Y,
                    SwingConstants.BOTTOM => viewRect.Y + viewRect.Height - iconHeight,
                    _ => viewRect.Y + (viewRect.Height - iconHeight) / 2,
                };
                iconRect = new Rectangle(x, y, iconWidth, iconHeight);
            }
            else if (hasText)
            {
                var textWidth = Math.Min(textSize.Width, viewRect.Width);
                var x = horizontalAlignment switch
                {
                    SwingConstants.LEFT => viewRect.X,
                    SwingConstants.RIGHT => viewRect.X + viewRect.Width - textWidth,
                    _ => viewRect.X + (viewRect.Width - textWidth) / 2,
                };
                var y = verticalAlignment switch
                {
                    SwingConstants.TOP => viewRect.Y,
                    SwingConstants.BOTTOM => viewRect.Y + viewRect.Height - textSize.Height,
                    _ => viewRect.Y + (viewRect.Height - textSize.Height) / 2,
                };
                textRect = new Rectangle(x, y, textWidth, textSize.Height);
            }
        }
    }

    /******	Renderers (Java private static nested classes) ******************/

    /// <summary>
    /// Abstract superclass of all tab renderers (Java nested class <c>AbstractRenderer</c>): it resolves the tab-border
    /// colours, answers the geometric knobs the layout asks for and declares the painting hooks the eight concrete renderers
    /// implement. Java declared its members <c>protected</c>; the port uses <c>public</c> on this private nested type because a
    /// C# enclosing type cannot reach a protected member of a nested type (documented substitution).
    /// </summary>
    private abstract class AbstractRenderer
    {
        /// <summary>No insets (Java <c>EMPTY_INSETS</c>).</summary>
        protected static readonly Padding EMPTY_INSETS = Inset(0, 0, 0, 0);

        /// <summary>One pixel on the north edge (Java <c>NORTH_INSETS</c>).</summary>
        protected static readonly Padding NORTH_INSETS = Inset(1, 0, 0, 0);

        /// <summary>One pixel on the west edge (Java <c>WEST_INSETS</c>).</summary>
        protected static readonly Padding WEST_INSETS = Inset(0, 1, 0, 0);

        /// <summary>One pixel on the south edge (Java <c>SOUTH_INSETS</c>).</summary>
        protected static readonly Padding SOUTH_INSETS = Inset(0, 0, 1, 0);

        /// <summary>One pixel on the east edge (Java <c>EAST_INSETS</c>).</summary>
        protected static readonly Padding EAST_INSETS = Inset(0, 0, 0, 1);

        /// <summary>The pane the renderer paints (Java field <c>tabPane</c>).</summary>
        protected readonly CTabbedPane m_tabPane;

        /// <summary>The tab placement the renderer was created for (Java field <c>tabPlacement</c>).</summary>
        protected readonly int m_tabPlacement;

        /// <summary>The tab shadow colour (Java field <c>shadowColor</c>).</summary>
        protected Color m_shadowColor;

        /// <summary>The tab dark-shadow colour (Java field <c>darkShadow</c>).</summary>
        protected Color m_darkShadow;

        /// <summary>The selected-tab colour (Java field <c>selectColor</c>).</summary>
        protected Color m_selectColor;

        /// <summary>The light colour of an unselected tab (Java field <c>selectLight</c>).</summary>
        protected Color m_selectLight;

        /// <summary>The selected-tab highlight colour (Java field <c>selectHighlight</c>).</summary>
        protected Color m_selectHighlight;

        /// <summary>The highlight colour of a tab border (Java field <c>lightHighlight</c>).</summary>
        protected Color m_lightHighlight;

        /// <summary>The focus colour (Java field <c>focus</c>).</summary>
        protected Color m_focus;

        /// <summary>Creates the renderer for a pane (Java <c>AbstractRenderer(JTabbedPane)</c>).</summary>
        /// <param name="tabPane">the pane.</param>
        protected AbstractRenderer(CTabbedPane tabPane)
        {
            InitColors();
            m_tabPane = tabPane;
            m_tabPlacement = tabPane.GetTabPlacement();
        }

        /// <summary>Creates the renderer for a tab placement (Java <c>createRenderer</c>).</summary>
        /// <param name="tabPane">the pane.</param>
        /// <returns>the renderer.</returns>
        public static AbstractRenderer CreateRenderer(CTabbedPane tabPane) => tabPane.GetTabPlacement() switch
        {
            SwingConstants.TOP => new TopRenderer(tabPane),
            SwingConstants.BOTTOM => new BottomRenderer(tabPane),
            SwingConstants.LEFT => new LeftRenderer(tabPane),
            SwingConstants.RIGHT => new RightRenderer(tabPane),
            _ => new TopRenderer(tabPane),
        };

        /// <summary>Creates the embedded renderer for a tab placement (Java <c>createEmbeddedRenderer</c>).</summary>
        /// <param name="tabPane">the pane.</param>
        /// <returns>the renderer.</returns>
        public static AbstractRenderer CreateEmbeddedRenderer(CTabbedPane tabPane) => tabPane.GetTabPlacement() switch
        {
            SwingConstants.TOP => new TopEmbeddedRenderer(tabPane),
            SwingConstants.BOTTOM => new BottomEmbeddedRenderer(tabPane),
            SwingConstants.LEFT => new LeftEmbeddedRenderer(tabPane),
            SwingConstants.RIGHT => new RightEmbeddedRenderer(tabPane),
            _ => new TopEmbeddedRenderer(tabPane),
        };

        /// <summary>
        /// Resolves the renderer colours (Java <c>initColors</c>) from the UI table, with the active theme as the fallback for
        /// the Metal entries the ported look-and-feels do not publish, and mixes the selected-tab light colour out of the
        /// selected and highlight colours.
        /// </summary>
        private void InitColors()
        {
            var theme = CompiereLookAndFeel.GetCurrentTheme();

            m_shadowColor = GetColor("TabbedPane.shadow", theme.GetControlShadow());
            m_darkShadow = GetColor("TabbedPane.darkShadow", theme.GetControlDarkShadow());
            m_selectColor = GetColor("TabbedPane.selected", theme.GetControlHighlight());
            m_focus = GetColor("TabbedPane.focus", theme.GetFocusColor());
            m_selectHighlight = GetColor("TabbedPane.selectHighlight", theme.GetPrimaryControlHighlight());
            m_lightHighlight = GetColor("TabbedPane.highlight", theme.GetControlHighlight());
            m_selectLight = Color.FromArgb(
                (2 * m_selectColor.R + m_selectHighlight.R) / 3,
                (2 * m_selectColor.G + m_selectHighlight.G) / 3,
                (2 * m_selectColor.B + m_selectHighlight.B) / 3);
        }

        /// <summary>
        /// Whether the tab is the first displayed one (Java <c>isFirstDisplayedTab</c>; the body only compares the index and
        /// keeps the position/pane-border arguments for compatibility).
        /// </summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="position">the position (unused).</param>
        /// <param name="paneBorder">the pane border (unused).</param>
        /// <returns><see langword="true"/> for tab 0.</returns>
        public virtual bool IsFirstDisplayedTab(int tabIndex, int position, int paneBorder)
        {
            _ = position;
            _ = paneBorder;
            return tabIndex == 0;
        }

        /// <summary>Returns the tab-area insets (Java <c>getTabAreaInsets</c>).</summary>
        /// <param name="defaultInsets">the defaults from the UI table.</param>
        /// <returns>the insets.</returns>
        public virtual Padding GetTabAreaInsets(Padding defaultInsets) => defaultInsets;

        /// <summary>Returns the content-border insets (Java <c>getContentBorderInsets</c>).</summary>
        /// <param name="defaultInsets">the defaults from the UI table.</param>
        /// <returns>the insets.</returns>
        public virtual Padding GetContentBorderInsets(Padding defaultInsets) => defaultInsets;

        /// <summary>Returns the horizontal label shift (Java <c>getTabLabelShiftX</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        /// <returns>the shift.</returns>
        public virtual int GetTabLabelShiftX(int tabIndex, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            return 0;
        }

        /// <summary>Returns the vertical label shift (Java <c>getTabLabelShiftY</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        /// <returns>the shift.</returns>
        public virtual int GetTabLabelShiftY(int tabIndex, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            return 0;
        }

        /// <summary>Returns the overlap of two tab runs (Java <c>getTabRunOverlay</c>).</summary>
        /// <param name="tabRunOverlay">the default from the UI table.</param>
        /// <returns>the overlay.</returns>
        public virtual int GetTabRunOverlay(int tabRunOverlay) => tabRunOverlay;

        /// <summary>Whether a run should be padded to the width of the wider runs (Java <c>shouldPadTabRun</c>).</summary>
        /// <param name="run">the run.</param>
        /// <param name="aPriori">the base answer.</param>
        /// <returns>the answer.</returns>
        public virtual bool ShouldPadTabRun(int run, bool aPriori)
        {
            _ = run;
            return aPriori;
        }

        /// <summary>Returns the indent of a run (Java <c>getTabRunIndent</c>).</summary>
        /// <param name="run">the run.</param>
        /// <returns>the indent in pixels.</returns>
        public virtual int GetTabRunIndent(int run)
        {
            _ = run;
            return 0;
        }

        /// <summary>Returns the insets of a tab (Java <c>getTabInsets</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults from the UI table.</param>
        /// <returns>the insets.</returns>
        public abstract Padding GetTabInsets(int tabIndex, Padding tabInsets);

        /// <summary>Draws the focus rectangle of a tab (Java <c>paintFocusIndicator</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public abstract void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected);

        /// <summary>Fills the background of a tab (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public abstract void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected);

        /// <summary>Paints the border of a tab (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public abstract void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected);

        /// <summary>Returns the additional insets of the selected tab (Java <c>getSelectedTabPadInsets</c>).</summary>
        /// <returns>the insets.</returns>
        public virtual Padding GetSelectedTabPadInsets() => EMPTY_INSETS;

        /// <summary>Draws the top edge of the content border (Java <c>paintContentBorderTopEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public virtual void PaintContentBorderTopEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            if (isContentBorderPainted)
            {
                FillRect(g, m_selectHighlight, x, y, w - 1, 1);
            }
        }

        /// <summary>Draws the bottom edge of the content border (Java <c>paintContentBorderBottomEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public virtual void PaintContentBorderBottomEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            if (isContentBorderPainted)
            {
                FillRect(g, m_darkShadow, x, y + h - 1, w - 1, 1);
            }
        }

        /// <summary>Draws the left edge of the content border (Java <c>paintContentBorderLeftEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public virtual void PaintContentBorderLeftEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            if (isContentBorderPainted)
            {
                FillRect(g, m_selectHighlight, x, y, 1, h - 1);
            }
        }

        /// <summary>Draws the right edge of the content border (Java <c>paintContentBorderRightEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public virtual void PaintContentBorderRightEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            if (isContentBorderPainted)
            {
                FillRect(g, m_darkShadow, x + w - 1, y, 1, h);
            }
        }

        /// <summary>Returns the overlap of two tabs (Java <c>getTabsOverlay</c>).</summary>
        /// <returns>the overlay in pixels.</returns>
        public virtual int GetTabsOverlay() => 0;
    }

    /// <summary>
    /// Renderer for tabs above the content with normal decoration (Java nested class <c>TopRenderer</c>).
    /// </summary>
    private sealed class TopRenderer : AbstractRenderer
    {
        /// <summary>Creates the renderer.</summary>
        /// <param name="tabPane">the pane.</param>
        public TopRenderer(CTabbedPane tabPane)
            : base(tabPane)
        {
        }

        /// <summary>Returns the tab-area insets (Java <c>getTabAreaInsets</c>).</summary>
        /// <param name="defaultInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabAreaInsets(Padding defaultInsets)
            => Inset(defaultInsets.Top, defaultInsets.Left + 4, defaultInsets.Bottom, defaultInsets.Right);

        /// <summary>Returns the vertical label shift (Java <c>getTabLabelShiftY</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        /// <returns>the shift.</returns>
        public override int GetTabLabelShiftY(int tabIndex, bool isSelected)
        {
            _ = tabIndex;
            return isSelected ? -1 : 0;
        }

        /// <summary>Returns the overlap of two runs (Java <c>getTabRunOverlay</c>).</summary>
        /// <param name="tabRunOverlay">the default.</param>
        /// <returns>the overlay.</returns>
        public override int GetTabRunOverlay(int tabRunOverlay) => tabRunOverlay - 2;

        /// <summary>Returns the indent of a run (Java <c>getTabRunIndent</c>).</summary>
        /// <param name="run">the run.</param>
        /// <returns>six pixels per run.</returns>
        public override int GetTabRunIndent(int run) => 6 * run;

        /// <summary>Returns the pad insets of the selected tab (Java <c>getSelectedTabPadInsets</c>).</summary>
        /// <returns>the insets.</returns>
        public override Padding GetSelectedTabPadInsets() => NORTH_INSETS;

        /// <summary>Returns the tab insets (Java <c>getTabInsets</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabInsets(int tabIndex, Padding tabInsets)
        {
            _ = tabIndex;
            return Inset(tabInsets.Top - 1, tabInsets.Left - 4, tabInsets.Bottom, tabInsets.Right - 4);
        }

        /// <summary>Draws the focus rectangle (Java <c>paintFocusIndicator</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected)
        {
            _ = iconRect;
            _ = textRect;

            if (!m_tabPane.Focused || !isSelected)
            {
                return;
            }

            var tabRect = rects[tabIndex];
            DrawRect(g, m_focus, tabRect.X + 4, tabRect.Y + 1, tabRect.Width - 9, tabRect.Height - 3);
        }

        /// <summary>Fills the tab background (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;

            var sel = isSelected ? 0 : 1;
            FillRect(g, m_selectColor, x, y + sel, w, h / 2);
            FillRect(g, m_selectColor, x - 1, y + sel + h / 2, w + 2, h - h / 2);
        }

        /// <summary>Paints the tab border (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;

            g.TranslateTransform(x - 4, y);

            //	top = 0
            var right = w + 6;

            //	Paint the border.
            //	Paint the left.
            DrawLine(g, m_selectHighlight, 1, h - 1, 4, 4);
            FillRect(g, m_selectHighlight, 5, 2, 1, 2);
            FillRect(g, m_selectHighlight, 6, 1, 1, 1);

            //	Paint the top.
            FillRect(g, m_selectHighlight, 7, 0, right - 12, 1);

            //	Paint the right.
            DrawLine(g, m_darkShadow, right, h - 1, right - 3, 4);
            FillRect(g, m_darkShadow, right - 4, 2, 1, 2);
            FillRect(g, m_darkShadow, right - 5, 1, 1, 1);

            g.TranslateTransform(-x + 4, -y);
        }

        /// <summary>Draws the top edge of the content border (Java <c>paintContentBorderTopEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public override void PaintContentBorderTopEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            _ = h;
            _ = isContentBorderPainted;

            var right = x + w - 1;
            var top = y;

            if (drawBroken && selRect.X >= x && selRect.X <= x + w)
            {
                //	Break the line to show the visual connection to the selected tab.
                FillRect(g, m_selectHighlight, x, top, selRect.X - 2 - x, 1);
                if (selRect.X + selRect.Width < x + w - 2)
                {
                    FillRect(g, m_selectHighlight, selRect.X + selRect.Width + 2, top,
                        right - 2 - selRect.X - selRect.Width, 1);
                }
                else
                {
                    FillRect(g, m_selectHighlight, x + w - 2, top, 1, 1);
                }
            }
            else
            {
                FillRect(g, m_selectHighlight, x, top, w - 1, 1);
            }
        }

        /// <summary>Returns the overlap of two tabs (Java <c>getTabsOverlay</c>).</summary>
        /// <returns>six pixels.</returns>
        public override int GetTabsOverlay() => 6;
    }

    /// <summary>
    /// Renderer for tabs below the content with normal decoration (Java nested class <c>BottomRenderer</c>).
    /// </summary>
    private sealed class BottomRenderer : AbstractRenderer
    {
        /// <summary>Creates the renderer.</summary>
        /// <param name="tabPane">the pane.</param>
        public BottomRenderer(CTabbedPane tabPane)
            : base(tabPane)
        {
        }

        /// <summary>Returns the tab-area insets (Java <c>getTabAreaInsets</c>).</summary>
        /// <param name="defaultInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabAreaInsets(Padding defaultInsets)
            => Inset(defaultInsets.Top, defaultInsets.Left + 5, defaultInsets.Bottom, defaultInsets.Right);

        /// <summary>Returns the vertical label shift (Java <c>getTabLabelShiftY</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        /// <returns>the shift.</returns>
        public override int GetTabLabelShiftY(int tabIndex, bool isSelected)
        {
            _ = tabIndex;
            return isSelected ? 0 : -1;
        }

        /// <summary>Returns the overlap of two runs (Java <c>getTabRunOverlay</c>).</summary>
        /// <param name="tabRunOverlay">the default.</param>
        /// <returns>the overlay.</returns>
        public override int GetTabRunOverlay(int tabRunOverlay) => tabRunOverlay - 2;

        /// <summary>Returns the indent of a run (Java <c>getTabRunIndent</c>).</summary>
        /// <param name="run">the run.</param>
        /// <returns>six pixels per run.</returns>
        public override int GetTabRunIndent(int run) => 6 * run;

        /// <summary>Returns the pad insets of the selected tab (Java <c>getSelectedTabPadInsets</c>).</summary>
        /// <returns>the insets.</returns>
        public override Padding GetSelectedTabPadInsets() => SOUTH_INSETS;

        /// <summary>Returns the tab insets (Java <c>getTabInsets</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabInsets(int tabIndex, Padding tabInsets)
        {
            _ = tabIndex;
            return Inset(tabInsets.Top, tabInsets.Left - 2, tabInsets.Bottom, tabInsets.Right - 2);
        }

        /// <summary>Draws the focus rectangle (Java <c>paintFocusIndicator</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected)
        {
            _ = iconRect;
            _ = textRect;

            if (!m_tabPane.Focused || !isSelected)
            {
                return;
            }

            var tabRect = rects[tabIndex];
            DrawRect(g, m_focus, tabRect.X + 6, tabRect.Y, tabRect.Width - 12, tabRect.Height - 3);
        }

        /// <summary>Fills the tab background (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            FillRect(g, m_selectColor, x, y, w, h);
        }

        /// <summary>Paints the tab border (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;

            var bottom = h - 1;
            var right = w + 4;

            g.TranslateTransform(x - 3, y);

            //	Paint the border.
            //	Paint the left.
            FillRect(g, m_selectHighlight, 0, 0, 1, 2);
            DrawLine(g, m_selectHighlight, 0, 2, 4, bottom - 4);
            FillRect(g, m_selectHighlight, 5, bottom - 3, 1, 2);
            FillRect(g, m_selectHighlight, 6, bottom - 1, 1, 1);

            //	Paint the bottom.
            FillRect(g, m_selectHighlight, 7, bottom, 1, 1);
            FillRect(g, m_darkShadow, 8, bottom, right - 13, 1);

            //	Paint the right.
            DrawLine(g, m_darkShadow, right + 1, 0, right - 3, bottom - 4);
            FillRect(g, m_darkShadow, right - 4, bottom - 3, 1, 2);
            FillRect(g, m_darkShadow, right - 5, bottom - 1, 1, 1);

            g.TranslateTransform(-x + 3, -y);
        }

        /// <summary>Draws the bottom edge of the content border (Java <c>paintContentBorderBottomEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public override void PaintContentBorderBottomEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            _ = isContentBorderPainted;

            var bottom = y + h - 1;
            var right = x + w - 1;
            g.TranslateTransform(x, bottom);

            if (drawBroken && selRect.X >= x && selRect.X <= x + w)
            {
                //	Break the line to show the visual connection to the selected tab.
                FillRect(g, m_darkShadow, 0, 0, selRect.X - x - 2, 1);
                if (selRect.X + selRect.Width < x + w - 2)
                {
                    FillRect(g, m_darkShadow, selRect.X + selRect.Width + 2 - x, 0,
                        right - selRect.X - selRect.Width - 2, 1);
                }
            }
            else
            {
                FillRect(g, m_darkShadow, 0, 0, w - 1, 1);
            }

            g.TranslateTransform(-x, -bottom);
        }

        /// <summary>Returns the overlap of two tabs (Java <c>getTabsOverlay</c>).</summary>
        /// <returns>four pixels.</returns>
        public override int GetTabsOverlay() => 4;
    }

    /// <summary>
    /// Renderer for tabs on the left with normal decoration (Java nested class <c>LeftRenderer</c>).
    /// </summary>
    private sealed class LeftRenderer : AbstractRenderer
    {
        /// <summary>Creates the renderer.</summary>
        /// <param name="tabPane">the pane.</param>
        public LeftRenderer(CTabbedPane tabPane)
            : base(tabPane)
        {
        }

        /// <summary>Returns the tab-area insets (Java <c>getTabAreaInsets</c>).</summary>
        /// <param name="defaultInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabAreaInsets(Padding defaultInsets)
            => Inset(defaultInsets.Top + 4, defaultInsets.Left, defaultInsets.Bottom, defaultInsets.Right);

        /// <summary>Returns the horizontal label shift (Java <c>getTabLabelShiftX</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        /// <returns>one pixel.</returns>
        public override int GetTabLabelShiftX(int tabIndex, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            return 1;
        }

        /// <summary>Returns the overlap of two runs (Java <c>getTabRunOverlay</c>).</summary>
        /// <param name="tabRunOverlay">the default.</param>
        /// <returns>one pixel.</returns>
        public override int GetTabRunOverlay(int tabRunOverlay)
        {
            _ = tabRunOverlay;
            return 1;
        }

        /// <summary>Whether a run is padded (Java <c>shouldPadTabRun</c>): never for vertical tabs.</summary>
        /// <param name="run">the run.</param>
        /// <param name="aPriori">the base answer.</param>
        /// <returns><see langword="false"/>.</returns>
        public override bool ShouldPadTabRun(int run, bool aPriori)
        {
            _ = run;
            _ = aPriori;
            return false;
        }

        /// <summary>Returns the tab insets (Java <c>getTabInsets</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabInsets(int tabIndex, Padding tabInsets)
        {
            _ = tabIndex;
            return Inset(tabInsets.Top, tabInsets.Left - 5, tabInsets.Bottom + 1, tabInsets.Right - 5);
        }

        /// <summary>Returns the pad insets of the selected tab (Java <c>getSelectedTabPadInsets</c>).</summary>
        /// <returns>the insets.</returns>
        public override Padding GetSelectedTabPadInsets() => WEST_INSETS;

        /// <summary>Draws the focus rectangle (Java <c>paintFocusIndicator</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected)
        {
            _ = iconRect;
            _ = textRect;

            if (!m_tabPane.Focused || !isSelected)
            {
                return;
            }

            var tabRect = rects[tabIndex];
            DrawRect(g, m_focus, tabRect.X + 3, tabRect.Y + 2, tabRect.Width - 6, tabRect.Height - 5);
        }

        /// <summary>Fills the tab background (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;

            if (!isSelected)
            {
                FillRect(g, m_selectLight, x + 1, y + 1, w - 1, h - 2);
            }
            else
            {
                FillRect(g, m_selectColor, x + 1, y + 1, w - 3, h - 2);
            }
        }

        /// <summary>Paints the tab border (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;

            var bottom = h - 1;
            const int left = 0;
            g.TranslateTransform(x, y);

            //	Paint the border.
            //	Paint the top.
            FillRect(g, m_selectHighlight, left + 2, 0, w - 2 - left, 1);

            //	Paint the left.
            FillRect(g, m_selectHighlight, left + 1, 1, 1, 1);
            FillRect(g, m_selectHighlight, left, 2, 1, bottom - 3);
            FillRect(g, m_darkShadow, left + 1, bottom - 1, 1, 1);

            //	Paint the bottom.
            FillRect(g, m_darkShadow, left + 2, bottom, w - 2 - left, 1);

            g.TranslateTransform(-x, -y);
        }

        /// <summary>Draws the left edge of the content border (Java <c>paintContentBorderLeftEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public override void PaintContentBorderLeftEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            _ = w;
            _ = isContentBorderPainted;

            if (drawBroken && selRect.Y >= y && selRect.Y <= y + h)
            {
                //	Break the line to show the visual connection to the selected tab.
                FillRect(g, m_selectHighlight, x, y, 1, selRect.Y + 1 - y);
                if (selRect.Y + selRect.Height < y + h - 2)
                {
                    FillRect(g, m_selectHighlight, x, selRect.Y + selRect.Height - 1, 1,
                        y + h - selRect.Y - selRect.Height);
                }
            }
            else
            {
                FillRect(g, m_selectHighlight, x, y, 1, h - 1);
            }
        }
    }

    /// <summary>
    /// Renderer for tabs on the right with normal decoration (Java nested class <c>RightRenderer</c>).
    /// </summary>
    private sealed class RightRenderer : AbstractRenderer
    {
        /// <summary>Creates the renderer.</summary>
        /// <param name="tabPane">the pane.</param>
        public RightRenderer(CTabbedPane tabPane)
            : base(tabPane)
        {
        }

        /// <summary>Returns the horizontal label shift (Java <c>getTabLabelShiftX</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        /// <returns>one pixel.</returns>
        public override int GetTabLabelShiftX(int tabIndex, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            return 1;
        }

        /// <summary>Returns the overlap of two runs (Java <c>getTabRunOverlay</c>).</summary>
        /// <param name="tabRunOverlay">the default.</param>
        /// <returns>one pixel.</returns>
        public override int GetTabRunOverlay(int tabRunOverlay)
        {
            _ = tabRunOverlay;
            return 1;
        }

        /// <summary>Whether a run is padded (Java <c>shouldPadTabRun</c>): never for vertical tabs.</summary>
        /// <param name="run">the run.</param>
        /// <param name="aPriori">the base answer.</param>
        /// <returns><see langword="false"/>.</returns>
        public override bool ShouldPadTabRun(int run, bool aPriori)
        {
            _ = run;
            _ = aPriori;
            return false;
        }

        /// <summary>Returns the tab insets (Java <c>getTabInsets</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabInsets(int tabIndex, Padding tabInsets)
        {
            _ = tabIndex;
            return Inset(tabInsets.Top, tabInsets.Left - 5, tabInsets.Bottom + 1, tabInsets.Right - 5);
        }

        /// <summary>Returns the pad insets of the selected tab (Java <c>getSelectedTabPadInsets</c>).</summary>
        /// <returns>the insets.</returns>
        public override Padding GetSelectedTabPadInsets() => EAST_INSETS;

        /// <summary>Draws the focus rectangle (Java <c>paintFocusIndicator</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected)
        {
            _ = iconRect;
            _ = textRect;

            if (!m_tabPane.Focused || !isSelected)
            {
                return;
            }

            var tabRect = rects[tabIndex];
            DrawRect(g, m_focus, tabRect.X + 3, tabRect.Y + 2, tabRect.Width - 6, tabRect.Height - 5);
        }

        /// <summary>Fills the tab background (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;

            if (!isSelected)
            {
                FillRect(g, m_selectLight, x, y, w, h);
            }
            else
            {
                FillRect(g, m_selectColor, x + 2, y, w - 2, h);
            }
        }

        /// <summary>Paints the tab border (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;

            var bottom = h - 1;
            var right = w;

            g.TranslateTransform(x, y);

            //	Paint the border.
            FillRect(g, m_selectHighlight, 0, 0, right - 1, 1);

            //	Paint the right.
            FillRect(g, m_darkShadow, right - 1, 1, 1, 1);
            FillRect(g, m_darkShadow, right, 2, 1, bottom - 3);

            //	Paint the bottom.
            FillRect(g, m_darkShadow, right - 1, bottom - 1, 1, 1);
            FillRect(g, m_darkShadow, 0, bottom, right - 1, 1);

            g.TranslateTransform(-x, -y);
        }

        /// <summary>Draws the right edge of the content border (Java <c>paintContentBorderRightEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public override void PaintContentBorderRightEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            _ = isContentBorderPainted;

            if (drawBroken && selRect.Y >= y && selRect.Y <= y + h)
            {
                //	Break the line to show the visual connection to the selected tab.
                FillRect(g, m_darkShadow, x + w - 1, y, 1, selRect.Y - y);
                if (selRect.Y + selRect.Height < y + h - 2)
                {
                    FillRect(g, m_darkShadow, x + w - 1, selRect.Y + selRect.Height, 1,
                        y + h - selRect.Y - selRect.Height);
                }
            }
            else
            {
                FillRect(g, m_darkShadow, x + w - 1, y, 1, h - 1);
            }
        }
    }

    /// <summary>
    /// Renderer for tabs above the content with minimal decoration (Java nested class <c>TopEmbeddedRenderer</c>).
    /// </summary>
    private sealed class TopEmbeddedRenderer : AbstractRenderer
    {
        /// <summary>Creates the renderer.</summary>
        /// <param name="tabPane">the pane.</param>
        public TopEmbeddedRenderer(CTabbedPane tabPane)
            : base(tabPane)
        {
        }

        /// <summary>Returns the tab-area insets (Java <c>getTabAreaInsets</c>): none, embedded tabs are minimal.</summary>
        /// <param name="insets">the defaults.</param>
        /// <returns>the empty insets.</returns>
        public override Padding GetTabAreaInsets(Padding insets)
        {
            _ = insets;
            return EMPTY_INSETS;
        }

        /// <summary>Returns the content-border insets (Java <c>getContentBorderInsets</c>): one pixel on top.</summary>
        /// <param name="defaultInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetContentBorderInsets(Padding defaultInsets)
        {
            _ = defaultInsets;
            return NORTH_INSETS;
        }

        /// <summary>Returns the tab insets (Java <c>getTabInsets</c>).</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabInsets(int tabIndex, Padding tabInsets)
        {
            _ = tabIndex;
            return Inset(tabInsets.Top, tabInsets.Left + 1, tabInsets.Bottom, tabInsets.Right);
        }

        /// <summary>Returns the pad insets of the selected tab (Java <c>getSelectedTabPadInsets</c>): none.</summary>
        /// <returns>the empty insets.</returns>
        public override Padding GetSelectedTabPadInsets() => EMPTY_INSETS;

        /// <summary>Paints no focus (Java <c>paintFocusIndicator</c>): minimal decoration is really minimal.</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected)
        {
            _ = g;
            _ = rects;
            _ = tabIndex;
            _ = iconRect;
            _ = textRect;
            _ = isSelected;
        }

        /// <summary>Fills the tab background (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            FillRect(g, m_selectColor, x, y, w, h);
        }

        /// <summary>Paints the tab border (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            g.TranslateTransform(x, y);

            var right = w;
            var bottom = h;

            if (IsFirstDisplayedTab(tabIndex, x, m_tabPane.Bounds.X))
            {
                if (isSelected)
                {
                    //	Left.
                    FillRect(g, m_selectHighlight, 0, 0, 1, bottom);
                    //	Top.
                    FillRect(g, m_selectHighlight, 0, 0, right - 1, 1);
                    //	Right.
                    FillRect(g, m_selectHighlight, right - 1, 0, 1, bottom);
                    //	Top-right corner.
                    FillRect(g, m_shadowColor, right - 1, 0, 1, 1);
                    //	Right.
                    FillRect(g, m_shadowColor, right, 1, 1, bottom);
                }
            }
            else
            {
                if (isSelected)
                {
                    FillRect(g, m_selectHighlight, 1, 1, 1, bottom - 1);
                    FillRect(g, m_selectHighlight, 2, 0, right - 3, 1);
                    FillRect(g, m_selectHighlight, right - 1, 1, 1, bottom - 1);

                    //	Left.
                    FillRect(g, m_shadowColor, 0, 1, 1, bottom - 1);
                    //	Top-left corner.
                    FillRect(g, m_shadowColor, 1, 0, 1, 1);
                    //	Top-right corner.
                    FillRect(g, m_shadowColor, right - 1, 0, 1, 1);
                    //	Right.
                    FillRect(g, m_shadowColor, right, 1, 1, bottom);
                }
                else
                {
                    FillRect(g, m_shadowColor, 0, 0, 1, bottom + 2 - bottom / 2);
                }
            }

            g.TranslateTransform(-x, -y);
        }

        /// <summary>Draws the top edge of the content border (Java <c>paintContentBorderTopEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public override void PaintContentBorderTopEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            _ = h;
            _ = drawBroken;
            _ = selRect;
            _ = isContentBorderPainted;
            FillRect(g, m_shadowColor, x, y, w, 1);
        }
    }

    /// <summary>
    /// Renderer for tabs below the content with minimal decoration (Java nested class <c>BottomEmbeddedRenderer</c>).
    /// </summary>
    private sealed class BottomEmbeddedRenderer : AbstractRenderer
    {
        /// <summary>Creates the renderer.</summary>
        /// <param name="tabPane">the pane.</param>
        public BottomEmbeddedRenderer(CTabbedPane tabPane)
            : base(tabPane)
        {
        }

        /// <summary>Returns the tab-area insets (Java <c>getTabAreaInsets</c>): none.</summary>
        /// <param name="insets">the defaults.</param>
        /// <returns>the empty insets.</returns>
        public override Padding GetTabAreaInsets(Padding insets)
        {
            _ = insets;
            return EMPTY_INSETS;
        }

        /// <summary>Returns the content-border insets (Java <c>getContentBorderInsets</c>): one pixel at the bottom.</summary>
        /// <param name="defaultInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetContentBorderInsets(Padding defaultInsets)
        {
            _ = defaultInsets;
            return SOUTH_INSETS;
        }

        /// <summary>Returns the pad insets of the selected tab (Java <c>getSelectedTabPadInsets</c>): none.</summary>
        /// <returns>the empty insets.</returns>
        public override Padding GetSelectedTabPadInsets() => EMPTY_INSETS;

        /// <summary>Returns the tab insets (Java <c>getTabInsets</c>): the defaults unchanged.</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabInsets(int tabIndex, Padding tabInsets)
        {
            _ = tabIndex;
            return Inset(tabInsets.Top, tabInsets.Left, tabInsets.Bottom, tabInsets.Right);
        }

        /// <summary>Paints no focus (Java <c>paintFocusIndicator</c>): minimal decoration is really minimal.</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected)
        {
            _ = g;
            _ = rects;
            _ = tabIndex;
            _ = iconRect;
            _ = textRect;
            _ = isSelected;
        }

        /// <summary>Fills the tab background (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            FillRect(g, m_selectColor, x, y, w + 1, h);
        }

        /// <summary>Paints the tab border (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            var bottom = h;
            var right = w + 1;

            g.TranslateTransform(x, y);

            if (IsFirstDisplayedTab(tabIndex, x, m_tabPane.Bounds.X))
            {
                if (isSelected)
                {
                    //	Selected and first in line.
                    FillRect(g, m_shadowColor, right, 0, 1, bottom - 1);
                    FillRect(g, m_shadowColor, right - 1, bottom - 1, 1, 1);
                    //	It is open to discussion whether the outer border of the tab should be painted, because in the
                    //	primary case it will not be visible anyway. Java's commented-out lines:
                    //	g.fillRect(0, bottom, right, 1);
                    //	g.fillRect(-1, 0, 1, bottom);
                    FillRect(g, m_selectHighlight, 0, 0, 1, bottom);
                    FillRect(g, m_selectHighlight, right - 1, 0, 1, bottom - 1);
                    FillRect(g, m_selectHighlight, 1, bottom - 1, right - 2, 1);
                }
            }
            else
            {
                if (isSelected)
                {
                    //	Selected and not first in line.
                    FillRect(g, m_shadowColor, 0, 0, 1, bottom - 1);
                    FillRect(g, m_shadowColor, 1, bottom - 1, 1, 1);
                    FillRect(g, m_shadowColor, right, 0, 1, bottom - 1);
                    FillRect(g, m_shadowColor, right - 1, bottom - 1, 1, 1);
                    //	Outside line:
                    //	g.fillRect(2, bottom, right - 3, 1);
                    FillRect(g, m_selectHighlight, 1, 0, 1, bottom - 1);
                    FillRect(g, m_selectHighlight, right - 1, 0, 1, bottom - 1);
                    FillRect(g, m_selectHighlight, 2, bottom - 1, right - 3, 1);
                }
                else
                {
                    FillRect(g, m_shadowColor, 1, h / 2, 1, h - (h / 2));
                }
            }

            g.TranslateTransform(-x, -y);
        }

        /// <summary>Draws the bottom edge of the content border (Java <c>paintContentBorderBottomEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public override void PaintContentBorderBottomEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            _ = drawBroken;
            _ = selRect;
            _ = isContentBorderPainted;
            FillRect(g, m_shadowColor, x, y + h - 1, w, 1);
        }
    }

    /// <summary>
    /// Renderer for tabs on the left with minimal decoration (Java nested class <c>LeftEmbeddedRenderer</c>).
    /// </summary>
    private sealed class LeftEmbeddedRenderer : AbstractRenderer
    {
        /// <summary>Creates the renderer.</summary>
        /// <param name="tabPane">the pane.</param>
        public LeftEmbeddedRenderer(CTabbedPane tabPane)
            : base(tabPane)
        {
        }

        /// <summary>Returns the tab-area insets (Java <c>getTabAreaInsets</c>): none.</summary>
        /// <param name="insets">the defaults.</param>
        /// <returns>the empty insets.</returns>
        public override Padding GetTabAreaInsets(Padding insets)
        {
            _ = insets;
            return EMPTY_INSETS;
        }

        /// <summary>Returns the content-border insets (Java <c>getContentBorderInsets</c>): one pixel on the left.</summary>
        /// <param name="defaultInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetContentBorderInsets(Padding defaultInsets)
        {
            _ = defaultInsets;
            return WEST_INSETS;
        }

        /// <summary>Returns the overlap of two runs (Java <c>getTabRunOverlay</c>): none.</summary>
        /// <param name="tabRunOverlay">the default.</param>
        /// <returns>zero.</returns>
        public override int GetTabRunOverlay(int tabRunOverlay)
        {
            _ = tabRunOverlay;
            return 0;
        }

        /// <summary>Whether a run is padded (Java <c>shouldPadTabRun</c>): never.</summary>
        /// <param name="run">the run.</param>
        /// <param name="aPriori">the base answer.</param>
        /// <returns><see langword="false"/>.</returns>
        public override bool ShouldPadTabRun(int run, bool aPriori)
        {
            _ = run;
            _ = aPriori;
            return false;
        }

        /// <summary>Returns the tab insets (Java <c>getTabInsets</c>): the defaults unchanged.</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabInsets(int tabIndex, Padding tabInsets)
        {
            _ = tabIndex;
            return Inset(tabInsets.Top, tabInsets.Left, tabInsets.Bottom, tabInsets.Right);
        }

        /// <summary>Returns the pad insets of the selected tab (Java <c>getSelectedTabPadInsets</c>): none.</summary>
        /// <returns>the empty insets.</returns>
        public override Padding GetSelectedTabPadInsets() => EMPTY_INSETS;

        /// <summary>Paints no focus (Java <c>paintFocusIndicator</c>): minimal decoration is really minimal.</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected)
        {
            _ = g;
            _ = rects;
            _ = tabIndex;
            _ = iconRect;
            _ = textRect;
            _ = isSelected;
        }

        /// <summary>Fills the tab background (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            FillRect(g, m_selectColor, x, y, w, h);
        }

        /// <summary>Paints the tab border (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            var bottom = h;
            var right = w;

            g.TranslateTransform(x, y);

            if (IsFirstDisplayedTab(tabIndex, y, m_tabPane.Bounds.Y))
            {
                if (isSelected)
                {
                    //	Selected and first in line.
                    FillRect(g, m_selectHighlight, 0, 0, right, 1);
                    FillRect(g, m_selectHighlight, 0, 0, 1, bottom - 1);
                    FillRect(g, m_selectHighlight, 1, bottom - 1, right - 1, 1);
                    FillRect(g, m_shadowColor, 0, bottom - 1, 1, 1);
                    FillRect(g, m_shadowColor, 1, bottom, right - 1, 1);
                    //	Outside line:
                    //	g.fillRect(-1, 0, 1, bottom - 1);
                }
            }
            else
            {
                if (isSelected)
                {
                    //	Selected but not first in line.
                    FillRect(g, m_selectHighlight, 1, 1, right - 1, 1);
                    FillRect(g, m_selectHighlight, 0, 2, 1, bottom - 2);
                    FillRect(g, m_selectHighlight, 1, bottom - 1, right - 1, 1);
                    FillRect(g, m_shadowColor, 1, 0, right - 1, 1);
                    FillRect(g, m_shadowColor, 0, 1, 1, 1);
                    FillRect(g, m_shadowColor, 0, bottom - 1, 1, 1);
                    FillRect(g, m_shadowColor, 1, bottom, right - 1, 1);
                    //	Outside line:
                    //	g.fillRect(-1, 2, 1, bottom - 3);
                }
                else
                {
                    FillRect(g, m_shadowColor, 0, 0, right / 3, 1);
                }
            }

            g.TranslateTransform(-x, -y);
        }

        /// <summary>Draws the left edge of the content border (Java <c>paintContentBorderLeftEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public override void PaintContentBorderLeftEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            _ = w;
            _ = drawBroken;
            _ = selRect;
            _ = isContentBorderPainted;
            FillRect(g, m_shadowColor, x, y, 1, h);
        }
    }

    /// <summary>
    /// Renderer for tabs on the right with minimal decoration (Java nested class <c>RightEmbeddedRenderer</c>).
    /// </summary>
    private sealed class RightEmbeddedRenderer : AbstractRenderer
    {
        /// <summary>Creates the renderer.</summary>
        /// <param name="tabPane">the pane.</param>
        public RightEmbeddedRenderer(CTabbedPane tabPane)
            : base(tabPane)
        {
        }

        /// <summary>Returns the tab-area insets (Java <c>getTabAreaInsets</c>): none.</summary>
        /// <param name="insets">the defaults.</param>
        /// <returns>the empty insets.</returns>
        public override Padding GetTabAreaInsets(Padding insets)
        {
            _ = insets;
            return EMPTY_INSETS;
        }

        /// <summary>Returns the content-border insets (Java <c>getContentBorderInsets</c>): one pixel on the right.</summary>
        /// <param name="defaultInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetContentBorderInsets(Padding defaultInsets)
        {
            _ = defaultInsets;
            return EAST_INSETS;
        }

        /// <summary>Returns the indent of a run (Java <c>getTabRunIndent</c>): four pixels per run.</summary>
        /// <param name="run">the run.</param>
        /// <returns>the indent.</returns>
        public override int GetTabRunIndent(int run) => 4 * run;

        /// <summary>Returns the overlap of two runs (Java <c>getTabRunOverlay</c>): none.</summary>
        /// <param name="tabRunOverlay">the default.</param>
        /// <returns>zero.</returns>
        public override int GetTabRunOverlay(int tabRunOverlay)
        {
            _ = tabRunOverlay;
            return 0;
        }

        /// <summary>Whether a run is padded (Java <c>shouldPadTabRun</c>): never.</summary>
        /// <param name="run">the run.</param>
        /// <param name="aPriori">the base answer.</param>
        /// <returns><see langword="false"/>.</returns>
        public override bool ShouldPadTabRun(int run, bool aPriori)
        {
            _ = run;
            _ = aPriori;
            return false;
        }

        /// <summary>Returns the tab insets (Java <c>getTabInsets</c>): the defaults unchanged.</summary>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="tabInsets">the defaults.</param>
        /// <returns>the insets.</returns>
        public override Padding GetTabInsets(int tabIndex, Padding tabInsets)
        {
            _ = tabIndex;
            return Inset(tabInsets.Top, tabInsets.Left, tabInsets.Bottom, tabInsets.Right);
        }

        /// <summary>Returns the pad insets of the selected tab (Java <c>getSelectedTabPadInsets</c>): none.</summary>
        /// <returns>the empty insets.</returns>
        public override Padding GetSelectedTabPadInsets() => EMPTY_INSETS;

        /// <summary>Paints no focus (Java <c>paintFocusIndicator</c>): minimal decoration is really minimal.</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="rects">the tab rectangles.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="iconRect">the icon rectangle.</param>
        /// <param name="textRect">the text rectangle.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintFocusIndicator(Graphics g, Rectangle[] rects, int tabIndex, Rectangle iconRect,
            Rectangle textRect, bool isSelected)
        {
            _ = g;
            _ = rects;
            _ = tabIndex;
            _ = iconRect;
            _ = textRect;
            _ = isSelected;
        }

        /// <summary>Fills the tab background (Java <c>paintTabBackground</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBackground(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            _ = tabIndex;
            _ = isSelected;
            FillRect(g, m_selectColor, x, y, w, h);
        }

        /// <summary>Paints the tab border (Java <c>paintTabBorder</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="tabIndex">the tab.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="isSelected">whether the tab is selected.</param>
        public override void PaintTabBorder(Graphics g, int tabIndex, int x, int y, int w, int h, bool isSelected)
        {
            var bottom = h;
            var right = w - 1;

            g.TranslateTransform(x + 1, y);

            if (IsFirstDisplayedTab(tabIndex, y, m_tabPane.Bounds.Y))
            {
                if (isSelected)
                {
                    //	Selected and first in line.
                    //	Outside lines:
                    //	g.fillRect(0, -1, right, 1);
                    //	g.fillRect(right, -1, 1, bottom);
                    FillRect(g, m_shadowColor, right - 1, bottom - 1, 1, 1);
                    FillRect(g, m_shadowColor, 0, bottom, right - 1, 1);
                    FillRect(g, m_selectHighlight, 0, 0, right - 1, 1);
                    FillRect(g, m_selectHighlight, right - 1, 0, 1, bottom - 1);
                    FillRect(g, m_selectHighlight, 0, bottom - 1, right - 1, 1);
                }
            }
            else
            {
                if (isSelected)
                {
                    //	Selected but not first in line.
                    FillRect(g, m_shadowColor, 0, -1, right - 1, 1);
                    FillRect(g, m_shadowColor, right - 1, 0, 1, 1);
                    //	Outside line:
                    //	g.fillRect(right, 0, 1, bottom);
                    FillRect(g, m_shadowColor, right - 1, bottom - 1, 1, 1);
                    FillRect(g, m_shadowColor, 0, bottom, right - 1, 1);
                    FillRect(g, m_selectHighlight, 0, 0, right - 1, 1);
                    FillRect(g, m_selectHighlight, right - 1, 1, 1, bottom - 2);
                    FillRect(g, m_selectHighlight, 0, bottom - 1, right - 1, 1);
                }
                else
                {
                    //	Not selected and not first in line.
                    FillRect(g, m_shadowColor, 2 * right / 3, 0, right / 3, 1);
                }
            }

            g.TranslateTransform(-x - 1, -y);
        }

        /// <summary>Draws the right edge of the content border (Java <c>paintContentBorderRightEdge</c>).</summary>
        /// <param name="g">the graphics context.</param>
        /// <param name="x">the x.</param>
        /// <param name="y">the y.</param>
        /// <param name="w">the width.</param>
        /// <param name="h">the height.</param>
        /// <param name="drawBroken">whether the edge is broken around the selected tab.</param>
        /// <param name="selRect">the selected tab's rectangle.</param>
        /// <param name="isContentBorderPainted">whether the content border is painted at all.</param>
        public override void PaintContentBorderRightEdge(Graphics g, int x, int y, int w, int h, bool drawBroken,
            Rectangle selRect, bool isContentBorderPainted)
        {
            _ = drawBroken;
            _ = selRect;
            _ = isContentBorderPainted;
            FillRect(g, m_shadowColor, x + w - 1, y, 1, h);
        }
    }
}