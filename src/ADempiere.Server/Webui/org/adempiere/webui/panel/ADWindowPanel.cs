using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.part;
using org.adempiere.webui.session;
using org.adempiere.webui.util;
using org.zkoss.zk.ui.@event;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.ADWindowPanel</c> (289 J): the concrete window panel. It is the panel part of a
/// window: <c>doCreatePart</c> builds the Borderlayout (north toolbar, south status bar, optional west/east tab selection
/// region and center tab body), <c>createADTab</c> creates the real <see cref="Component.CompositeADTab"/> container,
/// <c>initPanel</c> performs the Java post-initialisation (embedded sub-panels, focus, single-tab navigation side bar) and the
/// nested close/select handlers perform the tab close (Java <c>TabOnCloseHanlder</c>) and tab select (Java anonymous
/// <c>ITabOnSelectHandler</c>, scroll to the current row) behaviour.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK <c>Borderlayout</c>, <c>North</c>, <c>South</c>, <c>West</c>, <c>East</c>, <c>Center</c> and <c>Vbox</c> → the
/// ported component stand-ins. The port's <c>Borderlayout</c> is not an <c>HtmlBasedComponent</c>, so the region
/// <c>setParent(layout)</c> calls are honoured by the region classes (they register themselves in the layout's North/Center
/// slot) and <c>Borderlayout.appendChild</c> records the layout as the region parent. The layout also gained Java's
/// <c>getAttribute/setAttribute</c> so the <c>ITabOnSelectHandler</c> attribute can be stored.</item>
/// <item><c>CompositeADTab</c> is the real class Java's <c>createADTab</c> returns (the port's
/// <c>CompositeADTab : AbstractADTab : AbstractUIPart</c>; it is itself still a partial port - its ZK Div body and
/// button-list rendering are not ported, but the tab-panel list, labels, selection and external-selection behaviour are).
/// Its <c>ADButtonTabList</c> selection component is now a <c>Panel</c>/<c>HtmlBasedComponent</c>, so
/// <c>getTabSelectionComponent().setParent(west|east)</c> and the <c>adwindow-nav-content</c> sclass work as in Java.
/// <c>IADTab</c> now extends the ported <c>UIPart</c> (as Java <c>IADTab extends UIPart</c>), so
/// <c>adTab.createPart(contentArea)</c> is called through the interface.</item>
/// <item><c>org.zkforge.keylistener.Keylistener</c> → the ported <c>component.Keylistener</c> (control-key string,
/// auto-blur state, listeners); the ZK client key event dispatch is not ported. It is attached to the status bar as in
/// Java and listens for <c>Events.ON_CTRL_KEY</c> on both the toolbar and this panel.</item>
/// <item>The Java anonymous <c>ITabOnSelectHandler</c> → the nested <see cref="TabOnSelectHandler"/> (plus the port helper
/// <see cref="onSelect"/>, which was the previous stub's public member); the Java inner <c>TabOnCloseHanlder</c> (sic) →
/// the nested <see cref="TabOnCloseHanlder"/> (plus the port helper <see cref="onClose"/>).</item>
/// <item><c>Tabpanel.getLinkedTab()</c>/<c>detach()</c>, <c>Tab.getTabbox()</c>/<c>detach()</c> and
/// <c>Tabbox.getSelectedTab()</c>/<c>setSelectedIndex(int)</c> → support members added to the ported
/// <see cref="Component.Tabpanel"/>, <see cref="Component.Tab"/>/<see cref="Component.Tabbox"/> (which now pair tabs and
/// panels by index, like ZK). <c>Tabpanel.setOnCloseHandler(ITabOnCloseHandler)</c> is the Java method; the previous
/// port's <c>Action</c> overload remains. The close handler is installed when the parent is a <c>Tabpanel</c>.</item>
/// <item><c>SessionManager.getUserPreference()</c> can be <see langword="null"/> in the port (no servlet-session preference
/// in the cache), so the Java placement/collapsible reads fall back to left placement and non-collapsible (Java assumes
/// non-null). The right placement is the <c>else</c> branch as in Java (anything but null/"left").</item>
/// <item><c>SessionManager.getAppDesktop()</c> returns <see langword="object"/> in the port; the close handler casts it to
/// <see cref="org.adempiere.webui.desktop.IDesktop"/> before <c>unregisterWindow</c>.</item>
/// <item><c>ADTabPanel.setFocus(true)</c> is the ZK <c>Component.setFocus(boolean)</c> call (ADTabPanel extends ZK Div); the
/// ported <see cref="ADTabPanel.setFocus(bool)"/> delegates to the existing <c>focus()</c>. The scroll-to-current-row and
/// <c>includedAutoResize</c> calls use the ported <c>GridPanel.scrollToCurrentRow</c>/<c>ADTabPanel.includedAutoResize</c>.</item>
/// <item><b>Base-class gap carried over (not introduced here):</b> <c>AbstractADWindowPanel.initPanel</c>/<c>initTab</c> are
/// still the partial port's stubs (they do not yet build the <c>GridWindowVO</c>/<c>GridWindow</c>/tabs), so the
/// <c>super.initPanel(adWindowId, query)</c> call below currently only returns <see langword="true"/>. The Java
/// post-initialisation inside this override is ported in full and is safe for the current base (the toolbar and status bar
/// are real objects created by <c>AbstractADWindowPanel.initComponents</c>, registered with the panel as their listener).
/// <c>ADWindow.doCreatePart</c> now calls <c>ADWindowPanel.createPart(parent)</c> before <c>initPanel</c>, as in Java.</item>
/// </list>
/// </remarks>
public class ADWindowPanel : AbstractADWindowPanel
{
    /// <summary>Java <c>private Center contentArea</c>: the center region holding the tab body.</summary>
    private Component.Center? contentArea;

    /// <summary>Java <c>private West west</c>: the left tab-selection region.</summary>
    private Component.West? west;

    /// <summary>Java <c>private East east</c>: the right tab-selection region.</summary>
    private Component.East? east;

    /// <summary>Java <c>private Keylistener keyListener</c>: the control-key listener attached to the status bar.</summary>
    private Component.Keylistener? keyListener;

    /// <summary>Java <c>ADWindowPanel(Properties ctx, int windowNo)</c> (non-embedded mode).</summary>
    public ADWindowPanel(IDictionary<string, object?> ctx, int windowNo)
        : base(ctx, windowNo)
    {
    }

    /// <summary>Java <c>ADWindowPanel(Properties ctx, int windowNo, GridWindow gridWindow, int tabIndex, IADTabPanel
    /// tabPanel)</c> (embedded mode when <paramref name="tabIndex"/> &gt;= 0).</summary>
    public ADWindowPanel(IDictionary<string, object?> ctx, int windowNo, GridWindow? gridWindow, int tabIndex,
        IADTabPanel? tabPanel)
        : base(ctx, windowNo, gridWindow, tabIndex, tabPanel)
    {
    }

    /// <summary>Port-compatibility constructor for the previous partial port's four-argument signature (Java has no such
    /// constructor): the embedded tab index is resolved from the grid window and the tab panel's grid tab when possible,
    /// otherwise -1 (non-embedded).</summary>
    public ADWindowPanel(IDictionary<string, object?> ctx, int windowNo, object? gridWindow, object? tabPanel)
        : this(ctx, windowNo, gridWindow as GridWindow, TabIndexFor(gridWindow, tabPanel), tabPanel as IADTabPanel)
    {
    }

    /// <summary>Resolves the tab index of a grid tab panel inside a grid window (port helper for the compatibility ctor).</summary>
    private static int TabIndexFor(object? gridWindow, object? tabPanel)
    {
        if (gridWindow is GridWindow window && tabPanel is IADTabPanel panel && panel.getGridTab() is GridTab tab)
        {
            return window.GetTabIndex(tab);
        }

        return -1;
    }

    /// <inheritdoc />
    protected override object? doCreatePart(object? parent)
    {
        layout = new Component.Borderlayout();
        if (parent != null)
        {
            layout.setParent(parent);
            layout.setStyle("position:absolute");
            layout.setHeight("100%");
            layout.setWidth("100%");
        }
        else
        {
            layout.setPage(page);
        }

        if (!isEmbedded())
        {
            var n = new Component.North();
            n.setParent(layout);
            n.setCollapsible(false);
            n.setFlex(true);
            var box = new Component.Vbox();
            box.setWidth("100%");
            toolbar.setParent(box);
            box.setParent(n);
            toolbar.setWindowNo(getWindowNo());
            //	FR [ 588 ]
            var s = new Component.South();
            layout.appendChild(s);
            s.setCollapsible(false);
            statusBar!.setParent(s);
        }
        else
        {
            var s = new Component.South();
            layout.appendChild(s);
            s.setCollapsible(false);
            statusBar!.setParent(s);
        }

        LayoutUtils.addSclass("adwindow-status", statusBar!);

        if (!isEmbedded() && adTab?.isUseExternalSelection() == true)
        {
            var userPreference = SessionManager.getUserPreference();
            var tabPlacement = userPreference?.getProperty(UserPreference.P_WINDOW_TAB_PLACEMENT);
            if (string.IsNullOrEmpty(tabPlacement) || "left".Equals(tabPlacement, StringComparison.OrdinalIgnoreCase))
            {
                west = new Component.West();
                layout.appendChild(west);
                west.setSplittable(false);
                west.setAutoscroll(true);
                west.setFlex(true);
                LayoutUtils.addSclass("adwindow-nav adwindow-left-nav", west);
                adTab.setTabplacement(Component.IADTab.LEFT);
                if (adTab.getTabSelectionComponent() is Component.HtmlBasedComponent leftNav)
                {
                    leftNav.setParent(west);
                }

                if (userPreference?.isPropertyBool(UserPreference.P_WINDOW_TAB_COLLAPSIBLE) == true)
                {
                    west.setTitle(Msg.GetElement(Env.GetCtx(), "AD_Tab_ID"));
                    west.setCollapsible(true);
                }
            }
            else
            {
                east = new Component.East();
                layout.appendChild(east);
                east.setSplittable(false);
                east.setAutoscroll(true);
                east.setFlex(true);
                LayoutUtils.addSclass("adwindow-nav adwindow-right-nav", east);
                adTab.setTabplacement(Component.IADTab.RIGHT);
                if (adTab.getTabSelectionComponent() is Component.HtmlBasedComponent rightNav)
                {
                    rightNav.setParent(east);
                }

                if (userPreference?.isPropertyBool(UserPreference.P_WINDOW_TAB_COLLAPSIBLE) == true)
                {
                    east.setTitle(Msg.GetElement(Env.GetCtx(), "AD_Tab_ID"));
                    east.setCollapsible(true);
                }
            }

            if (adTab.getTabSelectionComponent() is Component.HtmlBasedComponent navContent)
            {
                LayoutUtils.addSclass("adwindow-nav-content", navContent);
            }
        }

        contentArea = new Component.Center();
        contentArea.setParent(layout);
        contentArea.setAutoscroll(true);
        contentArea.setFlex(true);
        adTab!.createPart(contentArea);

        if (parent is Component.Tabpanel tabPanel)
        {
            var handler = new TabOnCloseHanlder(this);
            tabPanel.setOnCloseHandler(handler);
        }

        if (!isEmbedded())
        {
            if (keyListener != null)
            {
                keyListener.detach();
            }

            keyListener = new Component.Keylistener();
            statusBar!.appendChild(keyListener);
            keyListener.setCtrlKeys("#f1#f2$#f2#f3#f4#f5#f6#f7#f8#f9#f10#f11#f12^f^i^n^s^d@#left@#right@#up@#down@#pgup@#pgdn@p^p@z@x");
            keyListener.addEventListener(Events.ON_CTRL_KEY, toolbar);
            keyListener.addEventListener(Events.ON_CTRL_KEY, this);
            keyListener.setAutoBlur(false);
        }

        layout.setAttribute(ITabOnSelectHandler.ATTRIBUTE_KEY, new TabOnSelectHandler(this));

        return layout;
    }

    /// <inheritdoc />
    protected override Component.IADTab createADTab()
    {
        var composite = new Component.CompositeADTab();
        return composite;
    }

    /// <inheritdoc />
    public override Component.Borderlayout? getComponent() => layout;

    /// <summary>Java <c>onSelect()</c> (the logic of the layout's anonymous <c>ITabOnSelectHandler</c>): when the selected
    /// tab panel is an <see cref="ADTabPanel"/> in grid view, scroll its list panel to the current row.</summary>
    public void onSelect()
    {
        var selected = getADTab()?.getSelectedTabpanel();
        if (selected is ADTabPanel adTabpanel && adTabpanel.isGridView()
            && adTabpanel.getGridView() is Component.GridPanel gridPanel)
        {
            gridPanel.scrollToCurrentRow();
        }
    }

    /// <inheritdoc />
    public override bool initPanel(int adWindowId, MQuery? query)
    {
        var retValue = base.initPanel(adWindowId, query);

        if (toolbar.getCurrentPanel() is ADTabPanel tabPanel)
        {
            var includedPanel = tabPanel.getIncludedPanel();
            if (includedPanel != null && includedPanel.Count > 0)
            {
                foreach (var panel in includedPanel)
                {
                    tabPanel.includedAutoResize(panel);
                }
            }

            tabPanel.setFocus(true);
        }

        if (adTab?.getTabCount() == 1)
        {
            if (west != null)
            {
                west.setVisible(false);
            }
            else if (east != null)
            {
                east.setVisible(false);
            }
        }

        return retValue;
    }

    /// <summary>Java <c>TabOnCloseHanlder.onClose(Tabpanel)</c> (the previous stub's public member): after
    /// <see cref="AbstractADWindowPanel.onExit"/> allows the close, selects the tab before the closed one when it was
    /// selected, detaches the panel and its tab, and unregisters the window number from the desktop.</summary>
    public void onClose(object? tabPanel)
    {
        if (tabPanel is not Component.Tabpanel panel)
        {
            return;
        }

        if (!onExit())
        {
            return;
        }

        var tab = panel.getLinkedTab();
        if (tab?.getTabbox() is Component.Tabbox tabbox)
        {
            if (ReferenceEquals(tabbox.getSelectedTab(), tab))
            {
                var tabs = tabbox.getTabs();
                var childs = tabs is not null ? tabs.getChildren() : new List<object?>();
                for (var i = 0; i < childs.Count; i++)
                {
                    if (ReferenceEquals(childs[i], tab))
                    {
                        if (i > 0)
                        {
                            tabbox.setSelectedIndex(i - 1);
                        }

                        break;
                    }
                }
            }
        }

        panel.detach();
        tab?.detach();
        if (getWindowNo() > 0 && SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            desktop.unregisterWindow(getWindowNo());
        }
    }

    /// <summary>Java inner class <c>TabOnCloseHanlder</c> (the Java spelling is kept): delegates to
    /// <see cref="onClose(object?)"/>.</summary>
    private sealed class TabOnCloseHanlder : ITabOnCloseHandler
    {
        private readonly ADWindowPanel panel;

        /// <summary>Creates the handler of the given window panel.</summary>
        public TabOnCloseHanlder(ADWindowPanel panel) => this.panel = panel;

        /// <inheritdoc />
        public void onClose(Component.Tabpanel tabPanel) => panel.onClose(tabPanel);
    }

    /// <summary>Java anonymous <c>ITabOnSelectHandler</c> installed on the layout attribute: delegates to
    /// <see cref="onSelect"/>.</summary>
    private sealed class TabOnSelectHandler : ITabOnSelectHandler
    {
        private readonly ADWindowPanel panel;

        /// <summary>Creates the handler of the given window panel.</summary>
        public TabOnSelectHandler(ADWindowPanel panel) => this.panel = panel;

        /// <inheritdoc />
        public void onSelect() => panel.onSelect();
    }
}
