using org.adempiere.webui.panel;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabpanel</c> (89 J): enabled, tabLevel, the linked tab and the
/// onClose handler (Java <see cref="ITabOnCloseHandler"/>).</summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java extends the ZK <c>org.zkoss.zul.Tabpanel</c> (children/size state and <c>getLinkedTab()</c>/<c>detach()</c>
/// from the ZK component) → the ported <see cref="Tabpanel"/> keeps those members; <see cref="Tabbox"/> pairs each tab with
/// its panel by index when they are appended.</item>
/// <item><c>setOnCloseHandler(ITabOnCloseHandler)</c> is the Java method; the previous port's <c>Action</c> overload is kept
/// as a compatibility helper (the handler is called with no argument).</item>
/// </list>
/// </remarks>
public class Tabpanel
{
    /// <summary>The ZK zclass (Java ZK <c>getZclass()</c>/<c>setZclass(String)</c>; WindowContainer sets
    /// "desktop-tabpanel").</summary>
    public string? Zclass { get; private set; }

    /// <summary>Java ZK <c>setZclass(String)</c>.</summary>
    public void setZclass(string? zclass) => Zclass = zclass;

    /// <summary>Java ZK <c>getZclass()</c>.</summary>
    public string? getZclass() => Zclass;

    /// <summary>Java ZK <c>getFirstChild()</c>: the first child panel content, or null.</summary>
    public object? getFirstChild() => Children.Count > 0 ? Children[0] : null;

    /// <summary>The child components (Java ZK <c>getChildren()</c>).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
    public string? Height { get; private set; }

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child)
    {
        if (child is not null)
        {
            Children.Add(child);
        }
    }

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>; WAcctViewer sets "position: relative" on the
    /// result tab panel).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Enabled.</summary>
    public bool Enabled { get; private set; }

    /// <summary>Tab level.</summary>
    public int tabLevel { get; private set; }

    /// <summary>The on-close handler action (Java ITabOnCloseHandler).</summary>
    public Action? onCloseHandler { get; set; }

    /// <summary>Java <c>ITabOnCloseHandler onCloseHandler</c>.</summary>
    private ITabOnCloseHandler? onCloseHandlerInterface;

    /// <summary>The linked tab (Java ZK <c>getLinkedTab()</c>).</summary>
    private Tab? linkedTab;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

    /// <summary>Java ZK <c>getLinkedTab()</c>.</summary>
    public Tab? getLinkedTab() => linkedTab;

    /// <summary>Java ZK <c>setLinkedTab(Tab)</c> (port helper used when the tab and panel are paired in a tabbox).</summary>
    public void setLinkedTab(Tab? tab) => linkedTab = tab;

    /// <summary>Java ZK <c>detach()</c>.</summary>
    public void detach() => Detached = true;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>getTabLevel</c>.</summary>
    public int getTabLevel() => tabLevel;

    /// <summary>Java <c>setTabLevel</c>.</summary>
    public void setTabLevel(int l) => tabLevel = l;

    /// <summary>Java <c>onClose()</c>: calls the registered <see cref="ITabOnCloseHandler"/>; without a handler it performs
    /// the Java default close (select the preceding tab when the linked tab is selected, detach the panel and the tab). The
    /// previous port's <c>Action</c> handler remains supported as a compatibility fallback.</summary>
    public void onClose()
    {
        if (onCloseHandlerInterface is not null)
        {
            onCloseHandlerInterface.onClose(this);
            return;
        }

        if (onCloseHandler is not null)
        {
            onCloseHandler();
            return;
        }

        var tab = getLinkedTab();
        if (tab?.getTabbox() is Tabbox tabbox)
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

        detach();
        tab?.detach();
    }

    /// <summary>Java <c>setOnCloseHandler(ITabOnCloseHandler)</c>.</summary>
    public void setOnCloseHandler(ITabOnCloseHandler handler)
    {
        onCloseHandlerInterface = handler;
        onCloseHandler = null;
    }

    /// <summary>Port-compatibility overload of the previous partial port: an <see cref="Action"/> close handler.</summary>
    public void setOnCloseHandler(Action handler)
    {
        onCloseHandler = handler;
        onCloseHandlerInterface = null;
    }
}
