namespace org.adempiere.webui.@event;

public class ContextMenuEvent
{
    private readonly string contextEvent;

    /// <summary>Creates the event.</summary>
    public ContextMenuEvent(string contextEvent) => this.contextEvent = contextEvent;

    /// <summary>The context event name.</summary>
    public string getContextEvent() => contextEvent;
}

/// <summary>Port of <c>ContextMenuListener</c> (29 J).</summary>
