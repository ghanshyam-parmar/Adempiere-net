namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabpanel</c> (89 J): enabled, tabLevel, onClose + handler.</summary>
public class Tabpanel
{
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

    /// <summary>Enabled.</summary>
    public bool Enabled { get; private set; }

    /// <summary>Tab level.</summary>
    public int tabLevel { get; private set; }

    /// <summary>The on-close handler action (Java ITabOnCloseHandler).</summary>
    public Action? onCloseHandler { get; set; }

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>getTabLevel</c>.</summary>
    public int getTabLevel() => tabLevel;

    /// <summary>Java <c>setTabLevel</c>.</summary>
    public void setTabLevel(int l) => tabLevel = l;

    /// <summary>Java <c>onClose()</c>: calls the handler.</summary>
    public void onClose() => onCloseHandler?.Invoke();

    /// <summary>Java <c>setOnCloseHandler(ITabOnCloseHandler)</c>.</summary>
    public void setOnCloseHandler(Action handler) => onCloseHandler = handler;
}
