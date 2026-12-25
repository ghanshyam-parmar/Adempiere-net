namespace org.adempiere.webui.@event;

public class ZkEvent
{
    /// <summary>Java <c>Event.getName()</c>.</summary>
    public string? Name { get; }

    /// <summary>Java <c>Event.getTarget()</c>.</summary>
    public object? Target { get; }

    /// <summary>Java <c>Event.getData()</c>.</summary>
    public object? Data { get; }

    /// <summary>Java <c>Event(String, Component, Object)</c>.</summary>
    /// <param name="name">the event name.</param>
    /// <param name="target">the target.</param>
    /// <param name="data">the data.</param>
    public ZkEvent(string? name, object? target, object? data)
    {
        Name = name;
        Target = target;
        Data = data;
    }

    /// <summary>Java <c>getName()</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java <c>getTarget()</c>.</summary>
    public object? getTarget() => Target;

    /// <summary>Java <c>getData()</c>.</summary>
    public object? getData() => Data;
}

/// <summary>Minimal substitute for <c>org.zkoss.zul.event.ListDataEvent</c> (type constants + constructor data).</summary>
