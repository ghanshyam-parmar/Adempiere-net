namespace org.adempiere.webui.@event;

/// <summary>
/// Minimal substitute for <c>org.zkoss.zk.ui.event.OpenEvent</c> (the ZK "open" event of a collapsible region): the
/// new open state.
/// </summary>
public class OpenEvent : ZkEvent
{
    /// <summary>Java <c>OpenEvent(String, Component, boolean)</c>.</summary>
    public OpenEvent(string? name, object? target, bool open)
        : base(name, target, null)
    {
        Open = open;
    }

    /// <summary>The open state (Java <c>isOpen()</c>).</summary>
    public bool Open { get; }

    /// <summary>Java ZK <c>isOpen()</c>.</summary>
    public bool isOpen() => Open;
}
