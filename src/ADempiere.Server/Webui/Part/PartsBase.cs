namespace Adempiere.Server.Webui.Part;

/// <summary>Port of <c>org.adempiere.webui.part.UIPart</c> (28 J): the UI part contract.</summary>
public interface UIPart
{
    /// <summary>Java <c>createPart(Object parent)</c>.</summary>
    object? CreatePart(object? parent);

    /// <summary>Java <c>getComponent()</c>.</summary>
    object? GetComponent();
}

/// <summary>Port of <c>org.adempiere.webui.part.AbstractUIPart</c> (46 J): the abstract UI part base.</summary>
public abstract class AbstractUIPart : UIPart
{
    /// <summary>Java protected Page page.</summary>
    protected object? page;

    /// <inheritdoc />
    public object? CreatePart(object? parent) => DoCreatePart(parent);

    /// <summary>Java <c>doCreatePart(Component parent)</c>.</summary>
    protected abstract object? DoCreatePart(object? parent);

    /// <inheritdoc />
    public virtual object? GetComponent() => null;
}

/// <summary>Port of <c>org.adempiere.webui.part.ITabOnSelectHandler</c> (30 J).</summary>
public interface ITabOnSelectHandler
{
    /// <summary>The attribute key.</summary>
    public const string ATTRIBUTE_KEY = "TabOnSelectHandler";

    /// <summary>Java <c>onSelect()</c>.</summary>
    void OnSelect();
}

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

/// <summary>Port of <c>org.adempiere.webui.part.WindowContainer</c> (304 J, partial): the window tab container.</summary>
public class WindowContainer : AbstractUIPart
{
    private readonly List<(object? Component, string? Title, bool Closeable, bool Enable)> windows = [];

    /// <summary>Java <c>WindowContainer()</c>.</summary>
    public WindowContainer()
    {
    }

    /// <inheritdoc />
    protected override object? DoCreatePart(object? parent) => this;

    /// <summary>Java <c>createFrom(Tabbox)</c>.</summary>
    public static WindowContainer CreateFrom(object? tabbox) => new();

    /// <summary>Java <c>addWindow(Component, String, boolean)</c>.</summary>
    public void AddWindow(object? comp, string? title, bool closeable) => windows.Add((comp, title, closeable, true));

    /// <summary>Java <c>addWindow(Component, String, boolean, boolean)</c>.</summary>
    public void AddWindow(object? comp, string? title, bool closeable, bool enable) => windows.Add((comp, title, closeable, enable));

    /// <summary>Java <c>insertBefore(Tab, Component, String, boolean, boolean)</c>.</summary>
    public void InsertBefore(object? refTab, object? comp, string? title, bool closeable, bool enable)
        => windows.Insert(0, (comp, title, closeable, enable));

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
