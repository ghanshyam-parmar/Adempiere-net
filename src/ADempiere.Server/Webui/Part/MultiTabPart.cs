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
    protected override object? DoCreatePart(object? parent) => this;

    /// <summary>Java <c>addTab(Component, String, boolean)</c>.</summary>
    public void AddTab(object? comp, string? title, bool closeable) => tabs.Add((comp, title, closeable, true));

    /// <summary>Java <c>addTab(Component, String, boolean, boolean)</c>.</summary>
    public void AddTab(object? comp, string? title, bool closeable, bool enable) => tabs.Add((comp, title, closeable, enable));

    /// <summary>Java <c>setSelectedTab(Tab)</c>.</summary>
    public void SetSelectedTab(object? tab) => SelectedTab = tab;

    /// <summary>The selected tab.</summary>
    public object? SelectedTab { get; private set; }

    /// <summary>Java <c>removeTab()</c>.</summary>
    public void RemoveTab()
    {
        if (tabs.Count > 0)
        {
            tabs.RemoveAt(tabs.Count - 1);
        }
    }

    /// <summary>Java <c>getComponent()</c> (a Tabbox in Java).</summary>
    public override object? GetComponent() => this;
}
