namespace org.adempiere.webui.part;

/// <summary>Port of <c>org.adempiere.webui.part.WindowContainer</c> (304 J, partial): the window tab container.</summary>
public class WindowContainer : AbstractUIPart
{
    private readonly List<(object? Component, string? Title, bool Closeable, bool Enable)> windows = [];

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
}

