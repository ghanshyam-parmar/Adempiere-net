namespace org.adempiere.webui.@event;

/// <summary>
/// Minimal substitute for <c>org.zkoss.zk.ui.event.SizeEvent</c> (the ZK component-resize event): the new width and
/// height as ZK size strings ("500px").
/// </summary>
public class SizeEvent : ZkEvent
{
    /// <summary>Java <c>SizeEvent(String, Component, String width, String height)</c>.</summary>
    public SizeEvent(string? name, object? target, string? width, string? height)
        : base(name, target, null)
    {
        Width = width;
        Height = height;
    }

    /// <summary>The new width (Java <c>getWidth()</c>).</summary>
    public string? Width { get; }

    /// <summary>The new height (Java <c>getHeight()</c>).</summary>
    public string? Height { get; }

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;
}
