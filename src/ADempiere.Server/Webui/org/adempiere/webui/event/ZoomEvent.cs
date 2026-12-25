namespace org.adempiere.webui.@event;

public class ZoomEvent : ZkEvent
{
    private const string EVENT_NAME = "onZoom";

    /// <summary>Creates the event.</summary>
    public ZoomEvent(object? target, object? data) : base(EVENT_NAME, target, data)
    {
    }
}

/// <summary>Port of <c>ToolbarListener</c> (142 J): the window-toolbar action callbacks.</summary>
