namespace org.adempiere.webui.@event;

/// <summary>
/// Minimal substitute for <c>org.zkoss.zk.ui.event.DropEvent</c>: the dragged component.
/// </summary>
public class DropEvent : ZkEvent
{
    /// <summary>Java <c>DropEvent(String, Component, Component dragged, Component target)</c>.</summary>
    public DropEvent(string? name, object? target, object? dragged)
        : base(name, target, null)
    {
        Dragged = dragged;
    }

    /// <summary>The dragged component (Java <c>getDragged()</c>).</summary>
    public object? Dragged { get; }

    /// <summary>Java ZK <c>getDragged()</c>.</summary>
    public object? getDragged() => Dragged;
}
