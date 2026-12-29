namespace org.adempiere.webui.part;

/// <summary>Port of <c>org.adempiere.webui.part.MultiTabPart</c> (94 J, partial): the multi-tab part.</summary>
public class MultiTabPart : AbstractUIPart
{
    private readonly List<(object? Component, string? Title, bool Closeable, bool Enable)> tabs = [];

    /// <summary>Java <c>MultiTabPart()</c>.</summary>
    public MultiTabPart()
    {
    }

    /// <inheritdoc />
    protected override object? doCreatePart(object? parent) => this;

    /// <summary>Java <c>addTab(Component, String, boolean)</c>.</summary>
    public void addTab(object? comp, string? title, bool closeable) => tabs.Add((comp, title, closeable, true));

    /// <summary>Java <c>addTab(Component, String, boolean, boolean)</c>.</summary>
    public void addTab(object? comp, string? title, bool closeable, bool enable) => tabs.Add((comp, title, closeable, enable));

    /// <summary>Java <c>setSelectedTab(Tab)</c>.</summary>
    public void setSelectedTab(object? tab) => selectedTab = tab;

    /// <summary>The selected tab.</summary>
    public object? selectedTab { get; private set; }

    /// <summary>Java <c>removeTab()</c>.</summary>
    public void removeTab()
    {
        if (tabs.Count > 0)
        {
            tabs.RemoveAt(tabs.Count - 1);
        }
    }

    /// <summary>Java <c>getComponent()</c> (a Tabbox in Java).</summary>
    public override object? getComponent() => this;

    /// <summary>The style of the part's component (Java <c>winMain.getComponent().setStyle(...)</c>; the port has no
    /// ZK Tabbox, so the style is recorded on the part).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>setStyle(String)</c> on the part's component.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getStyle()</c> on the part's component.</summary>
    public string? getStyle() => Style;
}
