namespace org.adempiere.webui.part;

/// <summary>Port of <c>org.adempiere.webui.part.WindowContainer</c> (304 J, partial): the window tab container.</summary>
public class WindowContainer : AbstractUIPart
{
    private readonly List<(object? Component, string? Title, bool Closeable, bool Enable)> windows = [];

    /// <summary>The selected tab index (Java tabbox.getSelectedTab()).</summary>
    private int selectedIndex = -1;

    /// <summary>Java <c>WindowContainer()</c>.</summary>
    public WindowContainer()
    {
    }

    /// <inheritdoc />
    protected override object? doCreatePart(object? parent) => this;

    /// <summary>Java <c>createFrom(Tabbox)</c>.</summary>
    public static WindowContainer createFrom(object? tabbox) => new();

    /// <summary>Java <c>addWindow(Component, String, boolean)</c>.</summary>
    public void addWindow(object? comp, string? title, bool closeable) => windows.Add((comp, title, closeable, true));

    /// <summary>Java <c>addWindow(Component, String, boolean, boolean)</c>.</summary>
    public void addWindow(object? comp, string? title, bool closeable, bool enable) => windows.Add((comp, title, closeable, enable));

    /// <summary>Java <c>insertBefore(Tab, Component, String, boolean, boolean)</c>.</summary>
    public void insertBefore(object? refTab, object? comp, string? title, bool closeable, bool enable)
        => windows.Insert(0, (comp, title, closeable, enable));

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>insertAfter(Tab refTab, Component comp, String title, boolean closeable, boolean enable)</c>:
    /// inserts after the reference component (adds when the reference is null).</summary>
    public void insertAfter(object? refTab, object? comp, string? title, bool closeable, bool enable)
    {
        if (refTab is null)
        {
            addWindow(comp, title, closeable, enable);
            return;
        }

        var index = windows.FindIndex(w => ReferenceEquals(w.Component, refTab));
        if (index >= 0 && index + 1 <= windows.Count)
        {
            windows.Insert(index + 1, (comp, title, closeable, enable));
        }
        else
        {
            windows.Add((comp, title, closeable, enable));
        }
    }

    /// <summary>Java <c>setSelectedTab(Tab tab)</c>.</summary>
    public void setSelectedTab(object? tab)
    {
        selectedIndex = tab is null ? -1 : windows.FindIndex(w => ReferenceEquals(w.Component, tab));
    }

    /// <summary>Java <c>getSelectedTab()</c>: the component of the selected tab.</summary>
    public object? getSelectedTab()
        => selectedIndex >= 0 && selectedIndex < windows.Count ? windows[selectedIndex].Component : null;

    /// <summary>Java <c>closeActiveWindow()</c>: closes (removes) the selected tab; true when it was closed.</summary>
    public bool closeActiveWindow()
    {
        if (selectedIndex < 0 || selectedIndex >= windows.Count)
        {
            return false;
        }

        windows.RemoveAt(selectedIndex);
        if (selectedIndex >= windows.Count)
        {
            selectedIndex = windows.Count - 1;
        }

        return true;
    }

    /// <summary>Java <c>setTabTitle(int tabNo, String title, String tooltip)</c>: sets the title (and tooltip) of the tab.</summary>
    public void setTabTitle(int tabNo, string? title, string? tooltip)
    {
        if (tabNo >= 0 && tabNo < windows.Count)
        {
            var w = windows[tabNo];
            windows[tabNo] = (w.Component, title, w.Closeable, w.Enable);
        }
    }

    /// <summary>Java <c>getComponent()</c>: the tabbox (the container itself in the port).</summary>
    public new object getComponent() => this;
}

